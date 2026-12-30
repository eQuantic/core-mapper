using Microsoft.CodeAnalysis;

namespace eQuantic.Mapper.Generator.Tests;

/// <summary>
/// A <c>[MapWhen]</c> hides a value, so one the generator cannot use has to hide it too: a condition that is
/// dropped maps the property for everyone.
/// </summary>
public class ConditionalMappingTests
{
    // A name the source does not have, an expression without the argument that says it is one, and nothing at all
    [TestCase("\"IsVisibel\"")]
    [TestCase("\"IsVisible == true\"")]
    [TestCase("\"\"")]
    [TestCase("null!")]
    [TestCase("\"\", true")]
    [TestCase("\"  \", true")]
    [TestCase("null!, true")]
    // An expression that needs the context of a mapper that has none
    [TestCase("\"Context?.Admin == true\", true")]
    [TestCase("\"source.IsVisible || Context!.Admin\", true")]
    [TestCase("\"this.Context?.Admin == true\", true")]
    public void A_condition_that_cannot_be_used_does_not_let_the_value_through(string arguments)
    {
        var generated = GeneratedMapper.From($$"""
            namespace Shop;

            public class Source { public bool IsVisible { get; set; } public string Secret { get; set; } = ""; }
            public class Destination { [MapWhen({{arguments}})] public string Secret { get; set; } = "hidden"; }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopAsyncMapper : IAsyncMapper;

            public static class Scenario
            {
                public static object? Run()
                {
                    var source = new Source { IsVisible = true, Secret = "leaked" };
                    var created = new ShopMapper(null!).Map(source);
                    var updated = new ShopMapper(null!).Map(source, new Destination { Secret = "kept" });
                    var createdAsync = new ShopAsyncMapper(null!).MapAsync(source).Result;
                    return $"{created!.Secret} {updated!.Secret} {createdAsync!.Secret}";
                }
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("hidden kept hidden"));
    }

    [TestCase("\"IsVisibel\"")]
    [TestCase("\"Context?.Admin == true\", true")]
    public void A_condition_that_cannot_be_used_does_not_let_the_value_into_a_record(string arguments)
    {
        Assert.That(GeneratedMapper.From($$"""
            namespace Shop;

            public class Source { public string Name { get; set; } = ""; public string? Secret { get; set; } }
            public record Destination(string Name, [property: MapWhen({{arguments}})] string? Secret)
            {
                [MapWhen({{arguments}}), MapFrom(typeof(Source), "Secret")] public string? Copy { get; init; }
            }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run()
                {
                    var source = new Source { Name = "Ana", Secret = "leaked" };
                    var mapper = new ShopMapper(null!);
                    return $"{mapper.Map(source)} {mapper.Map(source, new Destination("Rui", "kept"))}";
                }
            }
            """).Run(), Is.EqualTo(
            "Destination { Name = Ana, Secret = , Copy =  } Destination { Name = Ana, Secret = kept, Copy =  }"));
    }

    // The condition only reads the property, so one that is not mapped itself is as good as any other
    [TestCase("public bool IsVisible => Secret == \"shown\";")]
    [TestCase("[NotMapped] public bool IsVisible => Secret == \"shown\";")]
    [TestCase("[NotMapped] public bool IsVisible { get => Secret == \"shown\"; set { } }")]
    [TestCase("public bool? IsVisible => Secret == \"shown\" ? true : null;")]
    [TestCase("public string? IsVisible => Secret == \"shown\" ? \"yes\" : null;")]
    [TestCase("public object? IsVisible => Secret == \"shown\" ? new object() : null;")]
    public void A_condition_can_be_a_property_that_is_only_read(string property)
    {
        var generated = GeneratedMapper.From($$"""
            namespace Shop;

            public abstract class Base { public string Secret { get; set; } = ""; {{property}} }
            public class Source : Base;
            public class Destination { [MapWhen("IsVisible")] public string Secret { get; set; } = "hidden"; }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run()
                {
                    var mapper = new ShopMapper(null!);
                    return mapper.Map(new Source { Secret = "shown" })!.Secret + " " + mapper.Map(new Source { Secret = "leaked" })!.Secret;
                }
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("shown hidden"));
        Assert.That(generated.Diagnostics, Is.Empty);
    }

    // The word is there, but it is not the context of the mapper
    [TestCase("source.HasContext")]
    [TestCase("source.Context == \\\"open\\\"")]
    [TestCase("source?.Context == \\\"open\\\"")]
    [TestCase("source.Secret != \\\"Context\\\" && source.HasContext")]
    public void An_expression_that_only_looks_like_it_reads_the_context_is_used(string expression)
    {
        var generated = GeneratedMapper.From($$"""
            namespace Shop;

            public class Source
            {
                public bool HasContext { get; set; }
                public string Context { get; set; } = "";
                public string Secret { get; set; } = "";
            }

            public class Destination { [MapWhen("{{expression}}", true)] public string Secret { get; set; } = "hidden"; }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run()
                {
                    var mapper = new ShopMapper(null!);
                    return mapper.Map(new Source { Secret = "shown", HasContext = true, Context = "open" })!.Secret + " " +
                           mapper.Map(new Source { Secret = "leaked" })!.Secret;
                }
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("shown hidden"));
        Assert.That(generated.Diagnostics, Is.Empty);
    }

    [Test]
    public void The_context_can_be_a_member_the_mapper_declares_itself()
    {
        var generated = GeneratedMapper.From("""
            namespace Shop;

            public class Viewer { public bool Admin { get; set; } }
            public class Source { public string Secret { get; set; } = ""; }
            public class Destination { [MapWhen("Context?.Admin == true", true)] public string Secret { get; set; } = "hidden"; }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper
            {
                public Viewer? Context { get; set; }
            }

            public static class Scenario
            {
                public static object? Run()
                {
                    var source = new Source { Secret = "shown" };
                    return new ShopMapper(null!) { Context = new Viewer { Admin = true } }.Map(source)!.Secret + " " +
                           new ShopMapper(null!).Map(source)!.Secret;
                }
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("shown hidden"));
        Assert.That(generated.Diagnostics, Is.Empty);
    }
}
