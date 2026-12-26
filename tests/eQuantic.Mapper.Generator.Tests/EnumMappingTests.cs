namespace eQuantic.Mapper.Generator.Tests;

public class EnumMappingTests
{
    [TestCase("Status", "\"Paid\"", ExpectedResult = "Paid")]
    [TestCase("Status", "\"nonsense\"", ExpectedResult = "Open")]
    [TestCase("Status", "null", ExpectedResult = "Open")]
    [TestCase("Status?", "\"Paid\"", ExpectedResult = "Paid")]
    [TestCase("Status?", "\"nonsense\"", ExpectedResult = "")]
    [TestCase("Status?", "null", ExpectedResult = "")]
    [TestCase("Order.Kind", "\"Online\"", ExpectedResult = "Online")]
    [TestCase("Order.Kind?", "\"Online\"", ExpectedResult = "Online")]
    public object? A_string_maps_to_an_enum(string type, string value)
    {
        return GeneratedMapper.From($$"""
            namespace Shop;

            public enum Status { Open, Paid }
            public class Order { public enum Kind { Shop, Online } }
            public class Source { public string? Value { get; set; } }
            public class Destination { public {{type}} Value { get; set; } }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() => $"{new ShopMapper(null!).Map(new Source { Value = {{value}} })!.Value}";
            }
            """).Run();
    }

    [TestCase("Status", "State?", "Status.Paid", ExpectedResult = "Paid")]
    [TestCase("Status?", "State?", "null", ExpectedResult = "")]
    [TestCase("Status?", "State", "Status.Paid", ExpectedResult = "Paid")]
    [TestCase("int", "State?", "1", ExpectedResult = "Paid")]
    public object? A_value_maps_to_a_nullable_enum(string sourceType, string destinationType, string value)
    {
        return GeneratedMapper.From($$"""
            namespace Shop;

            public enum Status { Open, Paid }
            public enum State { Open, Paid }
            public class Source { public {{sourceType}} Value { get; set; } }
            public class Destination { public {{destinationType}} Value { get; set; } }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() => $"{new ShopMapper(null!).Map(new Source { Value = {{value}} })!.Value}";
            }
            """).Run();
    }

    [TestCase("Status", "Order.Kind", "Status.Paid", ExpectedResult = "Online")]
    [TestCase("Status?", "Order.Kind", "Status.Paid", ExpectedResult = "Online")]
    [TestCase("Status?", "Order.Kind?", "Status.Paid", ExpectedResult = "Online")]
    [TestCase("Order.Kind", "Status", "Order.Kind.Online", ExpectedResult = "Paid")]
    [TestCase("int", "Order.Kind", "1", ExpectedResult = "Online")]
    [TestCase("int", "Order.Kind?", "1", ExpectedResult = "Online")]
    public object? A_value_maps_to_an_enum_declared_inside_a_class(string sourceType, string destinationType, string value)
    {
        return GeneratedMapper.From($$"""
            namespace Shop;

            public enum Status { Open, Paid }
            public class Order { public enum Kind { Shop, Online } }
            public class Source { public {{sourceType}} Value { get; set; } }
            public class Destination { public {{destinationType}} Value { get; set; } }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() => $"{new ShopMapper(null!).Map(new Source { Value = {{value}} })!.Value}";
            }
            """).Run();
    }
}
