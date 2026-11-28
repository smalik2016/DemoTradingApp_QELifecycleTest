# Demo Trading Copilot Instructions

## Project boundary

- This is a local, simulation-only trading POC. Never connect it to a broker, exchange, payment provider, or real market.
- Keep generated UI copy explicit that trades are simulated and no real funds are involved.
- Follow `docs/requirements.md`, `docs/business-rules.md`, and `docs/architecture.md` as the acceptance baseline.
- Keep business audit events separate from diagnostic logs. Preserve an audit event for accepted and rejected decisions.
- Keep database investigation read-only and use the dedicated `trading_reader` MCP connection.
- Exploratory Testing must not receive source-edit, shell, database-write, or infrastructure-deployment tools.

## Change and approval boundaries

- Ask the human before installing external dependencies not already approved for this project, changing host permissions, creating new database principals/permissions, applying cloud infrastructure, or running destructive cleanup.
- Terraform may be formatted and planned locally. Do not apply it, create billable resources, or change cloud access without explicit approval.
- Do not remove Docker volumes or reset seeded/persistent data unless the human approves that destructive action.
- The approved Defect Management workflow may create a GitHub issue only for a reproduced, evidence-backed defect in the selected project repository. If the repository target is missing or ambiguous, return a report instead of posting elsewhere.
- Do not expose local credentials in files, command output, logs, screenshots, or issue bodies. `.env` is ignored; commit only `.env.example`.

## Agent workflow

- The Supervisor decomposes work and delegates to DevOps, Test Automation, Exploratory Testing, and Defect Management using Copilot's native `agent` tool when available.
- Keep work sequential across approval gates. Ask the human when an action requires approval; do not let another agent perform the gated action on your behalf.
- Test Automation owns deterministic tests. Exploratory Testing independently explores the running local build and reports findings without changing source.
- Defect Management accepts only reproducible findings with expected/actual behavior, impact, severity, steps, and sanitized evidence.
- Update `PROGRESS.md` at the end of each implementation/validation phase.
