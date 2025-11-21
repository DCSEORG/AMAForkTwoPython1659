// User-assigned managed identity for App Service
param location string = resourceGroup().location
param timestamp string = utcNow('dd-HH-mm')

var managedIdentityName = 'mid-AppModAssist-${timestamp}'

resource managedIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: managedIdentityName
  location: location
}

output managedIdentityId string = managedIdentity.id
output managedIdentityName string = managedIdentity.name
output principalId string = managedIdentity.properties.principalId
output clientId string = managedIdentity.properties.clientId
