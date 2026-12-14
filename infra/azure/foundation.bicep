// PREPARATION ONLY. Owner cost approval is required before any Azure deployment.
targetScope = 'resourceGroup'

@description('Choose only after subscription eligibility, first-free-database region and costs are confirmed.')
param location string
param sqlServerName string
param databaseName string = 'Billing'
param environmentName string = 'billing-demo-env'
param sqlAdministratorLogin string
@secure()
param sqlAdministratorPassword string

resource sql 'Microsoft.Sql/servers@2025-01-01' = {
  name: sqlServerName
  location: location
  properties: {
    administratorLogin: sqlAdministratorLogin
    administratorLoginPassword: sqlAdministratorPassword
    version: '12.0'
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
  }
}

// No firewall rules are created here: SQL initially denies public clients.
resource database 'Microsoft.Sql/servers/databases@2025-01-01' = {
  parent: sql
  name: databaseName
  location: location
  sku: {
    name: 'GP_S_Gen5_2'
    tier: 'GeneralPurpose'
    family: 'Gen5'
    capacity: 2
  }
  properties: {
    useFreeLimit: true
    freeLimitExhaustionBehavior: 'AutoPause'
    autoPauseDelay: 15
    minCapacity: json('0.5')
    maxSizeBytes: 34359738368
    requestedBackupStorageRedundancy: 'Local'
    zoneRedundant: false
  }
}

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' = {
  name: environmentName
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'none'
    }
    workloadProfiles: [
      {
        name: 'Consumption'
        workloadProfileType: 'Consumption'
      }
    ]
    zoneRedundant: false
  }
}

output databaseId string = database.id
output sqlHost string = sql.properties.fullyQualifiedDomainName
output managedEnvironmentName string = environment.name
