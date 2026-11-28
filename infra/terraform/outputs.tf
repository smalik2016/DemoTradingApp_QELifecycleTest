output "frontend_url" {
  description = "Public HTTPS URL of the demo frontend."
  value       = "https://${azurerm_container_app.frontend.ingress[0].fqdn}"
}

output "api_internal_fqdn" {
  description = "Internal-only API ingress hostname."
  value       = azurerm_container_app.api.ingress[0].fqdn
}

output "sql_server_fqdn" {
  description = "SQL Server endpoint with firewall limited to the Container Apps NAT address."
  value       = azurerm_mssql_server.demo.fully_qualified_domain_name
}

output "sql_nat_public_ip" {
  description = "Static Container Apps egress IP permitted by the SQL firewall."
  value       = azurerm_public_ip.nat.ip_address
}
