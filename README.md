# ProtectYou Insurance Claims Workbench

## Status

Milestone 1 is complete: .NET and Angular project scaffolding is in place. No claims business features have been implemented yet.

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

In one terminal from the repository root:

```powershell
dotnet run --project src/backend/ProtectYou.Claims.Api/ProtectYou.Claims.Api.csproj
```

In a second terminal:

```powershell
npm start --prefix src/frontend/claims-workbench
```

The Angular CLI prints its local URL. The API prints its listening URL; Swagger is enabled in Development. At this milestone the API and Angular app are clean scaffolds and are not connected by business endpoints yet.

## Structure

- `src/backend/ProtectYou.Claims.Domain`: domain project
- `src/backend/ProtectYou.Claims.Application`: application project, references Domain
- `src/backend/ProtectYou.Claims.Infrastructure`: infrastructure project, references Application and Domain; EF Core SQLite packages are installed
- `src/backend/ProtectYou.Claims.Api`: ASP.NET Core Web API, references Application and Infrastructure
- `src/frontend/claims-workbench`: Angular 18 standalone app with routing and Angular Material
- `tests/ProtectYou.Claims.*.Tests`: xUnit project scaffolds
- `outputs/architecture.md`: approved architecture and milestone plan
- `outputs/ai-working-journal.md`: actual AI/human collaboration record

The architecture proposal records design decisions and assumptions. The AI journal records events that actually occurred. Each later milestone will add its implementation and verification results and be committed separately.
