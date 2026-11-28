# Architecture

## Context and safety boundary

This proof of concept simulates trading for one demo account. It has no connectivity to brokers, exchanges, payments, or live market feeds. The matching function is a deterministic test/demo mechanism, not a production execution venue.

## Logical components

```text
Browser
  └── React + TypeScript frontend
        └── REST/JSON over HTTP
              └── ASP.NET Core Web API
                    ├── Domain and application services
                    ├── SQL Server persistence
                    └── Structured console logs

Quality tooling
  ├── Unit and API/integration automation
  ├── Playwright browser automation
  ├── Read-only API/database/log investigation tools
  └── Copilot specialist agents and supervisor workflow
```

## Technology choices

- **Frontend:** React and TypeScript, served separately from the API in development and containerized for the local stack.
- **Backend:** C# / ASP.NET Core Web API, with domain rules independent of HTTP and persistence concerns.
- **Database:** SQL Server. The current POC creates its schema from the EF Core model at startup; introduce versioned migrations before evolving or sharing a durable schema.
- **Local runtime:** Docker Compose for frontend, API, and SQL Server. Published ports bind to loopback.
- **Testing:** xUnit domain-rule tests and Playwright browser/API acceptance tests. Package versions are locked per workspace.
- **Logs:** structured JSON logs to stdout/stderr, correlation IDs propagated through requests, and a bounded in-memory log buffer exposed only in Development when explicitly enabled.

## Backend boundaries

- **Domain:** order state transitions, fill accounting, positions, limits, and audit event definitions.
- **Application:** use cases, transaction boundaries, request validation, and orchestration of domain operations.
- **Infrastructure:** EF Core SQL Server persistence and logging/configuration adapters. This initial POC uses `EnsureCreated`; it does not yet include migrations.
- **API:** versioned REST endpoints, request/response contracts, health checks, and error mapping.

## Initial API surface

Proposed endpoints (exact route and schema may be refined during implementation):

- `GET /health/live`, `GET /health/ready`
- `GET /api/v1/account`, `GET /api/v1/limits`
- `GET /api/v1/orders`, `GET /api/v1/orders/{id}`
- `POST /api/v1/orders`, `PUT /api/v1/orders/{id}`, `POST /api/v1/orders/{id}/cancel`
- `POST /api/v1/orders/{id}/fills` (demo-only controlled fill simulation)
- `GET /api/v1/fills`, `GET /api/v1/positions`, `GET /api/v1/audit`
- `GET /api/v1/diagnostics/logs` (Development only and disabled unless explicitly enabled)

Mutation endpoints validate state and limits in the backend. The fill endpoint exists only to demonstrate deterministic partial/full fill behavior and shall be visibly labeled as simulation-only.

## Persistence model

Initial entities: `Account`, `Instrument`, `TradingLimit`, `Order`, `Fill`, `Position`, and append-only `AuditEvent`. Monetary/quantity values use fixed precision decimal types. Timestamps use UTC. Order changes and fills must be committed consistently with their audit events.

## Security and access boundaries

- Demo-only account; no user authentication in the initial POC. UI and documentation must say this is not for real trading.
- Database credentials are runtime secrets and are not committed.
- The investigation MCP uses fixed, parameterized `SELECT` queries and a dedicated SQL login with `SELECT` grants on the seven application tables. The setup script is prepared but has not been run because creating the database principal/grants requires human approval.
- Exploratory testing receives browser and read-only API/database/log access. It receives no source-write capability, no DDL/DML credentials, and no infrastructure deployment rights.
- GitHub Issue creation is limited to reproducible, evidence-backed defects in the selected project repository; repository context must be unambiguous.
- Terraform planning may be prepared locally. Apply/provisioning remains blocked until explicit approval; teardown must identify targets and require confirmation.

## Observability

Each request receives or propagates a correlation ID. Logs include timestamp, level, message template, service, environment, correlation ID, and relevant entity identifiers. Avoid logging credentials, full sensitive payloads, or secrets. Audit records are business history and remain distinct from diagnostic logs. The log reader retains the latest 500 information-or-higher entries in process memory and is not a durable log store.

## Deployment evolution

Phase one runs locally through Docker Compose. Azure infrastructure and CI/CD artifacts may be prepared, but remain inert until separately reviewed and approved. Infrastructure costs, subscription choice, region, and network exposure must be established before provisioning.
