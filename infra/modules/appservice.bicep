@description('Azure region for all resources.')
param location string

@description('Name of the Linux App Service Plan.')
param appServicePlanName string

@description('Name of the Web App that hosts the Todo API backend.')
param webAppName string

@description('Name of the Key Vault that holds the jwt-secret (used to build the Jwt__Secret reference).')
param keyVaultName string

@description('Tags applied to every resource.')
param tags object

// Versionless Key Vault reference. App Service resolves it with its managed identity
// once the "Key Vault Secrets User" role assignment (in keyvault.bicep) is in place.
var jwtSecretReference = '@Microsoft.KeyVault(SecretUri=https://${keyVaultName}${environment().suffixes.keyvaultDns}/secrets/jwt-secret/)'

// Linux B1 plan as requested for the playground backend.
resource appServicePlan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: appServicePlanName
  location: location
  tags: tags
  sku: {
    name: 'B1'
    tier: 'Basic'
  }
  kind: 'linux'
  properties: {
    reserved: true
  }
}

resource webApp 'Microsoft.Web/sites@2024-04-01' = {
  name: webAppName
  location: location
  // azd matches this service tag to the "api" service declared in azure.yaml.
  tags: union(tags, {
    'azd-service-name': 'api'
  })
  // System-assigned identity is used to resolve the Key Vault reference below.
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      alwaysOn: true
      ftpsState: 'Disabled'
      appSettings: [
        {
          name: 'ASPNETCORE_ENVIRONMENT'
          value: 'Production'
        }
        {
          name: 'Jwt__Secret'
          value: jwtSecretReference
        }
      ]
    }
  }
}

output webAppName string = webApp.name
output defaultHostName string = webApp.properties.defaultHostName
output principalId string = webApp.identity.principalId
