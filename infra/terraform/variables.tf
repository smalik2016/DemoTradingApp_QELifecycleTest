variable "subscription_id" {
  description = "Azure subscription for the approved demo deployment."
  type        = string
}

variable "location" {
  description = "Azure region for demo resources. Confirm regional availability and pricing before apply."
  type        = string
  default     = "uksouth"
}

variable "name_prefix" {
  description = "Globally unique, lowercase alphanumeric prefix used for resource names and SQL server."
  type        = string

  validation {
    condition     = length(var.name_prefix) >= 8 && length(var.name_prefix) <= 24 && can(regex("^[a-z0-9]+$", var.name_prefix))
    error_message = "name_prefix must be 8-24 lowercase letters or numbers and globally unique for the SQL server."
  }
}

variable "api_image" {
  description = "Immutable API container image tag, normally a Git commit SHA in GHCR."
  type        = string
}

variable "frontend_image" {
  description = "Immutable production frontend image tag, normally the same Git commit SHA in GHCR."
  type        = string
}

variable "ghcr_username" {
  description = "GitHub account or organization allowed to pull the private GHCR images."
  type        = string
}

variable "ghcr_pull_token" {
  description = "GitHub token with read:packages for the Container Apps image pull. Store only in CI secrets."
  type        = string
  sensitive   = true
}

variable "sql_admin_user" {
  description = "Dedicated SQL administrator login for this demo database. Do not use a personal account."
  type        = string
}

variable "sql_admin_password" {
  description = "SQL Server administrator password. Terraform state contains this value; use protected remote state."
  type        = string
  sensitive   = true
}

variable "tags" {
  description = "Tags applied to Azure resources."
  type        = map(string)
  default = {
    application = "demo-trading"
    environment = "proof-of-concept"
    managed_by  = "terraform"
  }
}
