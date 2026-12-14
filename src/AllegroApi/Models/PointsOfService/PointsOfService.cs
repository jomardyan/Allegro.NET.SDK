using System.Text.Json.Serialization;

namespace AllegroApi.Models.PointsOfService;

/// <summary>
/// List of points of service.
/// </summary>
public record PointsOfServiceList
{
    /// <summary>
    /// Collection of points of service.
    /// </summary>
    [JsonPropertyName("posList")]
    public List<PointOfService>? PointsOfService { get; init; }
}

/// <summary>
/// Point of service details (pickup location).
/// </summary>
public record PointOfService
{
    /// <summary>
    /// Point of service identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// External identifier from seller's system.
    /// </summary>
    [JsonPropertyName("externalId")]
    public string? ExternalId { get; init; }

    /// <summary>
    /// Point of service name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Seller identifier.
    /// </summary>
    [JsonPropertyName("seller")]
    public SellerReference? Seller { get; init; }

    /// <summary>
    /// Point of service type.
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>
    /// Address details.
    /// </summary>
    [JsonPropertyName("address")]
    public Address? Address { get; init; }

    /// <summary>
    /// Phone number.
    /// </summary>
    [JsonPropertyName("phoneNumber")]
    public string? PhoneNumber { get; init; }

    /// <summary>
    /// Email address.
    /// </summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>
    /// Opening hours schedule.
    /// </summary>
    [JsonIgnore]
    public OpeningHours? OpeningHours { get; init; }

    [JsonPropertyName("openHours")]
    public List<OpenHour>? OpenHours
    {
        get => OpeningHours?.ToList();
        init => OpeningHours = value == null ? null : OpeningHours.FromList(value);
    }

    /// <summary>
    /// Service time in minutes.
    /// </summary>
    [JsonIgnore]
    public int? ServiceTime
    {
        get => ServiceDuration == null ? null : (int)System.Xml.XmlConvert.ToTimeSpan(ServiceDuration).TotalMinutes;
        init => ServiceDuration = value.HasValue ? System.Xml.XmlConvert.ToString(TimeSpan.FromMinutes(value.Value)) : null;
    }

    /// <summary>Service duration in ISO 8601 format.</summary>
    [JsonPropertyName("serviceTime")]
    public string? ServiceDuration { get; init; }

    /// <summary>
    /// Payment methods accepted.
    /// </summary>
    [JsonIgnore]
    public List<string>? Payments { get; init; }

    [JsonPropertyName("payments")]
    public List<PointPayment>? PaymentMethods
    {
        get => Payments?.ConvertAll(method => new PointPayment(method));
        init => Payments = value?.ConvertAll(payment => payment.Method);
    }

    /// <summary>
    /// Confirmation type required.
    /// </summary>
    [JsonIgnore]
    public bool? ConfirmationRequired
    {
        get => ConfirmationType == null ? null : ConfirmationType != "CONTACT_NOT_REQUIRED";
        init => ConfirmationType = value switch
        {
            true => "AWAIT_CONTACT",
            false => "CONTACT_NOT_REQUIRED",
            null => null
        };
    }

    public string? ConfirmationType { get; init; }
    public string? Status { get; init; }
    public List<PointLocation>? Locations { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
}

/// <summary>
/// Seller reference.
/// </summary>
public record SellerReference
{
    /// <summary>
    /// Seller identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }
}

/// <summary>
/// Address information.
/// </summary>
public record Address
{
    /// <summary>
    /// Street name.
    /// </summary>
    [JsonPropertyName("street")]
    public string? Street { get; init; }

    /// <summary>
    /// City name.
    /// </summary>
    [JsonPropertyName("city")]
    public string? City { get; init; }

    /// <summary>
    /// Postal code.
    /// </summary>
    [JsonPropertyName("zipCode")]
    public string? PostCode { get; init; }

    /// <summary>
    /// Country code (ISO 3166-1 alpha-2).
    /// </summary>
    [JsonPropertyName("countryCode")]
    public string? CountryCode { get; init; }

    /// <summary>
    /// Province/state.
    /// </summary>
    [JsonPropertyName("state")]
    public string? Province { get; init; }

    /// <summary>
    /// Geographic coordinates.
    /// </summary>
    [JsonPropertyName("coordinates")]
    public Coordinates? Coordinates { get; init; }
}

/// <summary>
/// Geographic coordinates.
/// </summary>
public record Coordinates
{
    /// <summary>
    /// Latitude.
    /// </summary>
    [JsonPropertyName("lat")]
    public decimal? Latitude { get; init; }

    /// <summary>
    /// Longitude.
    /// </summary>
    [JsonPropertyName("lon")]
    public decimal? Longitude { get; init; }
}

/// <summary>
/// Opening hours schedule.
/// </summary>
public record OpeningHours
{
    internal static OpeningHours FromList(List<OpenHour> hours)
    {
        var byDay = hours.ToLookup(hour => hour.DayOfWeek, hour => new TimeRange { From = hour.From, To = hour.To });
        return new OpeningHours
        {
            Monday = byDay["MONDAY"].ToList(),
            Tuesday = byDay["TUESDAY"].ToList(),
            Wednesday = byDay["WEDNESDAY"].ToList(),
            Thursday = byDay["THURSDAY"].ToList(),
            Friday = byDay["FRIDAY"].ToList(),
            Saturday = byDay["SATURDAY"].ToList(),
            Sunday = byDay["SUNDAY"].ToList()
        };
    }

    internal List<OpenHour> ToList()
    {
        var hours = new List<OpenHour>();
        Add("MONDAY", Monday);
        Add("TUESDAY", Tuesday);
        Add("WEDNESDAY", Wednesday);
        Add("THURSDAY", Thursday);
        Add("FRIDAY", Friday);
        Add("SATURDAY", Saturday);
        Add("SUNDAY", Sunday);
        return hours;

        void Add(string day, List<TimeRange>? ranges)
        {
            if (ranges != null)
                hours.AddRange(ranges.Select(range => new OpenHour(day, range.From, range.To)));
        }
    }

    /// <summary>
    /// Monday hours.
    /// </summary>
    [JsonPropertyName("MONDAY")]
    public List<TimeRange>? Monday { get; init; }

    /// <summary>
    /// Tuesday hours.
    /// </summary>
    [JsonPropertyName("TUESDAY")]
    public List<TimeRange>? Tuesday { get; init; }

    /// <summary>
    /// Wednesday hours.
    /// </summary>
    [JsonPropertyName("WEDNESDAY")]
    public List<TimeRange>? Wednesday { get; init; }

    /// <summary>
    /// Thursday hours.
    /// </summary>
    [JsonPropertyName("THURSDAY")]
    public List<TimeRange>? Thursday { get; init; }

    /// <summary>
    /// Friday hours.
    /// </summary>
    [JsonPropertyName("FRIDAY")]
    public List<TimeRange>? Friday { get; init; }

    /// <summary>
    /// Saturday hours.
    /// </summary>
    [JsonPropertyName("SATURDAY")]
    public List<TimeRange>? Saturday { get; init; }

    /// <summary>
    /// Sunday hours.
    /// </summary>
    [JsonPropertyName("SUNDAY")]
    public List<TimeRange>? Sunday { get; init; }
}

/// <summary>
/// Time range for opening hours.
/// </summary>
public record TimeRange
{
    /// <summary>
    /// Start time (HH:mm format).
    /// </summary>
    [JsonPropertyName("from")]
    public string? From { get; init; }

    /// <summary>
    /// End time (HH:mm format).
    /// </summary>
    [JsonPropertyName("to")]
    public string? To { get; init; }
}

public record OpenHour(string DayOfWeek, string? From, string? To);
public record PointPayment(string Method);
public record PointLocation(string Id);
