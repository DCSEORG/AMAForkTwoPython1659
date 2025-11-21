# Azure Architecture Diagram

## Expense Management System - Azure Services Architecture

```mermaid
graph TB
    User[👤 User/Browser]
    
    subgraph Azure["☁️ Azure Cloud"]
        AppService[🌐 App Service<br/>ASP.NET Core Web App<br/>with Swagger API]
        ManagedIdentity[🔑 Managed Identity<br/>mid-AppModAssist-XXX]
        
        subgraph Data["💾 Data Layer"]
            AzureSQL[(🗄️ Azure SQL Database<br/>Northwind<br/>Basic Tier)]
        end
        
        subgraph GenAI["🤖 GenAI Services (Optional)"]
            OpenAI[🧠 Azure OpenAI<br/>GPT-4o Model<br/>Sweden Central]
            AISearch[🔍 Azure AI Search<br/>Basic Tier<br/>RAG Support]
        end
    end
    
    User -->|HTTPS| AppService
    AppService -->|Uses| ManagedIdentity
    ManagedIdentity -->|Azure AD Auth| AzureSQL
    ManagedIdentity -->|Azure AD Auth| OpenAI
    ManagedIdentity -->|Azure AD Auth| AISearch
    AppService -->|Queries| AzureSQL
    AppService -->|Chat Requests| OpenAI
    AppService -->|Context Search| AISearch
    
    style AppService fill:#0078D4,stroke:#004578,color:#fff
    style ManagedIdentity fill:#00A4EF,stroke:#0078D4,color:#fff
    style AzureSQL fill:#E81123,stroke:#A4000F,color:#fff
    style OpenAI fill:#742774,stroke:#5E2061,color:#fff
    style AISearch fill:#00B294,stroke:#008272,color:#fff
```

## Components

### 1. **App Service (Web Application)**
- **Type**: Azure App Service (Linux, .NET 8.0)
- **SKU**: B1 (Basic) - Low cost for development
- **Location**: UK South
- **Features**:
  - ASP.NET Core Razor Pages UI
  - REST APIs with Swagger documentation
  - Chat interface with AI integration
  - Error handling with fallback to dummy data

### 2. **Managed Identity**
- **Type**: User-Assigned Managed Identity
- **Name**: mid-AppModAssist-[timestamp]
- **Purpose**: 
  - Passwordless authentication to Azure SQL
  - Secure access to Azure OpenAI
  - Access to Azure AI Search

### 3. **Azure SQL Database**
- **Database Name**: Northwind
- **Tier**: Basic (low cost)
- **Location**: UK South
- **Security**:
  - Azure AD-only authentication (MCAPS compliant)
  - No SQL authentication
  - Firewall rules for Azure services
- **Schema**: Expense Management (Users, Expenses, Categories, Status)

### 4. **Azure OpenAI (Optional)**
- **Model**: GPT-4o
- **SKU**: S0 (Standard)
- **Location**: Sweden Central
- **Purpose**: AI-powered chat assistant for expense queries
- **Authentication**: Managed Identity

### 5. **Azure AI Search (Optional)**
- **Tier**: Basic
- **Location**: UK South
- **Purpose**: RAG (Retrieval-Augmented Generation) support for contextual AI responses

## Deployment Options

### Option 1: Basic Deployment (deploy.sh)
- Deploys: App Service + SQL Database + Managed Identity
- Chat UI shows dummy responses
- Cost: ~£20-30/month

### Option 2: Full Deployment (deploy-with-chat.sh)
- Deploys: All services including Azure OpenAI + AI Search
- Fully functional AI chat assistant
- Cost: ~£50-70/month

## Security Features

1. **No Passwords or API Keys**: All authentication uses Managed Identity
2. **Azure AD Only**: SQL Server enforces Azure AD authentication
3. **HTTPS Only**: App Service configured for HTTPS
4. **TLS 1.2+**: Minimum TLS version enforced
5. **Role-Based Access**: Managed Identity has specific roles on each service

## API Endpoints

- `GET /api/expenses` - List expenses
- `POST /api/expenses` - Create expense
- `POST /api/expenses/{id}/submit` - Submit for approval
- `POST /api/expenses/{id}/approve` - Approve expense
- `POST /api/expenses/{id}/reject` - Reject expense
- `GET /api/expenses/categories` - List categories
- `POST /api/chat` - AI chat interaction
- `/swagger` - API documentation
