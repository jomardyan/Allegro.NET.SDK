using AllegroApi.Configuration;
using AllegroApi.Exceptions;
using FluentAssertions;
using Xunit;

namespace AllegroApi.Tests.Configuration;

public class AllegroApiOptionsTests
{
    [Fact]
    public void Validate_WithValidAccessToken_Succeeds()
    {
        // Arrange
        var options = new AllegroApiOptions
        {
            AccessToken = "valid-token"
        };

        // Act & Assert
        options.Invoking(o => o.Validate()).Should().NotThrow();
    }

    [Fact]
    public void Validate_WithValidClientCredentials_Succeeds()
    {
        // Arrange
        var options = new AllegroApiOptions
        {
            ClientId = "client-id",
            ClientSecret = "client-secret"
        };

        // Act & Assert
        options.Invoking(o => o.Validate()).Should().NotThrow();
    }

    [Fact]
    public void Validate_WithoutCredentials_ThrowsException()
    {
        // Arrange
        var options = new AllegroApiOptions();

        // Act & Assert
        options.Invoking(o => o.Validate())
            .Should().Throw<ArgumentException>()
            .WithMessage("*AccessToken*ClientId*ClientSecret*");
    }

    [Fact]
    public void Validate_WithEmptyBaseUrl_ThrowsException()
    {
        // Arrange
        var options = new AllegroApiOptions
        {
            BaseUrl = "",
            AccessToken = "token"
        };

        // Act & Assert
        options.Invoking(o => o.Validate())
            .Should().Throw<ArgumentException>()
            .WithMessage("*BaseUrl*");
    }

    [Fact]
    public void Validate_WithInvalidTimeout_ThrowsException()
    {
        // Arrange
        var options = new AllegroApiOptions
        {
            AccessToken = "token",
            TimeoutSeconds = -1
        };

        // Act & Assert
        options.Invoking(o => o.Validate())
            .Should().Throw<ArgumentException>()
            .WithMessage("*TimeoutSeconds*");
    }

    [Fact]
    public void ForEnvironment_Production_SetsCorrectUrls()
    {
        // Arrange
        var options = new AllegroApiOptions { AccessToken = "token" };

        // Act
        options.ForEnvironment(AllegroEnvironment.Production);

        // Assert
        options.BaseUrl.Should().Be("https://api.allegro.pl");
        options.TokenEndpoint.Should().Be("https://allegro.pl/auth/oauth/token");
    }

    [Fact]
    public void ForEnvironment_Sandbox_SetsCorrectUrls()
    {
        // Arrange
        var options = new AllegroApiOptions { AccessToken = "token" };

        // Act
        options.ForEnvironment(AllegroEnvironment.Sandbox);

        // Assert
        options.BaseUrl.Should().Be("https://api.allegro.pl.allegrosandbox.pl");
        options.TokenEndpoint.Should().Be("https://allegro.pl.allegrosandbox.pl/auth/oauth/token");
    }

    [Theory]
    [InlineData("api.example.test")]
    [InlineData("/api")]
    [InlineData("file:///api")]
    [InlineData("ftp://example.test/")]
    public void Validate_RejectsInvalidApiAndOAuthEndpoints(string endpoint)
    {
        var options = new AllegroApiOptions { BaseUrl = endpoint, AccessToken = "token" };
        Assert.Throws<ArgumentException>("BaseUrl", options.Validate);

        options.BaseUrl = "https://api.example.test";
        options.TokenEndpoint = endpoint;
        options.Validate(); // Static tokens do not make a client credentials request.
        options.AccessToken = null;
        options.ClientId = "id";
        options.ClientSecret = "secret";
        Assert.Throws<ArgumentException>("TokenEndpoint", options.Validate);
    }

    [Fact]
    public void DefaultOAuthEndpointFollowsSandboxApiUnlessOverridden()
    {
        var options = new AllegroApiOptions { BaseUrl = "https://API.ALLEGRO.PL.ALLEGROSANDBOX.PL/" };
        Assert.Equal("https://allegro.pl.allegrosandbox.pl/auth/oauth/token", options.TokenEndpoint);

        options.TokenEndpoint = "https://auth.example.test/token";
        Assert.Equal("https://auth.example.test/token", options.TokenEndpoint);
    }

    [Fact]
    public void InvalidEnvironmentDoesNotSilentlyRouteToProduction()
    {
        var options = new AllegroApiOptions();
        Assert.Throws<ArgumentOutOfRangeException>(() => options.ForEnvironment((AllegroEnvironment)42));
    }

    [Fact]
    public void Validate_RejectsTimeoutThatHttpClientCannotRepresent()
    {
        var options = new AllegroApiOptions { AccessToken = "token", TimeoutSeconds = int.MaxValue };
        Assert.Throws<ArgumentException>("TimeoutSeconds", options.Validate);
    }

    [Fact]
    public void RetryOptionsDisallowNegativeValuesAndDefaultToSafeWrites()
    {
        var options = new AllegroApiOptions { AccessToken = "token", MaxRetryAttempts = -1 };
        Assert.False(options.RetryNonIdempotentRequests);
        Assert.Throws<ArgumentException>("MaxRetryAttempts", options.Validate);
        options.MaxRetryAttempts = 0;
        options.RetryDelayMilliseconds = -1;
        Assert.Throws<ArgumentException>("RetryDelayMilliseconds", options.Validate);
        options.RetryDelayMilliseconds = 0;
        options.Validate();
    }
}
