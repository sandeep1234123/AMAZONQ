# Architecture Diagram

Genus Pulse is a browser-based operations application for meter installation, inventory, synchronization, and user access management. Its React frontend communicates with a layered ASP.NET Core API backed by PostgreSQL.

## Application Architecture

<!-- mermaid-checked: no \n, no em-dash/en-dash, no {} in labels, subgraphs are id["label"], arrows are -->|"label"|, all subgraphs closed by end, ids unique -->
```mermaid
flowchart TD
    subgraph ClientLayer["Client Layer"]
        Browser["Web browser"]
    end
    subgraph FrontendLayer["Frontend Layer - React"]
        Pages["Dashboard and operations pages"]
        Stores["Auth and UI state"]
        ApiClient["Axios API clients"]
    end
    subgraph ApiLayer["API Layer - ASP.NET Core 8"]
        Controllers["REST controllers"]
        Security["JWT authentication and permissions"]
        Middleware["Exception and logging middleware"]
    end
    subgraph ApplicationLayer["Application Layer"]
        Mediator["MediatR handlers and validation"]
        DomainModel["Domain and shared models"]
    end
    subgraph InfrastructureLayer["Infrastructure Layer"]
        Repositories["Dapper and Npgsql repositories"]
        Initializer["Database initializer"]
    end
    subgraph DataLayer["Data Layer"]
        PostgreSQL[("PostgreSQL - assetpulse and public")]
    end
    subgraph DownstreamLayer["Downstream Processing"]
        Workers["External sync consumers"]
    end

    Browser -->|"renders"| Pages
    Pages -->|"reads and updates"| Stores
    Pages -->|"sends authenticated requests"| ApiClient
    ApiClient -->|"JSON API requests"| Controllers
    Security -.->|"enforces configured policies"| Controllers
    Middleware -.->|"handles API errors and logs"| Controllers
    Controllers -->|"dispatches application requests"| Mediator
    Controllers -.->|"tracker reads and exports"| Repositories
    Mediator -->|"uses"| DomainModel
    Mediator -->|"calls persistence interfaces"| Repositories
    Repositories -->|"SQL queries and procedure calls"| PostgreSQL
    Initializer -->|"provisions application objects"| PostgreSQL
    PostgreSQL -.->|"exposes sync state for processing"| Workers
```

### Technology Stack Summary

| Layer | Technology | Version | Purpose |
|---|---|---:|---|
| Frontend | React, React DOM | 18.3.1 | Interactive dashboard and operations UI |
| Frontend | React Router | 7.18.5 | Client-side page routing |
| Frontend | Axios | 1.7.2 | HTTP API client with bearer-token handling |
| Frontend | Zustand | 4.5.4 | Authentication and UI state |
| Frontend tooling | Vite | 6.4.6 | Development server and production bundling |
| API | ASP.NET Core | .NET 8.0 | REST endpoints, authentication, and authorization |
| Application | MediatR | 12.4.1 | Request and command dispatch |
| Application | FluentValidation | 11.10.0 | Application validation support |
| Infrastructure | Dapper | 2.1.35 | SQL data access and row mapping |
| Infrastructure | Npgsql | 8.0.3 | PostgreSQL connectivity |
| Infrastructure | ClosedXML | 0.104.2 | XLSX export generation |
| API | Serilog and Swashbuckle | 8.0.3 and 6.7.3 | Structured logging and OpenAPI documentation |
| Data | PostgreSQL | Environment-defined | Application-owned and legacy source data |

### Data Storage & External Services

PostgreSQL is accessed through Npgsql and Dapper. The `assetpulse` schema stores application-owned users, permissions, operational records, audit records, and database routines. Existing meter and integration source tables remain in `public`; the meter tracker reporting views also read those public source tables. NSC and UBS operations update source synchronization state and write audit records. This codebase does not directly invoke WFM or UBS delivery services or include their workers; downstream processing is outside the application boundary.

### Key Architectural Decisions

- The .NET solution separates API, application handlers, domain models, shared contracts, and infrastructure into projects; most business operations use MediatR and repository interfaces.
- PostgreSQL access uses explicit SQL through Dapper rather than an ORM. The consolidated scripts in `database/` provision application routines and reporting objects while preserving the existing source-table schemas.
- Login exposes an allowlisted project/environment choice. The API binds the selected profile ID to the JWT and resolves its server-side connection strings per request; the browser never receives connection strings, and profile switching is not process-global. The administrator dashboard reports redacted Default, Consumer, and MDMS connectivity for the selected profile.
- JWT claims and endpoint-level permission policies protect configured API operations, with corresponding permission checks in the React routes and controls. Policy coverage is not uniform: `MeterInstallationController` currently has class-level `[Authorize]` without an explicit `metertracker:read` policy.

## Component Relationships

<!-- mermaid-checked: no \n, no em-dash/en-dash, no {} in labels, subgraphs are id["label"], arrows are -->|"label"|, all subgraphs closed by end, ids unique -->
```mermaid
flowchart LR
    subgraph cPresentation["Presentation"]
        cPages["Dashboard and tracker pages"]
        cActions["Inventory and resync pages"]
        cApiClient["Axios clients and auth store"]
    end
    subgraph cApi["API"]
        cControllers["Controllers"]
        cAuth["JWT and permission policies"]
        cErrors["Exception middleware"]
    end
    subgraph cApplication["Application"]
        cHandlers["MediatR handlers"]
        cRules["Input and business rules"]
        cModels["DTOs and shared models"]
    end
    subgraph cInfrastructure["Infrastructure"]
        cRepos["Dapper repositories"]
        cInit["Database initializer"]
    end
    subgraph cPersistence["Persistence"]
        cPostgreSQL[("PostgreSQL")]
    end

    cPages -->|"displays data and actions"| cApiClient
    cActions -->|"submits operations"| cApiClient
    cApiClient -->|"authenticated HTTP"| cControllers
    cAuth -.->|"authorizes"| cControllers
    cErrors -.->|"translates unhandled errors"| cControllers
    cControllers -->|"dispatches commands and queries"| cHandlers
    cControllers -.->|"tracker read and export calls"| cRepos
    cHandlers -->|"validates and applies"| cRules
    cHandlers -->|"returns"| cModels
    cHandlers -->|"uses repository contracts"| cRepos
    cRepos -->|"queries and updates"| cPostgreSQL
    cInit -->|"creates application objects"| cPostgreSQL
```

### Component Inventory

| Component | Layer | Type | Responsibility |
|---|---|---|---|
| Dashboard and operations pages | Frontend | React pages | Display metrics and provide meter, inventory, and synchronization workflows |
| Axios clients and auth store | Frontend | HTTP client and state store | Attach JWTs, call API routes, and manage client authentication state |
| Controllers | API | ASP.NET Core controllers | Enforce endpoint policies and map HTTP requests to application actions |
| JWT and permission policies | API | Authentication and authorization | Validate tokens and require operation-specific permissions |
| Exception middleware | API | Middleware | Log unhandled errors and return normalized API error responses |
| MediatR handlers | Application | Query and command handlers | Coordinate validation, business decisions, and repository calls |
| Input and business rules | Application | Validation logic | Normalize and constrain operation inputs and determine eligibility |
| DTOs and shared models | Application and shared kernel | Contracts and models | Carry requests, results, errors, and domain concepts between layers |
| Dapper repositories | Infrastructure | Persistence adapters | Execute parameterized PostgreSQL queries and invoke routines |
| Database initializer | Infrastructure | Startup service | Initialize application-owned database objects and bootstrap configured users |
| PostgreSQL | Data | Relational database | Persist application records, audit history, and existing source data |
