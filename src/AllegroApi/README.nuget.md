# AllegroApi 2.4.1 for .NET 8

Use the Allegro REST API from C# to search products, manage offers, process orders, ship parcels, issue refunds and handle buyer messages. The SDK provides 36 specialized clients, typed models, cancellation tokens, OAuth client credentials and support for seller access tokens.

This is an unofficial, community-maintained SDK. Allegro does not endorse or support it.

## Installation

```bash
dotnet add package AllegroApi --version 2.4.1
```

For the Visual Studio Package Manager Console, run `Install-Package AllegroApi -Version 2.4.1`.

## Upgrading from 2.4.0

- **Write retries** are disabled by default after a timeout, network failure or transient server error on POST and PATCH. Check the operation status before resubmitting. A 429 rejection remains retryable.
- **Authentication** now shares token refresh across concurrent requests. Caller-owned HTTP clients retain their original settings and lifetime.
- **Product search** uses `NextPage.Id` as `PageId`.
- **Refunds** require the order, payment, reason and individual items or charges.
- **Warehouse updates** to submitted notices require the latest `ETag` as `IfMatch`.
- **New methods** list refunds, retrieve bids, read assigned badges and tags, and create loyalty promotions.

Read the [2.4.1 migration table](https://github.com/jomardyan/Allegro.NET.SDK/blob/v2.4.1/RELEASE_NOTES.md#integration-changes-since-240) for the full list of changes. The [quality report](https://github.com/jomardyan/Allegro.NET.SDK/blob/v2.4.1/docs/sdk-quality.md) describes the 397 offline tests and sandbox verification limits.

## Quick Start

Use a sandbox seller token with permission to read orders. Set `ALLEGRO_SANDBOX_TOKEN` in your environment. The [sandbox guide](https://github.com/jomardyan/Allegro.NET.SDK/blob/v2.4.1/README.md#sandbox-testing) covers authorization.

```csharp
using AllegroApi;
using AllegroApi.Models.Orders;
using AllegroApi.Models.Products;

var token = Environment.GetEnvironmentVariable("ALLEGRO_SANDBOX_TOKEN")
    ?? throw new InvalidOperationException("Set ALLEGRO_SANDBOX_TOKEN first.");
using var client = AllegroApiClient.CreateSandbox(token);

var products = await client.Products.SearchProductsAsync(new ProductSearchParams { Phrase = "laptop" });
Console.WriteLine($"Products on this page: {products.Products.Count}");

var orders = await client.Orders.GetOrdersAsync(new OrderSearchParams
{
    Status = ["READY_FOR_PROCESSING"]
});
Console.WriteLine($"Ready orders: {orders.TotalCount}");
```

## Allegro API news

The December 2026 update adds campaign eligibility checks, PDF return forms, one-step invoice uploads, warehouse lookup and ingredient parsing. Use `client.Messaging.Beta` for purchase issues. Standard messaging keeps public.v1 pagination.

See the [API examples](https://github.com/jomardyan/Allegro.NET.SDK/blob/v2.4.1/README.md#allegro-api-news) and the bundled `RELEASE_NOTES.md`.

## Core Capabilities

Each example uses the sandbox `client` from Quick Start. Substitute IDs from your sandbox account. The offer, order and fulfillment examples make changes.

### Read assigned badges

```csharp
var page = await client.Badges.GetBadgesAsync("allegro-pl", limit: 20);
foreach (var badge in page.Badges)
    Console.WriteLine($"{badge.Offer.Id}  {badge.Campaign.Name}");
```

### Offer Management
```csharp
using AllegroApi.Models.Offers;

var matches = await client.Offers.SearchOffersAsync(new OfferSearchParams
{
    Name = "iPhone",
    PublicationStatus = ["ACTIVE"]
});

// To edit an existing offer, supply its ID and only the fields you want to change.
await client.Offers.EditProductOfferAsync("offer-id", new SaleProductOfferPatchRequestV1
{
    Stock = new Stock { Available = 10 }
});
```

### Order Processing
```csharp
using AllegroApi.Models.Orders;

var orders = await client.Orders.GetOrdersAsync(new OrderSearchParams
{
    Status = ["READY_FOR_PROCESSING"],
    Sort = "-lineItems.boughtAt"
});

// After shipping, pass the ID of the order you dispatched.
var order = await client.Orders.GetOrderAsync("shipped-order-id");
await client.Orders.UpdateFulfillmentStatusAsync(order.Id, new FulfillmentUpdateRequest
{
    Status = "SENT",
    Revision = order.Revision
});
```

### Fulfillment
```csharp
using AllegroApi.Models.Fulfillment;

var stock = await client.Fulfillment.GetFulfillmentStockAsync(limit: 50);
var notice = await client.Fulfillment.CreateAdvanceShipNoticeAsync(new CreateAdvanceShipNoticeRequest
{
    Items = [new ProductItem { Product = new Product { Id = "product-id" }, Quantity = 100 }],
    HandlingUnit = new HandlingUnit { UnitType = "BOX", Amount = 2 }
});

// Submit after completing the shipping details for your delivery method.
var commandId = Guid.NewGuid().ToString();
var submission = await client.Fulfillment.SubmitAdvanceShipNoticeAsync(commandId, new SubmitCommand
{
    Input = new SubmitCommandInput { AdvanceShipNoticeId = notice.Id }
});
```

## Error Handling

The following example handles common errors when fetching an offer.

```csharp
using AllegroApi.Exceptions;

try
{
    var offer = await client.Offers.GetProductOfferAsync("offer-id");
}
catch (AllegroNotFoundException)
{
    // 404 - Resource not found
}
catch (AllegroBadRequestException ex)
{
    // 400 - Validation errors
    foreach (var error in ex.ValidationErrors)
    {
        Console.WriteLine($"{error.Path}: {error.Message}");
    }
}
catch (AllegroRateLimitException ex)
{
    // 429 - Rate limit exceeded
    var delay = TimeSpan.FromSeconds(ex.RetryAfterSeconds ?? 60);
    Console.WriteLine($"Rate limited. Wait {delay} before retrying.");
}
catch (AllegroAuthenticationException)
{
    // 401 - Invalid or expired token
}
```

**Exception Types:** `AllegroAuthenticationException` (401), `AllegroAuthorizationException` (403), `AllegroNotFoundException` (404), `AllegroBadRequestException` (400), `AllegroUnprocessableEntityException` (422), `AllegroConflictException` (409), `AllegroRateLimitException` (429), `AllegroServerException` (5xx), `AllegroNetworkException`, `AllegroTimeoutException`.

## Configuration

For app-only access, configure `ClientId` and `ClientSecret` instead of `AccessToken`. The built-in OAuth handler obtains and refreshes an application token. Seller operations require a user-authorized token. This example uses a production seller token.

```csharp
using AllegroApi;
using AllegroApi.Configuration;

var options = new AllegroApiOptions
{
    AccessToken = Environment.GetEnvironmentVariable("ALLEGRO_ACCESS_TOKEN"),
    BaseUrl = "https://api.allegro.pl",
    TimeoutSeconds = 100,
    MaxRetryAttempts = 3,
    RetryDelayMilliseconds = 1000,
    AcceptLanguage = "en-US" // pl-PL, en-US, uk-UA, cs-CZ, sk-SK, hu-HU
};
using var client = new AllegroApiClient(options);
```

By default only GET, PUT and DELETE retry timeouts, network errors and transient server failures. Enable `RetryNonIdempotentRequests` only when POST and PATCH are safe to replay. All methods can retry a 429 rejection. When supplying your own `HttpClient`, disable automatic redirects on the primary handler.

## Requirements

- .NET 8.0 or later
- Allegro API credentials - available at [developer.allegro.pl](https://developer.allegro.pl/)

## Links

- [NuGet package](https://www.nuget.org/packages/AllegroApi/2.4.1)
- [GitHub source](https://github.com/jomardyan/Allegro.NET.SDK/tree/v2.4.1)
- [Allegro developer portal](https://developer.allegro.pl/)
- [Report an issue](https://github.com/jomardyan/Allegro.NET.SDK/issues)

## License

GPL-3.0-or-later — see [LICENSE](https://github.com/jomardyan/Allegro.NET.SDK/blob/v2.4.1/LICENSE) for details.

## Contributing

Contributions are welcome. Please open an issue or pull request on GitHub.
