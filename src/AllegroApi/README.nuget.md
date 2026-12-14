# Unofficial Allegro .NET SDK

[![NuGet](https://img.shields.io/nuget/v/AllegroApi.svg)](https://www.nuget.org/packages/AllegroApi/)
[![Downloads](https://img.shields.io/nuget/dt/AllegroApi.svg)](https://www.nuget.org/packages/AllegroApi/)
[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](https://www.gnu.org/licenses/gpl-3.0)
[![CI](https://github.com/jomardyan/Allegro.NET.SDK/actions/workflows/ci.yml/badge.svg)](https://github.com/jomardyan/Allegro.NET.SDK/actions/workflows/ci.yml)
[![Build and Test (Multi-OS)](https://github.com/jomardyan/Allegro.NET.SDK/actions/workflows/build-test.yml/badge.svg)](https://github.com/jomardyan/Allegro.NET.SDK/actions/workflows/build-test.yml)

A modern .NET client library for the [Allegro REST API](https://developer.allegro.pl/). This SDK provides strongly-typed access to 240+ API endpoints across 36 specialized clients.

> **Note:** This is an unofficial, community-maintained SDK. It is not officially endorsed or supported by Allegro.

## Key Features

**Comprehensive Coverage** - Access to 240+ API endpoints organized into 36 specialized clients covering offers, orders, fulfillment, shipping, payments, and more.

**Developer Experience** - Strongly typed requests and responses with full IntelliSense support, making integration straightforward and reducing errors.

**Modern Async** - All API calls use async/await patterns with cancellation token support for efficient resource usage.

**Reliability** - Cancellation, typed exceptions, automatic token refresh, rate limit handling and exponential backoff.

**Multi-Environment** - Switch between production and sandbox environments without code changes.

## Installation

```bash
dotnet add package AllegroApi
```

Or via Package Manager:

```powershell
Install-Package AllegroApi
```

## Quick Start

```csharp
using AllegroApi;
using AllegroApi.Models.Orders;
using AllegroApi.Models.Products;

// Use a seller access token with permission to read orders.
using var client = AllegroApiClient.CreateSandbox("your-sandbox-access-token");
var categories = await client.Categories.GetCategoriesAsync();
var products = await client.Products.SearchProductsAsync(new ProductSearchParams { Phrase = "laptop" });
var orders = await client.Orders.GetOrdersAsync(new OrderSearchParams
{
    Status = ["READY_FOR_PROCESSING"]
});
Console.WriteLine($"Ready orders: {orders.TotalCount}");
```

## Allegro API news

The December 2026 update adds campaign eligibility checks, PDF return forms, one-step invoice uploads, warehouse lookup and ingredient parsing. Use `client.Messaging.Beta` for purchase issues. Standard messaging keeps public.v1 pagination.

See [examples and migration notes](https://github.com/jomardyan/Allegro.NET.SDK#allegro-api-news) and the bundled RELEASE_NOTES.md.

## Core Capabilities

Each example uses the sandbox `client` from Quick Start. Supply IDs from your sandbox account.

### Offer Management
```csharp
using AllegroApi.Models.Offers;

var matches = await client.Offers.SearchOffersAsync(new OfferSearchParams
{
    Name = "iPhone",
    PublicationStatus = ["ACTIVE"]
});

// To edit an existing offer, supply its ID and only the fields you want to change.
await client.Offers.EditProductOfferAsync("offer-id", new SaleProductOfferPatchRequestV1
{
    Stock = new Stock { Available = 10 }
});
```

### Order Processing
```csharp
using AllegroApi.Models.Orders;

var orders = await client.Orders.GetOrdersAsync(new OrderSearchParams
{
    Status = ["READY_FOR_PROCESSING"],
    Sort = "-lineItems.boughtAt"
});

// After shipping, pass the ID of the order you dispatched.
var order = await client.Orders.GetOrderAsync("shipped-order-id");
await client.Orders.UpdateFulfillmentStatusAsync(order.Id, new FulfillmentUpdateRequest
{
    Status = "SENT",
    Revision = order.Revision
});
```

### Fulfillment
```csharp
using AllegroApi.Models.Fulfillment;

var stock = await client.Fulfillment.GetFulfillmentStockAsync(limit: 50);
var notice = await client.Fulfillment.CreateAdvanceShipNoticeAsync(new CreateAdvanceShipNoticeRequest
{
    Items = [new ProductItem { Product = new Product { Id = "product-id" }, Quantity = 100 }],
    HandlingUnit = new HandlingUnit { UnitType = "BOX", Amount = 2 }
});

// Submit after completing the shipping details for your delivery method.
var commandId = Guid.NewGuid().ToString();
var submission = await client.Fulfillment.SubmitAdvanceShipNoticeAsync(commandId, new SubmitCommand
{
    Input = new SubmitCommandInput { AdvanceShipNoticeId = notice.Id }
});
```

## Error Handling

The following example handles common errors when fetching an offer.

```csharp
using AllegroApi.Exceptions;

try
{
    var offer = await client.Offers.GetProductOfferAsync("offer-id");
}
catch (AllegroNotFoundException)
{
    // 404 - Resource not found
}
catch (AllegroBadRequestException ex)
{
    // 400 - Validation errors
    foreach (var error in ex.ValidationErrors)
    {
        Console.WriteLine($"{error.Path}: {error.Message}");
    }
}
catch (AllegroRateLimitException ex)
{
    // 429 - Rate limit exceeded
    var delay = TimeSpan.FromSeconds(ex.RetryAfterSeconds ?? 60);
    Console.WriteLine($"Rate limited. Wait {delay} before retrying.");
}
catch (AllegroAuthenticationException)
{
    // 401 - Invalid or expired token
}
```

**Exception Types:** `AllegroAuthenticationException` (401), `AllegroAuthorizationException` (403), `AllegroNotFoundException` (404), `AllegroBadRequestException` (400), `AllegroUnprocessableEntityException` (422), `AllegroConflictException` (409), `AllegroRateLimitException` (429), `AllegroServerException` (5xx), `AllegroNetworkException`, `AllegroTimeoutException`.

## Configuration

```csharp
using AllegroApi;
using AllegroApi.Configuration;

var options = new AllegroApiOptions
{
    AccessToken = "your-token",
    BaseUrl = "https://api.allegro.pl",
    TimeoutSeconds = 100,
    MaxRetryAttempts = 3,
    RetryDelayMilliseconds = 1000,
    AcceptLanguage = "en-US" // pl-PL, en-US, uk-UA, cs-CZ, sk-SK, hu-HU
};
using var client = new AllegroApiClient(options);
```

By default only GET, PUT and DELETE retry timeouts, network errors and transient server failures. Enable `RetryNonIdempotentRequests` only when POST and PATCH are safe to replay. All methods can retry a 429 rejection. When supplying your own `HttpClient`, disable automatic redirects on the primary handler.

## Requirements

- .NET 8.0 or later
- Allegro API credentials - available at [developer.allegro.pl](https://developer.allegro.pl/)

## Links

- **NuGet Package:** https://www.nuget.org/packages/AllegroApi/
- **GitHub Repository:** https://github.com/jomardyan/Allegro.NET.SDK
- **Allegro Developer Portal:** https://developer.allegro.pl/
- **Report Issues:** https://github.com/jomardyan/Allegro.NET.SDK/issues

## License

GPL-3.0-or-later — see [LICENSE](https://github.com/jomardyan/Allegro.NET.SDK/blob/main/LICENSE) for details.

## Contributing

Contributions are welcome. Please open an issue or pull request on GitHub.
