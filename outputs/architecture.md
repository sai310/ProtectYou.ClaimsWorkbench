# ProtectYou Claims Workbench — Revised Architecture and Implementation Plan

**Status:** The architecture was approved and implemented through Milestone 6. Milestone 7 completed final verification and documentation. The original proposal and milestone plan are retained below as design history; see the as-built review at the end for the current implementation state.

## Scope and evidence

The CECI brief is intentionally underspecified. Its domain prompts are guidance, not business requirements. The user's requested stack and refinements control this proposal. The lifecycle values and file size/storage details below are explicitly labeled demo/technical assumptions, not claims about Chubb or ProtectYou policy.

## Environment snapshot

Inspected 29 December 2026 in this Windows workspace:

| Tool | Installed version / state |
|---|---|
| .NET SDK | 6.0.423 and 8.0.302; use SDK 8.0.302 |
| Node.js / npm | v20.15.0 / 10.7.0 |
| Angular CLI | 18.0.7 |
| Git | 2.45.2.windows.1; installed (proposal-time snapshot before repository initialization) |
| Project dependencies | No application projects existed at proposal time; the approved projects and dependencies were subsequently implemented and restored. |

## Architecture

One deployable ASP.NET Core API and one Angular SPA form a modular monolith. The API owns use cases and persistence; the Angular app talks to it only through the HTTP contract below. SQLite stores claims, notes, activity, and document metadata. Document bytes live under a local application data directory, outside the database, with a generated storage key in the metadata row.

```text
Angular 18 + Material ── HTTP/JSON ── ASP.NET Core API
                                          │
                         API → Application → Domain
                                          │
                                 Infrastructure
                                  EF Core / SQLite
                                 local file storage
```

Keep dependencies inward: Domain has no framework dependency; Application owns use cases, DTOs, validation, and persistence/storage interfaces; Infrastructure implements EF Core and local file storage; API owns HTTP, DI composition, Swagger, validation responses, and centralized Problem Details handling. This is enough separation to test the rules and keep the app understandable; avoid generic repository frameworks, CQRS libraries, or extra services.

## Explicit demo assumptions

These decisions make the demo coherent and are not sourced business rules:

1. **Lifecycle:** `Open`, `InReview`, and `Closed`. Allowed demo transitions: `Open → InReview`, `InReview → Open`, `InReview → Closed`. `Closed` is terminal. Enforce transitions in the domain/application layer and expose the same allowed values to the UI. No roles or approval gates are assumed.
2. **Exposure:** Each claim has a non-negative `OutstandingLiabilityAmount` and ISO 4217 `CurrencyCode`. Dashboard exposure is calculated from claim rows by summing amounts grouped by currency. No currency conversion is performed. The initial demo sums all seeded claims; it does not infer a closed-claim exclusion rule.
3. **Documents:** Upload actual bytes to local disk and metadata to SQLite. Use a generated storage key, not a user filename, as the disk path. Demo technical bound: 10 MiB per file. Store original filename, content type, size, claim ID, and created timestamp. No authentication, malware scanning, retention policy, or production shared storage is implied.
4. **Data:** Seed a small fictional sample dataset for local demonstration. Claimant/policy fields remain limited to what the screens need; no real personal data.

## Domain model

- `Claim`: ID, claim reference, type, status, description/summary, reported date, assigned adjuster display identifier, claimant reference, optional policy reference, outstanding liability amount, currency code, concurrency/version token.
- `Claimant`: ID, name, and minimal demo contact fields.
- `Policy`: ID and policy reference; add only the minimal display data needed by claim details.
- `ClaimNote`: ID, claim ID, body, author display name, creation timestamp. Append-only for the demo.
- `ClaimActivity`: ID, claim ID, type, summary, actor display name, timestamp. Create alongside status changes, notes, and document additions.
- `ClaimDocument`: ID, claim ID, original filename, content type, size in bytes, storage key, creation timestamp.

## API contract (source of truth for Angular services)

Base path: `/api/v1`. JSON is camelCase; timestamps are UTC ISO 8601. IDs are UUIDs. Swagger/OpenAPI documents the same request and response DTOs used by controllers. Errors use `application/problem+json` with stable `type`, `title`, `status`, `detail`, and optional field errors. A stale update returns `409 Conflict`.

| Method and path | Request | Success response |
|---|---|---|
| `GET /dashboard` | none | `DashboardDto` |
| `GET /claims?q=&status=&type=&page=1&pageSize=20` | Optional filters; page is 1-based and bounded | `PagedResult<ClaimListItemDto>` |
| `GET /claims/{claimId}` | UUID path | `ClaimDetailDto` with claimant/policy summary, notes, recent activity, and document metadata |
| `PATCH /claims/{claimId}/status` | `{ "status": "InReview", "version": 3 }` | Updated `ClaimDetailDto` or `409` on stale version/invalid current state |
| `POST /claims/{claimId}/notes` | `{ "body": "..." }` | `ClaimNoteDto` (`201 Created`); matching activity added atomically |
| `GET /claims/{claimId}/activity` | none | Ordered `ClaimActivityDto[]` |
| `POST /claims/{claimId}/documents` | `multipart/form-data`, one `file` part | `ClaimDocumentDto` (`201 Created`); metadata saved after bytes are safely written |
| `GET /claims/{claimId}/documents/{documentId}` | UUID paths | File bytes with stored content type and safe download filename |

`DashboardDto` contains `openCount`, `inReviewCount`, `closedCount`, and `exposureByCurrency: [{ currencyCode, amount }]`. These status counts follow the explicit demo lifecycle. `ClaimListItemDto` includes ID, reference, type, status, claimant name, reported date, outstanding liability amount, currency code, and version. `ClaimDetailDto` includes the fields above plus claimant/policy summaries, notes, activity, and documents. `PagedResult<T>` has `items`, `page`, `pageSize`, and `totalCount`.

Document upload failure handling: write to a generated temporary file, move to its final generated key, then save metadata; if the database write fails, remove the stored file as compensation. Download checks claim/document association before opening the generated path. Local file storage is suitable for this single-machine demo only.

## Frontend workflow

- Dashboard: status counts and exposure totals grouped by currency.
- Claims: searchable/filterable/paged table, clear loading, empty, and error states.
- Detail: claimant/policy context, status, exposure, activity, notes, and document list.
- Actions: status change, note creation, file upload, and download. Show pending/success/error states; preserve note input on failure; refresh on stale status conflict.

Use Angular standalone components, Angular Material, typed reactive forms, typed DTOs matching the API, and a small API service layer. Use signals/local component state for this small workflow; defer a global store until a real cross-screen state need appears. Keep status enum values in one frontend model and verify against API responses/Swagger.

## Exact project creation commands

Run from the workspace root only after implementation approval. These commands create the skeleton and add dependencies; later milestones fill in application code.

```powershell
# Initialize source control before application work; keep the journal in every milestone commit.
git init -b main
dotnet new globaljson --sdk-version 8.0.302 --roll-forward latestPatch
dotnet new sln -n ProtectYou.Claims
 dotnet new gitignore

New-Item -ItemType Directory -Force src/backend, src/frontend, tests | Out-Null

dotnet new classlib -n ProtectYou.Claims.Domain -o src/backend/ProtectYou.Claims.Domain --framework net8.0
dotnet new classlib -n ProtectYou.Claims.Application -o src/backend/ProtectYou.Claims.Application --framework net8.0
dotnet new classlib -n ProtectYou.Claims.Infrastructure -o src/backend/ProtectYou.Claims.Infrastructure --framework net8.0
dotnet new webapi -n ProtectYou.Claims.Api -o src/backend/ProtectYou.Claims.Api --framework net8.0 --use-controllers
dotnet new xunit -n ProtectYou.Claims.Domain.Tests -o tests/ProtectYou.Claims.Domain.Tests --framework net8.0
dotnet new xunit -n ProtectYou.Claims.Application.Tests -o tests/ProtectYou.Claims.Application.Tests --framework net8.0
dotnet new xunit -n ProtectYou.Claims.Api.Tests -o tests/ProtectYou.Claims.Api.Tests --framework net8.0

dotnet sln ProtectYou.Claims.sln add src/backend/ProtectYou.Claims.Domain/ProtectYou.Claims.Domain.csproj src/backend/ProtectYou.Claims.Application/ProtectYou.Claims.Application.csproj src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj src/backend/ProtectYou.Claims.Api/ProtectYou.Claims.Api.csproj tests/ProtectYou.Claims.Domain.Tests/ProtectYou.Claims.Domain.Tests.csproj tests/ProtectYou.Claims.Application.Tests/ProtectYou.Claims.Application.Tests.csproj tests/ProtectYou.Claims.Api.Tests/ProtectYou.Claims.Api.Tests.csproj

dotnet add src/backend/ProtectYou.Claims.Application/ProtectYou.Claims.Application.csproj reference src/backend/ProtectYou.Claims.Domain/ProtectYou.Claims.Domain.csproj
dotnet add src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj reference src/backend/ProtectYou.Claims.Domain/ProtectYou.Claims.Domain.csproj src/backend/ProtectYou.Claims.Application/ProtectYou.Claims.Application.csproj
dotnet add src/backend/ProtectYou.Claims.Api/ProtectYou.Claims.Api.csproj reference src/backend/ProtectYou.Claims.Application/ProtectYou.Claims.Application.csproj src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj
dotnet add tests/ProtectYou.Claims.Domain.Tests/ProtectYou.Claims.Domain.Tests.csproj reference src/backend/ProtectYou.Claims.Domain/ProtectYou.Claims.Domain.csproj
dotnet add tests/ProtectYou.Claims.Application.Tests/ProtectYou.Claims.Application.Tests.csproj reference src/backend/ProtectYou.Claims.Application/ProtectYou.Claims.Application.csproj
dotnet add tests/ProtectYou.Claims.Api.Tests/ProtectYou.Claims.Api.Tests.csproj reference src/backend/ProtectYou.Claims.Api/ProtectYou.Claims.Api.csproj

dotnet add src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.34
dotnet add src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj package Microsoft.EntityFrameworkCore.Design --version 8.0.34
dotnet add tests/ProtectYou.Claims.Api.Tests/ProtectYou.Claims.Api.Tests.csproj package Microsoft.AspNetCore.Mvc.Testing --version 8.0.34
dotnet new tool-manifest
dotnet tool install dotnet-ef --version 8.0.34

ng new claims-workbench --directory src/frontend/claims-workbench --routing --style=scss --strict --package-manager=npm --skip-git --defaults
ng add @angular/material@18 --project claims-workbench --defaults --skip-confirmation
```

The Angular CLI command is available in this environment. Floating NuGet `8.0.*` selects the latest compatible .NET 8 patch at restore time; commit `packages.lock.json` files if deterministic restore is desired. Verify the solution builds and Angular installs before moving to feature work. If `dotnet new sln` emits a `.slnx` instead under a different SDK, use the generated solution filename consistently; the inspected SDK 8 CLI supports the `.sln` template.

## Backend implementation sequence

1. **Scaffold and boundaries:** run the commands above, create `global.json`, projects/references, initial app configuration, `.gitignore`, and baseline README. Confirm clean restore/build. Commit `chore: scaffold modular monolith`.
2. **Domain and seed data:** define demo enums/transitions, entities, value constraints, exposure money/currency validation, and fictional seed data. Add domain tests. Commit `feat: define claims domain and demo lifecycle`.
3. **Persistence and application use cases:** EF Core mappings/migrations, SQLite configuration, local storage interface/adapter, dashboard aggregation grouped by currency, filtered/paged queries, detail, status/note/activity/document use cases. Keep each write transaction narrow. Commit `feat: implement claims use cases and persistence`.
4. **HTTP contract and failures:** controllers/DTOs matching the contract, validation, Problem Details exception handler, conflict behavior, multipart upload/download, Swagger examples/metadata, and startup migration/seed approach. Commit `feat: expose claims workbench API`.
5. **Backend integration:** API integration tests with test SQLite and temporary document directory; verify endpoints, error responses, and local run instructions. Commit `test: cover claims API workflows`.

## Frontend implementation sequence

1. **Scaffold and API types:** create Angular workspace, add Material, routing, layout, typed DTOs, API services, and environment base URL. Generate or hand-maintain types against the reviewed API DTOs; do not create divergent frontend-only shapes. Commit with backend milestone 1 or `chore: scaffold Angular workbench`.
2. **Dashboard and claims list:** implement dashboard aggregates and searchable/filterable/paged claims table with loading/empty/error states. Commit `feat: add dashboard and claims list`.
3. **Claim detail and actions:** detail view, status transition, notes/activity, document upload/download, validation and pending/error/success handling. Commit `feat: complete claim detail workflow`.
4. **Integration and polish:** run both apps locally; exercise the adjuster flow, fix contract mismatches/accessibility/layout, finalize README and known gaps. Commit `fix: complete end-to-end workflow and docs`.

Update `docs/ai-working-journal.md` (or the existing `outputs/ai-working-journal.md` until moved) in every milestone commit with actual suggestions, human decisions/overrides, reasons, and observed outcomes. Do not backfill invented interactions.

## Testing plan

- **Domain xUnit:** allowed and rejected status transitions; closed terminal behavior; non-negative exposure and currency validation.
- **Application xUnit:** dashboard sums grouped by currency without cross-currency conversion; filtering/paging; note and activity creation; status update conflict; document metadata and compensation behavior using a fake storage adapter.
- **API integration xUnit:** `WebApplicationFactory` with isolated SQLite in-memory connection and temporary local storage. Verify dashboard/list/detail contracts, validation/404/409 Problem Details, multipart upload/download bytes/headers, and activity side effects.
- **Frontend:** Angular unit tests for DTO-driven services with `HttpTestingController`, transition action states, and currency-group rendering; component smoke tests for loading/empty/error branches. Run the production build for template/type checks.
- **End-to-end manual check:** start API and Angular locally, then dashboard → filter/open claim → status update → add note → upload/download document → verify grouped exposure and error state behavior.

Do not claim coverage percentages without measuring them. Keep test scope around the core adjuster journey; avoid adding a separate browser automation stack unless time remains.

## Milestones and time estimate

Target about 3 hours, within the assessment's 2–3 hour target; leave the 5-hour hard cap for unexpected integration issues. Time includes the milestone commit and journal update.

| Milestone | Estimate |
|---|---:|
| 1. Scaffold, restore, first commit, README skeleton | 20 min |
| 2. Domain model, demo lifecycle, seed data, domain tests | 25 min |
| 3. EF Core, use cases, exposure aggregation, local file adapter | 35 min |
| 4. API contract/controllers/errors and API integration tests | 25 min |
| 5. Angular scaffold, shared types/services, dashboard/list | 30 min |
| 6. Detail/actions including upload/download | 30 min |
| 7. Run-through, fixes, README/journal finalization | 15 min |
| **Total** | **2 hr 55 min** |

## Decisions and next gate

The original proposal incorporated the human's directions for local documents, a documented demo lifecycle, exposure grouped by currency, focused workflows, contract consistency, milestone commits, and a truthful journal. The architecture and plan were approved before implementation.

## As-built review after Milestone 7

- The repository contains four backend projects (Domain, Application, Infrastructure, API), three xUnit test projects, and one Angular 18 standalone frontend. Dependencies follow the approved inward boundaries. Infrastructure persists claim, claimant, optional policy, note, activity, and document metadata in SQLite; document bytes are stored under generated keys in local `App_Data/documents`.
- The actual API routes and JSON contracts match the approved `/api/v1` contract and Angular DTOs. Status updates include the expected claim version; domain transitions remain Open → InReview, InReview → Open, and InReview → Closed, with Closed terminal. Dashboard exposure is grouped by currency. API failures use centralized Problem Details. CORS allows only `http://localhost:4200`; structured request logs exclude request bodies and uploaded bytes.
- Development startup applies the initial EF migration. `dotnet-ef migrations list` finds `20261229135712_InitialClaimsSchema`; `dotnet-ef migrations has-pending-model-changes` reports no model changes. Seed data is fictional. The local database and uploaded documents are ignored by Git.
- Final verification: Release solution build succeeded with 0 errors and two `NU1900` warnings because NuGet vulnerability metadata could not be fetched. All 38 .NET tests passed (19 Domain, 6 Application/Infrastructure, 13 API). Angular production build succeeded. All 21 Angular specs executed successfully in Edge, but Karma reported a ChromeHeadless startup failure and returned nonzero after Edge completed the suite. This runner limitation is also in the README and AI journal.
- Native Edge verified the live dashboard, claims list and status filter, and claim detail against the existing local application/API. The M6 status smoke check restored the selected claim to Open; its status-change activity entries remain. Persistent note/document live writes were not repeated because the seeded local database has no delete path for those artifacts; isolated API integration tests cover note creation and document upload/download using a temporary database and document directory. Browser console inspection was unavailable through the accessible UI surface.
- The first Debug build could not replace assemblies held open by the already-running local API. The API process was left running; the complete Release build succeeded using separate Release outputs.
- No architecture or API contract redesign was needed. M7 corrected stale README and architecture status, and documented the observed test-runner and live verification limits. No dependencies were added for M7.
