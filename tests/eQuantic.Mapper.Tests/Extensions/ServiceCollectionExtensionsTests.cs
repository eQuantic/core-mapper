using eQuantic.Mapper.Tests.Mappers;
using eQuantic.Mapper.Tests.Models;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.Mapper.Tests.Extensions;

public class ServiceCollectionExtensionsTests
{

    [Test]
    public void ServiceCollectionExtensions_AddMappers_register_mapper_successfully()
    {
        var services = new ServiceCollection();
        services.AddMappers();
        
        var provider = services.BuildServiceProvider();

        var mapperFactory = provider.GetRequiredService<IMapperFactory>();
        var mapper = mapperFactory.GetMapper<ExampleA, ExampleB>();

        mapper.Should().NotBeNull();
    }
    
    [Test]
    public void ServiceCollectionExtensions_AddMappers_register_mapper_with_context_successfully()
    {
        var services = new ServiceCollection();
        services.AddMappers();
        
        var provider = services.BuildServiceProvider();

        var mapperFactory = provider.GetRequiredService<IMapperFactory>();
        var mapper = mapperFactory.GetMapper<ExampleA, ExampleB, ExampleContext>(new ExampleContext());

        mapper.Should().NotBeNull();
    }
    
    [Test]
    public void ServiceCollectionExtensions_AddMappers_register_async_mapper_successfully()
    {
        var services = new ServiceCollection();
        services.AddMappers();
        
        var provider = services.BuildServiceProvider();

        var mapperFactory = provider.GetRequiredService<IMapperFactory>();
        var mapper = mapperFactory.GetAsyncMapper<ExampleA, ExampleB>();

        mapper.Should().NotBeNull();
    }
    
    [Test]
    public void ServiceCollectionExtensions_AddMappers_register_async_mapper_with_context_successfully()
    {
        var services = new ServiceCollection();
        services.AddMappers();
        
        var provider = services.BuildServiceProvider();

        var mapperFactory = provider.GetRequiredService<IMapperFactory>();
        var mapper = mapperFactory.GetAsyncMapper<ExampleA, ExampleB, ExampleContext>(new ExampleContext());

        mapper.Should().NotBeNull();
    }

    [Test]
    public void ServiceCollectionExtensions_AddMappers_register_both_directions_of_a_bidirectional_mapper()
    {
        using var provider = new ServiceCollection().AddMappers().BuildServiceProvider();

        provider.GetService<IMapper<Invoice, InvoiceDto>>().Should().BeOfType<InvoiceMapper>();
        provider.GetService<IMapper<InvoiceDto, Invoice>>().Should().BeOfType<InvoiceMapper>();
        provider.GetService<IAsyncMapper<Invoice, InvoiceDto>>().Should().BeOfType<AsyncInvoiceMapper>();
        provider.GetService<IAsyncMapper<InvoiceDto, Invoice>>().Should().BeOfType<AsyncInvoiceMapper>();
    }

    [Test]
    public void ServiceCollectionExtensions_AddMappers_register_both_directions_of_a_bidirectional_mapper_with_context()
    {
        using var provider = new ServiceCollection().AddMappers().BuildServiceProvider();

        provider.GetService<IMapper<Invoice, InvoiceDto, ExampleContext>>().Should().BeOfType<InvoiceWithContextMapper>();
        provider.GetService<IMapper<InvoiceDto, Invoice, ExampleContext>>().Should().BeOfType<InvoiceWithContextMapper>();
        provider.GetService<IAsyncMapper<Invoice, InvoiceDto, ExampleContext>>().Should().BeOfType<AsyncInvoiceWithContextMapper>();
        provider.GetService<IAsyncMapper<InvoiceDto, Invoice, ExampleContext>>().Should().BeOfType<AsyncInvoiceWithContextMapper>();
    }

    [Test]
    public void ServiceCollectionExtensions_AddMappers_register_a_mapper_with_context_only_with_its_context()
    {
        var services = new ServiceCollection().AddMappers();

        services.Where(o => o.ImplementationType == typeof(InvoiceWithContextMapper)).Select(o => o.ServiceType)
            .Should().BeEquivalentTo([
                typeof(IMapper<Invoice, InvoiceDto, ExampleContext>),
                typeof(IMapper<InvoiceDto, Invoice, ExampleContext>)
            ]);
    }
}
