namespace AllegroApi.Models.Products;

/// <summary>Raw ingredient declarations for products in one category.</summary>
public record ParseIngredientsRequest(string CategoryId, List<ProductIngredientsRequest> Products);

public record ProductIngredientsRequest(string Ingredients, string? ProductId = null);

public record ParseIngredientsResponse(List<ProductParseResult> Products);

public record ProductParseResult(
    string? ProductId,
    List<ParsedItem>? Items,
    List<ParseDiagnostic>? Errors,
    List<ParseDiagnostic>? Warnings);

public record ParsedItem(
    string? Name,
    List<Ingredient>? Ingredients,
    List<ParseDiagnostic>? Errors,
    List<ParseDiagnostic>? Warnings);

public record Ingredient(string Name);

public record ParseDiagnostic(string Code, string Message, string? Context);
