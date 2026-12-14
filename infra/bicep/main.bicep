// Recursos del Science Activity Agent: Azure AI Search y Azure OpenAI.
// Se despliega en tu suscripción, en un grupo de recursos propio:
//   az group create -n rg-science-activity-demo -l swedencentral
//   az deployment group create -g rg-science-activity-demo -f infra/bicep/main.bicep -p baseName=sciact
// Al terminar, usar las salidas (searchEndpoint, openAiEndpoint) como AzureSearch__Endpoint y AzureOpenAI__Endpoint.

@description('Región con los modelos gpt-4.1 y text-embedding-3-small disponibles en GlobalStandard.')
param location string = 'swedencentral'

@description('Prefijo corto para los nombres de los recursos (letras minúsculas y números).')
@minLength(3)
@maxLength(12)
param baseName string = 'sciact'

@description('Nombre del despliegue de chat. La aplicación lo lee de AzureOpenAI__ChatDeployment.')
param chatDeployment string = 'gpt-4.1'

@description('Nombre del despliegue de embeddings. La aplicación lo lee de AzureOpenAI__EmbeddingDeployment.')
param embeddingDeployment string = 'text-embedding-3-small'

// Sufijo estable por grupo de recursos: los nombres de Search y OpenAI son globales.
var suffix = uniqueString(resourceGroup().id)
var searchName = 'srch-${baseName}-${suffix}'
var openAiName = 'oai-${baseName}-${suffix}'

// Roles integrados de Azure RBAC.
var searchIndexDataContributor = '8ebe5a00-799e-43f5-93ac-243d3dce84a7'
var searchServiceContributor = '7ca78c08-252a-4471-8644-bb5ff32d4ba0'
var cognitiveServicesOpenAiUser = '5e0bd9bd-7b93-4f28-af87-19fc36ad61bd'

resource search 'Microsoft.Search/searchServices@2025-05-01' = {
  name: searchName
  location: location
  sku: {
    name: 'free'
  }
  properties: {
    publicNetworkAccess: 'enabled'
    // La aplicación usa Entra ID. Con aadOrApiKey, un token sin permiso devuelve 403 en lugar de 401.
    authOptions: {
      aadOrApiKey: {
        aadAuthFailureMode: 'http403'
      }
    }
  }
}

resource openAi 'Microsoft.CognitiveServices/accounts@2025-06-01' = {
  name: openAiName
  location: location
  kind: 'OpenAI'
  sku: {
    name: 'S0'
  }
  properties: {
    customSubDomainName: openAiName
    publicNetworkAccess: 'Enabled'
    // Solo Entra ID: no se usan claves de la cuenta.
    disableLocalAuth: true
  }
}

resource chat 'Microsoft.CognitiveServices/accounts/deployments@2025-06-01' = {
  parent: openAi
  name: chatDeployment
  sku: {
    name: 'GlobalStandard'
    capacity: 10
  }
  properties: {
    model: {
      format: 'OpenAI'
      name: 'gpt-4.1'
      version: '2025-04-14'
    }
  }
}

// Los despliegues de una misma cuenta se crean de uno en uno.
resource embedding 'Microsoft.CognitiveServices/accounts/deployments@2025-06-01' = {
  parent: openAi
  name: embeddingDeployment
  sku: {
    name: 'GlobalStandard'
    capacity: 50
  }
  dependsOn: [
    chat
  ]
  properties: {
    model: {
      format: 'OpenAI'
      name: 'text-embedding-3-small'
      version: '1'
    }
  }
}

// El usuario que despliega recibe los permisos que necesita la aplicación y la carga del catálogo.
resource searchIndexDataContributorRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(search.id, deployer().objectId, searchIndexDataContributor)
  scope: search
  properties: {
    principalId: deployer().objectId
    principalType: 'User'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', searchIndexDataContributor)
  }
}

resource searchServiceContributorRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(search.id, deployer().objectId, searchServiceContributor)
  scope: search
  properties: {
    principalId: deployer().objectId
    principalType: 'User'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', searchServiceContributor)
  }
}

resource cognitiveServicesOpenAiUserRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(openAi.id, deployer().objectId, cognitiveServicesOpenAiUser)
  scope: openAi
  properties: {
    principalId: deployer().objectId
    principalType: 'User'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', cognitiveServicesOpenAiUser)
  }
}

output searchEndpoint string = 'https://${search.name}.search.windows.net'
output openAiEndpoint string = openAi.properties.endpoint
output chatDeploymentName string = chat.name
output embeddingDeploymentName string = embedding.name
