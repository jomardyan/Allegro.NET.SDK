using System.Collections;
using System.Net;
using System.Reflection;
using System.Text.Json.Nodes;
using Microsoft.OpenApi.Any;
using System.Web;
using AllegroApi.Configuration;
using Microsoft.OpenApi.Models;
using Microsoft.OpenApi.Readers;

namespace AllegroApi.Tests.Clients;

/// <summary>
/// Exercise the public clients against a local handler backed by the checked-in OpenAPI snapshot.
/// The scenario tests cover business inputs and assert the deserialized field values separately.
/// </summary>
public class OpenApiContractTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PublicClients_ReachAllCurrentOperationsWithDeclaredHeadersAndQueryParameters(bool includeOptional)
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "swagger.yaml"));
        var spec = new OpenApiStreamReader().Read(stream, out _);
        var operations = spec.Paths.SelectMany(path => path.Value.Operations.Select(entry =>
                new Route(entry.Key, path.Key, entry.Value)))
            .OrderBy(route => route.Path.Count(c => c == '{')).ToList();
        Assert.NotEmpty(operations);

        var handler = new Probe(operations);
        using var http = new HttpClient(handler);
        using var sdk = new AllegroApiClient(http, new AllegroApiOptions { AccessToken = "fixture", MaxRetryAttempts = 0 });
        var clients = typeof(AllegroApiClient).GetProperties()
            .Where(p => p.PropertyType.Namespace == typeof(AllegroApi.Clients.ProductClient).Namespace)
            .Select(p => p.GetValue(sdk)!).Append(sdk.Messaging.Beta);

        var seen = new HashSet<Route>();
        var errors = new List<string>();
        foreach (var client in clients)
        {
            var methods = client.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
            foreach (var method in methods.Where(m => typeof(Task).IsAssignableFrom(m.ReturnType) && !m.IsDefined(typeof(ObsoleteAttribute))))
            {
                var name = $"{client.GetType().Name}.{method.Name}";
                handler.Request = null;
                try
                {
                    var arguments = method.GetParameters().Select(p => Argument(p, includeOptional)).ToArray();
                    await (Task)method.Invoke(client, arguments)!;
                }
                catch (RequestCapturedException) { }
                catch (Exception ex)
                {
                    var cause = ex.InnerException ?? ex;
                    errors.Add($"{name} failed. {cause.Message}");
                    continue;
                }

                if (handler.Request is not { } request)
                {
                    errors.Add($"{name} sent no request.");
                    continue;
                }
                var route = operations.FirstOrDefault(r => r.Matches(request));
                if (route == null)
                {
                    if (!LegacyMethods.Contains(name))
                        errors.Add($"{name} sent an unknown operation {request.Method} {request.Uri.AbsolutePath}");
                    continue;
                }
                seen.Add(route);
                Validate(route.Operation, request, name, errors);
            }
        }
        foreach (var route in operations.Where(r => !r.Operation.Deprecated && !seen.Contains(r)))
            errors.Add($"Missing operation {route.Method} {route.Path}");
        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
    }

    private static void Validate(OpenApiOperation operation, Request request, string name, List<string> errors)
    {
        foreach (var header in operation.Parameters.Where(p => p.Required && p.In == ParameterLocation.Header))
            if (!request.Headers.Contains(header.Name))
                errors.Add($"{name} omitted required header {header.Name}");
        var parameters = operation.Parameters.Where(p => p.In == ParameterLocation.Query).ToList();
        var query = HttpUtility.ParseQueryString(request.Uri.Query);
        foreach (var key in query.AllKeys)
            if (parameters.All(p => p.Name != key))
                errors.Add($"{name} uses unknown filter {key}");
        foreach (var parameter in parameters.Where(p => p.Required))
            if (string.IsNullOrEmpty(query[parameter.Name]))
                errors.Add($"{name} omitted required filter {parameter.Name}");

        var responses = operation.Responses.Where(r => r.Key.StartsWith('2'))
            .SelectMany(r => r.Value.Content.Keys).Select(k => k.Replace(" ", "")).ToHashSet();
        if (responses.Count > 0 && !responses.Contains("*/*") && request.Accept != "*/*" && !responses.Contains(request.Accept))
            errors.Add($"{name} uses unsupported Accept {request.Accept}");
        if (operation.RequestBody?.Content is { Count: > 0 } content &&
            (request.ContentType == null || !content.ContainsKey(request.ContentType)))
            errors.Add($"{name} uses unsupported Content-Type {request.ContentType}");
    }

    private sealed record Route(OperationType Method, string Path, OpenApiOperation Operation)
    {
        private readonly string[] _parts = Path.Split('/');

        public bool Matches(Request request)
        {
            if (!Method.ToString().Equals(request.Method, StringComparison.OrdinalIgnoreCase)) return false;
            var actual = request.Segments;
            if (_parts.Length != actual.Length) return false;
            for (var i = 0; i < _parts.Length; i++)
            {
                if (_parts[i] == actual[i]) continue;
                if (!_parts[i].StartsWith('{') || actual[i].Length == 0) return false;
            }
            return true;
        }
    }

    private sealed record Request(string Method, Uri Uri, string Accept, string? ContentType, HashSet<string> Headers)
    {
        public string[] Segments { get; } = Uri.AbsolutePath.Split('/');
    }
    private sealed class RequestCapturedException : Exception;

    private sealed class Probe(List<Route> routes) : HttpMessageHandler
    {
        public Request? Request { get; set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var headers = request.Headers.Select(h => h.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (request.Content != null) headers.UnionWith(request.Content.Headers.Select(h => h.Key));
            Request = new Request(request.Method.Method, request.RequestUri!,
                request.Headers.Accept.ToString(), request.Content?.Headers.ContentType?.MediaType, headers);
            var route = routes.FirstOrDefault(r => r.Matches(Request));
            var json = route?.Operation.Responses.Where(r => r.Key.StartsWith('2'))
                .SelectMany(r => r.Value.Content)
                .FirstOrDefault(c => c.Key.Contains("json", StringComparison.OrdinalIgnoreCase)).Value;
            // Binary and empty responses have their own scenario tests. Stop after capturing the route.
            if (json?.Schema == null) throw new RequestCapturedException();
            var payload = JsonFixture.Create(json.Schema)?.ToJsonString() ?? "{}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(payload) });
        }
    }

    // Use declared JSON types. Some scalar examples in the snapshot encode arrays or booleans as strings.
    private static class JsonFixture
    {
        public static JsonNode? Create(OpenApiSchema schema, string key = "", int depth = 0)
        {
            if (depth > 16) return null;
            var variant = schema.OneOf.FirstOrDefault() ?? schema.AnyOf.FirstOrDefault();
            if (variant != null) return Create(variant, key, depth + 1);
            if (schema.AllOf.Count > 0 || schema.Properties.Count > 0)
            {
                var value = new JsonObject();
                foreach (var part in schema.AllOf)
                {
                    var child = Create(part, key, depth + 1);
                    if (child is not JsonObject fields) return child;
                    foreach (var field in fields) value[field.Key] = field.Value?.DeepClone();
                }
                foreach (var field in schema.Properties)
                    if (Create(field.Value, field.Key, depth + 1) is { } item)
                        value[field.Key] = item;
                return value;
            }
            if (schema.Items != null)
                return Create(schema.Items, key, depth + 1) is { } element ? new JsonArray(element) : new JsonArray();

            return schema.Type switch
            {
                "integer" or "number" => 1,
                "boolean" => true,
                "string" when schema.Format == "date" || key == "date" => "2026-03-19",
                "string" when schema.Format == "date-time" || key.EndsWith("At", StringComparison.Ordinal) ||
                    key.EndsWith("Date", StringComparison.Ordinal) => "2026-03-19T13:02:32Z",
                "string" when schema.Format == "uuid" => "e022fff8-a83e-4ba5-8678-55f9bb306454",
                "string" when schema.Example is OpenApiString text => text.Value,
                "string" when schema.Enum.FirstOrDefault() is OpenApiString choice => choice.Value,
                "string" => "123",
                "object" => new JsonObject(),
                _ => null
            };
        }
    }

    private static object? Argument(ParameterInfo parameter, bool includeOptional)
    {
        if (parameter.Name == "type" && parameter.Member.Name.StartsWith("GetCompatible", StringComparison.Ordinal))
            return "CAR";
        return parameter.HasDefaultValue && !includeOptional
            ? parameter.DefaultValue
            : Sample(parameter.ParameterType, parameter.Name, includeFilters: includeOptional);
    }

    // Populate just enough of each argument to exercise client-side validation and URL construction.
    private static object? Sample(Type type, string? name, int depth = 0, bool includeFilters = false)
    {
        if (depth > 4) return null;
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(string))
            return name?.ToLowerInvariant() switch
            {
                "contenttype" or "mimetype" => "image/png",
                "language" => "pl-PL",
                "uploadurl" => "https://upload.allegro.pl/sale/issues/attachments/123",
                "imageurl" => "https://example.org/i.png",
                "email" => "seller@example.org",
                _ => "123"
            };
        if (type == typeof(byte[])) return new byte[] { 1, 2 };
        if (type == typeof(Stream)) return new MemoryStream([1]);
        if (type == typeof(int)) return 1;
        if (type == typeof(long)) return 1L;
        if (type == typeof(decimal)) return 1m;
        if (type == typeof(DateTime)) return DateTime.UnixEpoch;
        if (type == typeof(DateTimeOffset)) return DateTimeOffset.UnixEpoch;
        if (type.IsValueType) return Activator.CreateInstance(type);
        if (type.IsArray) return Array.CreateInstance(type.GetElementType()!, 1);
        if (type.IsGenericType && type.GetGenericArguments() is [var item])
        {
            var listType = typeof(List<>).MakeGenericType(item);
            if (type.IsAssignableFrom(listType))
            {
                var list = (IList)Activator.CreateInstance(listType)!;
                list.Add(Sample(item, name, depth + 1));
                return list;
            }
        }
        var constructor = type.GetConstructors().MinBy(c => c.GetParameters().Length);
        if (constructor == null || type.IsAbstract) return null;
        var value = constructor.Invoke(constructor.GetParameters().Select(p => Sample(p.ParameterType, p.Name, depth + 1)).ToArray());
        if (depth == 0 || name == "ProposedPrice")
        {
            foreach (var p in type.GetProperties().Where(p => p.CanWrite && p.GetIndexParameters().Length == 0))
            {
                if ((includeFilters && type.Name.EndsWith("Params", StringComparison.Ordinal)) ||
                    p.PropertyType == typeof(string) || p.PropertyType == typeof(decimal) ||
                    p.Name is "Size" or "Quantity" or "OfferIds" or "ProposedPrice" or "Benefits" or "OfferCriteria")
                    p.SetValue(value, Sample(p.PropertyType, p.Name, depth + 1));
            }
        }
        return value;
    }

    // These compatibility methods predate the current specification. They do not count towards coverage.
    private static readonly HashSet<string> LegacyMethods =
    [
        "OrderManagementClient.GetInvoiceFileAsync", "AccountClient.GetAccountSettingsAsync",
        "PaymentsClient.GetPaymentOperationsAsync", "PaymentsClient.GetPaymentAsync",
        "PaymentsClient.GetPaymentOperationAsync", "PaymentsClient.RefundPaymentOperationAsync",
        "BillingClient.GetInvoicesAsync", "BillingClient.GetInvoiceAsync",
        "UsersClient.GetUserInfoAsync", "UsersClient.GetUserAsync", "UsersClient.GetUserRatingsListAsync",
        "MiscellaneousClient.GetCharityCampaignsAsync", "MiscellaneousClient.GetBiddingOffersAsync",
        "MiscellaneousClient.GetAffiliateProgramInfoAsync", "MiscellaneousClient.GetDepositInfoAsync",
        "MiscellaneousClient.GetProductCompatibilityAsync", "ListingClient.GetListingAsync",
        "ListingClient.SearchByPhraseAsync", "ListingClient.SearchByCategoryAsync", "ListingClient.SearchBySellerAsync"
    ];
}
