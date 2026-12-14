using AllegroApi.Http;
using AllegroApi.Models.AdvancedOffers;

namespace AllegroApi.Clients;

/// <summary>
/// Client for managing advanced offer features (variants, attachments, smart offers).
/// </summary>
public class AdvancedOffersClient
{
    private readonly AllegroHttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of the AdvancedOffersClient class.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API communication.</param>
    public AdvancedOffersClient(AllegroHttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    #region Offer Variants

    /// <summary>
    /// Gets offer variants for a specific offer.
    /// </summary>
    /// <param name="offerId">The offer identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Offer variant set.</returns>
    [Obsolete("This endpoint was removed from the Allegro API; offer variants are no longer managed via /sale/offer-variants.", true)]
    public System.Threading.Tasks.Task<OfferVariantSet> GetOfferVariantsAsync(
        string offerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offerId);
        return _httpClient.GetAsync<OfferVariantSet>(
            $"/sale/offer-variants/{AllegroHttpClient.PathSegment(offerId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Creates a new offer variant set.
    /// </summary>
    /// <param name="variantSet">Variant set details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created variant set.</returns>
    [Obsolete("This endpoint was removed from the Allegro API; offer variants are no longer managed via /sale/offer-variants.", true)]
    public System.Threading.Tasks.Task<OfferVariantSet> CreateOfferVariantSetAsync(
        OfferVariantSet variantSet,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(variantSet);
        return _httpClient.PostAsync<OfferVariantSet, OfferVariantSet>(
            "/sale/offer-variants",
            variantSet,
            null,
            cancellationToken);
    }

    #endregion

    #region Offer Attachments

    /// <summary>
    /// Gets attachments for a specific offer.
    /// </summary>
    /// <param name="offerId">The offer identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of offer attachments.</returns>
    [Obsolete("Undocumented operation. Use Offers.GetProductOfferAsync and its Attachments property.")]
    public System.Threading.Tasks.Task<OfferAttachmentsList> GetOfferAttachmentsAsync(
        string offerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offerId);
        return _httpClient.GetAsync<OfferAttachmentsList>(
            $"/sale/offers/{AllegroHttpClient.PathSegment(offerId)}/attachments",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Creates a new offer attachment.
    /// </summary>
    /// <param name="offerId">The offer identifier.</param>
    /// <param name="request">Attachment details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created attachment.</returns>
    [Obsolete("Undocumented operation. Create a standalone attachment, upload it and associate it with the product offer.")]
    public System.Threading.Tasks.Task<OfferAttachment> CreateOfferAttachmentAsync(
        string offerId,
        CreateOfferAttachmentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offerId);
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.PostAsync<CreateOfferAttachmentRequest, OfferAttachment>(
            $"/sale/offers/{AllegroHttpClient.PathSegment(offerId)}/attachments",
            request,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Creates a standalone offer attachment to receive an upload URL.
    /// This is step 1 of the attachment upload flow. After creation, use UploadOfferAttachmentAsync to submit the file.
    /// Supports PDF, JPEG, and PNG files depending on attachment type.
    /// </summary>
    /// <param name="request">Attachment creation request with type and filename.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created attachment with a one-time UploadUrl for step 2.</returns>
    /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
    public async Task<OfferAttachmentResponse> CreateStandaloneAttachmentAsync(
        OfferAttachmentCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var response = await _httpClient.PostRawAsync(
            "/sale/offer-attachments", request, null, cancellationToken).ConfigureAwait(false);
        var attachment = await _httpClient.ReadJsonAsync<OfferAttachmentResponse>(response).ConfigureAwait(false);
        return attachment with { UploadUrl = response.Headers.Location?.OriginalString };
    }

    /// <summary>
    /// Uploads file content for a standalone attachment (step 2 after CreateStandaloneAttachmentAsync).
    /// Pass the one-time UploadUrl returned by CreateStandaloneAttachmentAsync.
    /// This method uploads binary file content to the attachment.
    /// </summary>
    /// <param name="attachmentId">The upload URL or a legacy attachment ID.</param>
    /// <param name="fileContent">Binary file content.</param>
    /// <param name="contentType">Content type (application/pdf, image/jpeg, or image/png).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated attachment with file URL.</returns>
    /// <exception cref="ArgumentNullException">Thrown when attachmentId or fileContent is null.</exception>
    public async System.Threading.Tasks.Task<OfferAttachmentResponse> UploadOfferAttachmentAsync(
        string attachmentId,
        byte[] fileContent,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(attachmentId);
        ArgumentNullException.ThrowIfNull(fileContent);
        ArgumentNullException.ThrowIfNull(contentType);

        var uploadBase = new Uri(_httpClient.UploadBaseUrl);
        // Prefer Allegro's one-time Location, including any query string. Retain the ID overload behavior.
        var target = Uri.TryCreate(attachmentId, UriKind.Absolute, out var url)
            ? url
            : new Uri(uploadBase, $"/sale/offer-attachments/{AllegroHttpClient.PathSegment(attachmentId)}");
        if (target.Scheme != uploadBase.Scheme || target.Authority != uploadBase.Authority || target.UserInfo.Length != 0)
            throw new ArgumentException("Expected an Allegro attachment upload URL.", nameof(attachmentId));

        using var response = await _httpClient.PutRawAsync(
            target.AbsoluteUri, fileContent, contentType, cancellationToken).ConfigureAwait(false);
        return await _httpClient.ReadJsonAsync<OfferAttachmentResponse>(response).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets details of an offer attachment by ID.
    /// Retrieves attachment information including download link.
    /// </summary>
    /// <param name="attachmentId">The attachment ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Attachment details.</returns>
    /// <exception cref="ArgumentNullException">Thrown when attachmentId is null.</exception>
    public System.Threading.Tasks.Task<OfferAttachmentResponse> GetOfferAttachmentDetailsAsync(
        string attachmentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(attachmentId);
        return _httpClient.GetAsync<OfferAttachmentResponse>(
            $"/sale/offer-attachments/{AllegroHttpClient.PathSegment(attachmentId)}",
            null,
            cancellationToken);
    }

    #endregion

    #region Smart Offers

    /// <summary>
    /// Gets smart offer configuration for a specific offer.
    /// </summary>
    /// <param name="offerId">The offer identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Smart offer configuration.</returns>
    public System.Threading.Tasks.Task<SmartOfferConfig> GetSmartConfigAsync(
        string offerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offerId);
        return _httpClient.GetAsync<SmartOfferConfig>(
            $"/sale/offers/{AllegroHttpClient.PathSegment(offerId)}/smart",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Enables or updates smart features for an offer.
    /// </summary>
    /// <param name="offerId">The offer identifier.</param>
    /// <param name="config">Smart offer configuration.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated smart offer configuration.</returns>
    [Obsolete("Undocumented operation. Smart! eligibility is read-only. Use GetSmartConfigAsync.")]
    public System.Threading.Tasks.Task<SmartOfferConfig> UpdateSmartConfigAsync(
        string offerId,
        SmartOfferConfig config,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offerId);
        ArgumentNullException.ThrowIfNull(config);
        return _httpClient.PutAsync<SmartOfferConfig, SmartOfferConfig>(
            $"/sale/offers/{AllegroHttpClient.PathSegment(offerId)}/smart",
            config,
            null,
            cancellationToken);
    }

    #endregion
}
