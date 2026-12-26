namespace eQuantic.Mapper.Generator.Tests;

public class MapperDirectionTests
{
    private const string Models = """
        namespace Shop;

        public class Source { public string Name { get; set; } = ""; }
        public class Destination { public string Name { get; set; } = ""; }

        """;

    [TestCase("[Mapper(typeof(Source), typeof(Destination))]")]
    [TestCase("[Mapper(typeof(Source), typeof(Destination), MapperDirection.Forward)]")]
    [TestCase("[Mapper(typeof(Source), typeof(Destination), Direction = MapperDirection.Forward)]")]
    public void Forward_generates_only_the_forward_mapper(string attribute)
    {
        var generated = GeneratedMapper.From(Models + attribute + """

            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() => new ShopMapper(null!).Map(new Source { Name = "Ana" })!.Name;
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana"));
        Assert.That(generated.InterfacesOf("ShopMapper"), Is.EqualTo(new[] { "IMapper<Source, Destination>" }));
    }

    [TestCase("[Mapper(typeof(Source), typeof(Destination), MapperDirection.Reverse)]")]
    [TestCase("[Mapper(typeof(Source), typeof(Destination), Direction = MapperDirection.Reverse)]")]
    public void Reverse_generates_only_the_reverse_mapper(string attribute)
    {
        var generated = GeneratedMapper.From(Models + attribute + """

            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() => new ShopMapper(null!).Map(new Destination { Name = "Ana" })!.Name;
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana"));
        Assert.That(generated.InterfacesOf("ShopMapper"), Is.EqualTo(new[] { "IMapper<Destination, Source>" }));
    }

    [Test]
    public void Bidirectional_generates_both_mappers()
    {
        var generated = GeneratedMapper.From(Models + """
            [Mapper(typeof(Source), typeof(Destination), MapperDirection.Bidirectional)]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run()
                {
                    var mapper = new ShopMapper(null!);
                    return mapper.Map(new Source { Name = "Ana" })!.Name + mapper.Map(new Destination { Name = "Rui" })!.Name;
                }
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("AnaRui"));
        Assert.That(generated.InterfacesOf("ShopMapper"),
            Is.EqualTo(new[] { "IMapper<Source, Destination>", "IMapper<Destination, Source>" }));
    }
}
