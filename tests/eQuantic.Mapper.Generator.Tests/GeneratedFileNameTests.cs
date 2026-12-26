namespace eQuantic.Mapper.Generator.Tests;

/// <summary>
/// Two generated files with one name make the generator throw, and then no mapper of the project is generated.
/// </summary>
public class GeneratedFileNameTests
{
    private const string Models = """
        public class Source { public string Name { get; set; } = ""; }
        public class Destination { public string Name { get; set; } = ""; }

        """;

    [Test]
    public void Mappers_in_different_namespaces_can_have_the_same_name()
    {
        var generated = GeneratedMapper.From(Models + """
            namespace Shop
            {
                [Mapper(typeof(Source), typeof(Destination))]
                public partial class NameMapper : IMapper;
            }

            namespace Shop.Billing
            {
                [Mapper(typeof(Destination), typeof(Source))]
                public partial class NameMapper : IMapper;
            }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class NameMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() => string.Join(" ",
                    new Shop.NameMapper(null!).Map(new Source { Name = "Ana" })!.Name,
                    new Shop.Billing.NameMapper(null!).Map(new Destination { Name = "Bia" })!.Name,
                    new NameMapper(null!).Map(new Source { Name = "Caio" })!.Name);
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana Bia Caio"));
    }

    [Test]
    public void Mapper_names_can_differ_only_by_case()
    {
        // The compiler compares the names of the generated files without looking at the case
        var generated = GeneratedMapper.From(Models + """
            namespace Shop
            {
                [Mapper(typeof(Source), typeof(Destination))]
                public partial class CrmMapper : IMapper;

                [Mapper(typeof(Destination), typeof(Source))]
                public partial class CRMMapper : IMapper;
            }

            public static class Scenario
            {
                public static object? Run() => string.Join(" ",
                    new Shop.CrmMapper(null!).Map(new Source { Name = "Ana" })!.Name,
                    new Shop.CRMMapper(null!).Map(new Destination { Name = "Bia" })!.Name);
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana Bia"));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void A_mapper_can_be_declared_in_two_files(bool attributeFirst)
    {
        const string declaration = """
            [Mapper(typeof(Source), typeof(Destination))]
            public partial class NameMapper : IMapper;

            """;
        const string customLogic = """
            public partial class NameMapper
            {
                partial void AfterConstructor() => OnAfterMap += (_, args) => args.Destination!.Name += "!";
            }

            """;
        const string scenario = Models + """
            public static class Scenario
            {
                public static object? Run() => new NameMapper(null!).Map(new Source { Name = "Ana" })!.Name;
            }
            """;

        var generated = attributeFirst
            ? GeneratedMapper.From(declaration, customLogic, scenario)
            : GeneratedMapper.From(customLogic, declaration, scenario);

        Assert.That(generated.Run(), Is.EqualTo("Ana!"));
        Assert.That(generated.Sources, Has.Count.EqualTo(1));
    }
}
