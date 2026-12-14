# Release Notes - Unofficial Allegro .NET SDK

> **Note:** This is an unofficial, community-maintained SDK. It is not officially endorsed or supported by Allegro.

## Version 2.4.1

Released December 14, 2026 for .NET 8. This update fixes duplicate write retries, token refresh races and mismatches with Allegro's request and response formats. Check the [migration table](#integration-changes-since-240) before upgrading seller workflows.

### Reliability

- GET, PUT and DELETE retry temporary network failures, timeouts and HTTP 500, 502, 503 and 504. POST and PATCH no longer retry those failures by default. Set `RetryNonIdempotentRequests` only when every write using the client is safe to repeat. HTTP 429 remains retryable for all methods. Both delay and date forms of `Retry-After` are supported.
- The OAuth client shares token acquisition between concurrent callers. An old 401 cannot discard a newer token. Shutdown cancels active and waiting requests. A fixed token no longer causes a second attempt on 401.
- SDK-created clients disable redirects. Requests carrying credentials stay on the configured API or corresponding upload origin. A caller-supplied `HttpClient` retains its base address, timeout, headers and lifetime. Disable redirects on your own primary handler, too.
- Exceptions preserve status, code, error metadata and validation details. SDK logging omits query strings, identifiers and bodies. Successful raw responses are owned by the caller. The SDK disposes failed and internally consumed responses.

### Integration changes since 2.4.0

| Area | What to check when upgrading |
| --- | --- |
| Orders and refunds | Filter checkout forms by a single status. Send a positive `Quantity` for commission claims. Identify both order and payment for refunds, specify the reason and itemize the refund. Reuse the same `CommandId` when repeating the same refund. |
| Product search | Use `NextPage.Id` as `PageId`. Allegro controls the page size. Legacy product `Limit` and `Offset` are ignored. |
| Batch offers | Use `Modification` and `OfferCriteria` for a shared change. Legacy price and quantity collections must specify one common value. For different values per offer use `CreateOfferBulkModificationCommandAsync`. |
| Campaigns and loyalty | An Alle Discount submission takes one offer and a proposed price. Withdraw by participation ID. The unfiltered loyalty helper reads the first page of each type. Use `GetLoyaltyPromotionsByTypeAsync` for more pages. |
| Fulfillment | Supply the notice's latest `ETag` as `IfMatch` when updating a submitted notice. Pickup point lookup resolves the seller via `/me` unless you pass the seller ID. |
| Messages and disputes | Dispute methods now use purchase issues. Declare the byte size of issue attachments and use the returned `UploadUrl` for issue and warranty uploads. Implied warranty periods in months must represent whole years. |
| Offers and contacts | Structured translations are available through the detail properties. Contact emails and phones are arrays. Update size table cells through `Values`. `Rows` returns a snapshot. Specify a type for compatible product searches. |
| Legacy methods | Some routes absent from the current specification now produce obsolete warnings. See the affected methods' XML documentation. For invoices, use `UploadBillingDocumentFileAsync` in place of the deprecated two-step upload. |

New methods include `GetPaymentRefundsAsync`, `GetBidAsync`, `GetBadgesAsync`, `GetAssignedOfferTagsAsync` and `CreateLoyaltyPromotionAsync`.

## Version 2.4.0 (December 14, 2026) — Allegro API news

Compared with the June snapshot, the [Allegro OpenAPI specification](https://developer.allegro.pl/swagger.yaml) adds seven operations and removes three. The new snapshot contains 271 operations.

- Check campaign eligibility with `Badges.GetSelectedOffersAsync` and track `OFFER_CAMPAIGN_PARTICIPATION_CHANGED` via `SellerOfferEvent.CampaignParticipation`.
- Synchronize customer returns with `updatedAtGte` and `updatedAtLte`, download PDF forms and read [new automotive reason codes](https://developer.allegro.pl/news/zwroty-klienckie-30-listopada-2026-dodamy-nowe-powody-zwrotu-towaru-4RexjR1EAfD) through `Reason` or `ReasonDetails`.
- Use `PostPurchaseIssues` to check Smart! free return availability and offer a label. Use `Messaging.Beta` for purchase issues, cursor pagination, participant roles and order filters. The SDK selects the media type per request.
- Upload PDF invoices in one request. Read Allegro Ads attribution on line items and settled cash-on-delivery payments on checkout forms.
- Get the assigned One Fulfillment warehouse, parse ingredients, set product composition and mark AI-generated images at upload time with `isAiCoCreated`.
- Read [brand protection acceptance](https://developer.allegro.pl/news/get-me-zwracamy-informacje-o-akceptacji-warunkow-ochrony-marek-5LeK4nx6Buo), [public.v1 rating details](https://developer.allegro.pl/news/oceny-sprzedazy-wdrozylismy-zmiany-w-wersji-public-v1-aMOGEZAwWCO), [billing groups and assets](https://developer.allegro.pl/news/historia-operacji-billingowych-dodalismy-nowe-pola-m0DjaeGlXI4), [custom deposit currencies](https://developer.allegro.pl/news/get-deposit-types-dodalismy-obsluge-kaucji-o-zmiennej-wartosci-d2d8be5Mwse) and [per-carrier waybills](https://developer.allegro.pl/news/wysylam-z-allegro-29-pazdziernika-przestaniemy-zwracac-numery-przewozowe-w-obiekcie-additionalproperties-WvgDEDPAlfX).
- Existing `ResponsiblePersons.GetResponsiblePersonAsync` and `ResponsibleProducers.DeleteResponsibleProducerAsync` now have tests against the documented GPSR routes.

### Compatibility

- Allegro [removed turnover discounts](https://developer.allegro.pl/news/usuwamy-zasoby-do-zarzadzania-rabatem-obrotowym-m0DoXYqY5CO) on November 2. The three SDK methods remain for compatibility and emit obsolete warnings. Remove these calls from integrations.
- Set `ShippingRatesSet.Type` and supply `DispatchCountry` for physical shipments. Delivery settings omit the retired `customCost` field. Set `IsFulfillment` when creating a return policy. The SDK omits this field on updates.
- The SDK writes offer quantities as `quantity.value` and image URLs as strings. Existing string accessors for rating comments, return reasons and billing types remain available alongside the structured fields.

## Version 2.3.0 (June 2026)

This release closes the remaining gaps against the latest Allegro REST API specification, bringing documented endpoint coverage to 100% (267/267 operations), and fixes several incorrect endpoint paths.

### What's New

**Flexible Bundles (`SaleExtensions`)**
- Full CRUD for flexible bundles (`/sale/flexible-bundles`): list, create, get, update, delete.

**Batch offer price & stock modification (`BatchOperations`, beta)**
- Create an offer bulk-modification command (`/sale/offer-bulk-modification-commands`) and poll its summary and per-task report.

**Order serial numbers & Fulfillment returns**
- Set line-item serial numbers on an order (`POST /order/checkout-forms/{id}/serial-numbers`).
- Refund dispositions report for Fulfillment returns (`GET /fulfillment/returns/refund-dispositions`).

**Shipment delivery proposals**
- Get available delivery options for an order (`GET /shipment-management/delivery-proposals/{orderId}`).

**Price Automation (`PriceAutomation` - new client, 6 methods)**
Manage automatic pricing rules:
- List, create, read, update and delete automatic pricing rules (`/sale/price-automation/rules`)
- Read the automatic pricing rules assigned to a specific offer

**Messaging - new endpoints (`Messaging`)**
- Write a brand-new message (`POST /messaging/messages`)
- Delete a single message
- Declare, upload (binary) and download message attachments
- Mark a thread as read/unread (`PUT /messaging/threads/{threadId}/read`)

**Order events, shipments & tracking (`Orders`)**
- Order events stream (`GET /order/events`)
- List and add parcel tracking numbers for an order (`/order/checkout-forms/{id}/shipments`)
- Carrier parcel tracking history (`/order/carriers/{carrierId}/tracking`)
- Allegro pickup/drop-off points (`/order/carriers/ALLEGRO/points`)
- Upload a URL to an order billing document

**Allegro Prices - account participation & subsidy commands (`AllegroPrices`)**
- Get/update account participation status
- Query offers status (`POST /sale/allegro-prices/offers-queries`)
- Submit/exclude offers commands and poll their status

**Sale extensions (`SaleExtensions`)**
- Get/delete a bundle and update bundle discounts
- Get/update/deactivate a single loyalty promotion
- Update and delete offer tags
- Get/modify a single additional services group
- Detailed promo-options command result (per-offer tasks)

**Other additions**
- Offer rating (`GET /sale/offers/{offerId}/rating`) and offers with unfilled parameters
- Category product parameters and scheduled category parameter changes
- Upload binary attachments for after-sales service conditions and post-purchase issues; download issue attachments; change claim status

### Production Hardening

- **OAuth2 client-credentials grant:** When only `ClientId`/`ClientSecret` are configured (no `AccessToken`), the SDK now automatically acquires an application token from `TokenEndpoint`, caches it, and refreshes it before expiry (and once on a 401 when `EnableAutoTokenRefresh` is set). Previously client-credentials-only configuration sent unauthenticated requests. New `IAllegroTokenProvider`, `ClientCredentialsTokenProvider`, `StaticTokenProvider`, and `AllegroAuthenticationHandler` types.
- **Dependency injection / IHttpClientFactory:** New `services.AddAllegroApi(options => ...)` extension registers `AllegroApiClient` as a typed client with a properly managed `HttpClient` lifecycle. A new `AllegroApiClient(HttpClient, AllegroApiOptions, ILoggerFactory?)` constructor supports factory-managed clients.
- **Reliable retries & exceptions:** Network failures now surface as `AllegroNetworkException` and request timeouts as `AllegroTimeoutException`, and both are retried with backoff. Caller-requested cancellation propagates as `OperationCanceledException`. Previously these were swallowed into a generic exception and never retried.
- **`ConfigureAwait(false)`** applied across the library to avoid deadlocks in synchronous host contexts.

### Bug Fixes

- **Messaging:** `GetMessageAsync` now calls `GET /messaging/messages/{messageId}` (previously used a non-existent thread-scoped path); replaced the incorrect `mark-read` call with `MarkThreadReadAsync` (`PUT /messaging/threads/{threadId}/read`).
- **Shipping:** `GetDeliverySettingsAsync`/`UpdateDeliverySettingsAsync` now use `/sale/delivery-settings` with the `marketplace.id` query parameter and a request body (previously used an incorrect path segment).
- **Users:** `RequestRatingRemovalAsync` now performs `PUT /sale/user-ratings/{ratingId}/removal` with the correct request body (previously POSTed to a non-existent `removal-request` path).
- **Images:** `UploadImageAsync`/`UploadImageFromStreamAsync` now POST the raw image bytes with the correct content type to the upload host (`upload.allegro.pl`). Previously they base64-encoded the bytes into a JSON `url` field and never used the upload host, so binary uploads could not succeed.
- Removed a build warning (`CS1998`) in the HTTP client.

### Compatibility

This release is backward compatible for additive APIs. A few previously broken methods changed signatures as part of fixing their endpoints (`Messaging.GetMessageAsync`, `Shipping.GetDeliverySettingsAsync`/`UpdateDeliverySettingsAsync`, `Users.RequestRatingRemovalAsync`).

**Removed endpoints (now compile-time errors):** the latest Allegro spec removed several endpoints that earlier versions of this SDK exposed. They are retained as members marked `[Obsolete(error: true)]`, so calling them is a **compilation error** that points to the replacement: offer variants (`AdvancedOffers.GetOfferVariantsAsync`/`CreateOfferVariantSetAsync`, `/sale/offer-variants`), `SaleExtensions.CreateBundleAsync` (`POST /sale/bundles` → use `CreateFlexibleBundleAsync`), and the legacy hyphenated Allegro Prices consent/eligibility methods (`/sale/allegro-prices-*` → use `GetAccountParticipationAsync`/`UpdateAccountParticipationAsync` and the offers-queries/submit/exclude commands).

---

## Version 2.1.0 (March 2026)

This release adds Allegro Prices / Alle Discount management and Marketplace information retrieval, bringing total API coverage to 97%+.

### What's New

**Allegro Prices & Alle Discount (`AllegroPricesClient` - 12 methods)**  
Full support for automated pricing programs and discount campaigns:
- **Consent Management:** Get and update per-offer Allegro Prices consent across marketplaces
- **Account Eligibility & Consent:** Check program eligibility and manage account-level consent
- **Alle Discount Campaigns:** List available discount campaigns
- **Eligible & Submitted Offers:** Query offers eligible for, or already enrolled in, discount campaigns
- **Submit / Withdraw Commands:** Submit or withdraw offers from discount campaigns and poll command status

**Marketplaces (`MarketplacesClient` - 1 method)**  
New client exposing marketplace configuration data:
- `GetAllMarketplacesAsync` – Retrieve details for all Allegro marketplaces (supported languages, currencies, and shipping countries)

### Improvements

- API coverage increased to 97%+ (185+ of 190 endpoints)
- Added 13 new API methods across 2 new clients
- Expanded models: `AllegroPricesOfferConsentResponse`, `AllegroPricesAccountEligibility`, `AllegroPricesAccountConsent`, `AlleDiscountCampaigns`, `AlleDiscountEligibleOffers`, `AlleDiscountSubmittedOffers`, `AlleDiscountCommandResponse`, `AllegroMarketplaces`

### Technical Details

**New Clients:**
- `AllegroPricesClient`: 12 methods
- `MarketplacesClient`: 1 method

**Totals:**
- Methods: 170+ → 185+ (+13)
- Clients: 33 → 35 (+2)

### Compatibility

This release is fully backward compatible with v2.0.0. No code changes are required when upgrading.

---

## Version 2.0.0 (October 2025)

This release focuses on warehouse management and marketplace features, bringing API coverage to 95%.

### What's New

**Fulfillment Support**  
Added comprehensive support for Allegro Fulfillment through the new `FulfillmentClient` (17 methods):
- Create and manage Advance Ship Notices (ASN)
- Track inventory with filtering and sorting
- Retrieve order parcels and available products
- Configure tax IDs for international shipping
- Set removal preferences

**Marketplace Features**  
Three new clients provide access to promotional and discovery tools:
- `ListingClient` - Search public offers by phrase, category, or seller (4 methods)
- `BadgesClient` - Create and manage badge campaigns (6 methods)
- `ClassifiedsClient` - Handle classifieds packages and assignments (4 methods)

**Enhanced Communication**  
- `DisputeAttachmentsClient` - Upload and download binary files for disputes (3 methods)
- Extended `SaleExtensionsClient` with additional service management (6 methods)
- Extended `AdvancedOffersClient` with offer attachment support (3 methods)
- Added fundraising campaign search to `MiscellaneousClient`

### Improvements

- API coverage increased from 86% to 95% (170+ of 180 endpoints)
- Added 44 new API methods across 5 new clients
- Extended `AllegroHttpClient` with binary data handling methods
- Expanded test suite to over 200 unit tests
- Complete XML documentation for all new APIs

### Technical Details

**New Clients:**
- FulfillmentClient: 17 methods
- ListingClient: 4 methods  
- BadgesClient: 6 methods
- ClassifiedsClient: 4 methods
- DisputeAttachmentsClient: 3 methods

**Extended Clients:**
- SaleExtensionsClient: +6 methods
- AdvancedOffersClient: +3 methods
- MiscellaneousClient: +1 method

**Totals:**
- Methods: 150 → 170+ (+20)
- Clients: 30 → 35 (+5)
- Model Classes: +80

### Compatibility

This release is fully backward compatible with v1.4.0. No code changes are required when upgrading.

## Version 1.4.0 (October 2025)

### New Features
- ✨ Added Compatibility List management (4 new methods) - Essential for automotive parts sellers
- ✨ Added Offer Events monitoring - Real-time tracking of offer changes
- ✨ Added CPS Conversions tracking - Affiliate program support
- ✨ Added Deposit Types retrieval
- ✨ Added Auction Bidding support
- ✨ Added Matching Categories with scoring

### Improvements
- 🎯 Increased API coverage from 81% to 86% (150/174 endpoints)
- 🐛 Fixed all build warnings - now 0 errors, 0 warnings
- ✅ All 105 unit tests passing (100%)
- 📝 Enhanced XML documentation for all new methods
- 🚀 Added 9 new model classes for new endpoints

### API Coverage
- **MiscellaneousClient:** 5 → 14 methods (+9)
- **ProductClient:** 4 → 5 methods (+1)
- **Total Methods:** 141 → 150+ (+9)

## Version 1.3.0 (October 2025)

### New Features
- Added Post-Purchase Issues management (5 methods)
- Added Refund Claims management (4 methods)
- Added Additional Emails management (4 methods)
- Added Contacts management (5 methods)
- Added Size Tables management (4 methods)
- Added Responsible Persons/Producers clients (GPSR compliance)

### Improvements
- Increased API coverage to 81%
- Added 34 new methods
- Enhanced order management capabilities

## Version 1.2.0 (October 2025)

### New Features
- Added Shipment Management (13 methods) - Create shipments, labels, protocols, pickups
- Added Batch Operations (9 methods) - Bulk price/quantity/modification changes
- Added Customer Returns (3 methods)

### Improvements
- Increased API coverage to ~75%
- Added 25 new methods
- Improved logistics capabilities

## Version 1.1.0 (October 2025)

### New Features
- Added After-Sales Services (12 methods) - Return policies, warranties, implied warranties
- Added Points of Service (5 methods) - Pickup locations
- Added User Ratings (5 methods) - Reputation management
- Added Messaging (5 methods) - Buyer-seller communication
- Added Disputes management (4 methods)

### Improvements
- Increased API coverage to ~65%
- Added 31 new methods
- Enhanced customer service capabilities

## Version 1.0.0 (October 2025)

### Initial Release
- 🎉 Core API implementation with 82 methods
- ✅ Offer Management (17 methods)
- ✅ Product Management (2 methods)
- ✅ Order Management (2 methods)
- ✅ Category Management (3 methods)
- ✅ Image Upload (3 methods)
- ✅ Pricing & Fees (1 method)
- ✅ Shipping & Delivery (7 methods)
- ✅ Payments & Billing (5 methods)
- 🛡️ 11 specialized exception types
- 🔄 Built-in retry logic with exponential backoff
- 📝 Full XML documentation
- ✅ 70+ unit tests
