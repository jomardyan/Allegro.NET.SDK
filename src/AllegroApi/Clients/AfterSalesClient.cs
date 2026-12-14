using AllegroApi.Http;
using AllegroApi.Models.AfterSales;

namespace AllegroApi.Clients;

/// <summary>
/// Client for managing after-sales service conditions (return policies, warranties, implied warranties).
/// </summary>
public class AfterSalesClient
{
    private readonly AllegroHttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of the AfterSalesClient class.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API communication.</param>
    public AfterSalesClient(AllegroHttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    #region Return Policies

    /// <summary>
    /// Gets the list of user's return policies.
    /// </summary>
    /// <param name="limit">The limit of elements in the response (1-60, default: 60).</param>
    /// <param name="offset">The offset of elements in the response (0-59, default: 0).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of return policies.</returns>
    public System.Threading.Tasks.Task<ReturnPoliciesList> GetReturnPoliciesAsync(
        int limit = 60,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<ReturnPoliciesList>(
            $"/after-sales-service-conditions/return-policies?limit={limit}&offset={offset}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets a specific return policy by ID.
    /// </summary>
    /// <param name="returnPolicyId">The return policy identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Return policy details.</returns>
    public System.Threading.Tasks.Task<ReturnPolicyResponse> GetReturnPolicyAsync(
        string returnPolicyId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(returnPolicyId);
        return _httpClient.GetAsync<ReturnPolicyResponse>(
            $"/after-sales-service-conditions/return-policies/{AllegroHttpClient.PathSegment(returnPolicyId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Creates a new return policy.
    /// </summary>
    /// <param name="request">Return policy details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created return policy.</returns>
    public System.Threading.Tasks.Task<ReturnPolicyResponse> CreateReturnPolicyAsync(
        ReturnPolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.PostAsync<ReturnPolicyRequest, ReturnPolicyResponse>(
            "/after-sales-service-conditions/return-policies",
            request with { IsFulfillment = request.IsFulfillment ?? false },
            null,
            cancellationToken);
    }

    /// <summary>
    /// Updates an existing return policy.
    /// </summary>
    /// <param name="returnPolicyId">The return policy identifier.</param>
    /// <param name="request">Updated return policy details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated return policy.</returns>
    public System.Threading.Tasks.Task<ReturnPolicyResponse> UpdateReturnPolicyAsync(
        string returnPolicyId,
        ReturnPolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(returnPolicyId);
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.PutAsync<ReturnPolicyRequest, ReturnPolicyResponse>(
            $"/after-sales-service-conditions/return-policies/{AllegroHttpClient.PathSegment(returnPolicyId)}",
            request with { IsFulfillment = null },
            null,
            cancellationToken);
    }

    /// <summary>Deletes a return policy. The operation may return 200 or 204.</summary>
    public Task DeleteReturnPolicyAsync(string returnPolicyId, CancellationToken cancellationToken = default)
    {
        return _httpClient.DeleteAsync(
            $"/after-sales-service-conditions/return-policies/{AllegroHttpClient.PathSegment(returnPolicyId)}", null, cancellationToken);
    }

    #endregion

    #region Warranties

    /// <summary>
    /// Gets the list of user's warranties.
    /// </summary>
    /// <param name="limit">The limit of elements in the response (1-60, default: 60).</param>
    /// <param name="offset">The offset of elements in the response (0-59, default: 0).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of warranties.</returns>
    public System.Threading.Tasks.Task<WarrantiesList> GetWarrantiesAsync(
        int limit = 60,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<WarrantiesList>(
            $"/after-sales-service-conditions/warranties?limit={limit}&offset={offset}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets a specific warranty by ID.
    /// </summary>
    /// <param name="warrantyId">The warranty identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Warranty details.</returns>
    public System.Threading.Tasks.Task<WarrantyResponse> GetWarrantyAsync(
        string warrantyId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(warrantyId);
        return _httpClient.GetAsync<WarrantyResponse>(
            $"/after-sales-service-conditions/warranties/{AllegroHttpClient.PathSegment(warrantyId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Creates a new warranty.
    /// </summary>
    /// <param name="request">Warranty details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created warranty.</returns>
    public System.Threading.Tasks.Task<WarrantyResponse> CreateWarrantyAsync(
        WarrantyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.PostAsync<WarrantyRequest, WarrantyResponse>(
            "/after-sales-service-conditions/warranties",
            PrepareWarranty(request),
            null,
            cancellationToken);
    }

    /// <summary>
    /// Updates an existing warranty.
    /// </summary>
    /// <param name="warrantyId">The warranty identifier.</param>
    /// <param name="request">Updated warranty details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated warranty.</returns>
    public System.Threading.Tasks.Task<WarrantyResponse> UpdateWarrantyAsync(
        string warrantyId,
        WarrantyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(warrantyId);
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.PutAsync<WarrantyRequest, WarrantyResponse>(
            $"/after-sales-service-conditions/warranties/{AllegroHttpClient.PathSegment(warrantyId)}",
            PrepareWarranty(request),
            null,
            cancellationToken);
    }

    // A response includes a download URL. Requests only accept attachment ID and name.
    private static WarrantyRequest PrepareWarranty(WarrantyRequest request) =>
        request.Attachment?.Url == null ? request : request with { Attachment = request.Attachment with { Url = null } };

    #endregion

    #region Implied Warranties

    /// <summary>
    /// Gets the list of user's implied warranties.
    /// </summary>
    /// <param name="limit">The limit of elements in the response (1-60, default: 60).</param>
    /// <param name="offset">The offset of elements in the response (0-59, default: 0).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of implied warranties.</returns>
    public System.Threading.Tasks.Task<ImpliedWarrantiesList> GetImpliedWarrantiesAsync(
        int limit = 60,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<ImpliedWarrantiesList>(
            $"/after-sales-service-conditions/implied-warranties?limit={limit}&offset={offset}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets a specific implied warranty by ID.
    /// </summary>
    /// <param name="impliedWarrantyId">The implied warranty identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Implied warranty details.</returns>
    public System.Threading.Tasks.Task<ImpliedWarrantyResponse> GetImpliedWarrantyAsync(
        string impliedWarrantyId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(impliedWarrantyId);
        return _httpClient.GetAsync<ImpliedWarrantyResponse>(
            $"/after-sales-service-conditions/implied-warranties/{AllegroHttpClient.PathSegment(impliedWarrantyId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Creates a new implied warranty.
    /// </summary>
    /// <param name="request">Implied warranty details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created implied warranty.</returns>
    public System.Threading.Tasks.Task<ImpliedWarrantyResponse> CreateImpliedWarrantyAsync(
        ImpliedWarrantyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.PostAsync<ImpliedWarrantyRequest, ImpliedWarrantyResponse>(
            "/after-sales-service-conditions/implied-warranties",
            request,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Updates an existing implied warranty.
    /// </summary>
    /// <param name="impliedWarrantyId">The implied warranty identifier.</param>
    /// <param name="request">Updated implied warranty details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated implied warranty.</returns>
    public System.Threading.Tasks.Task<ImpliedWarrantyResponse> UpdateImpliedWarrantyAsync(
        string impliedWarrantyId,
        ImpliedWarrantyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(impliedWarrantyId);
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.PutAsync<ImpliedWarrantyRequest, ImpliedWarrantyResponse>(
            $"/after-sales-service-conditions/implied-warranties/{AllegroHttpClient.PathSegment(impliedWarrantyId)}",
            request,
            null,
            cancellationToken);
    }

    #endregion

    #region Attachments

    /// <summary>
    /// Creates an attachment object to receive an upload URL for warranty documentation.
    /// Use the returned upload URL to submit the PDF file.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Attachment response with upload URL in Location header.</returns>
    public System.Threading.Tasks.Task<AfterSalesAttachmentResponse> CreateAttachmentAsync(
        CancellationToken cancellationToken = default)
    {
        return CreateAttachmentAsync("warranty.pdf", cancellationToken);
    }

    /// <summary>Declares a named warranty PDF and returns its one-time upload URL.</summary>
    public async Task<AfterSalesAttachmentResponse> CreateAttachmentAsync(
        string fileName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        string? uploadUrl = null;
        var attachment = await _httpClient.SendJsonAsync<AfterSalesAttachmentResponse>(
            HttpMethod.Post, "/after-sales-service-conditions/attachments", cancellationToken,
            body: new { name = fileName }, onSuccess: response => uploadUrl = response.Headers.Location?.OriginalString)
            .ConfigureAwait(false);
        return attachment with { UploadUrl = uploadUrl ?? attachment.UploadUrl };
    }

    /// <summary>
    /// Uploads the binary (PDF) content of a previously declared warranty attachment.
    /// </summary>
    /// <param name="attachmentId">The one-time UploadUrl returned by the declaration or a legacy attachment ID.</param>
    /// <param name="fileBytes">PDF file content as a byte array.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The uploaded attachment details.</returns>
    public async System.Threading.Tasks.Task<AfterSalesServicesAttachment> UploadAttachmentAsync(
        string attachmentId,
        byte[] fileBytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(attachmentId);
        ArgumentNullException.ThrowIfNull(fileBytes);
        var endpoint = Uri.TryCreate(attachmentId, UriKind.Absolute, out _) || attachmentId.StartsWith('/')
            ? attachmentId
            : $"{_httpClient.UploadBaseUrl}/after-sales-service-conditions/attachments/{AllegroHttpClient.PathSegment(attachmentId)}";
        using var response = await _httpClient.PutRawAsync(endpoint, fileBytes, "application/pdf", cancellationToken)
            .ConfigureAwait(false);
        return await _httpClient.ReadJsonAsync<AfterSalesServicesAttachment>(response).ConfigureAwait(false);
    }

    #endregion
}
