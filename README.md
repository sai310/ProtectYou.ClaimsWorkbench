# ProtectYou Insurance Claims Workbench

ProtectYou is a fictional motor and property claims workbench built for an insurance adjuster take-home assessment. It demonstrates a .NET 8 API and Angular 18 client for reviewing workload, searching claims, updating claim status, adding notes, reviewing activity, and managing local claim documents.

This is a local demo, not a production claims system. It has no authentication, authorization, malware scanning, cloud document storage, payment handling, or currency conversion.

## Architecture and stack

The solution is a modular monolith with Clean Architecture boundaries:

```text
Angular 18 + Angular Material
           │ HTTP / JSON and multipart files
           ▼
ASP.NET Core Web API (.NET 8) ── Application use cases and contracts
           │                              │
           └────────────── Domain rules ──┘
                          │
              Infrastructure: EF Core / SQLite / local files
```

- **Domain:** claim lifecycle, claim and activity entities, and liability/currency value objects.
- **Application:** use cases, DTOs, validation, and repository/document-storage ports.
- **Infrastructure:** EF Core mappings, SQLite migration, repositories, fictional seed records, and local document storage.
- **API:** versioned controllers, dependency injection, Swagger, CORS, structured request logging, and centralized Problem Details.
- **Frontend:** standalone Angular components, Angular Material, typed API DTOs/service, dashboard, claims list, and claim detail workflows.
- **Tests:** xUnit domain, infrastructure/application, and API integration tests; Angular/Karma unit tests.

See [outputs/architecture.md](outputs/architecture.md) for the approved design, explicit demo assumptions, API contract, and as-built notes. See [outputs/ai-working-journal.md](outputs/ai-working-journal.md) for the actual milestone work and verification history.

## Repository structure

```text
src/
  backend/
    ProtectYou.Claims.Domain/
    ProtectYou.Claims.Application/
    ProtectYou.Claims.Infrastructure/
    ProtectYou.Claims.Api/
  frontend/claims-workbench/
tests/
  ProtectYou.Claims.Domain.Tests/
  ProtectYou.Claims.Application.Tests/
  ProtectYou.Claims.Api.Tests/
outputs/
  architecture.md
  ai-working-journal.md
App_Data/                 # ignored local SQLite database and uploaded documents
ProtectYou.Claims.sln
global.json
```

## Prerequisites

- .NET SDK 8.0.302 (selected by `global.json`; a compatible .NET 8 SDK patch is accepted).
- Node.js 20 and npm 10.
- Git.
- Microsoft Edge or Google Chrome for the Angular unit tests.

## Restore and build

From the repository root in PowerShell:

```powershell
dotnet tool restore
dotnet restore ProtectYou.Claims.sln
dotnet build ProtectYou.Claims.sln
npm ci --prefix src/frontend/claims-workbench
npm run build --prefix src/frontend/claims-workbench
```

The repository pins the .NET SDK in `global.json`. No global EF CLI install is needed; commands below use the checked-in local dotnet tool manifest.

## Database and backend

Create or update the local SQLite database from the repository root:

```powershell
dotnet tool run dotnet-ef database update `
  --project src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj `
  --startup-project src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj
```

The migration creates `App_Data/claims.db` and seeds four fictional motor/property claims in Open, InReview, and Closed statuses with USD, INR, and EUR liability. The dashboard sums each currency separately and does not convert currencies. The database and its sidecar files are ignored by Git.

Start the API from the repository root:

```powershell
dotnet run --project src/backend/ProtectYou.Claims.Api/ProtectYou.Claims.Api.csproj --launch-profile http
```

The HTTP profile listens at `http://localhost:5267`. In Development, startup applies pending EF migrations. Swagger UI is at [http://localhost:5267/swagger](http://localhost:5267/swagger); OpenAPI JSON is at [http://localhost:5267/swagger/v1/swagger.json](http://localhost:5267/swagger/v1/swagger.json).

## Frontend

In a second terminal, from the repository root:

```powershell
npm ci --prefix src/frontend/claims-workbench
npm start --prefix src/frontend/claims-workbench
```

Open [http://localhost:4200](http://localhost:4200). The frontend calls the API at `http://localhost:5267`; the API's named CORS policy allows this Angular development origin only.

## API overview

All routes use `/api/v1`. JSON properties are camelCase, enum values are strings, and API timestamps are UTC ISO 8601. Errors use `application/problem+json`.

| Method | Path | Request / result |
|---|---|---|
| GET | `/api/v1/dashboard` | Workload counts and liability exposure grouped by currency. |
| GET | `/api/v1/claims?q=&status=&type=&page=1&pageSize=20` | Filtered, searched, server-paged claim list. |
| GET | `/api/v1/claims/{claimId}` | Claim, claimant, optional policy, notes, activity, and document metadata. |
| PATCH | `/api/v1/claims/{claimId}/status` | `{ "status": "InReview", "version": 0 }`; returns the refreshed detail. |
| POST | `/api/v1/claims/{claimId}/notes` | `{ "body": "Requested repair estimate." }`; returns 201 and note metadata. |
| GET | `/api/v1/claims/{claimId}/activity` | Activity entries for the claim. |
| POST | `/api/v1/claims/{claimId}/documents` | Multipart form with one `file` field; returns metadata. |
| GET | `/api/v1/claims/{claimId}/documents/{documentId}` | Original file bytes with stored content type and download filename. |

Validation errors return 400, missing resources return 404, stale versions and invalid status transitions return 409, and uploads over 10 MiB return 413. Unexpected failures return a generic 500 Problem Details response; internal exception details are not sent to clients. HTTP logging records method, path, status, and elapsed time, and does not read or log request bodies or document contents.

## Main workflows

1. Review total claims, lifecycle counts, and currency-separated exposure on the dashboard.
2. Search/filter claims and move through server-side result pages.
3. Open a claim to review claimant, policy, reported date, and outstanding liability.
4. Request an existing lifecycle transition with the current claim version; the API validates both transition and concurrency. Closing prompts for confirmation in the UI.
5. Add a non-empty note and review the chronological activity timeline.
6. Upload a local document (maximum 10 MiB), view its metadata, and download its bytes.

## Demo assumptions and limitations

- The documented demo lifecycle is Open → InReview, InReview → Open, and InReview → Closed. Closed is terminal. These are assessment/demo rules, not statements about real Chubb processes.
- Claimant, policy, adjuster, and claim records are fictional.
- Outstanding liability is grouped by currency without conversion.
- Uploaded document bytes live under `App_Data/documents` using generated storage keys; metadata lives in SQLite. Files are local to one machine and are not backed up or scanned for malware.
- There is no authentication. Activity is attributed to the claim's assigned adjuster as a demo assumption.
- The backend does not define a document MIME-type allowlist; the size limit is 10 MiB.
- This assessment does not implement settlement/payment, role-based workflows, cloud storage, or production data-retention controls.

## Testing

From the repository root:

```powershell
dotnet test ProtectYou.Claims.sln
npm test --prefix src/frontend/claims-workbench -- --watch=false --browsers=ChromeHeadless
```

Karma requires a Chrome-compatible browser. On Windows, the available Microsoft Edge executable can be selected for its Chromium engine:

```powershell
$env:CHROME_BIN = 'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
npm test --prefix src/frontend/claims-workbench -- --watch=false --browsers=ChromeHeadless
```

API integration tests use isolated in-memory SQLite and temporary document storage; they do not touch the local `App_Data/claims.db`. In the managed assessment environment, Edge executed all 21 frontend specs successfully, but Karma subsequently reported that its ChromeHeadless launcher could not start and returned a nonzero process status. Use an installed Chrome binary for a clean Karma exit, or treat that launcher issue as an environment limitation when running with Edge.

## Local data and Git

`App_Data/`, build outputs, dependency folders, and local secrets are excluded by `.gitignore`. Seeded data is recreated by the migration. Do not commit a local database or uploaded files.
