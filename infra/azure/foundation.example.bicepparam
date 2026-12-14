// Example only; review the region and supply secrets through your local process environment.
using './foundation.bicep'
param location = 'canadacentral' // Tentative: eligibility/region not yet confirmed.
param sqlServerName = 'replace-with-reviewed-unique-sql-name'
param sqlAdministratorLogin = 'replace-with-reviewed-admin-login'
param sqlAdministratorPassword = readEnvironmentVariable('BILLING_SQL_ADMIN_PASSWORD')
