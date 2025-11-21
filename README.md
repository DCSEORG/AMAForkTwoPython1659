![Header image](https://github.com/DougChisholm/App-Mod-Assist/blob/main/repo-header.png)

# App-Mod-Assist - Expense Management System

A modernized Azure cloud-native expense management application created from legacy app screenshots and database schema. This proof-of-concept demonstrates how GitHub Copilot can transform legacy applications into modern cloud solutions.

## 🚀 Features

- **Modern Web Interface**: Clean, responsive ASP.NET Core Razor Pages UI
- **REST API**: Full-featured expense management APIs with Swagger documentation
- **AI-Powered Chat**: Optional Azure OpenAI GPT-4o integration for natural language expense queries
- **Secure Authentication**: Passwordless Azure AD with Managed Identity
- **MCAPS Compliant**: Azure AD-only authentication for SQL Database

## 📋 Prerequisites

- Azure subscription
- Azure CLI installed and logged in
- .NET 8.0 SDK (for local development)
- Python 3.x (for database setup scripts)

## 🔧 Quick Start

### 1. Fork and Clone

```bash
# Fork this repository first, then clone your fork
git clone https://github.com/YOUR-USERNAME/AMAForkTwoPython1659
cd AMAForkTwoPython1659
```

### 2. Login to Azure

```bash
az login
az account set --subscription "YOUR-SUBSCRIPTION-ID"
```

### 3. Deploy (Choose One Option)

#### Option A: Basic Deployment (No AI Chat)
```bash
chmod +x deploy.sh
./deploy.sh
```

#### Option B: Full Deployment (With AI Chat)
```bash
chmod +x deploy-with-chat.sh
./deploy-with-chat.sh
```

### 4. Access the Application

After deployment completes, navigate to:
- **Main App**: `https://YOUR-APP-NAME.azurewebsites.net/Index`
- **Chat UI**: `https://YOUR-APP-NAME.azurewebsites.net/Chat`
- **API Docs**: `https://YOUR-APP-NAME.azurewebsites.net/swagger`

**Important**: Don't forget the `/Index` path - the root URL will not work!

## 🏗️ Architecture

See [ARCHITECTURE.md](./ARCHITECTURE.md) for detailed architecture diagram and component descriptions.

### Key Components:
- **App Service**: ASP.NET Core web application (Basic B1 tier)
- **Azure SQL**: Northwind database with expense schema (Basic tier)
- **Managed Identity**: Passwordless authentication
- **Azure OpenAI**: GPT-4o for AI chat (Optional, S0 tier)
- **Azure AI Search**: RAG support (Optional, Basic tier)

## 📊 Application Features

### Expense Management
- ✅ Add new expenses with category, amount, date, and description
- ✅ View all expenses with filtering
- ✅ Submit expenses for approval
- ✅ Approve/reject expenses (manager role)
- ✅ Status tracking (Draft, Submitted, Approved, Rejected)

### AI Chat Assistant (Optional)
- 🤖 Natural language queries about expenses
- 🤖 Help with creating and managing expenses
- 🤖 Contextual responses using RAG
- 🤖 Falls back to dummy data if GenAI not deployed

### REST API
All functionality available via REST API endpoints with Swagger documentation.

## 🔒 Security

- **Azure AD-Only Authentication**: SQL Server requires Azure AD (MCAPS compliant)
- **Managed Identity**: No passwords or connection strings stored
- **HTTPS Only**: All traffic encrypted
- **TLS 1.2+**: Minimum security standards enforced

## 💰 Estimated Costs

### Basic Deployment (No AI)
- App Service B1: ~£10/month
- SQL Database Basic: ~£4/month
- **Total**: ~£14/month

### Full Deployment (With AI)
- Basic costs: ~£14/month
- Azure OpenAI S0: ~£25/month (usage-based)
- AI Search Basic: ~£10/month
- **Total**: ~£49/month + usage

*Note: Costs are estimates and may vary by region and usage*

## 🛠️ Development

### Local Development

```bash
cd app/ExpenseManagement
dotnet run
```

### Rebuild app.zip

```bash
cd app/ExpenseManagement
dotnet publish -c Release -o ../../publish
cd ../../publish
zip -r ../app.zip .
```

## 📝 Original Purpose

This project demonstrates:
1. Legacy application modernization using GitHub Copilot
2. Cloud-native architecture patterns on Azure
3. Secure, scalable expense management solutions
4. AI integration with existing business applications

**For Collaborators**: Fork the repo fresh each time you test to maintain a clean template.

## 📄 License

See [LICENSE](./LICENSE) file for details.

## 🤝 Contributing

This is a template/demo project. Feel free to fork and modify for your own use cases!
