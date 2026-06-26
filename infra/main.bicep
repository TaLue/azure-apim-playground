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

// Stable-ish token so resource names are unique but deterministic per environment.
var resourceToken = uniqueString(subscription().id, resourceGroup().id, environmentName)
var tags = {
  'azd-env-name': environmentName
}

module appService 'modules/appservice.bicep' = {
  name: 'appservice'
  params: {
    location: location
    appServicePlanName: 'plan-${resourceToken}'
    webAppName: 'app-${resourceToken}'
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

output AZURE_LOCATION string = location
output BACKEND_HOSTNAME string = appService.outputs.defaultHostName
output APIM_GATEWAY_URL string = apim.outputs.apimGatewayUrl
output TODO_API_BASE_URL string = apim.outputs.todoApiBaseUrl
