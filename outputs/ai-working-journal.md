# AI Working Journal — ProtectYou Claims Workbench

**Status:** Initial entry. This journal records events that have happened; later entries must be added as the work proceeds.

## 2026-12-29 — Environment inspection and architecture proposal

**Human direction:** Build a take-home Claims Workbench for Chubb using ASP.NET Core Web API on .NET 8, Clean Architecture / Modular Monolith, Angular, Angular Material, SQLite with EF Core, xUnit, Swagger, and Git. Start with environment inspection and an architecture proposal only. Do not implement the application until the human approves. Do not invent business requirements.

**Brief read:** Read `CECI THA - FullStack Developer (Claims).docx`. It says the problem is deliberately underspecified, the candidate owns scope/API/data/UI decisions, the AI Working Journal is mandatory, the target is 2–3 hours with a 5-hour hard cap, and the deliverables include a locally runnable app, meaningful Git history, journal, README, and walkthrough. The document's guiding questions are prompts, not requirements. The brief allows .NET or Java and leaves frontend/database choices open; the human's requested stack narrows those choices.

**Environment observations:** .NET SDK 6.0.423 and 8.0.302; Node v20.15.0; npm 10.7.0; Angular CLI 18.0.7; Git 2.45.2.windows.1. The CLI is installed, but there is no existing Angular project or app dependency set in this workspace. The workspace is not currently a Git repository. No project-level EF Core, xUnit, or Angular Material dependencies are present because no application projects exist yet. A Python command was unavailable through the Windows app execution alias; Python is not required for the selected application stack.

**AI work in this entry:** Inspected the environment, extracted the assessment brief, and drafted the architecture proposal. Proposed a modular monolith, domain/application/infrastructure/API boundaries, an initial claims data model and API sketch, Angular workflow/state handling, and trade-offs. Identified unresolved business assumptions around status lifecycle/permissions, real document storage, and currency/exposure aggregation.

**Human/AI disagreement or override:** None recorded in this interaction. No human review or approval has occurred yet. Do not represent the AI's proposal as an agreed decision.

**Decision state:** Proposal only. Implementation is waiting for human approval. The unresolved items in `architecture.md` remain assumptions/questions, not requirements.

**Reflection:** The brief explicitly rewards critical AI use, so a journal entry should capture actual challenges and corrections as they occur. Do not manufacture an AI error, disagreement, override, or outcome to make this initial record look stronger. When implementation begins, append dated entries describing the prompt/context, AI suggestion, human challenge or decision, outcome, and reason.

## 2026-12-29 — Human review and revised implementation plan

**Human direction:** The human reviewed the architecture and approved it in principle, then refined the plan: retain modular monolith/Clean Architecture; implement actual local document upload/download with SQLite metadata; define a minimal lifecycle explicitly as a demo assumption; calculate exposure from claim data grouped by currency; focus on the adjuster workflow; favor end-to-end delivery over abstractions; keep frontend/backend contracts aligned; make meaningful milestone commits; continue this journal. They requested a revised plan and explicitly said to wait for approval before creating application code.

**Environment check:** Confirmed the installed .NET template list includes .NET 8 class library, Web API, xUnit, solution and global.json templates. Confirmed Angular CLI 18 supports `ng new` with noninteractive routing/strict/style options and `ng add @angular/material@18`. No project files or application code were created.

**AI suggestions in the revised plan:** Keep document bytes in a generated-key local file store and metadata in SQLite; use temporary-write/move plus cleanup compensation if metadata persistence fails; group claim liability values by currency without conversion; use typed OpenAPI DTOs and Problem Details; keep state local in Angular; cover the use cases with domain/application/API tests. Suggested demo lifecycle `Open → InReview`, `InReview → Open/Closed`, with `Closed` terminal, plus a 10 MiB technical upload bound.

**Human decisions/overrides:** Human explicitly directed actual local upload/download, grouped exposure, and a documented minimal lifecycle. The exact lifecycle values/transitions, upload size bound, and the assumption to sum all seeded claims without excluding closed claims are AI-proposed demo/technical choices, not independently specified business requirements. They are labeled as assumptions in the plan for review. No override or disagreement has occurred yet.

**Decision state:** Architecture approved in principle. Revised implementation plan is awaiting human approval. No application code, project scaffolding, package installation, Git initialization, or feature implementation has begun. After approval, execute in milestones, commit each logical milestone, and append only actual interactions and outcomes.

## 2026-12-29 — Milestone 1: project scaffolding

**Human authorization:** The human approved the revised plan and authorized Milestone 1 only: initialize Git, preserve the architecture/journal, scaffold the exact stack, restore dependencies, verify solution build and Angular install/run, update this journal, and commit. They instructed that no business features be implemented and that work stop after this milestone for review.

**Work performed:**
- Initialized Git on branch `main` and preserved both existing documents in `outputs/`.
- Pinned the SDK with `global.json` to .NET SDK 8.0.302.
- Created `ProtectYou.Claims.sln`; class libraries for Domain, Application, and Infrastructure; an ASP.NET Core Web API; three xUnit test projects; and the planned project references.
- Added EF Core SQLite and Design packages 8.0.34, ASP.NET Core MVC Testing 8.0.34, and local `dotnet-ef` 8.0.34.
- Created an Angular 18 standalone workspace with routing, strict checks, SCSS, and Angular Material.
- Removed the generated WeatherForecast sample API files so the API remains a clean scaffold. No claim entities, routes, or business behavior were added.
- Added the root README with local restore/build/run instructions and a scaffold-only status.

**Commands executed:** `git init -b main`; .NET `dotnet new globaljson`, `dotnet new sln`, `dotnet new gitignore`, `dotnet new classlib`, `dotnet new webapi --use-controllers`, `dotnet new xunit`, `dotnet sln add`, `dotnet add reference`, `dotnet add package`, `dotnet new tool-manifest`, and `dotnet tool install dotnet-ef`; Angular `ng new ... --routing --style=scss --strict --skip-git --defaults`, `npm install`, and `ng add @angular/material@18 ... --skip-confirmation`. Added a README and ignored task-local `work/` scratch files.

**Actual decisions and adjustments:**
- Git metadata and the .NET/NuGet user caches were blocked by the sandbox at first. The human had already authorized Git and dependency setup; a narrow permission request was needed for `.git` and CLI cache paths. NuGet continued to fail in its default cache, so dependencies were restored using a workspace-local package and HTTP cache. Restore of a project with project references failed during MSBuild graph traversal in this environment; project package graphs were restored individually with references temporarily removed, then the original references were reinstated. This was verified by a complete solution build with `--no-restore -m:1`.
- The approved `8.0.*` package command could not complete its compatibility restore in this environment. Queried NuGet and pinned the current .NET 8 package patch found, 8.0.34, then added packages without immediate restore and performed the isolated restores described above.
- Angular `ng add --defaults` stopped because this shell has no terminal for confirmation. Retried with Angular CLI's documented `--skip-confirmation` option; Material installation completed.
- Global Angular CLI is 18.0.7. The generated package ranges resolved workspace packages to Angular Core/Material/CDK 18.2.14 and CLI/devkit 18.2.21. This remains Angular 18 and is locked by `package-lock.json`.
- The first parallel solution build was canceled by the environment with MSB5021. Serial `-m:1` completed successfully; no source change was required.

**Verification outcomes:**
- All seven .NET projects restored package dependencies individually; `dotnet build ProtectYou.Claims.sln --no-restore -m:1 --verbosity minimal` succeeded with 0 warnings and 0 errors.
- `npm install` completed and added 954 packages. npm reported 70 audit findings (6 low, 34 moderate, 26 high, 4 critical). No automatic audit fix or broad dependency upgrade was run during scaffolding; this needs review before treating the generated dependency tree as production-ready.
- `npm run build` succeeded; initial production bundle was 317.16 kB raw / 76.47 kB estimated transfer.
- `npm start -- --host 127.0.0.1 --port 4201` launched the Angular development server; an HTTP GET to `http://127.0.0.1:4201/` returned 200 and the server was stopped afterward.

**Human/AI disagreement or override:** The human's requested scope was followed. No business features were added. The build/cache workarounds and package pinning were implementation adjustments to the environment, not business decisions. No disagreement or override occurred.

**Milestone state:** Milestone 1 only. The scaffold and docs are committed; do not begin Milestone 2 until the human reviews and approves this result.

## 2026-12-29 — Milestone 2: claim domain and rules

**Human authorization:** The human reviewed and approved Milestone 1, then authorized Milestone 2 only: implement domain entities/value objects, the lifecycle and exposure rules already documented in `architecture.md`, and domain tests; run relevant tests and the full .NET build; commit and stop for review. Browser preview investigation and Milestone 3 were explicitly out of scope.

**AI suggestions and implementation:** Implemented `Claim` as the aggregate root owning status and optimistic-concurrency version, `LiabilityExposure` and `CurrencyCode` as value objects, and small claimant, policy, note, activity, and document metadata entities. A claim starts `Open`; only `Open → InReview`, `InReview → Open`, and `InReview → Closed` are accepted. `Closed` is terminal; same-status requests and undefined enum values are rejected. A successful transition increments the version. Exposure accepts zero or positive decimal amounts and a recognized three-letter ISO currency code, canonicalized to uppercase; currency remains attached to the amount so later aggregation can group by code and avoid cross-currency addition. No exchange conversion was introduced. Document metadata uses a generated storage key and retains the architecture's 10 MiB technical bound; actual file storage belongs to a later milestone.

**Human/AI decisions and scope:** The human approved use of the architecture's demo lifecycle and requested liability validation/currency handling. The implementation did not add permissions, transition gates, claim status side effects, aggregation policy, or seed data. No fictional seed is needed in the domain milestone. Currency recognition uses the .NET platform's `RegionInfo` ISO currency data; this is a local validation source, not an external authoritative or updateable currency catalog. No disagreement or override occurred.

**Verification outcomes:** `dotnet test tests/ProtectYou.Claims.Domain.Tests/ProtectYou.Claims.Domain.Tests.csproj --no-restore -m:1 --verbosity minimal` passed: 19 passed, 0 failed, 0 skipped. `dotnet build ProtectYou.Claims.sln --no-restore -m:1 --verbosity minimal` succeeded with 0 warnings and 0 errors. The serial build was used consistently with the successful Milestone 1 workaround. No browser or network probes were run.

**Milestone state:** Milestone 2 implementation and verification are complete and ready for human review. The milestone commit records the domain files and this journal update. Do not begin Milestone 3 until the human approves.

## 2026-12-29 — Milestone 3: Application, persistence, and local documents

**Human authorization:** The human approved Milestone 2 and explicitly authorized Milestone 3 only. They requested Application service contracts/DTOs/validation, EF Core SQLite persistence and migration, fictional mixed-status/type/currency records, local document storage, focused automated tests, README setup instructions, and a milestone commit. API controllers/endpoints, preview troubleshooting, and Milestone 4 remain out of scope.

**AI assistance and classes implemented:** Added Application ports and typed contracts for claim search/detail, dashboard, status changes, notes/activity, and document upload/download. Added query, dashboard, status, notes/activity, and document use-case services with validation and application-level not-found, validation, conflict, concurrency, and missing-file exceptions. Infrastructure now has `ClaimsDbContext`, per-entity EF configurations, a focused `ClaimsRepository`, DI registration, a design-time factory, and `LocalClaimDocumentStorage`. Claim, claimant, policy, note, activity, and document entities are persisted with explicit relationships. Liability amount and currency code are nested owned values on Claim. `Claim.Version` is configured as an EF concurrency token; stale write failures are translated to an Application concurrency exception. SQLite stores UTC timestamps as ticks because its provider cannot order native DateTimeOffset mappings.

**Seed and local file decisions:** The initial migration is `20261229135712_InitialClaimsSchema`. It creates all six tables, indexes, foreign keys and a 10 MiB document size check, then inserts four fictional claim scenarios across Motor/Property, Open/InReview/Closed, and USD/INR/EUR. Dashboard exposure sums rows only within the same currency. No conversion is performed. Local document bytes use a generated GUID storage key and live in `App_Data/documents`; SQLite holds metadata. Storage verifies the actual streamed length against both the declared length and the 10 MiB limit, and removes partial files after write errors. `App_Data` and SQLite sidecar files are ignored by Git.

**Corrections discovered during implementation:** EF initially could not materialize get-only supporting entities, so private parameterless constructors/private setters were added for EF while public constructors retain their validation. The first persistence tests exposed SQLite's inability to order DateTimeOffset values and a Windows test file-lock issue; UTC tick converters and a narrower test stream lifetime fixed both. The first seed approach lived in a seeder that required an API startup hook; the human asked for a locally creatable database, so seed rows were moved into the initial migration. This makes `dotnet ef database update` create a usable fictional database without needing an API endpoint or startup wiring. The first EF command using API as startup required EF Design in the API; instead of adding an unnecessary API package, the existing Infrastructure design-time factory is used with Infrastructure as the EF startup project.

**Restore/build environment:** The NuGet restore graph failed while traversing project references in this environment. For the test project's dependency restore, project-reference entries in the test, Application, and Infrastructure project files were temporarily removed, packages restored from the workspace cache, and the exact project files restored immediately afterward. No project-reference edits were retained from that workaround. No external package upgrades were made. NuGet emitted `NU1900` because the vulnerability service index could not be reached; cached packages were usable.

**Verification outcomes:** `dotnet tool run dotnet-ef database update --project src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj --startup-project src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj --no-build` succeeded and created the database at the repository-level `App_Data/claims.db`. `dotnet test ProtectYou.Claims.sln --no-restore -m:1 --verbosity minimal` passed all 26 tests: 19 Domain, 6 Application/Infrastructure, and 1 existing API scaffold test. `dotnet build ProtectYou.Claims.sln --no-restore -m:1 --verbosity minimal` succeeded with 0 errors and one NU1900 warning from unavailable vulnerability metadata. Tests cover migration/seed persistence, claimant/policy foreign keys, repository filtering/detail, concurrency conflict, per-currency grouping, document write/read/missing/length errors, and paging validation.

**Human/AI decisions:** The human's approved stack, architecture, no-conversion rule, fictional-data boundary, document-size limit, and milestone boundaries were followed. No API controllers, endpoints, cloud storage, authentication, malware scanning, or unrelated refactoring were added. No disagreement or override occurred; the SQLite timestamp representation and migration-based seed placement are implementation corrections, not new business rules.

**Contract review correction:** During final review, actor display names were removed from the note/document request DTOs and kept as separate service arguments, matching the approved HTTP request shapes (`{ body }` for notes and file metadata derived from the multipart file). Paging now rejects unsupported enum filters and skip offsets outside the EF/SQLite integer range. No new HTTP fields were introduced.

**Milestone state:** Milestone 3 implementation and verification are complete and ready for human review. Only Milestone 3 files should be committed. Stop here; do not begin Milestone 4 until the human approves.

## 2026-12-29 — Milestone 4: versioned HTTP API

**Human authorization:** The human approved Milestone 3 and explicitly authorized Milestone 4 only: configure the existing API with DI, local migration, Swagger and `/api/v1`; expose the agreed workbench endpoints; return Problem Details; add isolated HTTP integration tests; update README; and create one local milestone commit. Angular implementation, preview troubleshooting, and Milestone 5 remain out of scope.

**AI assistance and implementation:** Added thin dashboard/claims controllers for dashboard, filtered/paged claim list, claim detail, status update, notes, activity, and multipart document upload/download. The API uses camelCase JSON and string enums; file downloads use a binary `FileStreamResult`. Development startup applies pending migrations and Swagger documents `/api/v1` routes. Application exceptions are mapped centrally to Problem Details (400 validation, 404 missing resource/document, 409 concurrency or invalid lifecycle transition, 413 payload size, and generic 500 without exception text). The API adds a direct Domain project reference because route query binding uses the Domain status/type enums; this keeps the shared enum contract instead of defining duplicate API enums.

**Actor and HTTP behavior decision:** The approved note body and document multipart contracts have no actor field, and this demo has no authentication. Controllers therefore attribute status, note, and document activity to the claim's existing assigned adjuster. README calls out this demo assumption. Lifecycle transition errors now map to Application conflict and HTTP 409; invalid/unknown enum input remains 400. A distinct Application payload-size exception maps over-limit uploads to HTTP 413.

**Corrections from integration testing:** The first API test pass showed lowercase search terms did not match uppercase text with SQLite's prior `Contains` translation. Search now uses escaped `LIKE` patterns, which are case-insensitive for the ASCII demo data. Swagger is available in Development and the isolated Testing environment so its OpenAPI document can be integration-tested. The initial API test project build lacked direct EF/Infrastructure references needed to replace the test database; those were added only to the test project. `dotnet restore` succeeded serially with `-m:1`, matching this environment's MSBuild graph limitation. Tests use a unique shared in-memory SQLite connection and a per-test temporary document root; they do not use or mutate `App_Data/claims.db`.

**Verification outcomes:** `dotnet test ProtectYou.Claims.sln --no-restore -m:1 --logger 'console;verbosity=minimal' --verbosity quiet` passed all 36 tests: 19 Domain, 6 Application/Infrastructure, and 11 API tests. API coverage includes dashboard, query filters/search/paging, detail/not-found, status success/invalid/stale conflicts, notes/activity, document upload/download/missing/invalid/oversize, Swagger, and generic 500 response redaction. `dotnet build ProtectYou.Claims.sln --no-restore -m:1 --verbosity minimal` succeeded with 0 errors and four `NU1900` warnings (NuGet vulnerability metadata unavailable in the environment). No dependency upgrades or preview troubleshooting were performed. README now documents API startup, migration, Swagger URL, endpoint contract/examples, status/error behavior, and the actor assumption.

**Human/AI decisions:** Existing Domain/Application/Infrastructure responsibilities and the approved HTTP paths/request shapes were retained. No auth, cloud storage, malware scanning, Angular features, or unrelated refactoring was added. The search translation and payload exception adjustments were made to satisfy observable HTTP behavior in tests; no new business lifecycle rules were introduced. No disagreement or override occurred.

**Milestone state:** Milestone 4 implementation and verification are complete and ready for human review. Commit only Milestone 4 changes and the journal. Stop here; do not begin Milestone 5 until the human approves.

## 2026-12-29 — Milestone 4 corrective follow-up: request logging and CORS

**Human direction:** The human's M4 review identified two missing approved instructions and explicitly authorized only a small correction: lightweight structured HTTP request logging and a named CORS policy for the Angular development origin `http://localhost:4200`. Preserve the existing M4 commit and API behavior; add focused tests, run full tests/build, update this journal, create one corrective commit, and stop before Milestone 5.

**Implementation:** Added `HttpRequestLoggingMiddleware` using built-in `ILogger`. It logs method, path, final status code, and elapsed milliseconds in structured fields. It never reads or logs request bodies or uploaded document bytes. Registered it outside exception handling so it records handled error responses too. Registered named policy `AngularDevelopment`, allowing only `http://localhost:4200` with the headers/methods needed for the API. The pipeline is request logging → exception handler → conditional Swagger → routing → CORS → HTTPS redirection → authorization → controllers. CORS is before HTTPS redirection so preflight requests receive CORS handling. No wildcard origin or credentials permission was added.

**Tests and outcomes:** Added a focused middleware test checking method/path/status/duration fields and that a sensitive request body remains unread and absent from logs. Added CORS integration checks for the allowed origin, successful PATCH preflight, and absence of an allow-origin header for `http://localhost:4300`. Full solution tests passed: 38 total (19 Domain, 6 Application/Infrastructure, 13 API), 0 failed. Full solution build succeeded with 0 errors and the same four `NU1900` warnings because NuGet vulnerability metadata is unavailable in this environment.

**Decisions/overrides:** Used a small custom middleware backed by the built-in logging abstraction because the requirement includes elapsed time and strict body exclusion. Kept the existing M4 commit unchanged and staged the change as a separate corrective commit. No other API behavior or Angular code was changed.

**Milestone state:** M4 corrective follow-up is implemented and verified, pending the human's review. Do not start Milestone 5.
