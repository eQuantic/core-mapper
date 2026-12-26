using Microsoft.CodeAnalysis;

namespace eQuantic.Mapper.Generator.Tests;

public class MapperDiagnosticsTests
{
    [TestCase("int", "string")]
    [TestCase("int", "long")]
    [TestCase("decimal", "double")]
    [TestCase("Guid", "string")]
    [TestCase("string", "Guid")]
    [TestCase("int?", "DayOfWeek")]
    [TestCase("List<int>", "string")]
    [TestCase("List<int>", "HashSet<int>")]
    public void Types_the_generator_cannot_convert_are_reported(string sourceType, string destinationType)
    {
        var generated = GeneratedMapper.From($$"""
            namespace Shop;

            public class Source { public {{sourceType}} Value { get; set; } = default!; }
            public class Destination { public {{destinationType}} Value { get; set; } = default!; }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;
            """);

        generated.AssertCompiles();
        var diagnostic = generated.Diagnostics.Single();
        Assert.Multiple(() =>
        {
            Assert.That(diagnostic.Id, Is.EqualTo("EQMAP001"));
            Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Warning));
            Assert.That(diagnostic.GetMessage(), Does.Contain("'Source.Value'").And.Contain("'Destination.Value'")
                .And.Contain($"'{sourceType}'").And.Contain($"'{destinationType}'"));
            Assert.That(TextAt(diagnostic), Does.StartWith("Mapper(typeof(Source)"));
        });
    }

    [Test]
    public void A_property_marked_NotMapped_is_not_reported()
    {
        var generated = GeneratedMapper.From("""
            namespace Shop;

            public class Source { public int Value { get; set; } }
            public class Destination { [NotMapped] public string Value { get; set; } = ""; }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;
            """);

        generated.AssertCompiles();
        Assert.That(generated.Diagnostics, Is.Empty);
    }

    [Test]
    public void A_pragma_around_the_mapper_silences_the_report()
    {
        var generated = GeneratedMapper.From("""
            namespace Shop;

            public class Source { public int Value { get; set; } }
            public class Destination { public string Value { get; set; } = ""; }

            #pragma warning disable EQMAP001
            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;
            #pragma warning restore EQMAP001
            """);

        Assert.That(generated.Diagnostics, Is.Empty);
    }

    [TestCase("\"Missing\"", "Missing")]
    [TestCase("\"Address.Missing\"", "Address.Missing")]
    [TestCase("\"Missing.Street\"", "Missing.Street")]
    [TestCase("new[] { \"Name\", \"Missing\" }, MapperPropertyAggregation.Concatenate", "Missing")]
    [TestCase("new[] { \"Name\", \"Address.Missing\" }, MapperPropertyAggregation.Concatenate", "Address.Missing")]
    public void A_MapFrom_name_that_does_not_exist_is_reported(string arguments, string missing)
    {
        var generated = GeneratedMapper.From($$"""
            namespace Shop;

            public class Address { public string Street { get; set; } = ""; }
            public class Source { public string Name { get; set; } = ""; public Address Address { get; set; } = new(); }
            public class Destination
            {
                [MapFrom(typeof(Source), {{arguments}})]
                public string Value { get; set; } = "";
            }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;
            """);

        generated.AssertCompiles();
        var diagnostic = generated.Diagnostics.Single();
        Assert.Multiple(() =>
        {
            Assert.That(diagnostic.Id, Is.EqualTo("EQMAP002"));
            Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Warning));
            Assert.That(diagnostic.GetMessage(), Does.Contain("'Destination.Value'").And.Contain($"'{missing}'").And.Contain("'Source'"));
            Assert.That(TextAt(diagnostic), Does.StartWith("MapFrom(typeof(Source)"));
        });
    }

    [Test]
    public void A_MapFrom_for_another_source_is_not_reported()
    {
        var generated = GeneratedMapper.From("""
            namespace Shop;

            public class Other { public string Title { get; set; } = ""; }
            public class Source { public string Name { get; set; } = ""; }
            public class Destination
            {
                [MapFrom(typeof(Other), "Title")]
                public string Name { get; set; } = "";
            }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;
            """);

        generated.AssertCompiles();
        Assert.That(generated.Diagnostics, Is.Empty);
    }

    [TestCase("\"IsVisibel\"", "names 'IsVisibel', and 'Source' has no such property to read")]
    [TestCase("\"IsHidden\"", "names 'IsHidden', and 'Source' has no such property to read")]
    [TestCase("\"IsWritten\"", "names 'IsWritten', and 'Source' has no such property to read")]
    [TestCase("\"Age >= 18\"", "names 'Age >= 18', and 'Source' has no such property to read")]
    [TestCase("\"Context?.Admin == true\", true", "reads the context, and 'ShopMapper' has no context type")]
    [TestCase("\"\"", "is empty")]
    [TestCase("null!, true", "is empty")]
    public void A_MapWhen_condition_that_cannot_be_checked_is_reported(string arguments, string problem)
    {
        var generated = GeneratedMapper.From($$"""
            namespace Shop;

            public class Source
            {
                public int Age { get; set; }
                public bool IsWritten { set { } }
                public string Secret { get; set; } = "";
                private bool IsHidden => true;
            }

            public class Destination { [MapWhen({{arguments}})] public string Secret { get; set; } = ""; }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;
            """);

        generated.AssertCompiles();
        var diagnostic = generated.Diagnostics.Single();
        Assert.Multiple(() =>
        {
            Assert.That(diagnostic.Id, Is.EqualTo("EQMAP004"));
            Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Warning));
            Assert.That(diagnostic.GetMessage(), Does.Contain("'Destination.Secret'").And.Contain($"its [MapWhen] {problem}."));
            Assert.That(TextAt(diagnostic), Does.StartWith("MapWhen("));
        });
    }

    [Test]
    public void A_shared_destination_is_reported_only_for_the_mapper_that_cannot_check_the_condition()
    {
        var generated = GeneratedMapper.From("""
            namespace Shop;

            public class Viewer { public bool Admin { get; set; } }
            public class Source { public string Secret { get; set; } = ""; }
            public class Other { public string Name { get; set; } = ""; }
            public class Destination
            {
                public string Name { get; set; } = "";
                [MapWhen("Context?.Admin == true", true)] public string Secret { get; set; } = "";
            }

            [Mapper(typeof(Source), typeof(Destination), typeof(Viewer))]
            public partial class CheckedMapper : IMapper;

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class UncheckedMapper : IMapper;

            // It has no Secret to leave out
            [Mapper(typeof(Other), typeof(Destination))]
            public partial class OtherMapper : IMapper;
            """);

        generated.AssertCompiles();
        Assert.That(generated.Diagnostics.Single().GetMessage(), Does.Contain("'UncheckedMapper'"));
    }

    [Test]
    public void A_required_member_whose_condition_cannot_be_checked_is_reported_once()
    {
        var generated = GeneratedMapper.From("""
            namespace Shop;

            public class Source { public string Secret { get; set; } = ""; }
            public class Destination { [MapWhen("IsVisibel")] public required string Secret { get; init; } }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;
            """);

        generated.AssertCompiles();
        Assert.That(generated.Diagnostics.Select(o => o.Id), Is.EqualTo(new[] { "EQMAP004" }));
    }

    [Test]
    public void A_pragma_around_the_condition_silences_the_report()
    {
        var generated = GeneratedMapper.From("""
            namespace Shop;

            public class Source { public string Secret { get; set; } = ""; }
            public class Destination
            {
            #pragma warning disable EQMAP004
                [MapWhen("Context?.Admin == true", true)]
            #pragma warning restore EQMAP004
                public string Secret { get; set; } = "";
            }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;
            """);

        generated.AssertCompiles();
        Assert.That(generated.Diagnostics, Is.Empty);
    }

    [Test]
    public void The_same_problem_is_reported_once_for_each_place()
    {
        var generated = GeneratedMapper.From("""
            namespace Shop;

            public class Source { public string Name { get; set; } = ""; }
            public class Destination
            {
                [MapFrom(typeof(Source), "Missing")]
                public string Value { get; set; } = "";
            }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopAsyncMapper : IAsyncMapper;
            """);

        generated.AssertCompiles();
        Assert.That(generated.Diagnostics.Select(o => o.Id), Is.EqualTo(new[] { "EQMAP002" }));
    }

    private static string TextAt(Diagnostic diagnostic) =>
        diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);
}
