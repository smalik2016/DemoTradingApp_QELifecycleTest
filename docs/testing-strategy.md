# Testing Strategy

## Test pyramid

1. **Unit tests:** order state machine, limit calculations, fill accounting, position netting, validation, and audit payload rules. These are the fastest and largest test group.
2. **Integration tests:** API plus SQL Server persistence; verify transactions, migrations, constraints, audit consistency, idempotency, and health/readiness behavior.
3. **API contract tests:** exercise REST request validation, response schemas, error mapping, and representative lifecycle flows.
4. **Browser end-to-end tests:** a small set of high-value user journeys, including submit/amend/cancel and partial/full fill with position/audit visibility.
5. **Exploratory testing:** risk-led, session-based charters against a running build. It supplements deterministic checks and does not modify source or data.

## Required business rule coverage

- Valid order accepted; malformed, nonpositive, disabled-instrument, and over-limit orders rejected.
- Amend open and partially filled orders; reject terminal-state amendments and total quantity below filled quantity.
- Cancel open and partially filled orders; reject duplicate cancellation.
- Partial and full fills; reject zero, negative, excessive, and duplicate fill requests.
- Position netting through long, reduction, flat, and reversal sequences.
- Accepted and rejected actions produce correctly correlated audit events.
- Fill, order, position, and audit updates are atomic on persistence failure.

## Exploratory charter format

Each charter records:

- **Mission:** behavior or risk area to explore.
- **Build/environment:** revision, deployment, configuration, and seeded data.
- **Timebox and data:** bounded session length and accounts/instruments used.
- **Risks and questions:** business impact and hypotheses.
- **Actions:** concise exploration notes and timestamps.
- **Evidence:** UI state, sanitized API request/response, read-only database observations, and correlated logs.
- **Outcome:** passed observations, anomalies, reproducibility, and follow-up recommendation.

The exploratory agent must use a dedicated demo environment, avoid real credentials, avoid mutations beyond intended demo trading actions, and use only read-only database/log tools. Any state reset must be performed by an authorized environment owner, not the exploratory agent.

## Evidence and defect quality

Evidence should identify application version, UTC time, correlation ID, and sanitized artifacts. Do not attach secrets, tokens, or unnecessary personal data. A defect is filed only after expected behavior is linked to a requirement/business rule and reproduction is sufficiently stable; uncertain hypotheses remain labeled as unconfirmed findings.

## Local validation stages

- Static/build checks for frontend and backend.
- Unit test suite.
- Database migration and API integration checks in a disposable local SQL Server instance.
- Browser smoke journeys against the composed stack.
- Exploratory charters on a seeded demo account, followed by evidence review.

Commands and exact expected results will be added to the README as implementation choices are made. Dependency installation and Docker permission changes are approval-gated.
