using AllegroApi.Http;
using AllegroApi.Models.BatchOperations;

namespace AllegroApi.Clients;

/// <summary>
/// Client for batch offer modification operations.
/// Provides functionality for modifying multiple offers at once (prices, quantities, general modifications, pricing rules).
/// Critical for high-volume sellers who need to manage large offer catalogs efficiently.
/// </summary>
public class BatchOperationsClient
{
    private readonly AllegroHttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of the BatchOperationsClient class.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API communication.</param>
    public BatchOperationsClient(AllegroHttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    /// <summary>
    /// Applies one change, such as a delivery setting, to the selected offers.
    /// Rate limit: 250,000 offer changes per hour or 9,000 offer changes per minute per user.
    /// </summary>
    /// <param name="commandId">Unique command identifier (use to track command status).</param>
    /// <param name="command">Command containing offers to modify with their new values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>General report with command status and statistics.</returns>
    public System.Threading.Tasks.Task<GeneralReport> ModifyOffersAsync(
        string commandId,
        OfferChangeCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        ArgumentNullException.ThrowIfNull(command);
        if (command.Offers != null)
            throw new ArgumentException("Use Modification and OfferCriteria for a shared change. Edit individual offers for per-offer fields.", nameof(command));
        return _httpClient.PutAsync<OfferChangeCommand, GeneralReport>(
            $"/sale/offer-modification-commands/{AllegroHttpClient.PathSegment(commandId)}",
            command,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the status and summary of a batch offer modification command.
    /// Rate limit: 270,000 offer changes per minute.
    /// </summary>
    /// <param name="commandId">Command identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Summary with number of successfully edited offers.</returns>
    public System.Threading.Tasks.Task<GeneralReport> GetModificationCommandStatusAsync(
        string commandId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        return _httpClient.GetAsync<GeneralReport>(
            $"/sale/offer-modification-commands/{AllegroHttpClient.PathSegment(commandId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets a detailed report of individual task statuses for a batch modification command.
    /// Rate limit: 270,000 offer changes per minute.
    /// </summary>
    /// <param name="commandId">Command identifier.</param>
    /// <param name="limit">Maximum number of tasks to return (1-1000, default 100).</param>
    /// <param name="offset">Offset for pagination (default 0, max 999).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Detailed report of task statuses.</returns>
    public System.Threading.Tasks.Task<TaskReport> GetModificationCommandTasksAsync(
        string commandId,
        int? limit = null,
        int? offset = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        
        var queryParams = new Dictionary<string, string>();
        if (limit.HasValue)
            queryParams["limit"] = limit.Value.ToString();
        if (offset.HasValue)
            queryParams["offset"] = offset.Value.ToString();

        return _httpClient.GetAsync<TaskReport>(
            $"/sale/offer-modification-commands/{AllegroHttpClient.PathSegment(commandId)}/tasks",
            queryParams.Count > 0 ? queryParams : null,
            cancellationToken);
    }

    /// <summary>
    /// Changes prices of multiple offers at once.
    /// Rate limit: 150,000 offer changes per hour or 9,000 offer changes per minute per user.
    /// </summary>
    /// <param name="commandId">Unique command identifier (use to track command status).</param>
    /// <param name="command">Command containing offers with new prices.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>General report with command status and statistics.</returns>
    public System.Threading.Tasks.Task<GeneralReport> ChangePricesAsync(
        string commandId,
        OfferPriceChangeCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        ArgumentNullException.ThrowIfNull(command);
        if (command.Offers is { } offers)
        {
            var price = offers.FirstOrDefault()?.BuyNowPrice;
            if (command.Modification != null || command.OfferCriteria != null ||
                price?.Amount == null || string.IsNullOrWhiteSpace(price.Currency) ||
                offers.Any(o => string.IsNullOrWhiteSpace(o?.Id) || o.BuyNowPrice != price))
                throw new ArgumentException("Provide one common price and valid offer IDs. Use CreateOfferBulkModificationCommandAsync for different prices.", nameof(command));
            command = command with
            {
                Offers = null,
                Modification = new("FIXED_PRICE", price),
                OfferCriteria = Criteria(offers.Select(o => o.Id!))
            };
        }
        return _httpClient.PutAsync<OfferPriceChangeCommand, GeneralReport>(
            $"/sale/offer-price-change-commands/{AllegroHttpClient.PathSegment(commandId)}",
            command,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the status and summary of a batch price change command.
    /// Rate limit: 270,000 offer changes per minute.
    /// </summary>
    /// <param name="commandId">Command identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Summary with command status and statistics.</returns>
    public System.Threading.Tasks.Task<GeneralReport> GetPriceChangeCommandStatusAsync(
        string commandId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        return _httpClient.GetAsync<GeneralReport>(
            $"/sale/offer-price-change-commands/{AllegroHttpClient.PathSegment(commandId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets a detailed report of individual task statuses for a batch price change command.
    /// Rate limit: 270,000 offer changes per minute.
    /// </summary>
    /// <param name="commandId">Command identifier.</param>
    /// <param name="limit">Maximum number of tasks to return (1-1000, default 100).</param>
    /// <param name="offset">Offset for pagination (default 0, max 999).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Detailed report of task statuses.</returns>
    public System.Threading.Tasks.Task<TaskReport> GetPriceChangeCommandTasksAsync(
        string commandId,
        int? limit = null,
        int? offset = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        
        var queryParams = new Dictionary<string, string>();
        if (limit.HasValue)
            queryParams["limit"] = limit.Value.ToString();
        if (offset.HasValue)
            queryParams["offset"] = offset.Value.ToString();

        return _httpClient.GetAsync<TaskReport>(
            $"/sale/offer-price-change-commands/{AllegroHttpClient.PathSegment(commandId)}/tasks",
            queryParams.Count > 0 ? queryParams : null,
            cancellationToken);
    }

    /// <summary>
    /// Changes quantities of multiple offers at once.
    /// Rate limit: 250,000 offer changes per hour or 9,000 offer changes per minute per user.
    /// </summary>
    /// <param name="commandId">Unique command identifier (use to track command status).</param>
    /// <param name="command">Command containing offers with new quantities.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>General report with command status and statistics.</returns>
    public System.Threading.Tasks.Task<GeneralReport> ChangeQuantitiesAsync(
        string commandId,
        OfferQuantityChangeCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        ArgumentNullException.ThrowIfNull(command);
        if (command.Offers is { } offers)
        {
            var quantity = offers.FirstOrDefault()?.Stock?.Available;
            if (command.Modification != null || command.OfferCriteria != null || quantity == null ||
                offers.Any(o => string.IsNullOrWhiteSpace(o?.Id) || o.Stock?.Available != quantity))
                throw new ArgumentException("Provide one common quantity and valid offer IDs. Use CreateOfferBulkModificationCommandAsync for different quantities.", nameof(command));
            command = command with
            {
                Offers = null,
                Modification = new("FIXED", quantity.Value),
                OfferCriteria = Criteria(offers.Select(o => o.Id!))
            };
        }
        return _httpClient.PutAsync<OfferQuantityChangeCommand, GeneralReport>(
            $"/sale/offer-quantity-change-commands/{AllegroHttpClient.PathSegment(commandId)}",
            command,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the status and summary of a batch quantity change command.
    /// Rate limit: 270,000 offer changes per minute.
    /// </summary>
    /// <param name="commandId">Command identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Summary with command status and statistics.</returns>
    public System.Threading.Tasks.Task<GeneralReport> GetQuantityChangeCommandStatusAsync(
        string commandId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        return _httpClient.GetAsync<GeneralReport>(
            $"/sale/offer-quantity-change-commands/{AllegroHttpClient.PathSegment(commandId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets a detailed report of individual task statuses for a batch quantity change command.
    /// Rate limit: 270,000 offer changes per minute.
    /// </summary>
    /// <param name="commandId">Command identifier.</param>
    /// <param name="limit">Maximum number of tasks to return (1-1000, default 100).</param>
    /// <param name="offset">Offset for pagination (default 0, max 999).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Detailed report of task statuses.</returns>
    public System.Threading.Tasks.Task<TaskReport> GetQuantityChangeCommandTasksAsync(
        string commandId,
        int? limit = null,
        int? offset = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        
        var queryParams = new Dictionary<string, string>();
        if (limit.HasValue)
            queryParams["limit"] = limit.Value.ToString();
        if (offset.HasValue)
            queryParams["offset"] = offset.Value.ToString();

        return _httpClient.GetAsync<TaskReport>(
            $"/sale/offer-quantity-change-commands/{AllegroHttpClient.PathSegment(commandId)}/tasks",
            queryParams.Count > 0 ? queryParams : null,
            cancellationToken);
    }

    private static List<Models.Offers.OfferCriterion> Criteria(IEnumerable<string> ids) =>
        [new() { Offers = ids.Select(id => new Models.Offers.OfferIdReference { Id = id }).ToList() }];

    #region Price Automation Commands

    /// <summary>
    /// Modifies automatic pricing rules for multiple offers.
    /// Rate limit: 150,000 offer changes per hour or 9,000 per minute.
    /// </summary>
    /// <param name="command">Pricing automation command with offer criteria and rule modifications.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Command report with execution status.</returns>
    public System.Threading.Tasks.Task<GeneralReport> CreatePriceAutomationCommandAsync(
        object command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return _httpClient.PostAsync<object, GeneralReport>(
            "/sale/offer-price-automation-commands",
            command,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the status and summary of an automatic pricing command.
    /// Rate limit: 270,000 offer changes per minute.
    /// </summary>
    /// <param name="commandId">Command identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Command execution report.</returns>
    public System.Threading.Tasks.Task<GeneralReport> GetPriceAutomationCommandStatusAsync(
        string commandId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        return _httpClient.GetAsync<GeneralReport>(
            $"/sale/offer-price-automation-commands/{AllegroHttpClient.PathSegment(commandId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets a detailed report of individual task statuses for an automatic pricing command.
    /// Rate limit: 270,000 offer changes per minute.
    /// </summary>
    /// <param name="commandId">Command identifier.</param>
    /// <param name="limit">Maximum number of tasks to return (1-1000, default 100).</param>
    /// <param name="offset">Offset for pagination (default 0).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Detailed report of task statuses.</returns>
    public System.Threading.Tasks.Task<TaskReport> GetPriceAutomationCommandTasksAsync(
        string commandId,
        int? limit = null,
        int? offset = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        
        var queryParams = new Dictionary<string, string>();
        if (limit.HasValue)
            queryParams["limit"] = limit.Value.ToString();
        if (offset.HasValue)
            queryParams["offset"] = offset.Value.ToString();

        return _httpClient.GetAsync<TaskReport>(
            $"/sale/offer-price-automation-commands/{AllegroHttpClient.PathSegment(commandId)}/tasks",
            queryParams.Count > 0 ? queryParams : null,
            cancellationToken);
    }

    #endregion

    #region Offer Bulk Modification (price & stock, beta)

    /// <summary>
    /// Creates a batch command modifying offer prices and/or stock (beta).
    /// </summary>
    /// <param name="command">Bulk change command with per-offer modifications.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Summary report for the command.</returns>
    public System.Threading.Tasks.Task<OfferBulkModificationReport> CreateOfferBulkModificationCommandAsync(
        OfferBulkChangeCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return _httpClient.SendBetaAsync<OfferBulkModificationReport>(
            HttpMethod.Post, "/sale/offer-bulk-modification-commands", cancellationToken, body: command);
    }

    /// <summary>
    /// Gets the summary status of an offer bulk modification command (beta).
    /// </summary>
    /// <param name="commandId">Command identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Summary report for the command.</returns>
    public System.Threading.Tasks.Task<OfferBulkModificationReport> GetOfferBulkModificationCommandStatusAsync(
        string commandId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        return _httpClient.GetAsync<OfferBulkModificationReport>(
            $"/sale/offer-bulk-modification-commands/{AllegroHttpClient.PathSegment(commandId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the detailed per-task report of an offer bulk modification command (beta).
    /// </summary>
    /// <param name="commandId">Command identifier.</param>
    /// <param name="limit">Maximum number of tasks to return.</param>
    /// <param name="offset">Offset for pagination.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Detailed per-task report.</returns>
    public System.Threading.Tasks.Task<OfferBulkModificationTaskReport> GetOfferBulkModificationCommandTasksAsync(
        string commandId,
        int? limit = null,
        int? offset = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        var queryParams = new Dictionary<string, string>();
        if (limit.HasValue)
            queryParams["limit"] = limit.Value.ToString();
        if (offset.HasValue)
            queryParams["offset"] = offset.Value.ToString();

        return _httpClient.GetAsync<OfferBulkModificationTaskReport>(
            $"/sale/offer-bulk-modification-commands/{AllegroHttpClient.PathSegment(commandId)}/tasks",
            queryParams.Count > 0 ? queryParams : null,
            cancellationToken);
    }

    #endregion
}
