namespace eQuantic.Mapper.Generator.Tests;

public class AggregationTests
{
    [TestCase("MapperPropertyAggregation.Concatenate", ExpectedResult = "AnaLima")]
    [TestCase("MapperPropertyAggregation.ConcatenateWithSpace", ExpectedResult = "Ana Lima")]
    [TestCase("MapperPropertyAggregation.ConcatenateWithComma", ExpectedResult = "Ana, Lima")]
    [TestCase("MapperPropertyAggregation.ConcatenateWithSeparator, \" - \"", ExpectedResult = "Ana - Lima")]
    [TestCase("MapperPropertyAggregation.FirstNonEmpty", ExpectedResult = "Ana")]
    [TestCase("MapperPropertyAggregation.LastNonEmpty", ExpectedResult = "Lima")]
    public object? A_text_aggregation_compiles_without_a_warning(string aggregation)
    {
        return GeneratedMapper.From($$"""
            namespace Shop;

            public class Source
            {
                public string First { get; set; } = "";
                public string? Middle { get; set; }
                public string Last { get; set; } = "";
            }

            public class Destination
            {
                [MapFrom(typeof(Source), new[] { "First", "Middle", "Last" }, {{aggregation}})]
                public string Name { get; set; } = "";
            }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() => new ShopMapper(null!).Map(new Source { First = "Ana", Last = "Lima" })!.Name;
            }
            """).Run();
    }

    [Test]
    public void VerifyNullability_leaves_no_warning_after_an_aggregation_or_a_path()
    {
        Assert.That(GeneratedMapper.From("""
            namespace Shop;

            public class Address { public string? Street { get; set; } public string? City { get; set; } }
            public class Source { public string? Name { get; set; } public Address? Address { get; set; } }
            public class Destination
            {
                [MapFrom(typeof(Source), "Address.City")]
                public string City { get; set; } = "-";

                [MapFrom(typeof(Source), new[] { "Address.Street", "Address.City" }, MapperPropertyAggregation.ConcatenateWithComma)]
                public string Address { get; set; } = "-";

                [MapFrom(typeof(Source), new[] { "Name", "Name" }, MapperPropertyAggregation.Concatenate)]
                public string Twice { get; set; } = "-";

                public string Name { get; set; } = "-";
            }

            [Mapper(typeof(Source), typeof(Destination), true)]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                private static string Text(Destination? o) => $"{o!.City}|{o.Address}|{o.Twice}|{o.Name}";

                public static object? Run()
                {
                    var mapper = new ShopMapper(null!);
                    var full = mapper.Map(new Source { Name = "Ana", Address = new() { Street = "Rua A", City = "Porto" } });
                    return Text(full) + " " + Text(mapper.Map(new Source { Name = "Rui" }));
                }
            }
            """).Run(), Is.EqualTo("Porto|Rua A, Porto|AnaAna|Ana -|-|RuiRui|Rui"));
    }
}
