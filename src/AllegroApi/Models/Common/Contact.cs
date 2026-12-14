using System.Text.Json.Serialization;

namespace AllegroApi.Models.Common;

/// <summary>
/// Response containing list of contacts.
/// </summary>
public record ContactResponseList
{
    /// <summary>
    /// List of contacts.
    /// </summary>
    [JsonPropertyName("contacts")]
    public List<ContactResponse>? Contacts { get; init; }
}

/// <summary>
/// Contact information.
/// </summary>
public record ContactResponse
{
    /// <summary>
    /// Contact identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// Contact name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Phone number.
    /// </summary>
    [JsonIgnore]
    public string? PhoneNumber
    {
        get => Phones?.FirstOrDefault()?.Number;
        init => Phones = value == null ? null : [new ContactPhone(value)];
    }

    [JsonPropertyName("phones")]
    public List<ContactPhone>? Phones { get; init; }

    /// <summary>
    /// Email address.
    /// </summary>
    [JsonIgnore]
    public string? Email
    {
        get => Emails?.FirstOrDefault()?.Address;
        init => Emails = value == null ? null : [new ContactEmail(value)];
    }

    [JsonPropertyName("emails")]
    public List<ContactEmail>? Emails { get; init; }

    /// <summary>
    /// Company name.
    /// </summary>
    [JsonIgnore]
    public string? CompanyName { get; init; }

    /// <summary>
    /// Contact address.
    /// </summary>
    [JsonIgnore]
    public ContactAddress? Address { get; init; }
}

/// <summary>
/// Request to create or update a contact.
/// </summary>
public record ContactRequest
{
    /// <summary>
    /// Contact name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Phone number.
    /// </summary>
    [JsonIgnore]
    public string? PhoneNumber
    {
        get => Phones?.FirstOrDefault()?.Number;
        init => Phones = value == null ? null : [new ContactPhone(value)];
    }

    [JsonPropertyName("phones")]
    public List<ContactPhone>? Phones { get; init; }

    /// <summary>
    /// Email address.
    /// </summary>
    [JsonIgnore]
    public string? Email
    {
        get => Emails?.FirstOrDefault()?.Address;
        init => Emails = value == null ? null : [new ContactEmail(value)];
    }

    [JsonPropertyName("emails")]
    public List<ContactEmail>? Emails { get; init; }

    /// <summary>
    /// Company name.
    /// </summary>
    [JsonIgnore]
    public string? CompanyName { get; init; }

    /// <summary>
    /// Contact address.
    /// </summary>
    [JsonIgnore]
    public ContactAddress? Address { get; init; }
}

public record ContactEmail([property: JsonPropertyName("address")] string Address);
public record ContactPhone([property: JsonPropertyName("number")] string Number);

/// <summary>
/// Contact address information.
/// </summary>
public record ContactAddress
{
    /// <summary>
    /// Street address.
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
    public string? ZipCode { get; init; }

    /// <summary>
    /// Country code.
    /// </summary>
    [JsonPropertyName("countryCode")]
    public string? CountryCode { get; init; }
}
