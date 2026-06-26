@description('Azure region for all resources.')
param location string

@description('Name of the Linux App Service Plan.')
param appServicePlanName string

@description('Name of the Web App that hosts the Todo API backend.')
param webAppName string

@description('Tags applied to every resource.')
param tags object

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
      ]
    }
  }
}

output webAppName string = webApp.name
output defaultHostName string = webApp.properties.defaultHostName
