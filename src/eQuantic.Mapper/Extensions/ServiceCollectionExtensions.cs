using eQuantic.Mapper;
using eQuantic.Mapper.Options;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for IServiceCollection to register mappers.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds mapper services to the specified IServiceCollection.
    /// </summary>
    /// <param name="services">The IServiceCollection to add services to.</param>
    /// <returns>The IServiceCollection so that additional calls can be chained.</returns>
    public static IServiceCollection AddMappers(this IServiceCollection services)
    {
        return services.AddMappers(_ => { });
    }

    /// <summary>
    /// Adds mapper services to the specified IServiceCollection with configuration options.
    /// </summary>
    /// <param name="services">The IServiceCollection to add services to.</param>
    /// <param name="options">The configuration options for the mappers.</param>
    /// <returns>The IServiceCollection so that additional calls can be chained.</returns>
    public static IServiceCollection AddMappers(this IServiceCollection services, Action<MapperOptions>? options)
    {
        var mapperOptions = new MapperOptions();
        options?.Invoke(mapperOptions);

        var types = mapperOptions.GetAssemblies()
            .SelectMany(o => o.GetTypes())
            // A container cannot create a generic mapper without its types, and refuses to start with one
            .Where(o => o is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false } &&
                        o.GetInterfaces().Any(i => i == typeof(IMapper)));
        foreach (var type in types)
        {
            AddMapper(type, typeof(IMapper<,>), typeof(IMapper<,,>), services);
            AddMapper(type, typeof(IAsyncMapper<,>), typeof(IAsyncMapper<,,>), services);
        }

        services.TryAddTransient(typeof(IMapperFactory), typeof(MapperFactory));

        return services;
    }

    /// <summary>
    /// Adds a mapper to the service collection based on the concrete type and interface types.
    /// </summary>
    /// <param name="concreteType">The concrete mapper type.</param>
    /// <param name="interfaceType">The mapper interface type.</param>
    /// <param name="interfaceWithContextType">The mapper interface type with context.</param>
    /// <param name="services">The service collection.</param>
    private static void AddMapper(Type concreteType, Type interfaceType, Type interfaceWithContextType,
        IServiceCollection services)
    {
        var interfaces = concreteType.GetInterfaces().Where(o => o.IsGenericType).ToArray();
        var withContext = interfaces.Where(o => o.GetGenericTypeDefinition() == interfaceWithContextType).ToArray();

        // A bidirectional mapper implements the interface once for each direction
        var withoutContext = interfaces
            .Where(o => o.GetGenericTypeDefinition() == interfaceType &&
                        !withContext.Any(c => HasSameTypes(c, o)));

        foreach (var mapperInterface in withContext.Concat(withoutContext))
        {
            services.AddTransient(mapperInterface, concreteType);
        }
    }

    /// <summary>
    /// Whether both interfaces map the same source to the same destination.
    /// </summary>
    private static bool HasSameTypes(Type first, Type second) =>
        first.GenericTypeArguments[0] == second.GenericTypeArguments[0] &&
        first.GenericTypeArguments[1] == second.GenericTypeArguments[1];
}
