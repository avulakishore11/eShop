// AddApplicationServices() (and the Aspire components it calls, like AddAzureNpgsqlDataSource
// and AddServiceBusEventBus) is written against IHostApplicationBuilder, but the Functions
// Worker SDK's classic hosting model (ConfigureFunctionsWorkerDefaults) only builds an
// IHostBuilder. Bridge the two: configure services/configuration on a throwaway
// HostApplicationBuilder, then copy them into the Functions host instead of building it.
var appServicesBuilder = Host.CreateApplicationBuilder(args);
appServicesBuilder.AddApplicationServices();

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureAppConfiguration(config => Microsoft.Extensions.Configuration.ChainedBuilderExtensions.AddConfiguration(config, appServicesBuilder.Configuration))
    .ConfigureServices(services =>
    {
        foreach (var descriptor in appServicesBuilder.Services)
        {
            services.Add(descriptor);
        }
    })
    .Build();

await host.RunAsync();
