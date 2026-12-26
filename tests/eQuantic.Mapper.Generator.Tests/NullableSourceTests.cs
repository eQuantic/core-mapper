namespace eQuantic.Mapper.Generator.Tests;

public class NullableSourceTests
{
    [TestCase("int", "5", false, ExpectedResult = "5|0")]
    [TestCase("TimeSpan", "TimeSpan.FromHours(5)", false, ExpectedResult = "05:00:00|00:00:00")]
    [TestCase("TimeSpan", "TimeSpan.FromHours(5)", true, ExpectedResult = "05:00:00|00:00:00")]
    [TestCase("DateOnly", "new DateOnly(2026, 1, 2)", false, ExpectedResult = "2026-01-02|0001-01-01")]
    [TestCase("DateTimeOffset", "new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero)", false,
        ExpectedResult = "2026-01-02T00:00:00.0000000+00:00|0001-01-01T00:00:00.0000000+00:00")]
    [TestCase("Money", "new Money { Amount = 5 }", false, ExpectedResult = "5|0")]
    [TestCase("Money", "new Money { Amount = 5 }", true, ExpectedResult = "5|0")]
    public string? A_nullable_value_reaches_a_destination_that_takes_no_null(string type, string value, bool verifyNullability) =>
        (string?)GeneratedMapper.From($$"""
            namespace Shop;

            public struct Money { public int Amount { get; set; } }
            public class Source { public {{type}}? Value { get; set; } }
            public class Destination { public {{type}} Value { get; set; } }

            [Mapper(typeof(Source), typeof(Destination), {{(verifyNullability ? "true" : "false")}})]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static string Run()
                {
                    var mapper = new ShopMapper(null!);
                    return Text(mapper.Map(new Source { Value = {{value}} })!) + "|" + Text(mapper.Map(new Source())!);
                }

                private static string Text(Destination destination) => (object)destination.Value switch
                {
                    Money money => money.Amount.ToString(),
                    TimeSpan time => time.ToString("c"),
                    IFormattable other => other.ToString(typeof({{type}}) == typeof(int) ? "D" : "O", null),
                    _ => ""
                };
            }
            """).Run();

    [TestCase("int[]?", "List<int>")]
    [TestCase("List<int>?", "int[]")]
    [TestCase("ICollection<int>?", "List<int>")]
    [TestCase("ICollection<int>?", "IReadOnlyList<int>")]
    [TestCase("List<int>?", "IEnumerable<int>")]
    public void VerifyNullability_leaves_no_warning_for_a_list_that_can_be_null(string sourceType, string destinationType)
    {
        var generated = GeneratedMapper.From($$"""
            namespace Shop;

            public class Source { public {{sourceType}} Values { get; set; } }
            public class Destination { public {{destinationType}} Values { get; set; } = null!; }

            [Mapper(typeof(Source), typeof(Destination), true)]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static string Run()
                {
                    var mapper = new ShopMapper(null!);
                    var destination = mapper.Map(new Source { Values = new[] { 1, 2 }.{{(sourceType.StartsWith("int[]") ? "ToArray" : "ToList")}}() })!;
                    var untouched = mapper.Map(new Source(), destination)!;
                    return string.Join(",", untouched.Values);
                }
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("1,2"));
    }

    [Test]
    public void An_async_mapper_hands_over_the_list_it_built_without_copying_it()
    {
        var generated = GeneratedMapper.From("""
            namespace Shop;

            public class Item { public int Id { get; set; } }
            public class ItemDto { public int Id { get; set; } }
            public class Source { public List<Item> Items { get; set; } = []; }
            public class Destination { public IReadOnlyList<ItemDto> Items { get; set; } = []; }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IAsyncMapper;
            """);

        generated.AssertCompiles();
        Assert.That(generated.Sources.Single(), Does.Contain("destination.Items = listOfItems;"));
    }
}
