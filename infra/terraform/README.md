# Azure deployment artifacts

These files are a prepared, unvalidated deployment template. They have not been applied and have created no Azure resources.

## Cost and security boundaries

- The plan includes Azure Container Apps, a VNet/subnet, NAT Gateway and public IP, Azure SQL Database serverless, and Log Analytics. Some resources can incur charges even when the application scales to zero; Log Analytics ingestion and NAT/public IP have ongoing charges.
- SQL is exposed through its public endpoint with firewall access restricted to the Container Apps NAT IP. The API Container App has internal ingress; the frontend is public HTTPS.
- SQL/GHCR credentials become Terraform state values. Configure the private remote `azurerm` backend before init/apply; never apply with local state.
- Resource creation is gated behind a manual deployment workflow and a `confirm_apply` input. Configure the GitHub `azure-demo` environment with required reviewers before enabling the workflow.
- Confirm subscription, region, Azure pricing, SQL retention, egress, and public frontend audience before provisioning. No resource is created by a Terraform plan.

## Prerequisites for a later approved deployment

1. An explicitly approved Azure subscription and an OIDC federated identity for GitHub Actions with narrowly scoped permissions.
2. A private state Storage Account/container created separately and values copied into `backend.hcl`.
3. GitHub secrets/variables for Azure OIDC, SQL credentials, and a GHCR pull token with `read:packages`.
4. A selected GitHub repository and container package path.
5. A review of the plan output and explicit approval before running the manual apply job.

## Local checks

With Terraform installed, run `terraform fmt -check -recursive` and `terraform init -backend=false && terraform validate` from this directory. The current development host does not have Terraform installed, so these checks have not been run.

`Remove-DemoTrading.ps1` is plan-only by default. It requires `-Apply` plus an exact resource-group confirmation to execute a destroy plan. It is not run as part of CI.
