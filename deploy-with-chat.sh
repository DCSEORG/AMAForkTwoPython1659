#!/bin/bash

# deploy-with-chat.sh - Deploy Expense Management System with GenAI services
# This script deploys the full infrastructure including Azure OpenAI and AI Search

set -e  # Exit on error

echo "=================================================="
echo "  Expense Management System Deployment (With GenAI)"
echo "=================================================="
echo ""

# Configuration variables
RESOURCE_GROUP="rg-expense-mgmt-dev"
LOCATION="uksouth"

# Get the current user's Object ID and login name for SQL admin
echo "Getting current user information..."
ADMIN_OBJECT_ID=$(az ad signed-in-user show --query id -o tsv)
ADMIN_LOGIN=$(az ad signed-in-user show --query userPrincipalName -o tsv)

echo "Current user: $ADMIN_LOGIN"
echo "Object ID: $ADMIN_OBJECT_ID"
echo ""

# Create resource group
echo "Creating resource group..."
az group create --name $RESOURCE_GROUP --location $LOCATION
echo "✓ Resource group created"
echo ""

# Deploy infrastructure (WITH GenAI)
echo "Deploying infrastructure (App Service, SQL Database, Managed Identity, GenAI)..."
DEPLOYMENT_OUTPUT=$(az deployment group create \
  --resource-group $RESOURCE_GROUP \
  --template-file bicep/main.bicep \
  --parameters location=$LOCATION \
               adminObjectId=$ADMIN_OBJECT_ID \
               adminLogin=$ADMIN_LOGIN \
               deployGenAI=true \
  --query 'properties.outputs' \
  -o json)

echo "✓ Infrastructure deployed"
echo ""

# Extract outputs
SQL_SERVER=$(echo $DEPLOYMENT_OUTPUT | jq -r '.sqlServerFqdn.value')
DATABASE_NAME=$(echo $DEPLOYMENT_OUTPUT | jq -r '.databaseName.value')
MANAGED_IDENTITY_NAME=$(echo $DEPLOYMENT_OUTPUT | jq -r '.managedIdentityName.value')
MANAGED_IDENTITY_CLIENT_ID=$(echo $DEPLOYMENT_OUTPUT | jq -r '.managedIdentityClientId.value')
APP_SERVICE_NAME=$(echo $DEPLOYMENT_OUTPUT | jq -r '.appServiceName.value')
APP_SERVICE_URL=$(echo $DEPLOYMENT_OUTPUT | jq -r '.appServiceUrl.value')
OPENAI_ENDPOINT=$(echo $DEPLOYMENT_OUTPUT | jq -r '.openAIEndpoint.value')
OPENAI_MODEL_NAME=$(echo $DEPLOYMENT_OUTPUT | jq -r '.openAIModelName.value')
SEARCH_ENDPOINT=$(echo $DEPLOYMENT_OUTPUT | jq -r '.searchEndpoint.value')

echo "Deployment details:"
echo "  SQL Server: $SQL_SERVER"
echo "  Database: $DATABASE_NAME"
echo "  Managed Identity: $MANAGED_IDENTITY_NAME"
echo "  App Service: $APP_SERVICE_NAME"
echo "  App URL: $APP_SERVICE_URL"
echo "  OpenAI Endpoint: $OPENAI_ENDPOINT"
echo "  OpenAI Model: $OPENAI_MODEL_NAME"
echo "  Search Endpoint: $SEARCH_ENDPOINT"
echo ""

# Update Python scripts with actual server and database names
echo "Updating Python scripts with actual server and database names..."
sed -i.bak "s/SERVER = \"example.database.windows.net\"/SERVER = \"$SQL_SERVER\"/g" run-sql.py && rm -f run-sql.py.bak
sed -i.bak "s/DATABASE = \"Northwind\"/DATABASE = \"$DATABASE_NAME\"/g" run-sql.py && rm -f run-sql.py.bak
sed -i.bak "s/SERVER = \"example.database.windows.net\"/SERVER = \"$SQL_SERVER\"/g" run-sql-dbrole.py && rm -f run-sql-dbrole.py.bak
sed -i.bak "s/DATABASE = \"Northwind\"/DATABASE = \"$DATABASE_NAME\"/g" run-sql-dbrole.py && rm -f run-sql-dbrole.py.bak
sed -i.bak "s/MANAGED-IDENTITY-NAME/$MANAGED_IDENTITY_NAME/g" script.sql && rm -f script.sql.bak
echo "✓ Python scripts updated"
echo ""

# Install required Python packages
echo "Installing required Python packages..."
pip3 install --quiet pyodbc azure-identity
echo "✓ Python packages installed"
echo ""

# Execute SQL schema import
echo "Importing database schema..."
python3 run-sql.py
echo "✓ Database schema imported"
echo ""

# Configure managed identity database roles
echo "Configuring managed identity database roles..."
python3 run-sql-dbrole.py
echo "✓ Managed identity database roles configured"
echo ""

# Configure App Service settings (AFTER infrastructure deployment)
echo "Configuring App Service settings with GenAI endpoints..."
az webapp config appsettings set \
  --resource-group $RESOURCE_GROUP \
  --name $APP_SERVICE_NAME \
  --settings \
    "ConnectionStrings__DefaultConnection=Server=tcp:$SQL_SERVER,1433;Initial Catalog=$DATABASE_NAME;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;Authentication=Active Directory Managed Identity;User Id=$MANAGED_IDENTITY_CLIENT_ID;" \
    "ManagedIdentityClientId=$MANAGED_IDENTITY_CLIENT_ID" \
    "OpenAI__Endpoint=$OPENAI_ENDPOINT" \
    "OpenAI__DeploymentName=$OPENAI_MODEL_NAME" \
    "Search__Endpoint=$SEARCH_ENDPOINT" \
    "GenAIEnabled=true" \
  --output none
echo "✓ App Service settings configured with GenAI endpoints"
echo ""

# Deploy application code
if [ -f "app.zip" ]; then
  echo "Deploying application code..."
  az webapp deploy \
    --resource-group $RESOURCE_GROUP \
    --name $APP_SERVICE_NAME \
    --src-path ./app.zip \
    --type zip
  echo "✓ Application deployed"
  echo ""
else
  echo "⚠ app.zip not found - skipping application deployment"
  echo "  Build the application first and create app.zip"
  echo ""
fi

# Display summary
echo "=================================================="
echo "  Deployment Complete!"
echo "=================================================="
echo ""
echo "Resource Group: $RESOURCE_GROUP"
echo "App Service URL: $APP_SERVICE_URL"
echo "OpenAI Endpoint: $OPENAI_ENDPOINT"
echo ""
echo "IMPORTANT: To view the application, navigate to:"
echo "  $APP_SERVICE_URL/Index"
echo ""
echo "The AI-powered chat UI is available at:"
echo "  $APP_SERVICE_URL/Chat"
echo "  (Fully functional with Azure OpenAI GPT-4o)"
echo ""
