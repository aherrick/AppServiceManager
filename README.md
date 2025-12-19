# AppServiceManager

A Pulumi-based tool to provision and manage Azure App Services with Application Insights using infrastructure as code.

## Features

- ?? Automated Azure App Service deployment
- ?? Integrated Application Insights monitoring
- ?? Secure configuration using User Secrets
- ?? Uses existing App Service Plan
- ?? Automatic publish profile download
- ??? Easy teardown capability

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Azure subscription with appropriate permissions
- Azure authentication configured (Azure CLI, Visual Studio, or Managed Identity)
- Existing Azure App Service Plan

## Setup

### 1. Clone and Restore

```bash
dotnet restore
```

### 2. Configure User Secrets

Initialize user secrets and set your configuration:

```bash
dotnet user-secrets init
```

Set the required values:

```bash
# App Configuration
dotnet user-secrets set "WebAppName" "your-webapp-name"
dotnet user-secrets set "ProjectName" "your-project-name"
dotnet user-secrets set "PublishProfilePath" "publishProfile.xml"
dotnet user-secrets set "Destroy" "false"

# Azure Configuration
dotnet user-secrets set "Azure:SubscriptionId" "your-subscription-id"
dotnet user-secrets set "Azure:TenantId" "your-tenant-id"
dotnet user-secrets set "Azure:Location" "eastus2"
dotnet user-secrets set "Azure:ResourceGroupName" "your-resource-group"

# App Service Plan (must exist)
dotnet user-secrets set "AppServicePlan:ResourceGroupName" "your-plan-rg"
dotnet user-secrets set "AppServicePlan:Name" "your-plan-name"

# Custom App Settings (optional)
dotnet user-secrets set "AppSettings:YourKey" "YourValue"
```

### 3. View Your Secrets

```bash
dotnet user-secrets list
```

## Usage

### Deploy App Service

```bash
dotnet run
```

This will:
1. Create or update the Azure App Service
2. Configure Application Insights
3. Apply custom app settings
4. Download the publish profile

### Destroy App Service

Set the destroy flag and run:

```bash
dotnet user-secrets set "Destroy" "true"
dotnet run
```

**Remember to set it back to false:**

```bash
dotnet user-secrets set "Destroy" "false"
```

## Configuration

### Required Settings

| Setting | Description |
|---------|-------------|
| `WebAppName` | Name of the Azure App Service |
| `Azure:SubscriptionId` | Azure subscription ID |
| `Azure:TenantId` | Azure tenant ID |
| `Azure:ResourceGroupName` | Resource group for the app service |
| `AppServicePlan:ResourceGroupName` | Resource group of existing App Service Plan |
| `AppServicePlan:Name` | Name of existing App Service Plan |

### Optional Settings

| Setting | Default | Description |
|---------|---------|-------------|
| `ProjectName` | `appservice-manager` | Pulumi project name |
| `PublishProfilePath` | `publishProfile.xml` | Output path for publish profile |
| `Azure:Location` | `eastus2` | Azure region |
| `Destroy` | `false` | Set to `true` to destroy resources |

### App Settings

Add any custom application settings using the `AppSettings:` prefix:

```bash
dotnet user-secrets set "AppSettings:ApiKey" "your-api-key"
dotnet user-secrets set "AppSettings:ConnectionString" "your-connection-string"
```

These will be automatically injected into your App Service configuration.

## Project Structure

```
AppServiceManager/
??? Program.cs                  # Main application code
??? AppServiceManager.csproj    # Project file
??? README.md                   # This file
??? publishProfile.xml          # Downloaded publish profile (generated)
??? .pulumi-home/               # Pulumi home directory (generated)
??? .pulumi-backend/            # Local Pulumi state (generated)
```

## Key Technologies

- **Pulumi**: Infrastructure as Code framework
- **Azure SDK**: Direct Azure API integration
- **Azure App Service**: Web application hosting
- **Application Insights**: Application monitoring
- **User Secrets**: Secure local configuration

## Troubleshooting

### Authentication Issues

Ensure you're authenticated with Azure using one of:
- `az login` (Azure CLI)
- Visual Studio Azure account
- Managed Identity (when running in Azure)

### Missing App Service Plan

The specified App Service Plan must exist before running. Create it manually or with another tool.

### Pulumi State

This project uses a local file-based Pulumi backend stored in `.pulumi-backend/`. Don't delete this folder unless you want to lose state tracking.

## Security Notes

?? **Never commit your `secrets.json` file or `.pulumi-backend/` directory to source control!**

The `.gitignore` should include:
```
secrets.json
.pulumi-home/
.pulumi-backend/
publishProfile.xml
```

## License

MIT
