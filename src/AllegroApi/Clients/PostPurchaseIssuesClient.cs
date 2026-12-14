using AllegroApi.Http;
using AllegroApi.Models.PostPurchaseIssues;

namespace AllegroApi.Clients;

/// <summary>
/// Client for managing post-purchase issues (disputes and claims).
/// Provides functionality for viewing and responding to buyer-initiated disputes and warranty claims.
/// Critical for dispute resolution before escalation.
/// </summary>
public class PostPurchaseIssuesClient
{
    private readonly AllegroHttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of the PostPurchaseIssuesClient class.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API communication.</param>
    public PostPurchaseIssuesClient(AllegroHttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    /// <summary>
    /// Gets the list of user's disputes and claims ordered by descending opened date.
    /// </summary>
    /// <param name="checkoutFormId">Filter by checkout form identifier.</param>
    /// <param name="limit">Maximum number of issues to return (1-100, default 10).</param>
    /// <param name="offset">Index of first returned issue (default 0).</param>
    /// <param name="statuses">Filter by issue statuses.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of post-purchase issues.</returns>
    public System.Threading.Tasks.Task<PostPurchaseIssueListResponse> GetIssuesAsync(
        string? checkoutFormId = null,
        int? limit = null,
        int? offset = null,
        List<string>? statuses = null,
        CancellationToken cancellationToken = default)
    {
        var queryParams = new List<KeyValuePair<string, string>>();
        if (!string.IsNullOrEmpty(checkoutFormId))
            queryParams.Add(new("checkoutForm.id", checkoutFormId));
        if (limit.HasValue)
            queryParams.Add(new("limit", limit.Value.ToString()));
        if (offset.HasValue)
            queryParams.Add(new("offset", offset.Value.ToString()));
        if (statuses != null && statuses.Count > 0)
        {
            foreach (var status in statuses)
            {
                queryParams.Add(new("status", status));
            }
        }

        return _httpClient.SendBetaAsync<PostPurchaseIssueListResponse>(
            HttpMethod.Get, "/sale/issues", cancellationToken, queryParams);
    }

    /// <summary>
    /// Gets a single dispute or claim by ID with full details.
    /// </summary>
    /// <param name="issueId">Dispute or claim identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Post-purchase issue details.</returns>
    public System.Threading.Tasks.Task<PostPurchaseIssue> GetIssueAsync(
        string issueId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(issueId);
        return _httpClient.SendBetaAsync<PostPurchaseIssue>(
            HttpMethod.Get, $"/sale/issues/{AllegroHttpClient.PathSegment(issueId)}", cancellationToken);
    }

    /// <summary>
    /// Gets the list of messages and state changes within a dispute or claim.
    /// </summary>
    /// <param name="issueId">Dispute or claim identifier.</param>
    /// <param name="limit">Maximum number of messages to return.</param>
    /// <param name="offset">Index of first returned message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Chat history with messages and state changes.</returns>
    public System.Threading.Tasks.Task<IssueChatResponse> GetIssueChatAsync(
        string issueId,
        int? limit = null,
        int? offset = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(issueId);
        
        var queryParams = new Dictionary<string, string>();
        if (limit.HasValue)
            queryParams["limit"] = limit.Value.ToString();
        if (offset.HasValue)
            queryParams["offset"] = offset.Value.ToString();

        return _httpClient.SendBetaAsync<IssueChatResponse>(
            HttpMethod.Get, $"/sale/issues/{AllegroHttpClient.PathSegment(issueId)}/chat", cancellationToken, queryParams);
    }

    /// <summary>
    /// Adds a message to a dispute or claim.
    /// At least one of 'text' or 'attachment' must be provided.
    /// </summary>
    /// <param name="issueId">Dispute or claim identifier.</param>
    /// <param name="request">Message request with text and/or attachment.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created message details.</returns>
    public System.Threading.Tasks.Task<IssueMessage> AddMessageToIssueAsync(
        string issueId,
        AddIssueMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(issueId);
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.SendBetaAsync<IssueMessage>(
            HttpMethod.Post, $"/sale/issues/{AllegroHttpClient.PathSegment(issueId)}/message", cancellationToken, body: request);
    }

    /// <summary>
    /// Creates an attachment declaration to receive an upload URL.
    /// Use the URL from the Location response header to upload the file.
    /// </summary>
    /// <param name="declaration">Attachment declaration with file name and size in bytes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Attachment ID and upload URL (in Location header).</returns>
    public async System.Threading.Tasks.Task<IssueAttachmentId> CreateAttachmentDeclarationAsync(
        IssueAttachmentDeclaration declaration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(declaration);
        ArgumentException.ThrowIfNullOrWhiteSpace(declaration.FileName);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(declaration.Size);
        string? uploadUrl = null;
        var attachment = await _httpClient.SendBetaAsync<IssueAttachmentId>(
            HttpMethod.Post, "/sale/issues/attachments", cancellationToken, body: declaration,
            onSuccess: response => uploadUrl = response.Headers.Location?.OriginalString).ConfigureAwait(false);
        return attachment with { UploadUrl = uploadUrl };
    }

    /// <summary>
    /// Uploads the binary content of a previously declared issue attachment.
    /// </summary>
    /// <param name="attachmentId">The declaration’s one-time UploadUrl, or the attachment ID for older integrations.</param>
    /// <param name="fileBytes">File content as a byte array.</param>
    /// <param name="contentType">MIME type (image/png, image/gif, image/bmp, image/tiff, image/jpeg or application/pdf).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Identifier of the uploaded attachment.</returns>
    public async System.Threading.Tasks.Task<IssueAttachmentId> UploadAttachmentAsync(
        string attachmentId,
        byte[] fileBytes,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(attachmentId);
        ArgumentNullException.ThrowIfNull(fileBytes);
        ArgumentNullException.ThrowIfNull(contentType);
        var endpoint = Uri.TryCreate(attachmentId, UriKind.Absolute, out _) || attachmentId.StartsWith('/')
            ? attachmentId
            : $"/sale/issues/attachments/{AllegroHttpClient.PathSegment(attachmentId)}";
        return await _httpClient.SendBetaAsync<IssueAttachmentId>(
            HttpMethod.Put, endpoint, cancellationToken,
            createContent: () =>
            {
                var file = new ByteArrayContent(fileBytes);
                file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
                return file;
            }).ConfigureAwait(false);
    }

    /// <summary>
    /// Downloads the binary content of an issue attachment.
    /// </summary>
    /// <param name="attachmentId">The attachment identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>File content as a byte array.</returns>
    public System.Threading.Tasks.Task<byte[]> DownloadAttachmentAsync(
        string attachmentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(attachmentId);
        return _httpClient.GetBinaryAsync(
            $"/sale/issues/attachments/{AllegroHttpClient.PathSegment(attachmentId)}", "*/*", cancellationToken);
    }

    /// <summary>
    /// Changes the status of a claim.
    /// </summary>
    /// <param name="issueId">The issue (claim) identifier.</param>
    /// <param name="request">The new status and explanation message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public System.Threading.Tasks.Task ChangeIssueStatusAsync(
        string issueId,
        ClaimStatusChangeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(issueId);
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.SendBetaAsync<object?>(
            HttpMethod.Post, $"/sale/issues/{AllegroHttpClient.PathSegment(issueId)}/status", cancellationToken, body: request);
    }
}
