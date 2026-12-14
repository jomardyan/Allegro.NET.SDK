using System.Text.Json.Serialization;

namespace AllegroApi.Models.Messaging;

/// <summary>
/// List of message threads.
/// </summary>
public record MessageThreadsList
{
    /// <summary>Cursor for the next page of beta results, absent on the last page.</summary>
    [JsonPropertyName("nextPage")]
    public MessagePage? NextPage { get; init; }

    /// <summary>
    /// Collection of message threads.
    /// </summary>
    [JsonPropertyName("threads")]
    public List<MessageThread>? Threads { get; init; }

    [JsonPropertyName("offset")]
    public int? Offset { get; init; }

    [JsonPropertyName("limit")]
    public int? Limit { get; init; }

    /// <summary>Number of threads returned on this page.</summary>
    [JsonPropertyName("count")]
    public int? Count
    {
        get => _count ?? Threads?.Count;
        init => _count = value;
    }
    private readonly int? _count;
}

/// <summary>
/// Message thread details.
/// </summary>
public record MessageThread
{
    public bool? Read { get; init; }
    public string? Type { get; init; }
    public string? SubType { get; init; }
    public string? Status { get; init; }
    public DateTimeOffset? LastMessageDateTime { get; init; }
    public List<Interlocutor>? Participants { get; init; }
    public List<ThreadOrder>? Orders { get; init; }

    /// <summary>
    /// Thread identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// Related order ID.
    /// </summary>
    [JsonPropertyName("orderId")]
    public string? OrderId { get; init; }

    /// <summary>
    /// Related offer ID.
    /// </summary>
    [JsonPropertyName("offerId")]
    public string? OfferId { get; init; }

    /// <summary>
    /// Thread subject.
    /// </summary>
    [JsonPropertyName("subject")]
    public string? Subject { get; init; }

    /// <summary>
    /// Interlocutor (other party) information.
    /// </summary>
    [JsonPropertyName("interlocutor")]
    public Interlocutor? Interlocutor { get; init; }

    /// <summary>
    /// Last message details.
    /// </summary>
    [JsonPropertyName("lastMessage")]
    public MessageSummary? LastMessage { get; init; }

    /// <summary>
    /// Indicates if thread has unread messages.
    /// </summary>
    [JsonPropertyName("unread")]
    public bool? Unread
    {
        get => !Read ?? _unread;
        init => _unread = value;
    }
    private readonly bool? _unread;

    /// <summary>
    /// Thread creation date.
    /// </summary>
    [JsonPropertyName("createdAt")]
    public DateTime? CreatedAt { get; init; }
}

/// <summary>
/// Interlocutor (message participant) information.
/// </summary>
public record Interlocutor
{
    public string? Role { get; init; }

    [JsonPropertyName("avatarUrl")]
    public string? AvatarUrl { get; init; }

    [JsonPropertyName("isInterlocutor")]
    public bool? IsInterlocutor { get; init; }

    /// <summary>
    /// User identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// User login name.
    /// </summary>
    [JsonPropertyName("login")]
    public string? Login { get; init; }
}

/// <summary>
/// Message summary information.
/// </summary>
public record MessageSummary
{
    /// <summary>
    /// Message text preview.
    /// </summary>
    [JsonPropertyName("text")]
    public string? Text { get; init; }

    /// <summary>
    /// Message creation date.
    /// </summary>
    [JsonPropertyName("createdAt")]
    public DateTime? CreatedAt { get; init; }
}

/// <summary>
/// Full message details.
/// </summary>
public record Message
{
    public string? Status { get; init; }
    public string? Type { get; init; }
    public string? Subject { get; init; }
    public MessageReference? Thread { get; init; }
    public MessageRelation? RelatesTo { get; init; }
    public bool? HasAdditionalAttachments { get; init; }
    public MessageAdditionalInformation? AdditionalInformation { get; init; }

    /// <summary>
    /// Message identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// Thread identifier.
    /// </summary>
    [JsonPropertyName("threadId")]
    public string? ThreadId
    {
        get => Thread?.Id ?? _threadId;
        init => _threadId = value;
    }
    private readonly string? _threadId;

    /// <summary>
    /// Message text content.
    /// </summary>
    [JsonPropertyName("text")]
    public string? Text { get; init; }

    /// <summary>
    /// Message author information.
    /// </summary>
    [JsonPropertyName("author")]
    public Interlocutor? Author { get; init; }

    /// <summary>
    /// Message creation date.
    /// </summary>
    [JsonPropertyName("createdAt")]
    public DateTime? CreatedAt { get; init; }

    /// <summary>
    /// Indicates if message was read.
    /// </summary>
    [JsonPropertyName("read")]
    public bool? Read { get; init; }

    /// <summary>
    /// Message attachments.
    /// </summary>
    [JsonPropertyName("attachments")]
    public List<MessageAttachment>? Attachments { get; init; }
}

/// <summary>
/// Message attachment information.
/// </summary>
public record MessageAttachment
{
    public string? Status { get; init; }

    /// <summary>
    /// Attachment identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// Attachment filename.
    /// </summary>
    [JsonPropertyName("fileName")]
    public string? FileName { get; init; }

    /// <summary>
    /// Attachment MIME type.
    /// </summary>
    [JsonPropertyName("mimeType")]
    public string? MimeType { get; init; }

    /// <summary>
    /// Attachment URL.
    /// </summary>
    [JsonPropertyName("url")]
    public string? Url { get; init; }
}

/// <summary>
/// Request for sending a message.
/// </summary>
public record SendMessageRequest
{
    /// <summary>
    /// Message text content.
    /// </summary>
    [JsonPropertyName("text")]
    public string? Text { get; init; }

    /// <summary>
    /// List of attachment IDs.
    /// </summary>
    [JsonIgnore]
    public List<string>? AttachmentIds { get; init; }

    /// <summary>Attachment references in Allegro's message format.</summary>
    [JsonPropertyName("attachments")]
    public IReadOnlyList<MessageAttachmentId>? Attachments
    {
        get => AttachmentIds?.ConvertAll(id => new MessageAttachmentId { Id = id });
        init => AttachmentIds = value?.Select(attachment => attachment.Id!).ToList();
    }
}

/// <summary>
/// List of messages in a thread.
/// </summary>
public record MessagesList
{
    /// <summary>Cursor for the next page of beta results, absent on the last page.</summary>
    [JsonPropertyName("nextPage")]
    public MessagePage? NextPage { get; init; }

    /// <summary>
    /// Collection of messages.
    /// </summary>
    [JsonPropertyName("messages")]
    public List<Message>? Messages { get; init; }

    [JsonPropertyName("offset")]
    public int? Offset { get; init; }

    [JsonPropertyName("limit")]
    public int? Limit { get; init; }

    /// <summary>Number of messages returned on this page.</summary>
    [JsonPropertyName("count")]
    public int? Count
    {
        get => _count ?? Messages?.Count;
        init => _count = value;
    }
    private readonly int? _count;
}

public record MessagePage(string Id);

public record ThreadOrder(string Id, List<ThreadOrderOffer>? Offers);

public record ThreadOrderOffer(string Id, int Quantity);

public record MessageReference(string Id);

public record MessageRelation(MessageReference? Offer, MessageOrderReference? Order);

public record MessageAdditionalInformation(string? Vin);
