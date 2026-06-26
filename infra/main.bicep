targetScope = 'resourceGroup'

@minLength(1)
@maxLength(64)
@description('Name of the azd environment - used to derive resource names.')
param environmentName string

@description('Azure region for all resources.')
param location string = resourceGroup().location

@description('Publisher email shown on the APIM developer portal.')
param publisherEmail string

@description('Publisher/organization name shown on the APIM developer portal.')
param publisherName string

@description('Base64-encoded HS256 signing key. Stored in Key Vault as jwt-secret.')
@secure()
param jwtSigningSecret string

@description('Shared gateway secret. Stored in Key Vault as gateway-key; APIM sends it on X-Gateway-Key.')
@secure()
param gatewayKey string

// Stable-ish token so resource names are unique but deterministic per environment.
var resourceToken = uniqueString(subscription().id, resourceGroup().id, environmentName)
var keyVaultName = 'kv-${resourceToken}'
var todoApiName = 'todo-api'
var tags = {
  'azd-env-name': environmentName
}

module appService 'modules/appservice.bicep' = {
  name: 'appservice'
  params: {
    location: location
    appServicePlanName: 'plan-${resourceToken}'
    webAppName: 'app-${resourceToken}'
    keyVaultName: keyVaultName
    tags: tags
  }
}

module apim 'modules/apim.bicep' = {
  name: 'apim'
  params: {
    location: location
    apimName: 'apim-${resourceToken}'
    publisherEmail: publisherEmail
    publisherName: publisherName
    backendUrl: 'https://${appService.outputs.defaultHostName}'
    tags: tags
  }
}

// Key Vault + RBAC. Needs both identities, so it runs after appService and apim.
module keyVault 'modules/keyvault.bicep' = {
  name: 'keyvault'
  params: {
    location: location
    keyVaultName: keyVaultName
    apimPrincipalId: apim.outputs.principalId
    appPrincipalId: appService.outputs.principalId
    jwtSigningSecret: jwtSigningSecret
    gatewayKey: gatewayKey
    tags: tags
  }
}

// Named value (Key Vault-backed) + API policy. Must run after the vault, secret and
// role assignments exist, so the policy's {{jwt-secret}} reference resolves.
module apimConfig 'modules/apimconfig.bicep' = {
  name: 'apimconfig'
  params: {
    apimName: apim.outputs.apimName
    apiName: todoApiName
    keyVaultName: keyVault.outputs.keyVaultName
  }
}

output AZURE_LOCATION string = location
output BACKEND_HOSTNAME string = appService.outputs.defaultHostName
output APIM_GATEWAY_URL string = apim.outputs.apimGatewayUrl
output TODO_API_BASE_URL string = apim.outputs.todoApiBaseUrl
output KEY_VAULT_NAME string = keyVault.outputs.keyVaultName
