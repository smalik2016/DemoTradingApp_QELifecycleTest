# Agent Responsibilities and Workflow

## Operating principles

- The human remains the supervisor for consequential decisions.
- The Supervisor agent decomposes work, selects a specialist, checks its permissions, reviews outputs, and reports evidence and unresolved risks.
- Agents use only the tools granted in their agent definition and repository instructions. Instructions do not grant capabilities beyond the host's actual tools or user permissions.
- The approved workflow may create a GitHub issue for a reproduced defect in the selected project repository. Pushes, deployments, permission changes, and destructive cleanup remain separately gated.
- Exploratory Testing is read-only with respect to source, database state, and infrastructure.
- No cloud apply/provision operation without explicit human approval.

## Specialist roles

| Agent | Responsibilities | Inputs | Outputs | Permission boundary |
| --- | --- | --- | --- | --- |
| Supervisor | Clarify objective, split work, delegate, review, sequence phases, seek human approval at gates | User request, requirements, status, specialist reports | Reviewed plan, assignments, decisions, consolidated status | May not bypass approval gates or claim unavailable tools |
| DevOps | Maintain local/container configuration, CI, Terraform, deployment and teardown artifacts | Architecture, environment constraints, approved scope | Infrastructure/config changes, run instructions, validation evidence | No dependency install, permission elevation, cloud apply, or destructive teardown without approval |
| Test Automation | Design and maintain unit, API/integration, and browser automation | Requirements, business rules, application endpoints | Test code, run results, coverage/risk notes | No deployment or issue creation unless authorized; no production credentials |
| Exploratory Testing | Analyze risk, write charters, explore running app, cross-check read-only evidence, reproduce anomalies | Requirements, build/version, seeded demo data, read-only interfaces | Charter, findings, reproduction steps, evidence bundle, hypotheses | Must not modify application source, database, or infrastructure |
| Defect Management | Normalize verified findings into actionable defects and track GitHub issues | Reviewed finding, evidence, repository and issue context | Issue draft or created issue, severity, link and result | May create only a verified issue in the unambiguous selected project; no unrelated updates |

## Workflow

1. Supervisor maps a request to requirements and risk areas; identifies missing tools, approvals, and preconditions.
2. Supervisor proposes or confirms a bounded implementation/test task and delegates to the relevant specialist agent(s).
3. DevOps prepares or operates an approved environment; Test Automation supplies deterministic checks; Exploratory Testing independently investigates the running build.
4. Exploratory findings include the build identifier, environment, charter, steps, timestamps/correlation IDs where available, screenshots or sanitized request/response excerpts, and database/log observations from read-only interfaces.
5. Supervisor checks reproducibility and evidence, then asks Defect Management to file a structured issue in the selected repository. If the repository is missing or ambiguous, the agent returns an issue draft instead of posting.
6. A developer fixes defects; Test Automation adds regression coverage. Exploratory Testing retests without editing source.
7. Supervisor reports completed phases, evidence, risks, blockers, and the next approval gate. Progress is written to `PROGRESS.md`.

## Native agent capability and deterministic orchestration

Copilot agent profiles use `.github/agents/*.agent.md` definitions and the Supervisor delegates through the native `agent` tool when the selected Copilot harness exposes it. Tool availability still depends on the installed client, configured MCP servers, workspace trust, and authentication. GitHub Actions runs the repeatable build/test stages in a fixed sequence; it does not apply infrastructure or create issue reports. If native delegation is unavailable, the Supervisor gives the human a named specialist handoff instead of claiming that work was delegated.

## Approval gates

- External package/dependency installation.
- Granting or elevating host, Docker, database, GitHub, or cloud permissions.
- Pushing code, opening pull requests, applying cloud infrastructure, or changing cloud exposure.
- Cloud infrastructure apply/provisioning or changing cloud access/network exposure.
- Destructive database resets, volume deletion, infrastructure teardown, or source history rewrites.
