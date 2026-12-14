using './application.bicep'
param location = 'canadacentral' // Tentative only.
param appImage = readEnvironmentVariable('BILLING_APP_IMAGE_DIGEST')
param mockImage = readEnvironmentVariable('BILLING_MOCK_IMAGE_DIGEST')
param sqlRuntimeConnection = readEnvironmentVariable('BILLING_SQL_RUNTIME_CONNECTION')
param accessKey = readEnvironmentVariable('BILLING_ACCESS_KEY')
