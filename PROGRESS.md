# Progress

Updated: 2026-11-28

## Completed

- Inspected the workspace and available local tools.
- Started from an empty local Git repository; the initial implementation is now committed and pushed to the selected remote.
- Recorded the initial scope, architecture, business rules, agent workflow, testing approach, and approval boundaries in Markdown.
- Implemented the React/TypeScript UI, ASP.NET Core REST API, EF Core SQL Server persistence, deterministic fill simulation, positions, trading limits, audit trail, correlation-aware JSON logging, and local Docker Compose stack.
- Added five GitHub Copilot custom agent profiles, workspace MCP configuration, a fixed-query read-only SQL MCP server, and a Development-only log reader.
- Added xUnit domain-rule tests, Playwright API/UI tests, and a GitHub Actions quality workflow.
- Ran the full local acceptance flow through Docker Compose and verified order submit/amend/cancel, partial/full fills, idempotent replay, position reconciliation, limit rejection, audit events, UI HTTP response, and structured logs.
- Updated SQL Server transitive dependency pin to the patched Pkcs release; the .NET package audit reports no vulnerable packages.
- Added the manual, explicitly gated Azure deployment workflow; Terraform configuration, private-state example, cost/security notes, and guarded teardown script are prepared. No infrastructure has been provisioned.
- Added local quality test results: 19 xUnit tests and 3 Playwright UI/API tests passed; production frontend build and Compose configuration checks passed.
- Added Terraform-backed deployment artifacts, with validation pending because Terraform CLI is not installed in the environment.
- Added and verified a Development-only application log MCP call in the MCP smoke test.
- Replaced the selected private GitHub repository's `main` contents with this local implementation using a lease pinned to the inspected remote commit. GitHub Actions passed for unit tests, frontend build, and Docker-backed E2E tests.
- Enhanced CI to add individual .NET and Playwright test outcomes to each job summary and publish downloadable TRX and Playwright HTML/diagnostic artifacts.
- Added passing-state UI screenshots to each Playwright test; summaries link to the run's downloadable screenshot and HTML report artifacts.
- CI job summaries distinguish individual outcomes with green pass checks, red failure marks, and separate skipped/flaky indicators.
- Added ESLint with recommended TypeScript and React Hooks rules, .NET 10 recommended analyzers as errors, and a pinned Semgrep Community Edition CI scan.
- Fixed the initial React effect finding; ESLint, TypeScript, frontend production build, and the 19 .NET unit tests pass locally. The frontend npm audit reports no vulnerabilities.
- Hardened the local API and frontend development containers to run as non-root; both Docker images build successfully.
- Reviewed the initial Semgrep findings, pinned GitHub Actions to immutable commit SHAs, and documented two narrowly scoped suppressions for fixed SQL and CI-generated TRX parsing. The corrected Linux CI scan passed with no blocking findings.

## Current phase

**Local application phase — implemented and validated.** Agent configuration and deployment artifacts are prepared. Terraform and host Copilot-client integration remain unverified.

## Outstanding work

- Run the SQL read-only login setup after approval; then exercise the SQL MCP queries against the local database.
- Verify the Copilot custom agent/MCP configuration in the user's installed Copilot client.
- Validate Terraform after the CLI is available; add remote state values and Azure identity only for a later approved deployment.
- Review business assumptions, especially demo limits, instrument set, authentication, and audit retention before extending the POC.

## Decisions

- The POC is simulation-only and has no broker/exchange connectivity.
- Initial scope is one seeded demo account with limit orders and deterministic fill simulation.
- Business audit history is separate from diagnostic logs.
- Exploratory testing is source/database/infrastructure read-only; intended simulated trading actions are allowed in the demo UI.
- Defect Management may file verified defects only in the selected project repository.
- Local-only ports bind to loopback. SQL Server uses a persistent named volume; container shutdown preserves data.
- Cloud provisioning and destructive teardown require explicit approval.

## Environment constraints and limitations

- Node.js `v24.18.0` was available in the normal shell; an elevated Node `v22.23.1`/npm `12.0.2` installation was used for dependency operations because the normal npm shim resolves to a broken path.
- .NET SDK `10.0.401` is installed.
- Docker CLI `28.1.1` and Docker Compose `v2.35.1-desktop.1` are installed. Elevated daemon access was approved; the local stack is currently stopped.
- Python `3.14.6` is installed.
- No `gh` executable was found. The connected GitHub integration can access the selected repository and issues.
- Copilot MCP configuration is written but not verified in an active Copilot client.
- The read-only SQL login/grants setup has not run. The database MCP can list tools, but SQL queries cannot succeed until this grant is approved and applied.
- No Azure/Terraform resources have been provisioned.

## Approval gates

- Approval was given for project dependency installation and elevated local Docker validation.
- Obtain approval before creating/granting the dedicated SQL investigation login.
- Obtain explicit approval before chargeable cloud provisioning or destructive infrastructure/database operations.
- The initial local implementation replaced `main` in `smalik2016/DemoTradingApp_QELifecycleTest` at the user's request. The prior main tree was overwritten.

## Validation results

- `dotnet build` for the API completed with no warnings; `dotnet test tests/Trading.Tests` passed (19/19).
- Frontend production build succeeded; `npm test --prefix tests/e2e` passed (3/3 Playwright tests).
- Docker Compose local acceptance passed for service health, order lifecycle, partial/full fills and idempotency, positions, price/limit rejection, audit events, UI response, and structured logs.
- MCP tool discovery and live structured-log reading passed for all seven read-only investigation tools.
- Docker Compose configuration check passed with Docker user-config access.
- GitHub Actions passed on the pushed commit, including .NET unit tests, frontend production build, and Compose-backed Playwright tests.
- The local Semgrep scan resolves its rules but is slow on the Windows/OneDrive mount; the pinned and scoped CI scan runs successfully on GitHub's Linux runner.
- CI reporting validation passed: the .NET summary contains all 19 test rows, the Playwright summary script was checked against generated JSON, and the successful GitHub Actions run uploaded both report artifacts.
- Static analysis validation passed: ESLint and TypeScript checks, .NET 10 recommended analyzers, frontend and API image builds, and the Semgrep CE scan all passed.
- Dependency audit reported no vulnerable frontend/tool packages or audited .NET packages.
- Terraform formatting/validation has not run because the CLI is unavailable. Azure workflow does not run unless manually dispatched with `confirm_apply=true`; nothing has been applied.
