
# ProtectYou Insurance Claims Workbench

A fictional insurance claims management application built for a full-stack take-home assessment. It provides an interface for insurance adjusters to review claims, monitor workloads, update claim statuses, add notes, track claim activity, and manage supporting documents.

## Technology Stack

| Layer | Technology |
|---|---|
| Backend | .NET 8, ASP.NET Core Web API |
| Frontend | Angular 18, Angular Material |
| ORM | Entity Framework Core 8 |
| Database | SQLite |
| Backend Testing | xUnit |
| Frontend Testing | Angular / Karma |
| API Documentation | Swagger / OpenAPI |

## Architecture and Project Structure

The application follows **Clean Architecture principles** and is structured as a modular monolith. The backend separates HTTP handling, application use cases, domain rules, and infrastructure concerns into independent projects.

### High-Level Architecture

```text
Angular 18 + Angular Material
            |
            | HTTP / JSON
            v
ASP.NET Core Web API (.NET 8)
            |
            v
Application Layer
(Services, Interfaces, DTOs)
            |
            v
Domain Layer
(Entities, Value Objects, Business Rules)

Infrastructure Layer
(EF Core, SQLite, Repositories, File Storage)
            |
            v
SQLite Database + Local Document Storage
```

The Application layer defines abstractions for persistence and external services. The Infrastructure layer implements these abstractions, keeping business logic independent of database and storage technologies.

### Backend Project Responsibilities

| Project | Responsibility | Main Components |
|---|---|---|
| ProtectYou.Claims.Api | Handles HTTP requests and responses | Controllers, middleware, DI, Swagger, CORS |
| ProtectYou.Claims.Application | Application use cases and orchestration | Services, interfaces, DTOs, request/response contracts |
| ProtectYou.Claims.Domain | Core business model and rules | Entities, value objects, claim lifecycle rules |
| ProtectYou.Claims.Infrastructure | Data access and infrastructure implementations | DbContext, EF Core, repositories, migrations, local file storage |

### Understanding Each Layer

**1. API Layer – ProtectYou.Claims.Api**

The entry point for frontend requests.

- Receives HTTP requests through controllers.
- Uses dependency injection to resolve application services.
- Returns appropriate HTTP status codes and JSON responses.
- Handles cross-cutting concerns through middleware, including request logging and exception handling.

**2. Application Layer – ProtectYou.Claims.Application**

Coordinates the application's use cases.

- Contains application services and interfaces.
- Defines DTOs for communication between application and API layers.
- Coordinates claim retrieval, status updates, note creation, and document operations.
- Uses abstractions for persistence and file storage rather than depending directly on infrastructure implementations.

**3. Domain Layer – ProtectYou.Claims.Domain**

Contains the core business model and rules.

- Includes Claim, Claimant, Policy, ClaimNote, ClaimActivity, and ClaimDocument entities.
- Encapsulates claim lifecycle and status transition rules.
- Contains value objects and domain-level validation.
- Remains independent of ASP.NET Core and EF Core.

**4. Infrastructure Layer – ProtectYou.Claims.Infrastructure**

Implements technical infrastructure.

- Uses Entity Framework Core for database operations.
- Contains the application DbContext and entity configurations.
- Implements persistence and repository abstractions.
- Contains database migrations and local document storage.
- Uses SQLite for local persistence.

### Request Flow

For example, when Angular requests the claims list:

1. Angular calls the claims API using HttpClient.
2. `ClaimsController` receives the HTTP request.
3. The controller invokes the appropriate application service.
4. The application service coordinates the use case and repository abstraction.
5. Infrastructure uses EF Core to query SQLite.
6. The application layer returns the result as a DTO.
7. The API serializes the DTO into JSON and returns it to Angular.

### Frontend Structure

The Angular application is organized by responsibility and feature:

- **Core:** API services and shared application infrastructure.
- **Features/Dashboard:** Dashboard metrics and exposure summaries.
- **Features/Claims:** Claims register, claim details, status updates, notes, and documents.
- **Shared:** Reusable UI components and formatting utilities.

Angular services communicate with the backend through typed HTTP contracts. The frontend does not access the database directly.

### Test Projects

| Test Project | Coverage |
|---|---|
| ProtectYou.Claims.Domain.Tests | Domain entities, lifecycle rules, and business invariants |
| ProtectYou.Claims.Application.Tests | Application use cases and validation |
| ProtectYou.Claims.Api.Tests | API integration tests and HTTP behaviour |

## Running the Application Locally

### Prerequisites

- .NET SDK compatible with the repository's `global.json`.
- Node.js 20 and npm 10.
- Git.
- Microsoft Edge or Google Chrome.

### 1. Restore Dependencies

Run from the repository root:

```powershell
dotnet tool restore
dotnet restore ProtectYou.Claims.sln
npm ci --prefix src/frontend/claims-workbench
```

### 2. Initialize the Database

```powershell
dotnet tool run dotnet-ef database update `
  --project src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj `
  --startup-project src/backend/ProtectYou.Claims.Infrastructure/ProtectYou.Claims.Infrastructure.csproj
```

This creates the local SQLite database and seeds four fictional claims.

### 3. Start the Backend

```powershell
dotnet run --project src/backend/ProtectYou.Claims.Api/ProtectYou.Claims.Api.csproj --launch-profile http
```

- API: http://localhost:5267
- Swagger: http://localhost:5267/swagger

### 4. Start the Frontend

Open another terminal:

```powershell
npm start --prefix src/frontend/claims-workbench
```

Open the application:

http://localhost:4200

## API Overview

All API endpoints use the `/api/v1` prefix.

| Method | Endpoint | Description |
|---|---|---|
| GET | `/dashboard` | Retrieve dashboard metrics |
| GET | `/claims` | Search, filter and paginate claims |
| GET | `/claims/{claimId}` | Retrieve claim details |
| PATCH | `/claims/{claimId}/status` | Update claim status |
| POST | `/claims/{claimId}/notes` | Add a claim note |
| GET | `/claims/{claimId}/activity` | Retrieve claim activity |
| POST | `/claims/{claimId}/documents` | Upload a document |
| GET | `/claims/{claimId}/documents/{documentId}` | Download a document |

The complete API contract is available through Swagger.

## Architectural Benefits

- **Separation of concerns:** Each project has a clearly defined responsibility.
- **Maintainability:** Business rules are separated from HTTP and database implementation details.
- **Testability:** Domain and application behaviour can be tested independently.
- **Dependency management:** Infrastructure implements abstractions owned by the application layer.
- **Extensibility:** The modular structure allows future capabilities, such as market-specific rules and external partner integrations, to be introduced without tightly coupling them to existing workflows.

## Assumptions and Limitations

- Claimant, policy, adjuster, and claim records are fictional.
- The demo lifecycle supports Open → InReview, InReview → Open, and InReview → Closed. Closed is terminal.
- Exposure is grouped by currency without conversion.
- Documents are stored locally, with a maximum upload size of 10 MiB.
- Authentication, authorization, and malware scanning are not implemented.
- Production cloud storage, payment processing, and external partner integrations are outside the assessment scope.

These are demonstration assumptions and are not representations of actual Chubb business processes.
