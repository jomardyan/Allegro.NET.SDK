# SDK quality review

**December 14, 2026** · .NET SDK 8.0.428 on Linux · Compared with [AllegroApi 2.4.0](https://github.com/jomardyan/Allegro.NET.SDK/commit/edd5bd0cc4f43ba2c9a97f34510089aeb265e6c4)

The offline checks passed. The main release risk is integration behavior that depends on seller permissions, account state or Allegro's live validation. No live or sandbox account was used. Review the [migration notes](../RELEASE_NOTES.md#version-241) and test the affected workflows with a sandbox seller before rollout.

## Results

| Check | Baseline | Updated SDK |
| --- | ---: | ---: |
| Passing .NET tests | 207 | 397 |
| Line coverage | 35.3% | 80.5% |
| Branch coverage | 44.9% | 71.8% |
| HTTP transport line coverage | 82.6% | 100% |
| Authentication line coverage | 82.0% | 96.2% |
| Client line coverage | 35.7% | 94.4% |
| Model line coverage | 24.5% | 69.2% |

All 397 tests passed in three Release runs and one Debug run with zero skips. They include 270 client tests, 61 HTTP tests, 31 authentication tests, 15 configuration tests, 12 top-level client tests and eight exception tests. Coverage comes from one Release run using Coverlet, with 5,428 of 6,741 lines and 1,261 of 1,756 branches exercised. The source changed between measurements. Coverage counts execution, including generated scenarios, and does not guarantee every result was correct. Files ending in `.cs.disabled` are historical fixtures outside the compiled test suite.

## Findings and regression checks

| Failure mode | Change and verification |
| --- | --- |
| A timeout or 5xx after a write could duplicate an operation. | POST and PATCH no longer replay these failures by default. Tests cover ambiguous writes, explicit opt-in, 429 rejection, retry delays, caller cancellation and repeatable bodies. |
| A late 401 could discard a newly refreshed token. | Token invalidation checks the rejected token. Tests exercise 100 concurrent callers, delayed failures, token expiry and disposal with queued callers. |
| Shared HTTP settings could change another caller's requests. | Requests set credentials and overrides individually. A 240-request test interleaves public JSON, beta JSON and PDFs. Loopback tests verify that SDK-created handlers reject redirects for uploads and OAuth. |
| Invalid responses could leak resources or lose error details. | Tests verify disposal on failure and successful caller ownership of raw messages. Exception assertions include HTTP status, codes, metadata and validation paths. |
| Some API payloads used incorrect shapes. | Independent JSON fixtures verify translations, itemized refunds, shipping commands, issue attachments, contacts, product offers and more. Money parsing is tested under four locales. |

## API snapshot

The [OpenAPI tests](../tests/AllegroApi.Tests/Clients/OpenApiContractTests.cs) construct requests through the actual public clients. The audit matched **269 of 271 operations** in the [snapshot](../API%20DOC/swagger.yaml), including all **263 non-deprecated operations**. The two remaining operations are the deprecated invoice declaration and file upload steps. Use `Orders.UploadBillingDocumentFileAsync` for the one-step workflow.

The audit also replayed 255 generated JSON samples through client methods. Typed fixtures follow schema types when a documented example is malformed or represents an array as a string. The tests exercise representative union variants. They do not exhaust all field combinations or verify that the server accepts synthetic input. Legacy methods absent from the snapshot receive no coverage credit for a documented route.

## Build and package checks

- The solution and demo application built in Release with warnings treated as errors. All 38 fenced C# examples in the 2.4.1 project and NuGet READMEs compiled in a local harness with shared variables and imports.
- .NET package validation succeeded against the published 2.4.0 baseline. The test package was installed from a local feed in a separate .NET 8 app. Over a loopback Kestrel server it completed 100 concurrent reads, a forced token refresh and one binary image upload. Nothing was published by this test.
- NuGet reported no known vulnerabilities in the solution or demo, including transitive dependencies. Six repository tooling tests passed.

See the [test guide](../tests/AllegroApi.Tests/README.md) for reproduction and the remaining sandbox checks.
