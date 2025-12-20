using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.AppService;
using Azure.ResourceManager.AppService.Models;
using Microsoft.Extensions.Configuration;
using Pulumi;
using Pulumi.Automation;
using Pulumi.AzureNative;
using Pulumi.AzureNative.ApplicationInsights;
using Pulumi.AzureNative.Web;
using Pulumi.AzureNative.Web.Inputs;

// ------------------------------------------------------------

// Load configuration from User Secrets
var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();

// Flip this to true when you want to delete the app service.
var destroy = bool.TryParse(configuration["Destroy"], out var d) && d;

// App Service (Web App)
var WebAppName =
    configuration["WebAppName"] ?? throw new InvalidOperationException("WebAppName is required");

// Publish profile download target
var PublishProfilePath = configuration["PublishProfilePath"] ?? "publishProfile.xml";

// Hardcoded inputs (keep it simple)
// ------------------------------------------------------------
var ProjectName = configuration["ProjectName"] ?? "appservice-manager";

// Use the web app name as the stack name for easy targeting/destroy
var StackName = WebAppName;

// Explicit Azure scope
var SubscriptionId =
    configuration["Azure:SubscriptionId"]
    ?? throw new InvalidOperationException("Azure:SubscriptionId is required");
var TenantId =
    configuration["Azure:TenantId"]
    ?? throw new InvalidOperationException("Azure:TenantId is required");

var Location = configuration["Azure:Location"] ?? "eastus2";
var ResourceGroupName =
    configuration["Azure:ResourceGroupName"]
    ?? throw new InvalidOperationException("Azure:ResourceGroupName is required");

// Existing App Service Plan (must already exist)
var AppServicePlanResourceGroupName =
    configuration["AppServicePlan:ResourceGroupName"]
    ?? throw new InvalidOperationException("AppServicePlan:ResourceGroupName is required");
var AppServicePlanName =
    configuration["AppServicePlan:Name"]
    ?? throw new InvalidOperationException("AppServicePlan:Name is required");

// Custom app settings (name/value pairs) - loaded from configuration
var CustomAppSettings = configuration
    .GetSection("AppSettings")
    .GetChildren()
    .ToDictionary(x => x.Key, x => x.Value ?? string.Empty);

// This is the actual flag behind “Download publish profile”.
const bool AllowBasicPublishingCredentials = true;

// No app settings for now.

try
{
    var program = PulumiFn.Create(() =>
    {
        var azureProvider = new Provider(
            "azure",
            new ProviderArgs { SubscriptionId = SubscriptionId, TenantId = TenantId }
        );

        // Fetch existing App Service Plan (assumed created already)
        var plan = GetAppServicePlan.Invoke(
            new GetAppServicePlanInvokeArgs
            {
                Name = AppServicePlanName,
                ResourceGroupName = AppServicePlanResourceGroupName,
            }
        );

        // Application Insights (same name as the web app)
        var appInsights = new Component(
            $"{WebAppName}-appinsights",
            new ComponentArgs
            {
                ResourceGroupName = ResourceGroupName,
                ResourceName = WebAppName,
                Location = Location,
                ApplicationType = "web",
                Kind = "web",
                IngestionMode = "ApplicationInsights",
            },
            new CustomResourceOptions { Provider = azureProvider }
        );

        var app = new WebApp(
            WebAppName,
            new WebAppArgs
            {
                Name = WebAppName,
                ResourceGroupName = ResourceGroupName,
                Location = Location,
                ServerFarmId = plan.Apply(p => p.Id),
                HttpsOnly = true,
                ClientAffinityEnabled = false,
                SiteConfig = new SiteConfigArgs
                {
                    AlwaysOn = true,
                    NetFrameworkVersion = "v10.0",
                    LinuxFxVersion = "DOTNETCORE|10.0",
                    AppSettings = new List<NameValuePairArgs>
                    {
                        new()
                        {
                            Name = "APPINSIGHTS_INSTRUMENTATIONKEY",
                            Value = appInsights.InstrumentationKey,
                        },
                        new()
                        {
                            Name = "APPLICATIONINSIGHTS_CONNECTION_STRING",
                            Value = appInsights.ConnectionString,
                        },
                        // Enable Application Insights auto-instrumentation (codeless attach)
                        new()
                        {
                            Name = "ApplicationInsightsAgent_EXTENSION_VERSION",
                            Value = "~3",
                        },
                        new()
                        {
                            Name = "XDT_MicrosoftApplicationInsights_Mode",
                            Value = "Recommended",
                        },
                    }
                        .Concat(
                            CustomAppSettings.Select(kvp => new NameValuePairArgs
                            {
                                Name = kvp.Key,
                                Value = kvp.Value,
                            })
                        )
                        .ToList(),
                },
            },
            new CustomResourceOptions { Provider = azureProvider, DependsOn = { appInsights } }
        );

        // ARM id shape: .../sites/{name}/basicPublishingCredentialsPolicies/scm
        _ = new WebAppScmAllowed(
            $"{WebAppName}-scmAllowed",
            new WebAppScmAllowedArgs
            {
                Name = app.Name,
                ResourceGroupName = ResourceGroupName,
                Allow = AllowBasicPublishingCredentials,
            },
            new CustomResourceOptions
            {
                Parent = app,
                DependsOn = { app },
                Provider = azureProvider,
            }
        );

        return new Dictionary<string, object?>
        {
            ["resourceGroup"] = ResourceGroupName,
            ["appName"] = app.Name,
            ["defaultHostname"] = app.DefaultHostName,
            ["appInsightsName"] = appInsights.Name,
            ["appInsightsInstrumentationKey"] = appInsights.InstrumentationKey,
            ["appInsightsConnectionString"] = appInsights.ConnectionString,
        };
    });

    // Force a local backend so we don't hit any previously configured remote (e.g., Azure Blob).
    var workDir = Directory.GetCurrentDirectory();
    var pulumiHome = Path.Combine(workDir, ".pulumi-home");
    var backendDir = Path.Combine(workDir, ".pulumi-backend");
    Directory.CreateDirectory(pulumiHome);
    Directory.CreateDirectory(backendDir);
    var backendUrl = $"file://{backendDir.Replace("\\", "/")}";

    Environment.SetEnvironmentVariable("PULUMI_BACKEND_URL", backendUrl);
    Environment.SetEnvironmentVariable("PULUMI_HOME", pulumiHome);

    // Make subscription/tenant explicit for the provider (avoids hidden CLI context).
    Environment.SetEnvironmentVariable("ARM_SUBSCRIPTION_ID", SubscriptionId);
    Environment.SetEnvironmentVariable("ARM_TENANT_ID", TenantId);

    var stack = await LocalWorkspace.CreateOrSelectStackAsync(
        new InlineProgramArgs(ProjectName, StackName, program)
    );

    await stack.Workspace.InstallPluginAsync("azure-native", "v3.11.0");

    Console.WriteLine($"Stack: {StackName} (project: {ProjectName})");

    if (destroy)
    {
        await stack.DestroyAsync(
            new DestroyOptions
            {
                OnStandardOutput = Console.WriteLine,
                OnStandardError = Console.Error.WriteLine,
            }
        );
        await stack.Workspace.RemoveStackAsync(StackName);
        Console.WriteLine("Destroyed.");
        return 0;
    }

    var up = await stack.UpAsync(
        new UpOptions
        {
            OnStandardOutput = Console.WriteLine,
            OnStandardError = Console.Error.WriteLine,
        }
    );
    Console.WriteLine("Updated.");
    foreach (var output in up.Outputs)
        Console.WriteLine($"{output.Key}: {output.Value.Value}");

    await DownloadPublishProfileAsync(ResourceGroupName, WebAppName, PublishProfilePath);
    Console.WriteLine($"Publish profile saved to {PublishProfilePath}.");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex);
    return 1;
}

static async Task DownloadPublishProfileAsync(
    string resourceGroup,
    string webAppName,
    string outputPath
)
{
    var credential = new DefaultAzureCredential();
    var armClient = new ArmClient(credential);

    var subscriptionId =
        Environment.GetEnvironmentVariable("ARM_SUBSCRIPTION_ID")
        ?? throw new InvalidOperationException("ARM_SUBSCRIPTION_ID environment variable not set");

    var webAppResourceId = WebSiteResource.CreateResourceIdentifier(
        subscriptionId,
        resourceGroup,
        webAppName
    );

    var webApp = armClient.GetWebSiteResource(webAppResourceId);

    var options = new CsmPublishingProfile { Format = PublishingProfileFormat.WebDeploy };

    var publishingProfileStream = await webApp.GetPublishingProfileXmlWithSecretsAsync(options);

    using var reader = new StreamReader(publishingProfileStream.Value);
    var profileContent = await reader.ReadToEndAsync();
    await File.WriteAllTextAsync(outputPath, profileContent);
}