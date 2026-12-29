# ProtectYou Insurance Claims Workbench

## Status

Milestone 4 is complete: the API exposes the claims adjuster workflow over the approved Application and Infrastructure layers. Angular workflow features remain for a later milestone.

## Prerequisites

- .NET SDK 8.0.302 (pinned by `global.json`)
- Node.js 20.x and npm 10.x
- Git

## Restore and build

From the repository root:

```powershell
dotnet restore ProtectYou.Claims.sln
dotnet build ProtectYou.Claims.sln
npm ci --prefix src/frontend/claims-workbench
npm run build --prefix src/frontend/claims-workbench
```

## Run locally

Create or update the local SQLite database from the repository root:

```powershell
dotnet tool run dotnet-ef database update `
  --project src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj `
  --startup-project src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj
```

The initial migration creates `App_Data/claims.db` and inserts four fictional claims across Motor and Property types, Open/InReview/Closed statuses, and USD/INR/EUR exposure. Totals are stored and grouped per currency without conversion. The database and locally uploaded document bytes under `App_Data/` are ignored by Git.

Local document bytes are stored by generated key beneath `App_Data/documents`; SQLite holds the claim association and original filename/content metadata. The 10 MiB per-file limit is checked against both declared and streamed byte counts.

## Run the API

From the repository root, start the API in its HTTP Development profile:

```powershell
dotnet run --project src/backend/ProtectYou.Claims.Api/ProtectYou.Claims.Api.csproj --launch-profile http
```

Development startup applies pending EF migrations before serving requests. The initial migration seeds fictional local claims. Swagger UI is at `http://localhost:5267/swagger`; OpenAPI JSON is at `http://localhost:5267/swagger/v1/swagger.json`.

## API v1

All JSON uses camelCase. Claim status/type and activity type values are strings. Timestamps are UTC ISO 8601. Errors use `application/problem+json` with `type`, `title`, `status`, `detail`, and `instance`.

| Method | Path | Request | Success |
|---|---|---|---|
| GET | `/api/v1/dashboard` | — | 200 dashboard counts and `exposureByCurrency` |
| GET | `/api/v1/claims?q=&status=&type=&page=1&pageSize=20` | Query filters | 200 paged claim list |
| GET | `/api/v1/claims/{claimId}` | — | 200 claim detail, claimant/policy, notes, activity, documents |
| PATCH | `/api/v1/claims/{claimId}/status` | `{ "status": "InReview", "version": 0 }` | 200 updated detail; 409 stale version or disallowed transition |
| POST | `/api/v1/claims/{claimId}/notes` | `{ "body": "Requested repair estimate." }` | 201 note DTO and matching activity entry |
| GET | `/api/v1/claims/{claimId}/activity` | — | 200 activity array |
| POST | `/api/v1/claims/{claimId}/documents` | `multipart/form-data`, one `file` part | 201 document metadata |
| GET | `/api/v1/claims/{claimId}/documents/{documentId}` | — | 200 file bytes with stored content type and download filename |

Example list response:

```json
{
  "items": [{
    "id": "30000000-0000-0000-0000-000000000001",
    "claimReference": "CLM-DEMO-2401",
    "type": "Motor",
    "status": "Open",
    "claimantName": "Avery Morgan",
    "reportedAt": "2026-12-01T09:00:00Z",
    "outstandingLiabilityAmount": 8500,
    "currencyCode": "USD",
    "version": 0
  }],
  "page": 1,
  "pageSize": 20,
  "totalCount": 4
}
```

Example note request:

```json
{ "body": "Requested repair estimate." }
```

Invalid input returns 400, missing claims/documents return 404, stale updates and invalid lifecycle transitions return 409, and files over 10 MiB return 413. Unexpected errors return a generic 500 Problem Details response; internal exception text is logged server-side only. Because this demo has no authentication, activity is attributed to the claim's assigned adjuster.

HTTP requests are logged with method, path, response status, and elapsed milliseconds. Request bodies and uploaded document contents are not read or logged by this middleware. The named `AngularDevelopment` CORS policy allows only `http://localhost:4200`; preflight requests are handled before HTTPS redirection.

## Run Angular scaffold

In a second terminal:

```powershell
npm start --prefix src/frontend/claims-workbench
```

The Angular CLI prints its local URL. The Angular UI remains a scaffold and does not yet consume these endpoints.

## Structure

- `src/backend/ProtectYou.Claims.Domain`: domain project
- `src/backend/ProtectYou.Claims.Application`: application project, references Domain
- `src/backend/ProtectYou.Claims.Infrastructure`: EF Core SQLite context/configuration, migration, repositories, local document storage, and database initializer
- `src/backend/ProtectYou.Claims.Api`: ASP.NET Core Web API, references Application and Infrastructure
- `src/frontend/claims-workbench`: Angular 18 standalone app with routing and Angular Material
- `tests/ProtectYou.Claims.*.Tests`: xUnit project scaffolds
- `outputs/architecture.md`: approved architecture and milestone plan
- `outputs/ai-working-journal.md`: actual AI/human collaboration record

The architecture proposal records design decisions and assumptions. The AI journal records events that actually occurred. Each later milestone will add its implementation and verification results and be committed separately.
