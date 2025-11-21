# Deployment Guide

## Prerequisites

Before deploying, ensure you have:

1. **Azure Subscription** with sufficient permissions to create resources
2. **Azure CLI** installed and authenticated
3. **Python 3.x** with pip
4. **ODBC Driver 18 for SQL Server** (for database scripts)
   - Ubuntu/Debian: `sudo apt-get install msodbcsql18`
   - macOS: `brew install msodbcsql18`
5. **Git** for cloning the repository

## Step-by-Step Deployment

### 1. Clone the Repository

```bash
git clone https://github.com/DCSEORG/AMAForkTwoPython1659
cd AMAForkTwoPython1659
```

### 2. Login to Azure

```bash
az login
az account list --output table
az account set --subscription "YOUR-SUBSCRIPTION-ID"
```

### 3. Choose Deployment Type

You have two deployment options:

#### Option A: Basic Deployment (No AI Features)
- **Cost**: ~£14/month
- **Features**: Web app, database, APIs, chat UI with dummy responses
- **Deployment**: `./deploy.sh`

#### Option B: Full Deployment (With AI Features)
- **Cost**: ~£49/month + usage
- **Features**: Everything in Basic + Azure OpenAI GPT-4o chat assistant
- **Deployment**: `./deploy-with-chat.sh`

### 4. Run Deployment Script

```bash
# Make scripts executable
chmod +x deploy.sh deploy-with-chat.sh

# For basic deployment
./deploy.sh

# OR for full deployment with AI
./deploy-with-chat.sh
```

### 5. Deployment Process

The script will:
1. ✅ Create resource group (`rg-expense-mgmt-dev`)
2. ✅ Deploy Bicep infrastructure
3. ✅ Update Python scripts with actual resource names
4. ✅ Import database schema
5. ✅ Configure managed identity permissions
6. ✅ Set App Service environment variables
7. ✅ Deploy application code

**Estimated Time**: 10-15 minutes

### 6. Access Your Application

After successful deployment, you'll see:

```
==================================================
  Deployment Complete!
==================================================

App Service URL: https://app-expense-mgmt-xxxxx.azurewebsites.net

IMPORTANT: To view the application, navigate to:
  https://app-expense-mgmt-xxxxx.azurewebsites.net/Index

The chat UI is available at:
  https://app-expense-mgmt-xxxxx.azurewebsites.net/Chat
```

## URLs to Test

1. **Main Application**: `/Index`
   - View and filter expenses
   - Modern, responsive UI

2. **Add Expense**: `/AddExpense`
   - Create new expenses
   - Select category, enter amount, date, description

3. **Approve Expenses**: `/ApproveExpenses`
   - Manager view
   - Approve or reject submitted expenses

4. **AI Chat**: `/Chat`
   - Natural language queries (if GenAI deployed)
   - Dummy responses otherwise

5. **API Documentation**: `/swagger`
   - Interactive API testing
   - Full API reference

## Testing the Application

### Test Scenarios

1. **Add an Expense**
   - Navigate to `/AddExpense`
   - Fill in: Amount £50.00, Category "Travel", Today's date
   - Description: "Test expense"
   - Click Submit

2. **View Expenses**
   - Navigate to `/Index`
   - Should see your new expense
   - Use filter to search

3. **Test APIs**
   - Navigate to `/swagger`
   - Try `GET /api/expenses`
   - Test `POST /api/expenses` with JSON body

4. **Test Chat UI**
   - Navigate to `/Chat`
   - Type: "Show me all expenses"
   - Observe response (real AI or dummy)

### Expected Behavior

- ✅ Database connection via Managed Identity
- ✅ Error handling shows errors in header bar if DB fails
- ✅ Dummy data displayed if database unavailable
- ✅ All APIs respond correctly
- ✅ Chat shows either AI or dummy responses

## Troubleshooting

### Common Issues

#### 1. Database Connection Errors

**Symptom**: Red error banner at top of page

**Causes**:
- Managed Identity permissions not yet propagated (wait 5 minutes)
- Firewall rules not allowing Azure services
- SQL Server Azure AD admin not configured

**Solution**:
```bash
# Re-run the database permission script
python3 run-sql-dbrole.py
```

#### 2. Application Not Loading

**Symptom**: 404 error

**Solution**:
- Ensure you're navigating to `/Index` not just the root URL
- Check App Service logs: `az webapp log tail --name <app-name> --resource-group rg-expense-mgmt-dev`

#### 3. Python ODBC Driver Missing

**Symptom**: `pyodbc.Error: ('01000', "[01000] [unixODBC][Driver Manager]...`

**Solution**:
```bash
# Ubuntu/Debian
curl https://packages.microsoft.com/keys/microsoft.asc | sudo apt-key add -
curl https://packages.microsoft.com/config/ubuntu/$(lsb_release -rs)/prod.list | sudo tee /etc/apt/sources.list.d/mssql-release.list
sudo apt-get update
sudo ACCEPT_EULA=Y apt-get install -y msodbcsql18

# macOS
brew tap microsoft/mssql-release https://github.com/Microsoft/homebrew-mssql-release
brew update
brew install msodbcsql18
```

#### 4. Bicep Deployment Fails

**Symptom**: `ERROR: ... resource already exists`

**Solution**:
```bash
# Delete the resource group and retry
az group delete --name rg-expense-mgmt-dev --yes
./deploy.sh  # or deploy-with-chat.sh
```

#### 5. Azure OpenAI Not Available

**Symptom**: `Location 'swedencentral' does not support Azure OpenAI`

**Solution**:
- Check which regions support GPT-4o: `az cognitiveservices model list --location swedencentral`
- Edit `bicep/genai.bicep` to use an available region

## Customization

### Change Resource Group Name

Edit deployment scripts:
```bash
# In deploy.sh and deploy-with-chat.sh
RESOURCE_GROUP="your-custom-name"
```

### Change Azure Region

Edit Bicep files:
```bash
# In bicep/main.bicep
param location string = 'uksouth'  # Change to your preferred region
```

### Change SKUs (for cost optimization)

Edit Bicep files to use different SKUs:
- **App Service**: B1 → F1 (free, but limited)
- **SQL Database**: Basic → Free (limited, not for production)
- **Azure OpenAI**: S0 (pay-as-you-go)

### Add Authentication

The current version uses hardcoded user IDs (1 for employee, 2 for manager). To add real authentication:

1. Enable App Service Authentication (Azure AD)
2. Update controllers to read user from `HttpContext.User`
3. Query database for user role based on authenticated identity

## Monitoring and Logs

### View Application Logs

```bash
# Live logs
az webapp log tail \
  --name <app-service-name> \
  --resource-group rg-expense-mgmt-dev

# Download logs
az webapp log download \
  --name <app-service-name> \
  --resource-group rg-expense-mgmt-dev
```

### View SQL Metrics

```bash
az sql db show-usage \
  --name Northwind \
  --server <sql-server-name> \
  --resource-group rg-expense-mgmt-dev
```

### Monitor Azure OpenAI Usage

In Azure Portal:
1. Navigate to Azure OpenAI resource
2. Click "Metrics"
3. View "Total Calls" and "Tokens Generated"

## Cost Management

### Daily Cost Estimates

- **App Service B1**: £0.40/day
- **SQL Basic**: £0.13/day
- **Azure OpenAI**: Usage-based (~£0.002/1K tokens)
- **AI Search Basic**: £0.33/day

### Cost Optimization Tips

1. **Use Consumption Plan**: Consider Azure Functions for APIs
2. **Serverless SQL**: Use Azure SQL Database serverless tier
3. **Scale Down**: Stop App Service when not in use
4. **Monitor Usage**: Set up cost alerts in Azure Portal

### Cleanup

To remove all resources and stop incurring costs:

```bash
az group delete --name rg-expense-mgmt-dev --yes --no-wait
```

## Security Best Practices

✅ **Implemented**:
- Azure AD-only authentication for SQL
- Managed Identity (no passwords/keys in code)
- HTTPS enforced
- TLS 1.2+ minimum
- Firewall rules properly configured

🔒 **Additional Recommendations**:
- Enable App Service authentication
- Implement RBAC for expense approvals
- Add audit logging
- Enable Azure Security Center
- Implement rate limiting on APIs

## Support

For issues or questions:
1. Check the [README.md](./README.md)
2. Review [ARCHITECTURE.md](./ARCHITECTURE.md)
3. Open an issue in the GitHub repository

## Next Steps

After deployment:
1. ✅ Test all functionality
2. ✅ Add your own test data
3. ✅ Customize UI styling
4. ✅ Implement authentication
5. ✅ Set up CI/CD pipeline
6. ✅ Configure monitoring alerts
