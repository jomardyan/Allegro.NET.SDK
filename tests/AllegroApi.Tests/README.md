# Testing AllegroApi 2.4.1

The [2.4.1 quality review](../../docs/sdk-quality.md) covers 397 tests, including checks for all 263 non-deprecated operations in the bundled specification. The offline suite exercises HTTP behavior and model binding. Sandbox verification still matters for permissions and seller-specific workflows.

Run the following checks from the repository root with the .NET 8 SDK. The unit and contract tests use local handlers and loopback HTTP servers. They require no Allegro credentials. Package restore and the vulnerability check need access to NuGet unless dependencies and audit data are cached.

```bash
dotnet build AllegroApi.sln -c Release -warnaserror
dotnet test AllegroApi.sln -c Release --no-build --collect:"XPlat Code Coverage"
dotnet test AllegroApi.sln -c Debug
dotnet build examples/DemoApp/DemoApp.csproj -c Release -warnaserror
python tools/check_dotnet_dependencies.py AllegroApi.sln
python tools/check_dotnet_dependencies.py examples/DemoApp/DemoApp.csproj
```

The coverage collector writes a Cobertura XML file under the test results directory. To isolate one failure, run a filtered test such as `dotnet test -c Release --filter FullyQualifiedName~OpenApiContractTests`.

## Check package compatibility

Compare the public .NET API with the previous NuGet release. Run this from the repository root with access to NuGet.org for the 2.4.0 baseline.

```bash
dotnet pack src/AllegroApi/AllegroApi.csproj -c Release -p:GeneratePackageOnBuild=false -p:EnablePackageValidation=true -p:PackageValidationBaselineVersion=2.4.0
```

Package validation checks the public assembly surface. See the [upgrade notes](../../RELEASE_NOTES.md#version-241) for changes to retry behavior and serialized payloads.

## What the tests check

- [OpenAPI contracts](Clients/OpenApiContractTests.cs) invoke the public clients with default and populated optional parameters. A terminal HTTP handler matches requests against the [checked-in snapshot](../../API%20DOC/swagger.yaml). The tests fail for missing current operations, undeclared routes outside the compatibility list, unknown query names, missing required filters or headers, unsupported media types and failures reading generated JSON.
- Handwritten fixtures in `Clients/*ContractTests.cs` verify decoded values, repeated query keys, escaped IDs, multipart uploads, conditional writes, typed error responses and binary files. The fixtures are independent of SDK serialization, so an incorrectly renamed field can fail the test.
- [Authentication tests](Authentication/AuthenticationReliabilityTests.cs) cover simultaneous grants, cancellation and shutdown, delayed 401 responses, single-use bodies, fixed tokens, DI, and redirects with loopback servers.
- [Transport tests](Http/TransportReliabilityTests.cs) exercise timeouts, retry policy, server-directed waits, response ownership, credential boundaries, logging and concurrent public, beta and PDF requests.

## Updating the API snapshot

After replacing the snapshot, inspect each missing operation. Add a client method and a scenario with realistic input and expected output. Extend the test argument factory only when a new operation needs special input to reach the handler. Legacy methods absent from the snapshot do not count towards API coverage. The two deprecated invoice upload steps are superseded by `Orders.UploadBillingDocumentFileAsync`.

The synthetic responses use one representative shape for a union, and use typed values when examples disagree with the schema. They can detect conversion failures but cannot prove that every field, enum or combination is handled. The tests do not verify server-side business rules, permissions, quotas, live availability of legacy methods or production throughput.

## Before deploying to a seller account

Use a sandbox application and a test seller with the scopes your integration needs. Verify reads and pagination against known data. For writes, create an isolated draft, update it, read it back and clean up that draft only. Check status and command IDs before resubmitting any write with an uncertain result. Test your own invoice, refund and shipment flows with sandbox orders before enabling them in production.
