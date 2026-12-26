namespace eQuantic.Mapper.Generator.Tests;

public class GlobalNamespaceTests
{
    private const string Mapper = """
        [Mapper(typeof(Source), typeof(Destination))]
        public partial class ShopMapper : IMapper;

        public static class Scenario
        {
            public static object? Run() => new ShopMapper(null!).Map(new Source { Name = "Ana" })!.FullName;
        }

        """;

    private const string Models = """
        public class Source { public string Name { get; set; } = ""; }
        public class Destination
        {
            [MapFrom(typeof(Source), nameof(Source.Name))]
            public string FullName { get; set; } = "";
        }

        """;

    [Test]
    public void The_models_and_the_mapper_can_be_in_the_global_namespace()
    {
        Assert.That(GeneratedMapper.From(Mapper + Models).Run(), Is.EqualTo("Ana"));
    }

    [Test]
    public void The_models_can_be_in_the_global_namespace()
    {
        Assert.That(GeneratedMapper.From($"namespace Shop {{ {Mapper} }} {Models}").Run(), Is.EqualTo("Ana"));
    }

    [Test]
    public void The_mapper_can_be_in_the_global_namespace()
    {
        Assert.That(GeneratedMapper.From($"using Shop; {Mapper} namespace Shop {{ {Models} }}").Run(), Is.EqualTo("Ana"));
    }
}
