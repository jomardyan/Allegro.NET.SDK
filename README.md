# Unofficial Allegro .NET SDK

[![NuGet](https://img.shields.io/nuget/v/AllegroApi.svg)](https://www.nuget.org/packages/AllegroApi/)
[![Downloads](https://img.shields.io/nuget/dt/AllegroApi.svg)](https://www.nuget.org/packages/AllegroApi/)
[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)  
[![CI](https://github.com/jomardyan/Allegro.NET.SDK/actions/workflows/ci.yml/badge.svg)](https://github.com/jomardyan/Allegro.NET.SDK/actions/workflows/ci.yml)
[![Build and Test (Multi-OS)](https://github.com/jomardyan/Allegro.NET.SDK/actions/workflows/build-test.yml/badge.svg)](https://github.com/jomardyan/Allegro.NET.SDK/actions/workflows/build-test.yml)
[![Publish to NuGet](https://github.com/jomardyan/Allegro.NET.SDK/actions/workflows/publish-nuget.yml/badge.svg)](https://github.com/jomardyan/Allegro.NET.SDK/actions/workflows/publish-nuget.yml)

**[AllegroApi 2.4.1](https://www.nuget.org/packages/AllegroApi/2.4.1)** provides async .NET 8 clients for the Allegro REST API. Search products, publish offers, process orders, manage shipments and handle refunds through a single `AllegroApiClient`.

Upgrading from 2.4.0? [Review the integration changes](RELEASE_NOTES.md#version-241) for write retries, product pagination, refund requests and warehouse updates. The [quality report](docs/sdk-quality.md) lists the checks and remaining sandbox work.

> **Note:** This is an unofficial, community-maintained SDK. It is not officially endorsed or supported by Allegro.

---

## Table of Contents

- [Features](#features)
- [Installation](#installation)
- [Quick Start](#quick-start)
- [Sandbox Testing](#sandbox-testing)
- [Allegro API news](#allegro-api-news)
- [API Coverage](#api-coverage)
- [Usage Examples](#usage-examples)
- [Error Handling](#error-handling)
- [Configuration](#configuration)
- [Testing](#testing)
- [Contributing](#contributing)
- [Release Notes](#release-notes)
- [License](#license)

---

## Features

### Comprehensive API Support

The SDK groups Allegro operations into 36 specialized clients.

- **Listing Management** - Create, update, and manage product offers with translations and attachments
- **Order Processing** - Handle orders from receipt through fulfillment, including invoicing and returns
- **Fulfillment Integration** - Manage advance ship notices and track warehouse inventory
- **Category System** - Navigate the category tree and manage product parameters
- **Pricing & Promotions** - Calculate fees, manage Allegro Prices, and run discount campaigns
- **Shipping** - Configure shipping rates and delivery methods
- **Customer Service** - Handle messaging, disputes, and after-sales support
- **Batch Operations** - Update prices and quantities across multiple listings efficiently
- **Marketplace Tools** - Manage badges, classifieds, and loyalty programs
- **Compliance** - EU GPSR support for responsible persons and producers

### Reliability and diagnostics

- **Strongly Typed** - Typed models and XML documentation for client methods
- **Modern Async** - All API calls use async/await patterns with cancellation token support
- **Resilient** - Retries with exponential backoff and support for the server’s `Retry-After` header
- **Well Tested** - Tests exercise the checked-in OpenAPI routes, authentication, retries and data contracts
- **Multiple Environments** - Seamless switching between production and sandbox
- **Error Handling** - Detailed exception types make debugging straightforward

---

## Installation

### NuGet Package Manager Console
```powershell
Install-Package AllegroApi -Version 2.4.1
```

### .NET CLI
```bash
dotnet add package AllegroApi --version 2.4.1
```

### Package Reference
```xml
<PackageReference Include="AllegroApi" Version="2.4.1" />
```

Requires .NET 8 or later. To try the SDK with a test seller, follow the [console demo setup](examples/DemoApp/README.md). Set `USE_SANDBOX=true` before starting the demo.

---

## Quick Start

### Installation and Setup

```csharp
using AllegroApi;
using AllegroApi.Configuration;

// Production environment
using var client = AllegroApiClient.CreateProduction("your-access-token");

// Sandbox environment (for testing)
using var sandboxClient = AllegroApiClient.CreateSandbox("your-sandbox-token");

// Custom configuration
var options = new AllegroApiOptions
{
    AccessToken = "your-access-token",
    BaseUrl = "https://api.allegro.pl",
    TimeoutSeconds = 100,
    MaxRetryAttempts = 3,
    EnableLogging = true
};
using var customClient = new AllegroApiClient(options);
```

### Dependency Injection (recommended for ASP.NET Core / hosts)

```csharp
using AllegroApi;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddAllegroApi(options => options.AccessToken = "your-access-token");
services.AddTransient<MyService>();

public class MyService(AllegroApiClient allegro)
{
    public AllegroApiClient Client { get; } = allegro;
}
```

### OAuth2 client credentials (application access)

```csharp
using AllegroApi;
using AllegroApi.Configuration;

// No pre-acquired token needed — the SDK obtains and refreshes one automatically.
var options = new AllegroApiOptions
{
    ClientId = "your-client-id",
    ClientSecret = "your-client-secret"
};
using var client = new AllegroApiClient(options);
```

### Basic Operations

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

---

## Sandbox Testing

AllegroApi includes complete support for Allegro's sandbox environment, letting you test your integration safely without affecting production data or real transactions.

### Using the Sandbox

```csharp
using AllegroApi;
using AllegroApi.Models.Products;

// Create sandbox client
using var sandboxClient = AllegroApiClient.CreateSandbox("your-sandbox-access-token");

// Use the same methods as in production
var categories = await sandboxClient.Categories.GetCategoriesAsync();
var products = await sandboxClient.Products.SearchProductsAsync(new ProductSearchParams { Phrase = "test" });
```

### Environment Comparison

| Feature | Production | Sandbox |
|---------|-----------|---------|
| **API Base URL** | `https://api.allegro.pl` | `https://api.allegro.pl.allegrosandbox.pl` |
| **Auth URL** | `https://allegro.pl/auth/oauth/token` | `https://allegro.pl.allegrosandbox.pl/auth/oauth/token` |
| **Image Upload** | `https://upload.allegro.pl` | `https://upload.allegro.pl.allegrosandbox.pl` |
| **Real Money** | ✅ Yes | ❌ No (test mode) |
| **Real Orders** | ✅ Yes | ❌ No (simulated) |
| **Rate Limits** | Full limits | Same limits |
| **All 36 Clients** | ✅ Available | ✅ Available |

### Getting Sandbox Credentials

1. **Register Sandbox Application**
   - Visit: https://apps.developer.allegro.pl.allegrosandbox.pl/
   - Create a new app to get Client ID and Client Secret
   - Configure OAuth redirect URI

2. **Generate Access Token**
   
   **Option A: Using OAuth2 Authorization Code Flow (Recommended)**
   
   ```csharp
   using System.Text;

   var clientId = "your-sandbox-client-id";
   var clientSecret = Environment.GetEnvironmentVariable("ALLEGRO_SANDBOX_CLIENT_SECRET");
   ArgumentException.ThrowIfNullOrWhiteSpace(clientSecret);
   var redirectUri = "http://localhost:5000/callback";
   var state = Guid.NewGuid().ToString("N");
   var authUrl = "https://allegro.pl.allegrosandbox.pl/auth/oauth/authorize?" +
       $"response_type=code&client_id={Uri.EscapeDataString(clientId)}" +
       $"&redirect_uri={Uri.EscapeDataString(redirectUri)}&state={state}";

   // Save state in the session and direct the user to authUrl.
   // In the callback, verify state before exchanging the authorization code.
   using var httpClient = new HttpClient();
   using var tokenRequest = new FormUrlEncodedContent(new Dictionary<string, string>
   {
       ["grant_type"] = "authorization_code",
       ["code"] = "authorization-code-from-callback",
       ["redirect_uri"] = redirectUri
   });
   var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{clientId}:{clientSecret}"));
   httpClient.DefaultRequestHeaders.Authorization = new("Basic", credentials);
   using var response = await httpClient.PostAsync(
       "https://allegro.pl.allegrosandbox.pl/auth/oauth/token", tokenRequest);
   response.EnsureSuccessStatusCode();
   var tokenResponse = await response.Content.ReadAsStringAsync();
   // Parse access_token and refresh_token and store them securely.
   ```
   
   **Option B: Client credentials for application endpoints**

   ```csharp
   using AllegroApi;
   using AllegroApi.Configuration;

   var options = new AllegroApiOptions
   {
       ClientId = "your-sandbox-client-id",
       ClientSecret = "your-sandbox-client-secret"
   }.ForEnvironment(AllegroEnvironment.Sandbox);
   using var client = new AllegroApiClient(options);
   var categories = await client.Categories.GetCategoriesAsync();
   ```

### Configuration Options

#### Method 1: Factory Methods (Recommended)

```csharp
using AllegroApi;

// Production
using var prodClient = AllegroApiClient.CreateProduction("prod-token");

// Sandbox
using var sandboxClient = AllegroApiClient.CreateSandbox("sandbox-token");
```

#### Method 2: Manual Configuration

```csharp
using AllegroApi;
using AllegroApi.Configuration;

var sandboxOptions = new AllegroApiOptions
{
    AccessToken = "your-sandbox-token",
    TimeoutSeconds = 100,
    MaxRetryAttempts = 3,
    EnableLogging = true,
    AcceptLanguage = "en-US"
}.ForEnvironment(AllegroEnvironment.Sandbox);

using var client = new AllegroApiClient(sandboxOptions);
```

#### Method 3: Custom URLs

```csharp
using AllegroApi;
using AllegroApi.Configuration;

var customOptions = new AllegroApiOptions
{
    AccessToken = "your-token",
    BaseUrl = "https://api.allegro.pl.allegrosandbox.pl",
    TokenEndpoint = "https://allegro.pl.allegrosandbox.pl/auth/oauth/token"
};

using var client = new AllegroApiClient(customOptions);
```

### Testing Best Practices

#### 1. Environment-Specific Configuration

```csharp
using AllegroApi;

using var client = AllegroClientFactory.Create(useSandbox: true);

public class AllegroClientFactory
{
    public static AllegroApiClient Create(bool useSandbox = false)
    {
        var token = useSandbox 
            ? Environment.GetEnvironmentVariable("ALLEGRO_SANDBOX_TOKEN")
            : Environment.GetEnvironmentVariable("ALLEGRO_PRODUCTION_TOKEN");
        
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        return useSandbox 
            ? AllegroApiClient.CreateSandbox(token)
            : AllegroApiClient.CreateProduction(token);
    }
}
```

#### 2. Integration Tests with Sandbox

```csharp
using Xunit;
using AllegroApi;
using AllegroApi.Models.Products;

public class AllegroIntegrationTests
{
    [Fact]
    public async Task Can_SearchProducts_InSandbox()
    {
        var token = Environment.GetEnvironmentVariable("ALLEGRO_SANDBOX_TOKEN");
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        using var client = AllegroApiClient.CreateSandbox(token);
        var page = await client.Products.SearchProductsAsync(new ProductSearchParams { Phrase = "laptop" });
        Assert.NotNull(page.Products);
    }
}
```

#### 3. Feature Toggle Pattern

```csharp
using AllegroApi;
using AllegroApi.Models.Offers;
using Microsoft.Extensions.Configuration;

public class OfferService : IDisposable
{
    private readonly AllegroApiClient _client;
    private readonly bool _isProduction;
    
    public OfferService(IConfiguration config)
    {
        _isProduction = config.GetValue<bool>("Allegro:UseProduction");
        var token = config.GetValue<string>(
            _isProduction ? "Allegro:ProductionToken" : "Allegro:SandboxToken");
        
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        _client = _isProduction 
            ? AllegroApiClient.CreateProduction(token)
            : AllegroApiClient.CreateSandbox(token);
    }
    
    public void Dispose() => _client.Dispose();

    public async Task<string> CreateOfferAsync(SaleProductOfferRequestV1 request)
    {
        if (!_isProduction)
        {
            // Add test data prefix in sandbox
            request.Name = $"[TEST] {request.Name}";
        }
        
        var offer = await _client.Offers.CreateProductOfferAsync(request);
        return offer.Id;
    }
}
```

### Sandbox-Specific Features

#### Test Data Management

```csharp
using AllegroApi;
using AllegroApi.Models.Offers;

using var sandboxClient = AllegroApiClient.CreateSandbox("your-sandbox-token");
var drafts = await sandboxClient.Offers.SearchOffersAsync(new OfferSearchParams
{
    PublicationStatus = ["INACTIVE"],
    Name = "Test Offer"
});

// Review the matching IDs before deleting a specific test draft.
foreach (var draft in drafts.Offers)
    Console.WriteLine($"{draft.Id} {draft.Name}");
```

#### Error Scenario Testing

```csharp
using AllegroApi;
using AllegroApi.Exceptions;

using var client = AllegroApiClient.CreateSandbox("your-sandbox-token");
try
{
    await client.Categories.GetCategoriesAsync();
}
catch (AllegroAuthenticationException ex)
{
    Console.WriteLine(ex.Message);
}
catch (AllegroRateLimitException ex)
{
    var delay = TimeSpan.FromSeconds(ex.RetryAfterSeconds ?? 60);
    Console.WriteLine($"Wait {delay} before retrying.");
}
```

### Switching Between Environments

```csharp
using AllegroApi;

var useSandbox = Environment.GetEnvironmentVariable("ALLEGRO_USE_SANDBOX") != "false";
var token = Environment.GetEnvironmentVariable(
    useSandbox ? "ALLEGRO_SANDBOX_TOKEN" : "ALLEGRO_PRODUCTION_TOKEN");
ArgumentException.ThrowIfNullOrWhiteSpace(token);
using var client = useSandbox
    ? AllegroApiClient.CreateSandbox(token)
    : AllegroApiClient.CreateProduction(token);

var categories = await client.Categories.GetCategoriesAsync();
```

### Troubleshooting Sandbox Issues

#### Common Issues

1. **"401 Unauthorized" Error**
   ```csharp
   using AllegroApi;

   var sandboxToken = Environment.GetEnvironmentVariable("ALLEGRO_SANDBOX_TOKEN");
   ArgumentException.ThrowIfNullOrWhiteSpace(sandboxToken);
   using var client = AllegroApiClient.CreateSandbox(sandboxToken);
   ```

2. **"404 Not Found" - Wrong Base URL**
   ```csharp
   using AllegroApi;
   using AllegroApi.Configuration;

   var options = new AllegroApiOptions { AccessToken = "your-sandbox-token" }
       .ForEnvironment(AllegroEnvironment.Sandbox);
   using var client = new AllegroApiClient(options);
   ```

3. **Token Expiration**
   ```csharp
   using AllegroApi;
   using AllegroApi.Configuration;

   // For application endpoints the SDK can renew client credentials automatically.
   // Seller operations require a user token refreshed by your OAuth authorization flow.
   var options = new AllegroApiOptions
   {
       ClientId = "your-sandbox-client-id",
       ClientSecret = "your-sandbox-client-secret"
   }.ForEnvironment(AllegroEnvironment.Sandbox);
   using var client = new AllegroApiClient(options);
   ```

### Environment Variables Setup

```bash
# .env file for development
ALLEGRO_PRODUCTION_TOKEN=your-production-token
ALLEGRO_SANDBOX_TOKEN=your-sandbox-token
ALLEGRO_USE_SANDBOX=true

# Linux/macOS
export ALLEGRO_SANDBOX_TOKEN="your-sandbox-token"
export ALLEGRO_USE_SANDBOX=true

# Windows PowerShell
$env:ALLEGRO_SANDBOX_TOKEN="your-sandbox-token"
$env:ALLEGRO_USE_SANDBOX="true"

# Windows Command Prompt
set ALLEGRO_SANDBOX_TOKEN=your-sandbox-token
set ALLEGRO_USE_SANDBOX=true
```

### ASP.NET Core Integration

```csharp
using AllegroApi.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
var useSandbox = builder.Configuration.GetValue("Allegro:UseSandbox", true);
builder.Services.AddAllegroApi(options =>
{
    options.AccessToken = builder.Configuration[
        useSandbox ? "Allegro:SandboxToken" : "Allegro:ProductionToken"];
    if (useSandbox)
        options.ForEnvironment(AllegroEnvironment.Sandbox);
});
var app = builder.Build();
app.Run();
```

Set the token through a secret provider or an environment variable such as `Allegro__SandboxToken`. Select the environment in `appsettings.Development.json`.

```json
{
  "Allegro": { "UseSandbox": true }
}
```

### Sandbox Limitations

**Important Differences from Production:**

1. **No Real Payments** - Orders are simulated, no actual money transactions
2. **Limited Test Data** - Some categories may have fewer products
3. **Simulated Fulfillment** - Warehouse operations are mocked
4. **Email Notifications** - Not sent in sandbox (or sent to test addresses)
5. **Same Rate Limits** - Sandbox has the same API rate limits as production
6. **Data Persistence** - Sandbox data may be periodically reset by Allegro

### Resources

- **Sandbox Documentation:** https://developer.allegro.pl/tutorials/uwierzytelnianie-i-autoryzacja-zlq9e75GdIR#testowanie-w-srodowisku-sandbox
- **Sandbox Apps Console:** https://apps.developer.allegro.pl.allegrosandbox.pl/
- **Developer Forum:** https://allegro.pl/dla-sprzedajacych/forum/
- **API Reference:** https://developer.allegro.pl/documentation/

---

## Allegro API news

Updated December 14, 2026 against [Allegro’s announcements](https://developer.allegro.pl/news) and [REST API specification](https://developer.allegro.pl/swagger.yaml). These examples use a configured `AllegroApiClient` named `client` with a seller access token.

### Returns and claims

Use [inclusive update timestamps](https://developer.allegro.pl/news/zwroty-klienckie-dodalismy-pole-z-data-ostatniej-zmiany-oraz-nowe-opcje-filtrowania-6MeB3qn2ofZ) to synchronize returns. Keep the last successful upper bound for the next run and deduplicate by return ID. The [return form](https://developer.allegro.pl/news/wroty-klienckie-udostepnilismy-mozliwosc-pobrania-pliku-ze-szczegolami-zwrotu-b2YRkYbaYFK) is a PDF. Its language override applies to that download only.

```csharp
var page = await client.CustomerReturns.GetCustomerReturnsAsync(
    updatedAtGte: "2026-12-01T00:00:00Z",
    updatedAtLte: "2026-12-02T00:00:00Z");

if (page.CustomerReturns?.FirstOrDefault()?.Id is { } returnId)
{
    var pdf = await client.CustomerReturns.DownloadCustomerReturnPdfAsync(returnId, "en-US");
    await File.WriteAllBytesAsync("return.pdf", pdf);
}
```

For an eligible claim, check `issue.CurrentState?.IsFreeReturnAvailable == true` before sending an `AddIssueMessageRequest` with `Type = AddIssueMessageRequest.AllegroFreeReturn` and your message text. This lets the buyer generate a [free Smart! return label](https://developer.allegro.pl/news/reklamacje-udostepnilismy-mozliwosc-wygenerowania-etykiety-w-ramach-allegro-smart-LR33gm89RCY).

### Campaigns and buyer messages

The [campaign selection endpoint](https://developer.allegro.pl/news/kampanie-udostepnilismy-endpoint-do-sprawdzania-ofert-3-grudnia-2026-dodamy-nowy-typ-eventu-w-dzienniku-zdarzen-7GeEjGM3WUY) is available for supported campaigns during their application window. Omit `meetsConditions` for all selected offers. Use `false` to investigate violations or `true` to inspect price and stock restrictions.

```csharp
var campaignId = "campaign-id";
var selected = await client.Badges.GetSelectedOffersAsync(campaignId, meetsConditions: false);
foreach (var entry in selected.SelectedOffers)
    foreach (var violation in entry.OfferConditions.Violations ?? [])
        Console.WriteLine($"{entry.Offer.Id} {violation.Code} {violation.Message}");

var events = await client.Miscellaneous.GetOfferEventsAsync(
    type: "OFFER_CAMPAIGN_PARTICIPATION_CHANGED");

var threads = await client.Messaging.Beta.GetThreadsAsync(
    types: ["POST_PURCHASE_ISSUE"], status: "OPEN", read: false);
```

Use `threads.NextPage?.Id` as `pageId` for the next page, stopping when the cursor is absent. [Purchase issues](https://developer.allegro.pl/news/centrum-wiadomosci-wdrozylismy-problemy-z-zakupem-jako-nowy-typ-komunikacji-w-ramach-centrum-wiadomosci-Pg8gbOZBPcL) use beta messaging. Existing `client.Messaging` methods keep public.v1 and offset pagination. Earlier disputes and claims remain under `client.PostPurchaseIssues`.

### Invoices, warehouses and ingredients

- [Upload a PDF invoice](https://developer.allegro.pl/news/zamowienia-uproscilismy-zalaczanie-faktur-jn0aj75mxcW) in one call with `await client.Orders.UploadBillingDocumentFileAsync(orderId, pdfBytes, invoiceNumber)`. The invoice number is optional. The result contains the invoice ID.
- For One Fulfillment, set the offer’s `Location` to `(await client.Fulfillment.GetWarehouseAsync()).Location` to use the seller’s [assigned warehouse](https://developer.allegro.pl/news/one-fulfillment-by-allegro-nowy-endpoint-do-sprawdzania-magazynu-i-zmiana-w-wystawianiu-ofert-x5e9E0GaLFW).
- [Parse a declaration](https://developer.allegro.pl/news/wprowadzilismy-zmiany-w-zakresie-zarzadzania-informacjami-o-skladnikach-znajdujacych-sie-w-produkcie-x5ebWAPwrSO) with `await client.Products.ParseIngredientsAsync(new("5363", [new("Aqua, Glycerin")]))`. Supply the offer category and inspect warnings and errors on each product and item before using the ingredients in `ProductSet.Composition`.

## API Coverage

The [checked-in OpenAPI snapshot](API%20DOC/swagger.yaml) describes 271 operations. The [contract tests](tests/AllegroApi.Tests/Clients/OpenApiContractTests.cs) exercise all 263 non-deprecated operations and six deprecated operations through the public clients. They compare HTTP methods, paths, query names, required headers and media types, and replay generated JSON responses. Check your application permissions and business rules in the sandbox before rollout.

See the [upgrade notes](RELEASE_NOTES.md#version-241) for changes to retries, refunds, pagination, attachments and conditional updates.

### Client Organization

<details>
<summary><b>Core Commerce</b></summary>

- **OfferManagementClient** - Create, edit, delete offers, translations, batch operations
- **ProductClient** - Product search, details, change proposals, ingredient parsing
- **OrderManagementClient** - Order search, details, fulfillment, invoice uploads
- **CategoryClient** - Categories, parameters, tax settings, events
</details>

<details>
<summary><b>Fulfillment & Warehouse</b></summary>

- **FulfillmentClient** - Warehouse location, ASN management, stock, parcels, tax IDs, removal preferences
</details>

<details>
<summary><b>Pricing & Campaigns</b></summary>

- **PricingClient** - Fee calculations
- **AllegroPricesClient** - Account participation, Alle Discount campaigns and offer subsidy commands
- **PriceAutomationClient** - Automatic pricing rules (create, read, update, delete, per-offer rules)
- **BatchOperationsClient** - Shared and per-offer changes, price automation and command reports
</details>

<details>
<summary><b>Shipping & Logistics</b></summary>

- **ShippingClient** - Shipping rates, delivery methods
- **ShipmentManagementClient** - Shipments, labels, protocols, pickups
- **PointsOfServiceClient** - Pickup locations CRUD
</details>

<details>
<summary><b>After-Sales & Compliance</b></summary>

- **AfterSalesClient** - Return policies, warranties, implied warranties
- **CustomerReturnsClient** - Returns management
- **RefundClaimsClient** - Create, list, inspect and cancel commission claims
- **PostPurchaseIssuesClient** - Issue management
- **ResponsiblePersonsClient** - EU GPSR compliance
- **ResponsibleProducersClient** - Producer compliance
</details>

<details>
<summary><b>Communication</b></summary>

- **MessagingClient** - Buyer-seller messaging
- **DisputesClient** - Dispute management
- **DisputeAttachmentsClient** - Binary file handling
</details>

<details>
<summary><b>Marketplace Features</b></summary>

- **BadgesClient** - Campaigns, eligibility, applications and badges assigned to offers
- **ClassifiedsClient** - Classifieds packages
- **ListingClient** - Legacy public offer search for verified applications
- **SaleExtensionsClient** - Bundles, loyalty promotions, offer tags and additional services
- **AdvancedOffersClient** - Smart! classification and offer attachments
</details>

<details>
<summary><b>Account & Quality</b></summary>

- **AccountClient** - Profile, sales quality, Smart! classification
- **UsersClient** - Seller ratings, replies and removal requests
- **MarketplacesClient** - Marketplace information
</details>

<details>
<summary><b>Additional Services</b></summary>

- **ImageClient** - Image uploads
- **SizeTablesClient** - Read templates, create and update size tables
- **ContactsClient** - Read, create and update seller contacts
- **AdditionalEmailsClient** - List, add and delete account email addresses
- **MiscellaneousClient** - Bids, compatibility lists, offer events and conversion reports
</details>

<details>
<summary><b>Financial Operations</b></summary>

- **PaymentsClient** - Payment history, itemized refunds and refund status
- **BillingClient** - Billing entries and operation types
</details>

---

## Usage Examples

These snippets use the sandbox `client` from Basic Operations. Replace the sample IDs with your sandbox values.

### Offer Management

#### Create a Product Offer

```csharp
using AllegroApi.Models.Offers;
using AllegroApi.Models.Common;

// Create a draft using a catalog product. Supply any additional fields required for its category.
var request = new SaleProductOfferRequestV1
{
    ProductSet = new List<ProductSet>
    {
        new ProductSet
        {
            Product = new ProductIdentifier { Id = "product-id" },
            Quantity = 1
        }
    },
    SellingMode = new SellingMode
    {
        Format = "BUY_NOW",
        Price = new Money { Amount = "99.99", Currency = "PLN" }
    },
    Stock = new Stock { Available = 10 },
    Publication = new Publication { Status = "INACTIVE" }
};

var response = await client.Offers.CreateProductOfferAsync(request);
Console.WriteLine($"Offer created: {response.Id}");
```

#### Batch Price Update

```csharp
using AllegroApi.Models.BatchOperations;

// One price change command sets the same price on each selected offer.
var price = new PriceDto { Amount = 149.99m, Currency = "PLN" };
var priceChanges = new OfferPriceChangeCommand
{
    Offers =
    [
        new OfferPriceDto { Id = "offer-1", BuyNowPrice = price },
        new OfferPriceDto { Id = "offer-2", BuyNowPrice = price }
    ]
};
var commandId = Guid.NewGuid().ToString();
var report = await client.BatchOperations.ChangePricesAsync(commandId, priceChanges);
Console.WriteLine($"Command ID: {report.Id}");
```

### Order Management

```csharp
using AllegroApi.Models.Orders;

var orders = await client.Orders.GetOrdersAsync(new OrderSearchParams
{
    Status = ["READY_FOR_PROCESSING"],
    BuyerLogin = "buyer123",
    Sort = "-lineItems.boughtAt"
});

foreach (var item in orders.CheckoutForms)
{
    var documents = await client.Orders.GetOrderInvoicesAsync(item.Id);
    Console.WriteLine($"{item.Id} {item.Buyer?.Login} {documents.Invoices?.Count ?? 0} invoices");
}

// After shipping, pass the ID of the order you dispatched.
var order = await client.Orders.GetOrderAsync("shipped-order-id");
await client.Orders.UpdateFulfillmentStatusAsync(order.Id, new FulfillmentUpdateRequest
{
    Status = "SENT",
    Revision = order.Revision
});
```

### Fulfillment & Warehouse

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

### Public Listing Search

```csharp
// Search public offers
var listings = await client.Listing.SearchByPhraseAsync(
    phrase: "laptop gaming", 
    limit: 20
);

// Search within category
var categoryListings = await client.Listing.SearchByCategoryAsync(
    categoryId: "12345",
    limit: 50
);

// Search by seller
var sellerListings = await client.Listing.SearchBySellerAsync(
    sellerId: "seller-123"
);
```

### Badge Management

```csharp
using AllegroApi.Models.Badges;

var campaigns = await client.Badges.GetBadgeCampaignsAsync();
var result = await client.Badges.CreateBadgeApplicationAsync(new BadgeApplicationRequest
{
    Campaign = new BadgeApplicationCampaign { Id = "campaign-id" },
    Offer = new BadgeApplicationOffer { Id = "offer-id" }
});
```

### Classifieds Packages

```csharp
using AllegroApi.Models.Classifieds;

// Get packages for offer
var packages = await client.Classifieds.GetClassifiedPackagesAsync("offer-id");

// Assign package to offer
var assignRequest = new ClassifiedPackages
{
    BasePackage = new ClassifiedPackage { Id = "base-pkg-1" },
    ExtraPackages = new List<ClassifiedPackage>
    {
        new ClassifiedPackage { Id = "extra-pkg-1" }
    }
};

await client.Classifieds.AssignClassifiedPackagesAsync("offer-id", assignRequest);
```

---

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
    Console.WriteLine("Offer not found");
}
catch (AllegroBadRequestException ex)
{
    // 400 - Validation error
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
    Console.WriteLine("Authentication failed");
}
catch (AllegroAuthorizationException)
{
    // 403 - Insufficient permissions
    Console.WriteLine("Access denied");
}
catch (AllegroServerException ex)
{
    // 500+ - Server error
    Console.WriteLine($"Server error: {ex.StatusCode}");
}
```

### Exception Hierarchy

- `AllegroApiException` (base)
  - `AllegroBadRequestException` (400)
  - `AllegroAuthenticationException` (401)
  - `AllegroAuthorizationException` (403)
  - `AllegroNotFoundException` (404)
  - `AllegroConflictException` (409)
  - `AllegroUnprocessableEntityException` (422)
  - `AllegroRateLimitException` (429)
  - `AllegroServerException` (500+)
  - `AllegroNetworkException` (network errors)
  - `AllegroTimeoutException` (timeouts)

---

## Configuration

### AllegroApiOptions

```csharp
using AllegroApi;
using AllegroApi.Configuration;

var options = new AllegroApiOptions
{
    // Required
    AccessToken = "your-access-token",
    
    // Optional
    BaseUrl = "https://api.allegro.pl", // or sandbox URL
    TimeoutSeconds = 100,
    MaxRetryAttempts = 3,
    RetryDelayMilliseconds = 1000,
    EnableLogging = true,
    AcceptLanguage = "en-US" // en-US, pl-PL, uk-UA, sk-SK, cs-CZ, hu-HU
};

using var client = new AllegroApiClient(options);
```

### Environment URLs

| Environment | Base URL |
|-------------|----------|
| **Production** | `https://api.allegro.pl` |
| **Sandbox** | `https://api.allegro.pl.allegrosandbox.pl` |

### Retries and client ownership

The SDK retries GET, PUT and DELETE after a network error, a timeout or a 500, 502, 503 or 504 response. By default it makes up to three additional attempts. A lost response to a POST or PATCH can mean the server already applied the write. Leave `RetryNonIdempotentRequests` disabled unless all writes through that client can be safely repeated.

A 429 response can trigger a retry on any method. When present, `Retry-After` controls the wait for rate limits and retryable server responses. Otherwise the wait starts at `RetryDelayMilliseconds` and doubles on each attempt. A cancellation token interrupts both the request and the wait.

SDK-created clients disable automatic redirects. For a caller-owned `HttpClient`, configure its primary handler with `AllowAutoRedirect = false`. The shorter of the caller's timeout and the SDK timeout applies. Dispose successful raw responses after use. The SDK releases failed responses before it retries or throws.

---

## Testing

The 2.4.1 suite includes 397 tests. The [test guide](tests/AllegroApi.Tests/README.md) explains the offline checks, limitations and sandbox verification steps.

### Running Tests

```bash
# Run all tests
dotnet test

# Run specific test class
dotnet test --filter "FullyQualifiedName~ProductClientTests"

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"
```

### Test Categories

- **Client tests** - OpenAPI route coverage, typed requests and response fixtures
- **HTTP Tests** - HTTP communication and error mapping
- **Configuration Tests** - Options validation
- **Exception Tests** - Exception behavior

---

## Contributing

Contributions are welcome. Please follow these guidelines:

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes with clear messages
4. Push to the branch and open a Pull Request

### Development Guidelines

- Follow existing code patterns and naming conventions
- Add unit tests for new features
- Include XML documentation for all public APIs
- Verify implementations against the `swagger.yaml` specification
- Ensure all tests pass before submitting

---

## Release Notes

### Version 2.4.1 (December 14, 2026)

- POST and PATCH no longer retry ambiguous failures by default. [Review the retry rules](#retries-and-client-ownership) before enabling write retries.
- Concurrent OAuth requests share a token refresh. A caller-owned `HttpClient` retains its existing settings and lifetime.
- Get payment refunds, current bids, assigned badges and offer tags, or create a loyalty promotion. Product search uses cursor pagination. Translation responses retain their structured content.

See the [2.4.1 upgrade notes](RELEASE_NOTES.md#version-241) for request changes and the [verification report](docs/sdk-quality.md) for test results.

### Version 2.4.0 (December 14, 2026)

See [Allegro API news](#allegro-api-news) for the December update and [release notes](RELEASE_NOTES.md) for compatibility guidance.

### Version 2.3.0 (June 2026)

Closes the remaining gaps against the latest Allegro REST API spec (100% documented coverage — 267/267 operations) and hardens the SDK for production.

- **New endpoints:** automatic pricing rules (new `PriceAutomation` client), messaging attachments & new-message/thread-read, order events & parcel tracking, Allegro Prices account participation & subsidy commands, bundle/loyalty/tag management, offer rating & unfilled parameters, category product parameters, attachment upload/download and claim status changes.
- **OAuth2 client credentials:** application token is acquired and refreshed automatically when only `ClientId`/`ClientSecret` are configured.
- **Dependency injection:** new `services.AddAllegroApi(...)` extension backed by `IHttpClientFactory`.
- **Reliability:** network/timeout errors now surface as `AllegroNetworkException`/`AllegroTimeoutException` and are retried; `ConfigureAwait(false)` applied library-wide.
- **Bug fixes:** corrected messaging, delivery-settings, rating-removal endpoint paths and binary image upload.

See [RELEASE_NOTES.md](RELEASE_NOTES.md) for full details.

### Version 2.1.0 (March 2026)

Adds Allegro Prices / Alle Discount management (`AllegroPricesClient`) and marketplace information (`MarketplacesClient`), raising coverage to 97%+.

### Version 2.0.0 (October 14, 2025)

This release adds warehouse management and marketplace features, bringing API coverage to 95%.

**New Clients:**

- FulfillmentClient (17 methods) - ASN management, inventory tracking, tax IDs
- ListingClient (4 methods) - Public offer search and discovery
- BadgesClient (6 methods) - Badge campaign management
- ClassifiedsClient (4 methods) - Classifieds package handling
- DisputeAttachmentsClient (3 methods) - Binary file uploads

**Extended Clients:**

- SaleExtensionsClient (+6 methods) - Additional service management
- AdvancedOffersClient (+3 methods) - Offer attachment support
- MiscellaneousClient (+1 method) - Charity campaign search

**Statistics:** API coverage increased from 86% to 95% (170+ of 180 endpoints). Added 44 new methods across 5 new clients.

### Version 1.4.0 (October 2025)

Added compatibility lists (4 methods), offer events monitoring, CPS conversion tracking, deposit types, and auction bidding. Coverage increased from 81% to 86%.

### Version 1.3.0 (October 2025)

Implemented post-purchase issues (5 methods), refund claims (4 methods), additional emails and contacts (9 methods), and size tables (4 methods). Coverage increased from 75% to 81%.

### Version 1.2.0 (October 2025)

Added shipment management (13 methods), batch operations (9 methods), and customer returns (3 methods). Coverage increased from 65% to 75%.

### Version 1.1.0 (October 2025)

Introduced after-sales services (12 methods), points of service (5 methods), user ratings (5 methods), and messaging and disputes (9 methods). Coverage increased from 50% to 65%.

### Version 1.0.0 (October 2025)

Initial release with 82 API methods covering core functionality (offers, products, orders, categories), 11 exception types, and retry logic with exponential backoff.

---

## License

This project is licensed under the **GNU General Public License v3.0 or later** (GPL-3.0-or-later).

See [LICENSE](LICENSE) file for details.

---

## Links

- **NuGet Package:** https://www.nuget.org/packages/AllegroApi/
- **GitHub Repository:** https://github.com/jomardyan/Allegro.NET.SDK
- **Allegro API Documentation:** https://developer.allegro.pl/
- **Issue Tracker:** https://github.com/jomardyan/Allegro.NET.SDK/issues

---

## Support

For questions, issues, or feature requests:
- Open an issue on GitHub
- Check existing documentation
- Review the [Allegro API docs](https://developer.allegro.pl/)


## Contributor verification

See [repository verification](docs/repository-verification.md) for reproducible local commands, CI, security scanning, packaging, and validation limits.

## Copyright

Copyright (c) 2026 Hayk Jomardyan - Lolisoft.
See COPYRIGHT.md for attribution and existing license notices.

## Make commands

See [MAKEFILE.md](MAKEFILE.md) for targets, Windows prerequisites, tool overrides, and safe cleanup.
