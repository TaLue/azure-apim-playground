@description('Azure region for all resources.')
param location string

@description('Name of the API Management instance.')
param apimName string

@description('Publisher email shown on the APIM developer portal.')
param publisherEmail string

@description('Publisher/organization name shown on the APIM developer portal.')
param publisherName string

@description('Backend base URL (App Service) that APIM forwards requests to.')
param backendUrl string

@description('Tags applied to every resource.')
param tags object

// APIM Consumption tier (serverless, capacity must be 0).
// System-assigned identity lets APIM read the jwt-secret from Key Vault.
resource apim 'Microsoft.ApiManagement/service@2024-05-01' = {
  name: apimName
  location: location
  tags: tags
  sku: {
    name: 'Consumption'
    capacity: 0
  }
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    publisherEmail: publisherEmail
    publisherName: publisherName
  }
}

// API is mounted at the ROOT path ('') so the gateway URL is {gateway}/todos,
// matching the controller's [Route("todos")]. Setting path to 'todos' here would
// double the segment into /todos/todos, so it is intentionally left empty.
resource todoApi 'Microsoft.ApiManagement/service/apis@2024-05-01' = {
  parent: apim
  name: 'todo-api'
  properties: {
    displayName: 'Todo API'
    path: ''
    protocols: [
      'https'
    ]
    serviceUrl: backendUrl
    subscriptionRequired: true
  }
}

// Operations matching the backend surface. urlTemplate is relative to the API path.
resource opGetTodos 'Microsoft.ApiManagement/service/apis/operations@2024-05-01' = {
  parent: todoApi
  name: 'get-todos'
  properties: {
    displayName: 'List todos'
    method: 'GET'
    urlTemplate: '/todos'
  }
}

resource opGetTodoById 'Microsoft.ApiManagement/service/apis/operations@2024-05-01' = {
  parent: todoApi
  name: 'get-todo-by-id'
  properties: {
    displayName: 'Get todo by id'
    method: 'GET'
    urlTemplate: '/todos/{id}'
    templateParameters: [
      {
        name: 'id'
        type: 'string'
        required: true
      }
    ]
  }
}

resource opCreateTodo 'Microsoft.ApiManagement/service/apis/operations@2024-05-01' = {
  parent: todoApi
  name: 'create-todo'
  properties: {
    displayName: 'Create todo'
    method: 'POST'
    urlTemplate: '/todos'
  }
}

resource opUpdateTodo 'Microsoft.ApiManagement/service/apis/operations@2024-05-01' = {
  parent: todoApi
  name: 'update-todo'
  properties: {
    displayName: 'Update todo'
    method: 'PUT'
    urlTemplate: '/todos/{id}'
    templateParameters: [
      {
        name: 'id'
        type: 'string'
        required: true
      }
    ]
  }
}

resource opDeleteTodo 'Microsoft.ApiManagement/service/apis/operations@2024-05-01' = {
  parent: todoApi
  name: 'delete-todo'
  properties: {
    displayName: 'Delete todo'
    method: 'DELETE'
    urlTemplate: '/todos/{id}'
    templateParameters: [
      {
        name: 'id'
        type: 'string'
        required: true
      }
    ]
  }
}

// Token endpoint. The inbound policy skips validate-jwt for paths containing /auth,
// so this operation is reachable without a bearer token.
resource opAuthToken 'Microsoft.ApiManagement/service/apis/operations@2024-05-01' = {
  parent: todoApi
  name: 'auth-token'
  properties: {
    displayName: 'Get token'
    method: 'POST'
    urlTemplate: '/auth/token'
  }
}

// NOTE: The API inbound policy is applied in apimconfig.bicep, not here. The policy
// references the {{jwt-secret}} named value, which must exist (Key Vault + RBAC in
// place) before the policy can be set - otherwise the deployment fails.

// Product that the API belongs to. The subscription is scoped to this product
// so the issued key works for the Todo API on Consumption tier.
resource product 'Microsoft.ApiManagement/service/products@2024-05-01' = {
  parent: apim
  name: 'playground'
  properties: {
    displayName: 'Playground'
    description: 'Playground product for the Todo API.'
    subscriptionRequired: true
    approvalRequired: false
    state: 'published'
  }
}

// Associate the Todo API with the product.
resource productApi 'Microsoft.ApiManagement/service/products/apis@2024-05-01' = {
  parent: product
  name: todoApi.name
}

// Subscription scoped to the product (NOT the whole service / allApis).
resource subscription 'Microsoft.ApiManagement/service/subscriptions@2024-05-01' = {
  parent: apim
  name: 'playground-sub'
  properties: {
    displayName: 'Playground Subscription'
    scope: product.id
    state: 'active'
  }
  dependsOn: [
    productApi
  ]
}

output apimName string = apim.name
output principalId string = apim.identity.principalId
output apimGatewayUrl string = apim.properties.gatewayUrl
output todoApiBaseUrl string = '${apim.properties.gatewayUrl}/todos'
// Convenience output for the playground. (Bicep will warn that this is a secret;
// that is expected here - see README for the az CLI alternative.)
output subscriptionKey string = subscription.listSecrets().primaryKey
