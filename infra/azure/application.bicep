// PREPARATION ONLY. SQL schema and runtime user must exist before importing.
targetScope = 'resourceGroup'
param location string
param environmentName string = 'billing-demo-env'
param appName string = 'billing-feed-reconciler'
@description('Public reviewed image reference pinned with @sha256; no registry resource is created.')
param appImage string
@description('Reviewed mock image pinned with @sha256.')
param mockImage string
@secure()
@description('Restricted runtime SQL user. Encrypt=True;TrustServerCertificate=False; no admin credentials.')
param sqlRuntimeConnection string
@secure()
@minLength(32)
param accessKey string

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' existing = {
  name: environmentName
}

resource app 'Microsoft.App/containerApps@2025-01-01' = {
  name: appName
  location: location
  properties: {
    managedEnvironmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      secrets: [
        { name: 'sql-runtime-connection', value: sqlRuntimeConnection }
        { name: 'access-key', value: accessKey }
      ]
      ingress: {
        external: true
        allowInsecure: false
        targetPort: 8080
        transport: 'http'
      }
    }
    template: {
      containers: [
        {
          name: 'reconciler'
          image: appImage
          resources: { cpu: json('0.25'), memory: '0.5Gi' }
          env: [
            { name: 'ASPNETCORE_HTTP_PORTS', value: '8080' }
            { name: 'Payments__BaseUrl', value: 'http://localhost:8081/' }
            { name: 'ConnectionStrings__Billing', secretRef: 'sql-runtime-connection' }
            { name: 'AccessKey', secretRef: 'access-key' }
          ]
          probes: [
            {
              type: 'Startup'
              httpGet: { path: '/health/live', port: 8080, scheme: 'HTTP' }
              periodSeconds: 5
              timeoutSeconds: 2
              failureThreshold: 24
            }
            {
              type: 'Liveness'
              httpGet: { path: '/health/live', port: 8080, scheme: 'HTTP' }
              periodSeconds: 30
              timeoutSeconds: 2
              failureThreshold: 3
            }
            {
              type: 'Readiness'
              httpGet: { path: '/health/ready', port: 8080, scheme: 'HTTP' }
              periodSeconds: 15
              timeoutSeconds: 2
              failureThreshold: 3
            }
          ]
        }
        {
          name: 'mock'
          image: mockImage
          resources: { cpu: json('0.25'), memory: '0.5Gi' }
          env: [
            { name: 'ASPNETCORE_HTTP_PORTS', value: '8081' }
            { name: 'FailOnce', value: 'false' }
          ]
          probes: [
            {
              type: 'Readiness'
              httpGet: { path: '/health', port: 8081, scheme: 'HTTP' }
              periodSeconds: 15
              timeoutSeconds: 2
              failureThreshold: 3
            }
          ]
        }
      ]
      scale: {
        minReplicas: 0
        maxReplicas: 1
        rules: [
          {
            name: 'http'
            http: { metadata: { concurrentRequests: '8' } }
          }
        ]
      }
    }
  }
}

output appUrl string = 'https://${app.properties.configuration.ingress.fqdn}'
output outboundIpAddresses array = app.properties.outboundIpAddresses
