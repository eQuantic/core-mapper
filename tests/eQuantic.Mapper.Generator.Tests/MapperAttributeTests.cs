namespace eQuantic.Mapper.Generator.Tests;

public class MapperAttributeTests
{
    private const string Models = """
        namespace Shop;

        public class Tenant { public string Id { get; set; } = ""; }
        public class Source { public string? Name { get; set; } public string? Nick { get; set; } }
        public class Destination { public string Name { get; set; } = "unset"; public string Nick { get; set; } = "unset"; }

        """;

    [TestCase("typeof(Tenant)")]
    [TestCase("typeof(Tenant), true")]
    [TestCase("typeof(Tenant), false")]
    [TestCase("typeof(Tenant), true, false")]
    [TestCase("typeof(Tenant), VerifyNullability = true")]
    [TestCase("context: typeof(Tenant), verifyNullability: true")]
    [TestCase("typeof(Tenant), Direction = MapperDirection.Forward")]
    public void The_context_is_kept_whatever_follows_it(string arguments)
    {
        var generated = GeneratedMapper.From(Models + $$"""
            [Mapper(typeof(Source), typeof(Destination), {{arguments}})]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() => new ShopMapper(null!) { Context = new Tenant { Id = "acme" } }.Context!.Id;
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("acme"));
        Assert.That(generated.InterfacesOf("ShopMapper"), Is.EqualTo(new[] { "IMapper<Source, Destination, Tenant>" }));
    }

    [TestCase("true", ExpectedResult = "Ana/unset")]
    [TestCase("true, false", ExpectedResult = "Ana/unset")]
    [TestCase("false", ExpectedResult = "Ana/")]
    [TestCase("false, false", ExpectedResult = "Ana/")]
    [TestCase("typeof(Tenant), true", ExpectedResult = "Ana/unset")]
    [TestCase("typeof(Tenant), true, false", ExpectedResult = "Ana/unset")]
    [TestCase("typeof(Tenant), false", ExpectedResult = "Ana/")]
    public object? VerifyNullability_is_read_from_every_constructor(string arguments)
    {
        return GeneratedMapper.From(Models + $$"""
            [Mapper(typeof(Source), typeof(Destination), {{arguments}})]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run()
                {
                    var destination = new ShopMapper(null!).Map(new Source { Name = "Ana" })!;
                    return destination.Name + "/" + destination.Nick;
                }
            }
            """).Run();
    }

    [TestCase("true, true")]
    [TestCase("false, true")]
    [TestCase("typeof(Tenant), true, true")]
    [TestCase("typeof(Tenant), false, true")]
    [TestCase("OmitConstructor = true")]
    public void OmitConstructor_is_read_from_every_constructor(string arguments)
    {
        var generated = GeneratedMapper.From(Models + $$"""
            [Mapper(typeof(Source), typeof(Destination), {{arguments}})]
            public partial class ShopMapper : IMapper
            {
                public ShopMapper(IMapperFactory mapperFactory) => MapperFactory = mapperFactory;
            }

            public static class Scenario
            {
                public static object? Run() => new ShopMapper(null!).Map(new Source { Name = "Ana" })!.Name;
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana"));
    }
}
