@description('Azure region for all resources.')
param location string

@description('Globally-unique Key Vault name (3-24 chars).')
param keyVaultName string

@description('Principal id of the APIM system-assigned identity.')
param apimPrincipalId string

@description('Principal id of the App Service system-assigned identity.')
param appPrincipalId string

@description('Base64-encoded HS256 signing key stored as the jwt-secret secret.')
@secure()
param jwtSigningSecret string

@description('Shared gateway secret stored as the gateway-key secret. APIM sends it on the X-Gateway-Key header; the backend rejects requests without it.')
@secure()
param gatewayKey string

@description('Tags applied to every resource.')
param tags object

// Built-in role "Key Vault Secrets User" (read secret values).
var keyVaultSecretsUserRoleId = '4633458b-17de-408a-b874-0445c86b69e6'

// RBAC permission model so access is granted via role assignments below.
resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: keyVaultName
  location: location
  tags: tags
  properties: {
    sku: {
      family: 'A'
      name: 'standard'
    }
    tenantId: subscription().tenantId
    enableRbacAuthorization: true
  }
}

// The base64 signing key. Same value APIM's validate-jwt and the .NET TokenService use.
resource jwtSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: keyVault
  name: 'jwt-secret'
  properties: {
    value: jwtSigningSecret
  }
}

// Shared gateway secret. APIM reads it for the X-Gateway-Key named value; App Service
// reads it for the Gateway__Key app setting. Same value on both sides.
resource gatewayKeySecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: keyVault
  name: 'gateway-key'
  properties: {
    value: gatewayKey
  }
}

// Let APIM read the secret (for the Key Vault-backed named value).
resource apimSecretsUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: keyVault
  name: guid(keyVault.id, apimPrincipalId, keyVaultSecretsUserRoleId)
  properties: {
    principalId: apimPrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', keyVaultSecretsUserRoleId)
  }
}

// Let App Service read the secret (for the Jwt__Secret Key Vault reference).
resource appSecretsUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: keyVault
  name: guid(keyVault.id, appPrincipalId, keyVaultSecretsUserRoleId)
  properties: {
    principalId: appPrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', keyVaultSecretsUserRoleId)
  }
}

output keyVaultName string = keyVault.name
