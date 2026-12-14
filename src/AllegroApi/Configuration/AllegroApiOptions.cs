namespace AllegroApi.Configuration;

/// <summary>
/// Configuration settings for Allegro API client
/// </summary>
public class AllegroApiOptions
{
    /// <summary>
    /// Base URL for Allegro API (default: https://api.allegro.pl)
    /// For sandbox environment use: https://api.allegro.pl.allegrosandbox.pl
    /// </summary>
    public string BaseUrl { get; set; } = "https://api.allegro.pl";

    /// <summary>
    /// OAuth2 Bearer token for authentication
    /// </summary>
    public string? AccessToken { get; set; }

    /// <summary>
    /// Client ID for OAuth2 authentication
    /// </summary>
    public string? ClientId { get; set; }

    /// <summary>
    /// Client Secret for OAuth2 authentication
    /// </summary>
    public string? ClientSecret { get; set; }

    private string? _tokenEndpoint;

    /// <summary>
    /// OAuth2 token endpoint. Defaults to the sandbox endpoint for the sandbox API
    /// and the production endpoint otherwise. An explicit override takes precedence.
    /// </summary>
    public string TokenEndpoint
    {
        get => _tokenEndpoint ?? (Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri)
            && uri.Host.Equals("api.allegro.pl.allegrosandbox.pl", StringComparison.OrdinalIgnoreCase)
                ? "https://allegro.pl.allegrosandbox.pl/auth/oauth/token"
                : "https://allegro.pl/auth/oauth/token");
        set => _tokenEndpoint = value;
    }

    /// <summary>
    /// Request timeout in seconds (default: 100)
    /// </summary>
    public int TimeoutSeconds { get; set; } = 100;

    /// <summary>
    /// Maximum number of retry attempts for failed requests (default: 3)
    /// </summary>
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>Allow replay of POST and PATCH after a transport failure or transient server error.
    /// Enable only for operations that can safely be repeated. Defaults to false.</summary>
    public bool RetryNonIdempotentRequests { get; set; }

    /// <summary>
    /// Delay between retry attempts in milliseconds (default: 1000)
    /// </summary>
    public int RetryDelayMilliseconds { get; set; } = 1000;

    /// <summary>
    /// Enable automatic token refresh (default: true)
    /// </summary>
    public bool EnableAutoTokenRefresh { get; set; } = true;

    /// <summary>
    /// The SDK version, derived from the assembly version so the User-Agent never drifts.
    /// </summary>
    private static readonly string SdkVersion =
        typeof(AllegroApiOptions).Assembly.GetName().Version?.ToString(3) ?? "2.4.1";

    /// <summary>
    /// User-Agent header value (default: AllegroApi-CSharp/{assembly version})
    /// </summary>
    public string UserAgent { get; set; } = $"AllegroApi-CSharp/{SdkVersion}";

    /// <summary>
    /// Accept-Language header value (default: en-US)
    /// Supported values: en-US, pl-PL, uk-UA, sk-SK, cs-CZ, hu-HU
    /// </summary>
    public string AcceptLanguage { get; set; } = "en-US";

    /// <summary>
    /// Enable request/response logging (default: false).
    /// When true, HTTP requests, responses and retry attempts are written via
    /// the <see cref="Microsoft.Extensions.Logging.ILogger"/> passed to the client.
    /// Flip this at runtime or via appsettings.json ("AllegroApi:EnableLogging": true).
    /// </summary>
    public bool EnableLogging { get; set; } = false;

    /// <summary>
    /// Minimum log level for SDK messages when <see cref="EnableLogging"/> is true.
    /// Defaults to <see cref="Microsoft.Extensions.Logging.LogLevel.Debug"/>.
    /// Change to <see cref="Microsoft.Extensions.Logging.LogLevel.Information"/> to reduce noise.
    /// </summary>
    public Microsoft.Extensions.Logging.LogLevel SdkLogLevel { get; set; } = Microsoft.Extensions.Logging.LogLevel.Debug;

    /// <summary>
    /// Validate configuration
    /// </summary>
    public void Validate()
    {
        if (!IsHttpEndpoint(BaseUrl))
            throw new ArgumentException("BaseUrl must be an absolute HTTP or HTTPS URL.", nameof(BaseUrl));

        if (string.IsNullOrWhiteSpace(AccessToken))
        {
            if (string.IsNullOrWhiteSpace(ClientId) || string.IsNullOrWhiteSpace(ClientSecret))
                throw new ArgumentException(
                    "Either AccessToken or both ClientId and ClientSecret must be provided");

            if (!IsHttpEndpoint(TokenEndpoint))
                throw new ArgumentException("TokenEndpoint must be an absolute HTTP or HTTPS URL.", nameof(TokenEndpoint));
        }

        if (TimeoutSeconds <= 0 || TimeoutSeconds > int.MaxValue / 1000)
            throw new ArgumentException("TimeoutSeconds must be positive and within the HttpClient timeout range.", nameof(TimeoutSeconds));

        if (MaxRetryAttempts < 0)
            throw new ArgumentException("MaxRetryAttempts must be non-negative", nameof(MaxRetryAttempts));

        if (RetryDelayMilliseconds < 0)
            throw new ArgumentException("RetryDelayMilliseconds must be non-negative", nameof(RetryDelayMilliseconds));
    }

    private static bool IsHttpEndpoint(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}

/// <summary>
/// Supported environments
/// </summary>
public enum AllegroEnvironment
{
    /// <summary>
    /// Production environment (api.allegro.pl)
    /// </summary>
    Production,
    
    /// <summary>
    /// Sandbox environment for testing (api.allegro.pl.allegrosandbox.pl)
    /// </summary>
    Sandbox
}

/// <summary>
/// Helper class to create configuration for different environments
/// </summary>
public static class AllegroApiOptionsExtensions
{
    /// <summary>
    /// Configures the API options for a specific environment.
    /// </summary>
    /// <param name="options">The API options to configure.</param>
    /// <param name="environment">The target environment (Production or Sandbox).</param>
    /// <returns>The configured API options.</returns>
    public static AllegroApiOptions ForEnvironment(
        this AllegroApiOptions options, 
        AllegroEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(options);
        switch (environment)
        {
            case AllegroEnvironment.Production:
                options.BaseUrl = "https://api.allegro.pl";
                options.TokenEndpoint = "https://allegro.pl/auth/oauth/token";
                break;
            case AllegroEnvironment.Sandbox:
                options.BaseUrl = "https://api.allegro.pl.allegrosandbox.pl";
                options.TokenEndpoint = "https://allegro.pl.allegrosandbox.pl/auth/oauth/token";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(environment), environment, "Unknown Allegro environment.");
        }
        return options;
    }
}
