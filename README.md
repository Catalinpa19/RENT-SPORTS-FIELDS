# SportBook

[Open the public demo](https://andrei1609.github.io/sportbook-demo/) · [Frontend guide](frontend/README.md) · [Rubric checklist](RUBRIC.md)

The GitHub Pages build uses fictional records in tab storage. Choose a role under **Autentificare**. Only use fictional information. The API, file storage, Turnstile and payments run in the full application.

## Local HTTPS evaluation on Windows

The evaluation setup uses Apache on https://localhost:8443, the API on loopback port 5284 and a dedicated PostgreSQL 18 cluster on port 55475. It keeps records separate from the public demo. The launcher creates five example fields and two local accounts on first setup. It preserves existing customers, edited fields and bookings on restart.

Run `./scripts/Show-EvaluationAccounts.ps1` in a private PowerShell window to see the generated passwords for `admin@sportbook.test` and `owner@sportbook.test`. Keep them private and close that terminal before screen sharing. They are stored encrypted for your Windows user under `%LOCALAPPDATA%/SportBook`. The accounts only exist in the local evaluation database.

Customers can request owner access during registration or from their profile. Go to **Administrare → Utilizatori** as admin to review applications and change roles. Role changes require a fresh login. The API prevents self-demotion, changes that would leave fields without an owner and changes while a customer has upcoming bookings. The public demo uses a single tab's storage. Use **Autentificare → Administrator** in the same tab to review a new demo account.

On the configured PC, start from the project root in PowerShell 7. Use these commands **after stopping any existing evaluation instance**.

```powershell
./scripts/Start-Evaluation.ps1 -Stripe
# In a second terminal
./scripts/Open-Evaluation.ps1
node scripts/check-local-https.mjs --real-widget
```

Stop the launcher with Ctrl+C. Omit `-Stripe` to skip the sandbox listener. Apache serves the production frontend build and proxies /api to the API. The launcher creates a self-signed localhost certificate valid for 90 days. The browser helper opens a separate Edge profile with an exception scoped to that certificate's public key. It makes no system trust changes. Use this profile only for local evaluation. Regenerate the certificate and key together when they expire.

For a fresh setup, install PowerShell 7.2+, Node 24, .NET 10, EF Core CLI 10 and PostgreSQL 18. Extract [Apache Lounge for Windows](https://www.apachelounge.com/download/) so that `artifacts/inspection/httpd/Apache24/bin/httpd.exe` exists. Run `npm ci --prefix frontend` and `dotnet restore`. For Stripe, see the sandbox section below.

Create a separate managed [Turnstile widget](https://dash.cloudflare.com/?to=/:account/turnstile) for hostname `localhost`. Run `./scripts/Set-LocalTurnstile.ps1` once. The secret is encrypted for the Windows user in the local SportBook data directory. The launcher sets Captcha__Hostname to localhost and verifies this against Siteverify. For test keys only use `-TestCaptcha` and omit `--real-widget` from the check. Never expose test keys on a public deployment.

The dedicated database and encrypted configuration are under `%LOCALAPPDATA%/SportBook`. When using psql for local administration, use host 127.0.0.1, port 55475, database postgres and user sportbook. The local password is stored as a DPAPI-protected SecureString in database.xml. Keep local files private.

The [Security Headers Inspector result](docs/security-headers-local.png) applies to Apache on localhost. To reproduce it, install [Security Headers Inspector](https://chromewebstore.google.com/detail/security-headers-inspecto/glhchddldhembfjaicaelbimfbnpfoen) in the evaluation browser, reload the page and open the extension.

## Full application

Use .NET 10, PostgreSQL, Node 24 and the EF Core 10 CLI. Run the following in PowerShell from the repository root. Supply your own PostgreSQL connection string for a dedicated SportBook database and the public and private keys for a [Turnstile widget](https://developers.cloudflare.com/turnstile/get-started/). For localhost only, Cloudflare publishes [test keys](https://developers.cloudflare.com/turnstile/troubleshooting/testing/) that simulate success.

```powershell
npm ci --prefix frontend
dotnet restore
dotnet tool install --global dotnet-ef --version '10.*'
$env:ConnectionStrings__DefaultConnection = Read-Host 'PostgreSQL connection string' -MaskInput
$env:Jwt__Key = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
$env:Jwt__Issuer = 'SportBook'
$env:Jwt__Audience = 'SportBook'
$env:Captcha__SecretKey = Read-Host 'Turnstile secret' -MaskInput
$env:VITE_TURNSTILE_SITE_KEY = Read-Host 'Turnstile public key'
$env:VITE_DEMO = 'false'
$env:FrontendOrigin = 'http://localhost:5284'
dotnet ef database update
dotnet publish -c Release -o artifacts/app -p:IncludeFrontend=true
Set-Location artifacts/app
dotnet SportBook.Api.dll --urls http://localhost:5284
```

Open http://localhost:5284. The example uses process environment variables. Restarting with a new signing key invalidates earlier sessions. Use a persistent secret store and HTTPS in production. Leave VITE_API_URL unset for this combined build. VITE variables are bundled into public JavaScript.

Registration creates customers. To provision a first owner and administrator, register dedicated accounts and run the following in the dedicated PostgreSQL database with their actual emails. Log in again to refresh the JWT roles.

```sql
UPDATE "Users" SET "Role" = 1 WHERE "Email" = 'owner@example.test';
UPDATE "Users" SET "Role" = 2 WHERE "Email" = 'admin@example.test';
```

## Stripe sandbox

The local Windows checkout was verified on 17 December 2026 with the signed-in Stripe CLI profile `sportbook`. A 100 RON test payment returned a signed webhook and the paid label persisted after reload. The isolated test database was stopped afterwards.

To repeat with your local PostgreSQL database, follow the full application steps above through publishing. From the repository root in the same shell, run the following. The CLI executable lives in the ignored `artifacts/stripe-cli` directory. On another machine install the official CLI there and run `artifacts/stripe-cli/stripe.exe login -p sportbook` with a sandbox account first.

```powershell
. ./scripts/Start-StripeSandbox.ps1
Set-Location artifacts/app
dotnet SportBook.Api.dll --urls http://127.0.0.1:5284
# After stopping the app with Ctrl+C
$stripeListener.Kill()
```

Open http://127.0.0.1:5284 and keep that exact origin throughout checkout. The local adapter uses the CLI profile and accepts only test sessions. Leave Stripe__SandboxCli unset on deployed servers. For the standard SDK configuration use the following instructions.

Before starting the API, set `Stripe__SecretKey` to your Stripe test secret and `Stripe__WebhookSecret` to the webhook signing secret. Set `FrontendOrigin` to the public frontend origin for deployment. Forward local events with `stripe listen --forward-to localhost:5284/api/payments/webhook`. Subscribe the deployed webhook to `checkout.session.completed`, `checkout.session.expired`, `checkout.session.async_payment_succeeded` and `checkout.session.async_payment_failed`.

Create a field as owner, reserve it as customer and confirm it as owner. In **Rezervările mele**, choose **Plătește cu Stripe**. Use [Stripe test data](https://docs.stripe.com/testing) only in sandbox mode. Check the paid label after returning and reloading. The amount is fixed at confirmation in bani. Older confirmed records use the price at first checkout. Open sessions can be resumed. Cancellation is blocked while payment is unresolved or paid. Refunds require separate handling.

## Apache hosting

Serve only `frontend/dist` as DocumentRoot on an HTTPS virtual host. Enable mod_headers, mod_rewrite, mod_proxy and mod_proxy_http. Allow the included `.htaccess` with `AllowOverride All` for that directory. Proxy `/api/` to the ASP.NET service on loopback using ProxyPass and ProxyPassReverse. Keep the application directory, database, logs, signing keys and uploads outside DocumentRoot. For a reverse proxy configure trusted forwarding of client IP and scheme before relying on IP-based throttling. Verify protected paths such as `/logs/` return 403. The combined Kestrel build sets response headers directly and excludes the Apache file.

## Verification

Run `dotnet test tests/SportBook.Api.Tests` and the checks in the frontend guide. To reproduce the public SEO audit with Chrome installed, run `npx lighthouse https://andrei1609.github.io/sportbook-demo/ --only-categories=seo --output=html --output-path=../artifacts/lighthouse.html` from frontend after creating the artifacts directory.
