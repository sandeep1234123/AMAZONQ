# Genus Pulse - Implemented Design Patterns and Mechanisms

This inventory describes patterns evidenced by the current source tree. It
distinguishes implemented mechanisms from formal patterns that are not present.

## 1. Layered architecture and dependency inversion

The backend is divided into API, Application, Domain, Infrastructure, and
SharedKernel projects. Application use cases depend on repository interfaces
in `GenusPulse.Application.Common.Interfaces`; PostgreSQL implementations live
in Infrastructure and are registered by the API composition root.

This is Clean Architecture-inspired, but not a strict implementation: the API
references Infrastructure, and some controllers use repositories directly.
Avoid describing the system as microservices.

## 2. CQRS-style requests with MediatR

Read and write use cases are represented by distinct request types and
handlers. Examples include `SearchNscApplicationsQuery` versus
`RepushNscApplicationsCommand`, and
`SearchMeterInventoryQuery` versus `ChangeMeterInventoryCommand`.
Controllers generally dispatch these through `IMediator`.

The code shares one application and data model; it does not use separate
read/write databases, event sourcing, or an event bus. Some API functions,
including exports and health checks, use direct repository/database calls.

## 3. Repository pattern

Application-facing interfaces define persistence operations; Infrastructure
repositories encapsulate Dapper/Npgsql SQL and stored-procedure calls. This
keeps most handlers independent of PostgreSQL implementation details and
supports focused testing. Direct repository access in selected controllers is
an intentional exception visible in the current structure.

## 4. Dependency injection

`Program.cs` composes the API, MediatR, authentication/authorization,
OpenTelemetry instrumentation, and repository services. Repositories are
registered as scoped services. Schema provisioning is performed by DBA or
deployment scripts rather than a runtime initializer. Handlers receive the
interfaces they require through constructor injection.

## 5. DTO and request/response contracts

Request records and feature DTOs define API/use-case inputs and outputs, for
example `NscApplicationIdsRequest`, `NscUbsRequest`,
`MeterNumbersRequest`, and their result DTOs. This avoids returning persistence
implementation types directly from the feature handlers.

## 6. Permission-based RBAC

JWT claims include permission keys. API `[Authorize(Policy = "...")]`
attributes enforce read, execute, export, and administration capabilities.
The frontend `menuRegistry.js`, route guards, and conditional controls mirror
permissions for usability; server-side policies remain authoritative.
Policy coverage must be verified per endpoint: `MeterInstallationController`
currently uses class-level `[Authorize]` without an explicit
`metertracker:read` policy.

## 7. Transaction boundary with audit

Inventory changes, UBS repush updates, and their success audit records are
committed within database transactions. Inventory delegates its business
changes to `assetpulse.sp_change_meters_to_inventory`; UBS repush captures
before-state and writes audit rows in the same transaction. NSC WFM updates and
its audit inserts are also transactional. Inventory and UBS attempt failure
audit persistence after a rollback; the NSC WFM path does not currently write
equivalent failure-audit rows.

There is no shared `IUnitOfWork` abstraction. Transaction boundaries are
implemented in the repositories/stored procedure, so describe this as
transactional repository behavior rather than claiming a formal Unit of Work
pattern.

## 8. Parameterized SQL and constrained search strategy

Dapper commands bind values as parameters. UBS consumer and meter searches use
separate predefined SQL statements chosen by `NscUbsSearchType`; user input is
not used as a SQL identifier. NSC WFM and inventory filters also bind
collections as parameters.

## 9. Central exception middleware

`ExceptionMiddleware` logs unhandled exceptions and maps known validation,
not-found, authentication, database-unavailable, and timeout conditions to
structured API responses. Unexpected errors return a generic server response.

## 10. Metadata-driven frontend navigation

`menuRegistry.js` centralizes menu metadata and required permissions. The
layout filters visible navigation, while route guards check permission before
rendering protected pages. These frontend checks do not replace backend
authorization.

## Patterns not established by this source

- A formal Unit of Work abstraction shared across repositories
- Saga orchestration, event sourcing, or a message-broker architecture
- Outbox pattern or proven WFM/UBS delivery worker
- Factory, Decorator, or Adapter pattern as a general application mechanism
- Independently deployed microservices

## Representative flow

```text
React page -> Axios client (JWT) -> authorized API controller
-> MediatR request/handler -> repository interface
-> Dapper/Npgsql -> PostgreSQL
                                   -> transactional audit (write flows)
```

Some endpoints use a direct controller-to-repository/database path; see the
[HLD](../HLD/GenusPulse_HLD.md) for the as-built exceptions and feature flows.
