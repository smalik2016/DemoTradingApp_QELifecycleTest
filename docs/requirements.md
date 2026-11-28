# Business Requirements

## Purpose

Build a local proof of concept for autonomous, AI-assisted quality engineering of a simplified financial trading application. A human supervisor reviews consequential decisions. The application is a simulation and must not connect to a broker, exchange, payment service, or live market.

## Users and roles

- **Trader:** views account state and submits, amends, and cancels simulated orders.
- **Quality engineer:** executes deterministic automated checks and investigates the application through approved read-only interfaces.
- **Human supervisor:** approves scope changes, dependency installation, permission changes, cloud provisioning, and other significant decisions.
- **Specialist agents:** perform bounded development, operations, test, exploratory, and defect-management tasks under the supervisor's orchestration.

## Functional requirements

### Trading workflow

1. The system shall expose a REST API and a web frontend for a single seeded demo account.
2. A trader shall be able to submit a limit order with instrument, side, quantity, and limit price.
3. The system shall validate order fields and account trading limits before accepting an order.
4. A trader shall be able to amend an open order's quantity and/or limit price. The system shall reject amendments that would leave quantity below already-filled quantity.
5. A trader shall be able to cancel an open or partially filled order. A fully filled or already cancelled order cannot be cancelled again.
6. The simulated matching workflow shall support partial fills and completion of an order. It shall be deterministic and clearly identified as a demo/simulation.
7. The system shall show open orders, order history, fills, positions, and account limits.
8. Positions shall be derived from fills and reported by account and instrument. Opposite-side fills reduce or close a position; excess quantity opens the opposite direction.
9. The system shall retain an audit record for accepted and rejected order actions, fills, and limit decisions, with actor, timestamp, action, entity, and relevant before/after or decision details.
10. The system shall emit structured application logs with correlation identifiers and suitable severity levels. Secrets and credentials shall not be logged.

### Quality engineering

1. The repository shall include requirements, architecture, business rules, testing strategy, agent workflow, and progress documentation in Markdown.
2. Automated checks shall follow a test pyramid: domain/unit checks first, API and persistence integration checks next, and a smaller number of browser end-to-end flows last.
3. Exploratory testing shall use explicit charters and collect reproducible evidence across UI, API, database, and logs where available.
4. Exploratory and investigation access to application source shall be read-only. The exploratory agent shall not change source code or database state.
5. Defect reports shall include reproduction steps, expected and actual results, business impact, severity, and supporting evidence.
6. Agent outputs and handoffs shall be reviewable by a human and shall not silently perform external or destructive actions.

## Non-functional requirements

- Local-first operation using Docker Compose when Docker daemon access is available.
- Clear separation of frontend, API/application logic, domain rules, persistence, and test tooling.
- Safe retry behavior for state-changing API requests where practical; state transitions must be validated server-side.
- UTC timestamps in persisted records and logs; UI may render local time.
- Readiness/health endpoints shall distinguish application readiness from liveness.
- No real funds, external trading, or chargeable cloud resources.
- Configuration and secrets shall be supplied at runtime and excluded from source control.

## Out of scope

- Real brokerage or exchange integration, market data, investment advice, real-money execution, authentication/authorization for multiple real users, regulatory compliance certification, high availability, and production-grade risk management.
- Cloud resource creation before explicit human approval.
- Automatically filing issues or modifying external repositories unless the supervisor explicitly authorizes that run and the configured GitHub connection has access.

## Acceptance criteria

- A local operator can start the complete stack with documented commands once Docker access and dependencies are available.
- The UI and API can demonstrate submit, amend, cancel, partial fill, full fill, position update, limit rejection, and audit inspection.
- Domain/API/persistence/browser checks exercise the core business rules, with clear setup and teardown.
- Agent definitions describe scope, tools, permissions, inputs, outputs, and escalation points; supervisor instructions describe delegation and review.
- Exploratory investigation uses read-only interfaces and produces evidence-backed findings.
- Cloud artifacts are prepared but do not provision resources unless explicitly approved.
- `PROGRESS.md` records phase status, decisions, limitations, and blockers.
