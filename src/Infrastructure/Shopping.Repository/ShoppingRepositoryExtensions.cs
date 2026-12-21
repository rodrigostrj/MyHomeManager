using System.Reflection;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Repository.Persistence;
using Shopping.Repository.Persistence.Json;

namespace Shopping.Repository;

public static class ShoppingRepositoryExtensions
{
    /// <summary>Registers the Marten event store and the Shopping persistence ports.</summary>
    public static IServiceCollection AddShoppingPersistence(this IServiceCollection services, string connectionString)
    {
        services.AddMarten(options =>
            {
                options.Connection(connectionString);


                options.UseSystemTextJsonForSerialization(
                    configure: json =>
                    {
                        json.Converters.Add(new ItemNameJsonConverter());
                        json.Converters.Add(new QuantityJsonConverter());
                        json.Converters.Add(new StoreJsonConverter());
                        json.Converters.Add(new ListNameJsonConverter());
                    });

                foreach (var eventType in EventTypes())
                    options.Events.AddEventType(eventType);
            })
            .UseLightweightSessions();

        services.AddScoped<IShoppingListRepository, MartenShoppingListRepository>();
        services.AddScoped<IUnitOfWork, MartenUnitOfWork>();

        return services;
    }

    private static IEnumerable<Type> EventTypes() =>
        typeof(IDomainEvent).Assembly.GetTypes()
            .Where(type => typeof(IDomainEvent).IsAssignableFrom(type) && type is { IsClass: true, IsAbstract: false });
}
