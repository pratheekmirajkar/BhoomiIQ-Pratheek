# BhoomiIQ
Source-backed property research MVP for Mysuru. React + ASP.NET Core .NET 10 + PostgreSQL. Read [the full product requirements and system design](docs/BhoomiIQ_MVP_Product_Requirements_and_Design.md).

## Start locally

**Windows quick start:** install .NET 10 SDK and Node.js 24 LTS, then place `Start-BhoomiIQ.ps1` next to this README and run it from VS Code PowerShell. It generates local-only credentials, installs dependencies, builds the backend, starts PostgreSQL/API/React in separate terminals and opens the application. It does not send mail, push to GitHub or deploy. The generated `local-secrets.json` is git-ignored. Review the script before running it. Windows execution has not yet been tested on the owner's laptop.

Prerequisites: .NET 10 SDK, Node.js 22/24, and PostgreSQL 17 (local Docker, existing installed database, or optional embedded local launcher). No GitHub or cloud account required for demo research.

### 1. Database
Choose **one** method. Set your own local-only database password (12+ characters; never commit it).
- Docker: set environment variable `BHOOMIIQ_DB_PASSWORD`, then run `docker compose up -d postgres` from root.
- No Docker: in `database/`, run `npm ci`; set `BHOOMIIQ_DB_PASSWORD`; run `npm start` and keep the terminal open. This starts actual PostgreSQL 17 on loopback port 5437 and persists data in ignored .local-db. If binary installation fails, use native PostgreSQL or Docker instead.
- Existing PostgreSQL: create an empty bhoomiiq DB and point the API connection string to it.

### 2. Backend (PowerShell example)
From the repository root, in a new terminal:
```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://localhost:5080"
$env:ConnectionStrings__Default = "Host=127.0.0.1;Port=5437;Database=bhoomiiq;Username=postgres;Password=YOUR_LOCAL_DB_PASSWORD"
$env:Jwt__Key = "<paste a randomly generated key of at least 32 bytes>"
$env:Frontend__Origin = "http://localhost:5173"
# Optional: bootstrap your own local admin. Do not reuse these credentials in production.
$env:Admin__Email = "your-local-admin@example.test"
$env:Admin__Password = "<choose a strong 12+ character local admin password>"
# Real email delivery: create Brevo account and verified sender; set secrets locally.
$env:Email__ApiKey = "<your Brevo API key>"
$env:Email__SenderEmail = "<verified sending address>"
dotnet run --project backend/BhoomiIQ.Api --no-launch-profile
```
On bash, use export NAME='value' instead of PowerShell assignment. API applies EF migrations. On a fresh installation, curated demo seeds are disabled. Opt into archival demonstration records only with Seed__PublicEvidence=true. Existing manually reviewed records are retained; administrators can deactivate outdated ones without deleting saved reports. Check http://localhost:5080/health and http://localhost:5080/openapi/v1.json. Demo research works without Brevo; email register/verification/reset require configured sender, and an unconfirmed account cannot sign in. The optional bootstrapped local admin is already confirmed.

### 3. Frontend
In another terminal: 
```bash
cd frontend
npm ci
npm run dev
```
Open http://localhost:5173. Vite sends /api requests to localhost:5080. Use exactly the configured origin. Enter a report name and coordinates, or select a point on the map. Click Map view to expand, scroll to zoom, drag to pan and Escape or Close map to return. Enter optional area, asking quotation in rupees, and scenario rates. Select map locations, generate and print a report, sign in to save, compare saved snapshots, use admin evidence library if your account is admin.

### 4. Tests and build
```bash
dotnet test tests/BhoomiIQ.Tests/BhoomiIQ.Tests.csproj -c Release
dotnet build backend/BhoomiIQ.Api/BhoomiIQ.Api.csproj -c Release
cd frontend
npm run build
npm audit --omit=dev
```
CI workflow runs on GitHub branches and pull requests. Test email adapter proves token workflows, not live inbox delivery.

## Current market inventory (next iteration)

Generating a research report and selecting **Refresh market prices** request the configured inventory feeds. Requests share a five-minute cooldown. Configure authorized inventory feeds on the API server first; see [Market feed integration](docs/Market_Feeds_and_UX.md). No portal or builder API is included by default; a fresh installation has no hardcoded prices. A provider must grant access and supply a compatible feed or adapter. Reviewed advertisements are historical only, excluded from current valuations and hidden by default in the evidence list. No automatic website scraping or invented market data is used.

## Account administration
Use the top-right profile menu to sign out. Admin accounts can open **User management**; see [the V1.1 account administration design](docs/User_Management.md).

## Free deployment after approval
1. Set up free Neon project. Set API ConnectionStrings__Default as Npgsql connection string with SSL Mode=Require (host, database, username, password); keep credentials server-side.
2. Set up Brevo verified sender and transactional API key. Never put email keys in React or Git.
3. After owner approves, create private GitHub repository, add remote, push source. Never commit .env files, database folders, build artifacts, or secrets.
4. Use Render blueprint render.yaml (free Docker plan) or manually deploy backend/BhoomiIQ.Api/Dockerfile with context backend/BhoomiIQ.Api. Set env variables with Render secret manager. Set frontend origin once available. Confirm /health. Free service may cold start after idle.
5. Create Cloudflare Pages project from frontend/; build npm ci && npm run build (or standard npm run build), output dist, set VITE_API_URL to Render HTTPS API URL. SPA redirects configured. Update frontend origin on Render and restart.
6. Register test account, verify received email, sign in, save/compare, reset password, test admin role and data privacy.
7. Confirm no paid subscriptions or paid cloud service upgrades. Back up data before production use.

**MVP limitations:** manually reviewed evidence and optional authorized inventory feeds, rough locality distances, no legal zoning/title determination, no AI live research or payment; pure mathematical user-entered appreciation scenarios. Actual email provider, cloud accounts, security review and source licence review are launch prerequisites.
