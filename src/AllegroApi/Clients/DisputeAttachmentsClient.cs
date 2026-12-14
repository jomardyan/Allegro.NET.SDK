using AllegroApi.Http;
using AllegroApi.Models.Disputes;
using AllegroApi.Models.PostPurchaseIssues;

namespace AllegroApi.Clients;

/// <summary>
/// Client for managing dispute attachments (upload and download).
/// </summary>
public class DisputeAttachmentsClient
{
    private readonly PostPurchaseIssuesClient _issues;

    /// <summary>
    /// Initializes a new instance of the DisputeAttachmentsClient class.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API communication.</param>
    public DisputeAttachmentsClient(AllegroHttpClient httpClient)
    {
        _issues = new PostPurchaseIssuesClient(httpClient);
    }

    /// <summary>
    /// Creates a dispute attachment declaration.
    /// </summary>
    /// <param name="declaration">Attachment declaration (fileName, size).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Attachment identifier and upload URL (from Location header).</returns>
    /// <exception cref="AllegroBadRequestException">Validation error.</exception>
    /// <exception cref="AllegroAuthorizationException">Forbidden.</exception>
    /// <exception cref="AllegroAuthenticationException">Unauthorized.</exception>
    public async System.Threading.Tasks.Task<(DisputeAttachmentId Id, string UploadUrl)> CreateAttachmentDeclarationAsync(
        AttachmentDeclaration declaration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(declaration);
        var result = await _issues.CreateAttachmentDeclarationAsync(
            new IssueAttachmentDeclaration { FileName = declaration.FileName, Size = declaration.Size },
            cancellationToken).ConfigureAwait(false);
        return (new DisputeAttachmentId { Id = result.Id ?? string.Empty }, result.UploadUrl ?? string.Empty);
    }

    /// <summary>
    /// Uploads a dispute attachment file (binary).
    /// </summary>
    /// <param name="uploadUrl">Upload URL from Location header.</param>
    /// <param name="fileBytes">File content as byte array.</param>
    /// <param name="contentType">MIME type (e.g. image/jpeg, application/pdf).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if upload succeeded.</returns>
    /// <exception cref="AllegroBadRequestException">Validation error.</exception>
    /// <exception cref="AllegroAuthorizationException">Forbidden.</exception>
    /// <exception cref="AllegroAuthenticationException">Unauthorized.</exception>
    public async System.Threading.Tasks.Task<bool> UploadAttachmentAsync(
        string uploadUrl,
        byte[] fileBytes,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(uploadUrl);
        await _issues.UploadAttachmentAsync(uploadUrl, fileBytes, contentType, cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Downloads a dispute attachment file (binary).
    /// </summary>
    /// <param name="attachmentId">Attachment identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>File content as byte array.</returns>
    /// <exception cref="AllegroNotFoundException">Attachment not found.</exception>
    /// <exception cref="AllegroAuthorizationException">Forbidden.</exception>
    /// <exception cref="AllegroAuthenticationException">Unauthorized.</exception>
    public Task<byte[]> DownloadAttachmentAsync(
        string attachmentId,
        CancellationToken cancellationToken = default)
    {
        return _issues.DownloadAttachmentAsync(attachmentId, cancellationToken);
    }
}
