using AllegroApi.Http;
using AllegroApi.Models.Disputes;
using AllegroApi.Models.PostPurchaseIssues;

namespace AllegroApi.Clients;

/// <summary>
/// Compatibility view of disputes managed through the post-purchase issues API.
/// </summary>
public class DisputesClient
{
    private readonly PostPurchaseIssuesClient _issues;

    /// <summary>
    /// Initializes a new instance of the DisputesClient class.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API communication.</param>
    public DisputesClient(AllegroHttpClient httpClient)
    {
        _issues = new PostPurchaseIssuesClient(httpClient);
    }

    /// <summary>
    /// Gets a list of disputes.
    /// </summary>
    /// <param name="limit">Maximum number of disputes to return (default: 20).</param>
    /// <param name="offset">Number of disputes to skip (default: 0).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of disputes.</returns>
    public async Task<DisputesList> GetDisputesAsync(
        int limit = 20,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var page = await _issues.GetIssuesAsync(limit: limit, offset: offset,
            statuses: ["DISPUTE_ONGOING", "DISPUTE_CLOSED", "DISPUTE_UNRESOLVED"],
            cancellationToken: cancellationToken).ConfigureAwait(false);
        var disputes = page.Issues?.ConvertAll(ToDispute);
        return new DisputesList { Disputes = disputes, Count = disputes?.Count };
    }

    /// <summary>
    /// Gets a specific dispute by ID.
    /// </summary>
    /// <param name="disputeId">The dispute identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Dispute details.</returns>
    public async Task<Dispute> GetDisputeAsync(
        string disputeId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(disputeId);
        return ToDispute(await _issues.GetIssueAsync(disputeId, cancellationToken).ConfigureAwait(false));
    }

    /// <summary>
    /// Gets up to 100 messages. Use PostPurchaseIssues.GetIssueChatAsync for explicit pagination.
    /// </summary>
    /// <param name="disputeId">The dispute identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of dispute messages.</returns>
    public async Task<DisputeMessagesList> GetDisputeMessagesAsync(
        string disputeId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(disputeId);
        var chat = await _issues.GetIssueChatAsync(disputeId, limit: 100,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return new DisputeMessagesList { Messages = chat.Chat?.ConvertAll(ToMessage) };
    }

    /// <summary>
    /// Sends a message in a dispute.
    /// </summary>
    /// <param name="disputeId">The dispute identifier.</param>
    /// <param name="request">Message content.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created message.</returns>
    public async Task<DisputeMessage> SendDisputeMessageAsync(
        string disputeId,
        SendDisputeMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(disputeId);
        ArgumentNullException.ThrowIfNull(request);
        var message = await _issues.AddMessageToIssueAsync(disputeId,
            new AddIssueMessageRequest { Text = request.Text, Attachments = request.Attachments },
            cancellationToken).ConfigureAwait(false);
        return ToMessage(message);
    }

    private static Dispute ToDispute(PostPurchaseIssue issue) => new()
    {
        Id = issue.Id,
        CheckoutFormId = issue.CheckoutForm?.Id,
        Type = issue.Type,
        Status = issue.CurrentState?.Status,
        Reason = issue.Reason?.Type ?? issue.Subject,
        CreatedAt = issue.OpenedDate,
        Buyer = issue.Buyer == null ? null : new DisputeParty { Id = issue.Buyer.Id, Login = issue.Buyer.Login }
    };

    private static DisputeMessage ToMessage(IssueMessage message) => new()
    {
        Id = message.Id,
        Text = message.Text,
        Author = message.Author == null ? null : new DisputeParty { Login = message.Author.Login, Role = message.Author.Role },
        CreatedAt = message.CreatedAt,
        Attachments = message.Attachments?.ConvertAll(file => new DisputeAttachment
        {
            FileName = file.FileName,
            Url = file.Url
        })
    };
}
