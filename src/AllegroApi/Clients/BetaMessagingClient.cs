using AllegroApi.Http;
using AllegroApi.Models.Messaging;

namespace AllegroApi.Clients;

/// <summary>Allegro beta.v1 conversations, including post-purchase issues.</summary>
public sealed class BetaMessagingClient
{
    private readonly AllegroHttpClient _http;

    internal BetaMessagingClient(AllegroHttpClient http) => _http = http;

    /// <summary>Lists COMMON and POST_PURCHASE_ISSUE threads. Pass NextPage.Id as pageId to continue.</summary>
    public Task<MessageThreadsList> GetThreadsAsync(int limit = 20, string? pageId = null, bool? read = null,
        string? status = null, IEnumerable<string>? types = null, string? orderId = null,
        CancellationToken cancellationToken = default)
    {
        var query = PageQuery(limit, pageId);
        if (read.HasValue)
            query.Add(new("read", read.Value ? "true" : "false"));
        if (!string.IsNullOrEmpty(status))
            query.Add(new("status", status));
        if (types != null)
            foreach (var type in types)
                query.Add(new("type", type));
        if (!string.IsNullOrEmpty(orderId))
            query.Add(new("orderId", orderId));

        return _http.SendBetaAsync<MessageThreadsList>(HttpMethod.Get, "/messaging/threads", cancellationToken, query);
    }

    /// <summary>Gets a conversation with its participants, orders and issue status.</summary>
    public Task<MessageThread> GetThreadAsync(string threadId, CancellationToken cancellationToken = default) =>
        _http.SendBetaAsync<MessageThread>(HttpMethod.Get, ThreadPath(threadId), cancellationToken);

    /// <summary>Lists messages using the cursor returned in NextPage.Id.</summary>
    public Task<MessagesList> GetMessagesAsync(string threadId, int limit = 20, string? pageId = null,
        CancellationToken cancellationToken = default) =>
        _http.SendBetaAsync<MessagesList>(HttpMethod.Get, $"{ThreadPath(threadId)}/messages",
            cancellationToken, PageQuery(limit, pageId));

    /// <summary>Gets a message, including the author's role.</summary>
    public Task<Message> GetMessageAsync(string messageId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(messageId);
        return _http.SendBetaAsync<Message>(HttpMethod.Get, $"/messaging/messages/{Uri.EscapeDataString(messageId)}",
            cancellationToken);
    }

    /// <summary>Replies to an existing conversation.</summary>
    public Task<Message> SendMessageAsync(string threadId, SendMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var body = new { request.Text, attachments = request.AttachmentIds?.Select(id => new { id }) };
        return _http.SendBetaAsync<Message>(HttpMethod.Post, $"{ThreadPath(threadId)}/messages",
            cancellationToken, body: body);
    }

    /// <summary>Starts a conversation with a buyer.</summary>
    public Task<Message> WriteNewMessageAsync(NewMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        return _http.SendBetaAsync<Message>(HttpMethod.Post, "/messaging/messages", cancellationToken, body: message);
    }

    /// <summary>Updates the read flag for a thread.</summary>
    public Task<ThreadReadFlag> MarkThreadReadAsync(string threadId, bool read = true,
        CancellationToken cancellationToken = default) =>
        _http.SendBetaAsync<ThreadReadFlag>(HttpMethod.Put, $"{ThreadPath(threadId)}/read",
            cancellationToken, body: new ThreadReadFlag { Read = read });

    private static string ThreadPath(string threadId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(threadId);
        return $"/messaging/threads/{Uri.EscapeDataString(threadId)}";
    }

    private static List<KeyValuePair<string, string>> PageQuery(int limit, string? pageId)
    {
        var query = new List<KeyValuePair<string, string>> { new("limit", limit.ToString()) };
        if (!string.IsNullOrEmpty(pageId))
            query.Add(new("page.id", pageId));
        return query;
    }
}
