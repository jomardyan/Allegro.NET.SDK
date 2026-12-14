using System.Text.Json.Serialization;

namespace AllegroApi.Models.Offers;

public class OfferTranslations
{
    [JsonPropertyName("translations")]
    public List<Translation> Translations { get; set; } = new();
}

public class Translation
{
    [JsonPropertyName("language")]
    public string Language { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    [JsonConverter(typeof(TitleTranslationConverter))]
    public OfferTranslationValue<string>? TitleDetails { get; set; }

    [JsonPropertyName("description")]
    [JsonConverter(typeof(DescriptionTranslationConverter))]
    public OfferTranslationValue<Description>? DescriptionDetails { get; set; }

    [JsonPropertyName("safetyInformation")]
    [JsonConverter(typeof(SafetyTranslationConverter))]
    public OfferSafetyInformationTranslation? SafetyInformationDetails { get; set; }

    [JsonIgnore]
    public string? Title
    {
        get => TitleDetails?.Translation;
        set => TitleDetails = value == null ? null : new(value);
    }

    /// <summary>Text content. Use DescriptionDetails to retain sections and images.</summary>
    [JsonIgnore]
    public string? Description
    {
        get => DescriptionDetails?.Translation?.TextContent();
        set => DescriptionDetails = value == null ? null : new(Offers.Description.FromText(value));
    }

    /// <summary>Text for all products. SafetyInformationDetails includes each product ID and translation type.</summary>
    [JsonIgnore]
    public string? SafetyInformation
    {
        get => SafetyInformationDetails?.Products is { } products
            ? string.Join("\n", products.Select(product => product.Translation))
            : null;
        set => SafetyInformationDetails = value == null ? null : new([new(null, value)]);
    }
}

/// <summary>The translated content and its origin (BASE, AUTO or MANUAL).</summary>
public record OfferTranslationValue<T>(
    [property: JsonPropertyName("translation")] T? Translation,
    [property: JsonPropertyName("type")] string? Type = null);

public record OfferSafetyInformationTranslation(
    [property: JsonPropertyName("products")] List<ProductSafetyTranslation> Products);

public record ProductSafetyTranslation(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("translation")] string? Translation,
    [property: JsonPropertyName("type")] string? Type = null);

public class ManualTranslationUpdateRequest
{
    [JsonPropertyName("title")]
    public ManualTranslationValue<string>? TitleDetails { get; set; }

    [JsonPropertyName("description")]
    public ManualTranslationValue<Description>? DescriptionDetails { get; set; }

    [JsonPropertyName("safetyInformation")]
    public ManualSafetyInformationTranslation? SafetyInformationDetails { get; set; }

    [JsonIgnore]
    public string? Title
    {
        get => TitleDetails?.Translation;
        set => TitleDetails = value == null ? null : new(value);
    }

    /// <summary>Sets one TEXT item. Use DescriptionDetails for a multi-section description.</summary>
    [JsonIgnore]
    public string? Description
    {
        get => DescriptionDetails?.Translation?.TextContent();
        set => DescriptionDetails = value == null ? null : new(Offers.Description.FromText(value));
    }

    [JsonIgnore]
    public List<SafetyInformationTranslation>? SafetyInformation
    {
        get => SafetyInformationDetails?.Products;
        set => SafetyInformationDetails = value == null ? null : new(value);
    }
}

public record ManualTranslationValue<T>([property: JsonPropertyName("translation")] T Translation);

public record ManualSafetyInformationTranslation(
    [property: JsonPropertyName("products")] List<SafetyInformationTranslation> Products);

public class SafetyInformationTranslation
{
    [JsonPropertyName("id")]
    public string ProductId { get; set; } = string.Empty;

    [JsonPropertyName("translation")]
    public string Value { get; set; } = string.Empty;
}

internal sealed class TitleTranslationConverter : Common.StringOrObjectConverter<OfferTranslationValue<string>>
{
    protected override OfferTranslationValue<string> FromString(string value) => new(value);
}

internal sealed class DescriptionTranslationConverter : Common.StringOrObjectConverter<OfferTranslationValue<Description>>
{
    protected override OfferTranslationValue<Description> FromString(string value) => new(Description.FromText(value));
}

internal sealed class SafetyTranslationConverter : Common.StringOrObjectConverter<OfferSafetyInformationTranslation>
{
    protected override OfferSafetyInformationTranslation FromString(string value) => new([new(null, value)]);
}
