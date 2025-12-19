# AppServiceManager

Pulumi-driven provisioning for Azure App Service plus Application Insights, using local User Secrets for configuration and a local Pulumi backend for state.

## Features

- Automates App Service creation/updates against an existing App Service Plan
- Creates Application Insights and wires connection details into app settings
- Pulls custom app settings from User Secrets and applies them to the site
- Downloads the publish profile after each successful `up`
- Supports teardown by toggling a `Destroy` flag

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Azure subscription with rights to create resources in the target resource group
- Azure authentication available to the host (Azure CLI login, VS account, or Managed Identity)
- An existing App Service Plan (name + resource group)

## Quick Start

1) Restore dependencies

```bash
dotnet restore
```

2) Initialize User Secrets and provide configuration

```bash
dotnet user-secrets init

# Required
dotnet user-secrets set "WebAppName" "your-webapp-name"
dotnet user-secrets set "Azure:SubscriptionId" "your-subscription-id"
dotnet user-secrets set "Azure:TenantId" "your-tenant-id"
dotnet user-secrets set "Azure:ResourceGroupName" "your-resource-group"
dotnet user-secrets set "AppServicePlan:ResourceGroupName" "your-plan-rg"
dotnet user-secrets set "AppServicePlan:Name" "your-plan-name"

# Optional
dotnet user-secrets set "Azure:Location" "eastus2"
dotnet user-secrets set "ProjectName" "appservice-manager"
dotnet user-secrets set "PublishProfilePath" "publishProfile.xml"
dotnet user-secrets set "Destroy" "false"

# Custom app settings (repeat as needed)
dotnet user-secrets set "AppSettings:ApiKey" "your-api-key"
```

3) Verify what is stored

```bash
dotnet user-secrets list
```

4) Deploy

```bash
dotnet run
```

What happens:
1. Pulumi uses a file-based backend in `.pulumi-backend/` and home in `.pulumi-home/` (created automatically).
2. App Service and Application Insights are created/updated using the existing App Service Plan.
3. Custom app settings and Application Insights keys are applied.
4. The publish profile is downloaded to `publishProfile.xml` (or your override path).

5) Destroy (optional)

```bash
dotnet user-secrets set "Destroy" "true"
dotnet run
dotnet user-secrets set "Destroy" "false"
```

## Configuration Reference

### Required

| Setting | Description |
|---------|-------------|
| `WebAppName` | Name of the target Azure App Service |
| `Azure:SubscriptionId` | Azure subscription ID |
| `Azure:TenantId` | Azure tenant ID |
| `Azure:ResourceGroupName` | Resource group where the web app will live |
| `AppServicePlan:ResourceGroupName` | Resource group of the existing App Service Plan |
| `AppServicePlan:Name` | Name of the existing App Service Plan |

### Optional

| Setting | Default | Description |
|---------|---------|-------------|
| `ProjectName` | `appservice-manager` | Pulumi project name |
| `PublishProfilePath` | `publishProfile.xml` | Path to save the publish profile |
| `Azure:Location` | `eastus2` | Azure region |
| `Destroy` | `false` | `true` triggers teardown instead of deployment |

### App Settings

Use the `AppSettings:` prefix for custom settings. Each key/value becomes an App Service setting:

```bash
dotnet user-secrets set "AppSettings:ConnectionString" "your-connection-string"
```

## Project Layout

```
AppServiceManager/
├─ Program.cs                # Pulumi inline program
├─ AppServiceManager.csproj  # Project file
├─ README.md                 # This guide
├─ publishProfile.xml        # Generated publish profile (ignored)
├─ .pulumi-home/             # Pulumi home (generated)
└─ .pulumi-backend/          # Local Pulumi state (generated)
```

## Notes and Troubleshooting

- Ensure you are logged in to Azure (`az login` or equivalent) before running.
- The App Service Plan must exist; this project does not create it.
- State lives under `.pulumi-backend/`; deleting it will orphan resources from Pulumi's view.
- Application Insights is named after the web app and shares its resource group.

## Security

Never commit secrets or local Pulumi state. Keep the following ignored:

```
secrets.json
.pulumi-home/
.pulumi-backend/
publishProfile.xml
```

## License

MIT
