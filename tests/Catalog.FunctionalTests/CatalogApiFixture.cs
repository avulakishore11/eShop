using System.Reflection;
using System.Threading;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Azure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace eShop.Catalog.FunctionalTests;

public sealed class CatalogApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly IHost _app;

    public IResourceBuilder<PostgresServerResource> Postgres { get; private set; }
    public IResourceBuilder<PostgresDatabaseResource> CatalogDb { get; private set; }
    public IResourceBuilder<AzureServiceBusResource> ServiceBus { get; private set; }
    private string _postgresConnectionString;
    private string _serviceBusConnectionString;

    public CatalogApiFixture()
    {
        var options = new DistributedApplicationOptions { AssemblyName = typeof(CatalogApiFixture).Assembly.FullName, DisableDashboard = true };
        var appBuilder = DistributedApplication.CreateBuilder(options);

        Postgres = appBuilder.AddPostgres("postgres");
        CatalogDb = Postgres.AddDatabase("CatalogDB");

        var serviceBus = appBuilder.AddAzureServiceBus("eventbus")
            .RunAsEmulator();
        var eventBusTopic = serviceBus.AddServiceBusTopic("event-bus-kaseyadev");
        eventBusTopic.AddServiceBusSubscription("Catalog");
        ServiceBus = serviceBus;

        _app = appBuilder.Build();
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(config =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string>
            {
                { "ConnectionStrings:CatalogDB", _postgresConnectionString },
                { "ConnectionStrings:EventBus", _serviceBusConnectionString },
                });
        });
        return base.CreateHost(builder);
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _app.StopAsync();
        if (_app is IAsyncDisposable asyncDisposable)
        {
            await asyncDisposable.DisposeAsync().ConfigureAwait(false);
        }
        else
        {
            _app.Dispose();
        }
    }

    public async ValueTask InitializeAsync()
    {
        await _app.StartAsync();

        var notificationService = _app.Services.GetRequiredService<ResourceNotificationService>();
        await notificationService.WaitForResourceHealthyAsync(CatalogDb.Resource.Name, CancellationToken.None);
        await notificationService.WaitForResourceHealthyAsync(ServiceBus.Resource.Name, CancellationToken.None);

        _postgresConnectionString = await CatalogDb.Resource.ConnectionStringExpression.GetValueAsync(CancellationToken.None);
        _serviceBusConnectionString = await ServiceBus.Resource.ConnectionStringExpression.GetValueAsync(CancellationToken.None);
    }
}
