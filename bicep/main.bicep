// Main Bicep template for Expense Management System
targetScope = 'resourceGroup'

@description('Location for all resources except Azure OpenAI')
param location string = 'uksouth'

@description('Azure AD Object ID of the deployer (for SQL admin)')
param adminObjectId string

@description('Azure AD login name of the deployer (email)')
param adminLogin string

@description('Whether to deploy GenAI resources')
param deployGenAI bool = false

// Deploy managed identity
module managedIdentity 'managed-identity.bicep' = {
  name: 'managedIdentityDeployment'
  params: {
    location: location
  }
}

// Deploy App Service
module appService 'app-service.bicep' = {
  name: 'appServiceDeployment'
  params: {
    location: location
    managedIdentityId: managedIdentity.outputs.managedIdentityId
    managedIdentityClientId: managedIdentity.outputs.clientId
  }
  dependsOn: [
    managedIdentity
  ]
}

// Deploy Azure SQL
module azureSql 'azure-sql.bicep' = {
  name: 'azureSqlDeployment'
  params: {
    location: location
    adminObjectId: adminObjectId
    adminLogin: adminLogin
    managedIdentityPrincipalId: managedIdentity.outputs.principalId
    managedIdentityName: managedIdentity.outputs.managedIdentityName
  }
  dependsOn: [
    managedIdentity
  ]
}

// Deploy GenAI resources (conditionally)
module genAI 'genai.bicep' = if (deployGenAI) {
  name: 'genAIDeployment'
  params: {
    location: location
    managedIdentityPrincipalId: managedIdentity.outputs.principalId
  }
  dependsOn: [
    managedIdentity
  ]
}

// Outputs
output resourceGroupName string = resourceGroup().name
output managedIdentityName string = managedIdentity.outputs.managedIdentityName
output managedIdentityClientId string = managedIdentity.outputs.clientId
output appServiceName string = appService.outputs.appServiceName
output appServiceUrl string = appService.outputs.appServiceUrl
output sqlServerName string = azureSql.outputs.sqlServerName
output sqlServerFqdn string = azureSql.outputs.sqlServerFqdn
output databaseName string = azureSql.outputs.databaseName
output connectionString string = azureSql.outputs.connectionString

// Conditional outputs for GenAI
output openAIEndpoint string = deployGenAI ? genAI.outputs.openAIEndpoint : ''
output openAIModelName string = deployGenAI ? genAI.outputs.openAIModelName : ''
output openAIName string = deployGenAI ? genAI.outputs.openAIName : ''
output searchEndpoint string = deployGenAI ? genAI.outputs.searchEndpoint : ''
output searchServiceName string = deployGenAI ? genAI.outputs.searchServiceName : ''
