@description('Name of the existing APIM instance.')
param apimName string

@description('Name of the existing API on the APIM instance.')
param apiName string

@description('Name of the Key Vault that holds the jwt-secret.')
param keyVaultName string

// This module runs AFTER keyvault.bicep (see dependsOn in main.bicep), so APIM already
// has the Key Vault Secrets User role by the time the named value is created.
resource apim 'Microsoft.ApiManagement/service@2024-05-01' existing = {
  name: apimName
}

resource todoApi 'Microsoft.ApiManagement/service/apis@2024-05-01' existing = {
  parent: apim
  name: apiName
}

// Key Vault-backed named value. APIM fetches the secret with its managed identity.
// Versionless identifier so APIM auto-refreshes when the secret rotates.
resource jwtSecretNamedValue 'Microsoft.ApiManagement/service/namedValues@2024-05-01' = {
  parent: apim
  name: 'jwt-secret'
  properties: {
    displayName: 'jwt-secret'
    secret: true
    keyVault: {
      secretIdentifier: 'https://${keyVaultName}${environment().suffixes.keyvaultDns}/secrets/jwt-secret'
    }
  }
}

// Shared gateway secret. The policy sends it to the backend on X-Gateway-Key.
resource gatewayKeyNamedValue 'Microsoft.ApiManagement/service/namedValues@2024-05-01' = {
  parent: apim
  name: 'gateway-key'
  properties: {
    displayName: 'gateway-key'
    secret: true
    keyVault: {
      secretIdentifier: 'https://${keyVaultName}${environment().suffixes.keyvaultDns}/secrets/gateway-key'
    }
  }
}

// API inbound policy (CORS + validate-jwt + rate-limit + set-header). It references
// {{jwt-secret}} and {{gateway-key}}, so it must be applied only after both exist.
resource todoApiPolicy 'Microsoft.ApiManagement/service/apis/policies@2024-05-01' = {
  parent: todoApi
  name: 'policy'
  properties: {
    format: 'rawxml'
    value: loadTextContent('../apim/policies/inbound.xml')
  }
  dependsOn: [
    jwtSecretNamedValue
    gatewayKeyNamedValue
  ]
}
