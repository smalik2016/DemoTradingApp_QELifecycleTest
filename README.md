# Demo Trading Application

A local proof of concept for AI-assisted quality engineering of a simulated trading platform. It is not connected to an exchange or broker and must not be used for real trading.

## Run locally

1. Copy `.env.example` to `.env` and keep the local values private.
2. Run `docker compose up -d --build`.
3. Open the UI at [http://localhost:5173](http://localhost:5173).
4. Check readiness at [http://localhost:8080/health/ready](http://localhost:8080/health/ready).

The ports bind to loopback. The SQL Server data lives in a named Docker volume. `docker compose down` stops the stack and preserves that volume. Do not use `docker compose down -v` unless you intend to erase the demo database.

## Validation commands

- `dotnet test tests/Trading.Tests/Trading.Tests.csproj`
- `npm ci --prefix src/frontend`, then `npm run lint --prefix src/frontend` and `npm run build --prefix src/frontend`
- `npm ci --prefix tests/e2e`, then `npm exec --prefix tests/e2e -- playwright install chromium` and `npm test --prefix tests/e2e` while the local stack is running.
- `npm ci --prefix tools/investigation-mcp`, then `npm run mcp:check --prefix tools/investigation-mcp`.

The .NET projects use the .NET 10 recommended analyzers and enforce analyzer warnings as errors through `Directory.Build.props`. GitHub Actions runs Semgrep Community Edition against application, test, tool, Terraform, and workflow source, and ESLint against the React/TypeScript frontend.

The read-only SQL login setup script is [setup-read-only-login.ps1](tools/database/setup-read-only-login.ps1). It creates a local SQL login and grants `SELECT` on the application tables; run it only after approving that permission grant. The MCP log reader is available in Development only.

## Documentation

- [Business requirements](docs/requirements.md)
- [Architecture](docs/architecture.md)
- [Business rules](docs/business-rules.md)
- [Agent workflow](docs/agent-workflow.md)
- [Testing strategy](docs/testing-strategy.md)

## Runtime status

See [PROGRESS.md](PROGRESS.md) for implementation status, blockers, and approvals still needed. The UI, API, SQL Server, and automated acceptance flow are implemented locally. No cloud resources have been created. The local npm installation resolves differently between the regular and elevated shells on this machine; an elevated Node 22/npm 12 installation was used for approved dependency installs while Node 24 remains available to the normal runtime.
