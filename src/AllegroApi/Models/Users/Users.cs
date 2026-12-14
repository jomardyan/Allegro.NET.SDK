using System.Text.Json.Serialization;

namespace AllegroApi.Models.Users;

/// <summary>
/// User rating summary.
/// </summary>
public record RatingSummary
{
    public RatingCounts? Recommended { get; init; }
    public RatingCounts? NotRecommended { get; init; }

    /// <summary>Localized percentage, e.g. 99,8.</summary>
    public string? RecommendedPercentage { get; init; }
    public RatingStatistics? Statistics { get; init; }
    public RatingUser? User { get; init; }

    /// <summary>
    /// Average rating score.
    /// </summary>
    [JsonPropertyName("averageRating")]
    public decimal? AverageRating { get; init; }

    /// <summary>
    /// Total number of ratings.
    /// </summary>
    [JsonPropertyName("ratingCount")]
    public int? RatingCount { get; init; }

    /// <summary>
    /// Number of positive ratings.
    /// </summary>
    [JsonPropertyName("positiveRatingCount")]
    public int? PositiveRatingCount { get; init; }

    /// <summary>
    /// Number of neutral ratings.
    /// </summary>
    [JsonPropertyName("neutralRatingCount")]
    public int? NeutralRatingCount { get; init; }

    /// <summary>
    /// Number of negative ratings.
    /// </summary>
    [JsonPropertyName("negativeRatingCount")]
    public int? NegativeRatingCount { get; init; }

    /// <summary>
    /// Rating percentage.
    /// </summary>
    [JsonPropertyName("ratingPercentage")]
    public decimal? RatingPercentage { get; init; }
}

/// <summary>
/// List of user ratings.
/// </summary>
public record UserRatingsList
{
    /// <summary>
    /// Collection of ratings.
    /// </summary>
    [JsonPropertyName("ratings")]
    public List<UserRating>? Ratings { get; init; }

    /// <summary>
    /// Total count of ratings.
    /// </summary>
    [JsonPropertyName("count")]
    public int? Count { get; init; }
}

/// <summary>
/// User rating details.
/// </summary>
public record UserRating
{
    public RatingAuthor? Buyer { get; init; }
    public RatingOrder? Order { get; init; }
    public bool? Recommended { get; init; }
    public DateTimeOffset? EditedAt { get; init; }
    public DateTimeOffset? LastChangedAt { get; init; }
    public RatingExclusion? Exclusion { get; init; }
    public List<RatingJustification>? Justifications { get; init; }
    public UserRatingRemoval? Removal { get; init; }
    public bool? FirstNegativeReviewInLast30Days { get; init; }

    /// <summary>
    /// Rating identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// Related order ID.
    /// </summary>
    [JsonPropertyName("orderId")]
    public string? OrderId
    {
        get => Order?.Id ?? _orderId;
        init => _orderId = value;
    }
    private readonly string? _orderId;

    /// <summary>
    /// Rating score (e.g., "POSITIVE", "NEUTRAL", "NEGATIVE").
    /// </summary>
    [JsonPropertyName("score")]
    public string? Score { get; init; }

    /// <summary>
    /// Rating comment.
    /// </summary>
    [JsonIgnore]
    public string? Comment
    {
        get => CommentDetails?.Text;
        init => CommentDetails = value == null ? null : new RatingComment(value, null);
    }

    [JsonPropertyName("comment")]
    [JsonConverter(typeof(RatingCommentConverter))]
    public RatingComment? CommentDetails { get; init; }

    /// <summary>
    /// Rating author information.
    /// </summary>
    [JsonPropertyName("author")]
    public RatingAuthor? Author
    {
        get => Buyer ?? _author;
        init => _author = value;
    }
    private readonly RatingAuthor? _author;

    /// <summary>
    /// Rating creation date.
    /// </summary>
    [JsonPropertyName("createdAt")]
    public DateTime? CreatedAt { get; init; }

    /// <summary>
    /// Indicates if rating can be answered.
    /// </summary>
    [JsonPropertyName("canAnswer")]
    public bool? CanAnswer { get; init; }

    /// <summary>
    /// Seller's answer to the rating.
    /// </summary>
    [JsonPropertyName("answer")]
    public RatingAnswer? Answer { get; init; }

    /// <summary>
    /// Indicates if removal can be requested.
    /// </summary>
    [JsonPropertyName("canRequestRemoval")]
    public bool? CanRequestRemoval { get; init; }
}

/// <summary>
/// Rating author information.
/// </summary>
public record RatingAuthor
{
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
/// Rating answer (seller's response).
/// </summary>
public record RatingAnswer
{
    /// <summary>The write endpoint returns message and the read endpoints return text.</summary>
    public string? Message { get; init; }

    [JsonPropertyName("language")]
    public string? Language { get; init; }

    /// <summary>
    /// Answer text.
    /// </summary>
    [JsonPropertyName("text")]
    public string? Text
    {
        get => _text ?? Message;
        init => _text = value;
    }
    private readonly string? _text;

    /// <summary>
    /// Answer creation date.
    /// </summary>
    [JsonPropertyName("createdAt")]
    public DateTime? CreatedAt { get; init; }
}

/// <summary>
/// Request for answering a rating.
/// </summary>
public record AnswerRatingRequest
{
    /// <summary>
    /// Answer text (max 1000 characters).
    /// </summary>
    [JsonPropertyName("message")]
    public string? Text { get; init; }
}

/// <summary>
/// Request for rating removal.
/// </summary>
public record RatingRemovalRequest
{
    /// <summary>
    /// Details of the removal request.
    /// </summary>
    [JsonPropertyName("request")]
    public RatingRemovalRequestDetails? Request { get; init; }
}

/// <summary>
/// Details of a rating removal request.
/// </summary>
public record RatingRemovalRequestDetails
{
    /// <summary>
    /// Message containing the explanation for removing the rating (max 500 characters).
    /// </summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}

/// <summary>
/// Response to a rating removal request.
/// </summary>
public record UserRatingRemoval
{
    /// <summary>
    /// Date until which a removal request can be submitted (ISO 8601).
    /// </summary>
    [JsonPropertyName("possibleTo")]
    public string? PossibleTo { get; init; }

    /// <summary>
    /// The submitted removal request, when present.
    /// </summary>
    [JsonPropertyName("request")]
    public UserRatingRemovalInfo? Request { get; init; }
}

/// <summary>
/// Information about a submitted rating removal request.
/// </summary>
public record UserRatingRemovalInfo
{
    [JsonPropertyName("language")]
    public string? Language { get; init; }

    /// <summary>
    /// Date the removal request was created (ISO 8601).
    /// </summary>
    [JsonPropertyName("createdAt")]
    public string? CreatedAt { get; init; }

    /// <summary>
    /// Message associated with the removal request.
    /// </summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }

    /// <summary>
    /// Source of the removal request (SELLER or ADMIN).
    /// </summary>
    [JsonPropertyName("source")]
    public string? Source { get; init; }
}

public record RatingComment(string? Text, string? Language);

public record RatingOrder(string Id, List<RatingOrderOffer>? Offers);

public record RatingOrderOffer(string Id, string? Title, string? Snapshot);

public record RatingExclusion(string? Reason);

public record RatingJustification(string Text, bool VisibleForBuyer);

internal sealed class RatingCommentConverter : Common.StringOrObjectConverter<RatingComment>
{
    protected override RatingComment FromString(string value) => new(value, null);
}

public record RatingCounts(long Unique, long Total);

public record RatingStatistics(RatingTotal Received, RatingTotal Excluded, RatingRemovals Removed);

public record RatingTotal(long Total);

public record RatingRemovals(long Total, long ByAdmin, long ByBuyer, long ByBuyerDueToCompensation);

public record RatingUser(DateOnly CreatedAt);
