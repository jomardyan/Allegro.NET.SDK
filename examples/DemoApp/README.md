# AllegroApi 2.4.1 console demo

The demo uses .NET 8 and builds the [SDK project](../../src/AllegroApi/AllegroApi.csproj) directly from this checkout. Its 18 groups cover seller accounts, products and offers, orders, payments, shipping, fulfillment, messages, returns, pricing, public listings and error handling.

**Set `USE_SANDBOX=true` before running.** The app selects production if this variable is missing or has any value other than `true` (case-insensitive). Group 17 attempts to upload an image from an external URL. To skip the upload, comment out `await Group17_ImageUpload(client);` in `Main` in [Program.cs](Program.cs).

## Run in the sandbox

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). Register an app in the [Allegro sandbox](https://apps.developer.allegro.pl.allegrosandbox.pl/) and obtain a sandbox OAuth access token with seller authorization. See the [sandbox setup guide](../../README.md#sandbox-testing). Paste only the token at the prompt, without a `Bearer` prefix.

Run either example from the repository root. Both prompt without echoing the token or putting it in your shell history.

### Bash

```bash
(
  export USE_SANDBOX=true
  read -rsp 'Sandbox access token: ' ALLEGRO_API_TOKEN
  printf '\n'
  export ALLEGRO_API_TOKEN
  dotnet run --project examples/DemoApp/DemoApp.csproj
)
```

### PowerShell 7.1 or later

```powershell
$env:USE_SANDBOX = 'true'
$env:ALLEGRO_API_TOKEN = Read-Host 'Sandbox access token' -MaskInput
try {
    dotnet run --project examples/DemoApp/DemoApp.csproj
} finally {
    Remove-Item Env:ALLEGRO_API_TOKEN -ErrorAction SilentlyContinue
}
```

## Check the results

- Look for `Connected — Sandbox` at startup. The banner shows the selected environment. The first account request checks your credentials.
- Each example reports its own result and the demo continues after errors. For a 401, check token expiry and environment. For a 403, check OAuth scopes and seller access to the feature. Group 18 deliberately requests invalid IDs.
- The console may display account details, orders and messages. Keep the output private. [appsettings.json](appsettings.json) disables SDK logging by default. Serilog still writes application logs to `logs/allegro-*.log`. `DOTNET_ENVIRONMENT` selects configuration files and has no effect on the Allegro API environment.
