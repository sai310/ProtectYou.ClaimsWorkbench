# ProtectYou Insurance Claims Workbench

## Status

Milestone 3 is complete: the claims domain, Application contracts/use cases, SQLite persistence, local document storage, and fictional starter records are in place. API controllers/endpoints and the Angular workflow remain for later milestones.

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

## Run the applications

In one terminal from the repository root:

```powershell
dotnet run --project src/backend/ProtectYou.Claims.Api/ProtectYou.Claims.Api.csproj
```

In a second terminal:

```powershell
npm start --prefix src/frontend/claims-workbench
```

The Angular CLI prints its local URL. The API still has no claim controllers/endpoints; that is a later milestone.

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
