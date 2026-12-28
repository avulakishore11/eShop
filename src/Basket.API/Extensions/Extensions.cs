using System.Net;
using System.Text.Json.Serialization;
using StackExchange.Redis;
using eShop.Basket.API.Repositories;
using eShop.Basket.API.IntegrationEvents.EventHandling;
using eShop.Basket.API.IntegrationEvents.EventHandling.Events;

namespace eShop.Basket.API.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.AddDefaultAuthentication();

        builder.AddBasketRedis("redis");

        builder.Services.AddSingleton<IBasketRepository, RedisBasketRepository>();

        builder.AddServiceBusEventBus("eventbus")
               .AddSubscription<OrderStartedIntegrationEvent, OrderStartedIntegrationEventHandler>()
               .ConfigureJsonOptions(options => options.TypeInfoResolverChain.Add(IntegrationEventContext.Default));
    }

    private static void AddBasketRedis(this IHostApplicationBuilder builder, string connectionName)
    {
        var redis = builder.AddRedisClientBuilder(connectionName);

        // Azure Managed Redis has no password here: sign in with the app's managed identity instead.
        // A local Redis (for example the Aspire container) keeps using its connection string as is.
        var options = ConfigurationOptions.Parse(builder.Configuration.GetConnectionString(connectionName) ?? "");
        var isAzureRedis = options.EndPoints.OfType<DnsEndPoint>()
            .Any(e => e.Host.EndsWith(".redis.azure.net", StringComparison.OrdinalIgnoreCase));

        if (isAzureRedis && string.IsNullOrEmpty(options.Password))
        {
            redis.WithAzureAuthentication();
        }
    }
}

[JsonSerializable(typeof(OrderStartedIntegrationEvent))]
partial class IntegrationEventContext : JsonSerializerContext
{

}
