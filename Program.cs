// Program.cs
// Entry point for the .NET isolated-worker Azure Functions host.
//
// References:
// - Isolated worker guide: https://learn.microsoft.com/en-us/azure/azure-functions/dotnet-isolated-process-guide
// - Dependency injection in .NET isolated Functions: https://learn.microsoft.com/en-us/azure/azure-functions/dotnet-isolated-process-guide#dependency-injection
// - Azure.Data.Tables client registration pattern: https://learn.microsoft.com/en-us/dotnet/api/overview/azure/data.tables-readme

using Azure.Data.Tables;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices((context, services) =>
    {
        // Register a singleton TableServiceClient using the connection string
        // configured in local.settings.json (local dev) or Application Settings (Azure).
        services.AddSingleton(sp =>
        {
            var configuration = sp.GetRequiredService<IConfiguration>();
            var connectionString = configuration["TableStorageConnectionString"]
                ?? configuration["AzureWebJobsStorage"]
                ?? throw new InvalidOperationException(
                    "TableStorageConnectionString (or AzureWebJobsStorage) is not configured.");

            return new TableServiceClient(connectionString);
        });
    })
    .Build();

host.Run();