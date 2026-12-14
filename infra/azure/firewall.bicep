// Apply only explicitly reviewed exact IPv4 addresses. No blanket Azure-services rule.
targetScope = 'resourceGroup'
param sqlServerName string
@minLength(1)
@description('Exact approved admin-client or Container Apps outbound IPv4 addresses; never 0.0.0.0.')
param clientIpv4Addresses array

resource sql 'Microsoft.Sql/servers@2025-01-01' existing = {
  name: sqlServerName
}

resource rules 'Microsoft.Sql/servers/firewallRules@2025-01-01' = [for (ip, i) in clientIpv4Addresses: {
  parent: sql
  name: 'billing-reviewed-${i}'
  properties: {
    startIpAddress: ip
    endIpAddress: ip
  }
}]
