param(
    [switch] $Apply,
    [string] $ConfirmResourceGroup
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$vars = Join-Path $root 'terraform.tfvars'
$backend = Join-Path $root 'backend.hcl'
if (-not (Test-Path -LiteralPath $vars) -or -not (Test-Path -LiteralPath $backend)) {
    throw 'terraform.tfvars and protected backend.hcl must exist before planning destruction.'
}

Push-Location $root
try {
    terraform init -backend-config=backend.hcl
    if ($LASTEXITCODE -ne 0) { throw 'Terraform init failed.' }
    terraform plan -destroy -out=destroy.tfplan -var-file=terraform.tfvars
    if ($LASTEXITCODE -ne 0) { throw 'Terraform destroy plan failed.' }
    if (-not $Apply) {
        'Plan created only. No Azure resources were changed. Review destroy.tfplan before any apply.'
        exit 0
    }

    $expected = Select-String -Path $vars -Pattern '^name_prefix\s*=\s*"([a-z0-9]+)"' | ForEach-Object { $_.Matches[0].Groups[1].Value }
    $expectedResourceGroup = if ($expected) { "$expected-rg" } else { '' }
    if (-not $expectedResourceGroup -or $ConfirmResourceGroup -ne $expectedResourceGroup) {
        throw "Destruction requires -ConfirmResourceGroup '$expectedResourceGroup'. No resources were changed."
    }
    $typed = Read-Host "Type DESTROY $expectedResourceGroup to apply the destructive plan"
    if ($typed -ne "DESTROY $expectedResourceGroup") { throw 'Confirmation did not match. No resources were changed.' }
    terraform apply destroy.tfplan
    if ($LASTEXITCODE -ne 0) { throw 'Terraform destroy apply failed.' }
}
finally { Pop-Location }
