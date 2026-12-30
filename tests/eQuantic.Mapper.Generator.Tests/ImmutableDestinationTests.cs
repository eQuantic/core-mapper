using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.Mapper.Generator.Tests;

public class ImmutableDestinationTests
{
    private const string Source = """
        namespace Shop;

        public class Source
        {
            public string? Name { get; set; }
            public string? Email { get; set; }
            public int Age { get; set; }
            public bool IsPublic { get; set; }
            public List<string>? Tags { get; set; }
        }

        [Mapper(typeof(Source), typeof(Destination))]
        public partial class ShopMapper : IMapper;

        """;

    [Test]
    public void A_positional_record_is_built_through_its_constructor()
    {
        Assert.That(Run("""
            public record Destination(string Name, int Age, string? Email);

            public static class Scenario
            {
                public static object? Run() => new ShopMapper(null!)
                    .Map(new Source { Name = "Ana", Age = 30, Email = "ana@shop.pt" })!.ToString();
            }
            """), Is.EqualTo("Destination { Name = Ana, Age = 30, Email = ana@shop.pt }"));
    }

    [Test]
    public void A_positional_record_can_have_settable_and_init_only_members_too()
    {
        Assert.That(Run("""
            public record Destination(string Name)
            {
                public int Age { get; set; }
                public string? Email { get; init; }
            }

            public static class Scenario
            {
                public static object? Run() => new ShopMapper(null!)
                    .Map(new Source { Name = "Ana", Age = 30, Email = "ana@shop.pt" })!.ToString();
            }
            """), Is.EqualTo("Destination { Name = Ana, Age = 30, Email = ana@shop.pt }"));
    }

    [Test]
    public void A_record_that_inherits_a_positional_record_is_built_through_its_constructor()
    {
        Assert.That(Run("""
            public record Person(string Name);
            public record Destination(string Name, int Age) : Person(Name);

            public static class Scenario
            {
                public static object? Run() => new ShopMapper(null!).Map(new Source { Name = "Ana", Age = 30 })!.ToString();
            }
            """), Is.EqualTo("Destination { Name = Ana, Age = 30 }"));
    }

    [Test]
    public void The_attributes_of_a_positional_record_are_followed()
    {
        Assert.That(Run("""
            public record Destination(
                [property: MapFrom(typeof(Source), nameof(Source.Name))] string Title,
                [property: MapFrom(typeof(Source), new[] { "Name", "Age" }, MapperPropertyAggregation.ConcatenateWithSpace)] string Summary,
                [property: MapWhen(nameof(Source.IsPublic))] string? Email,
                [property: NotMapped] int Age);

            public static class Scenario
            {
                public static object? Run()
                {
                    var mapper = new ShopMapper(null!);
                    var source = new Source { Name = "Ana", Age = 30, Email = "ana@shop.pt" };
                    var hidden = mapper.Map(source);
                    source.IsPublic = true;
                    return $"{hidden} {mapper.Map(source)}";
                }
            }
            """), Is.EqualTo("Destination { Title = Ana, Summary = Ana 30, Email = , Age = 0 } " +
                             "Destination { Title = Ana, Summary = Ana 30, Email = ana@shop.pt, Age = 0 }"));
    }

    [Test]
    public void A_class_without_a_parameterless_constructor_is_built_through_the_one_it_has()
    {
        Assert.That(Run("""
            public class Destination
            {
                public Destination(string name, int age = 18) { Name = name; Age = age; }

                public string Name { get; }
                public int Age { get; private set; }
                public string? Email { get; set; }
            }

            public static class Scenario
            {
                public static object? Run()
                {
                    var destination = new ShopMapper(null!).Map(new Source { Name = "Ana", Age = 30, Email = "ana@shop.pt" })!;
                    return $"{destination.Name} {destination.Age} {destination.Email}";
                }
            }
            """), Is.EqualTo("Ana 30 ana@shop.pt"));
    }

    [Test]
    public void Init_only_members_are_set_while_the_destination_is_created()
    {
        Assert.That(Run("""
            public class Destination
            {
                public string Name { get; init; } = "";
                public int Age { get; init; }
                public string? Email { get; set; }
            }

            public static class Scenario
            {
                public static object? Run()
                {
                    var destination = new ShopMapper(null!).Map(new Source { Name = "Ana", Age = 30, Email = "ana@shop.pt" })!;
                    return $"{destination.Name} {destination.Age} {destination.Email}";
                }
            }
            """), Is.EqualTo("Ana 30 ana@shop.pt"));
    }

    [Test]
    public void An_init_only_member_with_no_source_keeps_its_own_value()
    {
        var generated = GeneratedMapper.From(Source + """
            public class Destination
            {
                public string Name { get; set; } = "";
                public string Country { get; init; } = "PT";
            }

            public static class Scenario
            {
                public static object? Run()
                {
                    var destination = new ShopMapper(null!).Map(new Source { Name = "Ana" })!;
                    return $"{destination.Name} {destination.Country}";
                }
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana PT"));
        Assert.That(generated.Diagnostics, Is.Empty);
    }

    [Test]
    public void Required_members_are_set_while_the_destination_is_created()
    {
        Assert.That(Run("""
            public class Destination
            {
                public required string Name { get; set; }
                public required int Age { get; init; }
                public string? Email { get; set; }
            }

            public static class Scenario
            {
                public static object? Run()
                {
                    var destination = new ShopMapper(null!).Map(new Source { Name = "Ana", Age = 30, Email = "ana@shop.pt" })!;
                    return $"{destination.Name} {destination.Age} {destination.Email}";
                }
            }
            """), Is.EqualTo("Ana 30 ana@shop.pt"));
    }

    [Test]
    public void A_constructor_that_sets_the_required_members_is_trusted()
    {
        var generated = GeneratedMapper.From(Source + """
            public class Destination
            {
                [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
                public Destination() { Code = "new"; }

                public required string Code { get; set; }
                public string Name { get; set; } = "";
            }

            public static class Scenario
            {
                public static object? Run()
                {
                    var destination = new ShopMapper(null!).Map(new Source { Name = "Ana" })!;
                    return $"{destination.Code} {destination.Name}";
                }
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("new Ana"));
        Assert.That(generated.Diagnostics, Is.Empty);
    }

    [TestCase("public record Destination(string Name, string Code);", "Code")]
    [TestCase("public class Destination { public string Name { get; set; } = \"\"; public required string Code { get; set; } }", "Code")]
    [TestCase("public class Destination { public string Name { get; set; } = \"\"; public required string Code; }", "Code")]
    public void A_value_the_destination_demands_and_the_source_lacks_is_reported(string destination, string member)
    {
        var generated = GeneratedMapper.From(Source + destination);

        generated.AssertCompiles();
        var diagnostic = generated.Diagnostics.Single();
        Assert.That(diagnostic.Id, Is.EqualTo("EQMAP003"));
        Assert.That(diagnostic.GetMessage(), Does.Contain($"'{member}'").And.Contain("'Destination'").And.Contain("'Source'"));
    }

    [Test]
    public void An_optional_parameter_the_source_lacks_keeps_its_default()
    {
        var generated = GeneratedMapper.From(Source + """
            public record Destination(string Name, string Country = "PT");

            public static class Scenario
            {
                public static object? Run() => new ShopMapper(null!).Map(new Source { Name = "Ana" })!.ToString();
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Destination { Name = Ana, Country = PT }"));
        Assert.That(generated.Diagnostics, Is.Empty);
    }

    [Test]
    public void A_value_of_a_type_the_generator_cannot_convert_is_reported_once()
    {
        var generated = GeneratedMapper.From(Source + "public record Destination(string Name, string Age);");

        generated.AssertCompiles();
        Assert.That(generated.Diagnostics.Select(o => o.Id), Is.EqualTo(new[] { "EQMAP001" }));
    }

    [Test]
    public void A_null_source_maps_to_null()
    {
        Assert.That(Run("""
            public record Destination(string Name);

            public static class Scenario
            {
                public static object? Run() => new ShopMapper(null!).Map(null);
            }
            """), Is.Null);
    }

    [Test]
    public void A_null_text_becomes_an_empty_one_where_the_destination_takes_no_null()
    {
        Assert.That(Run("""
            public record Destination(string Name, string? Email, IReadOnlyList<string> Tags);

            public static class Scenario
            {
                public static object? Run()
                {
                    var destination = new ShopMapper(null!).Map(new Source())!;
                    return $"{destination.Name == ""} {destination.Email == null} {destination.Tags.Count}";
                }
            }
            """), Is.EqualTo("True True 0"));
    }

    [Test]
    public void The_events_run_for_a_new_record()
    {
        Assert.That(GeneratedMapper.From("""
            namespace Shop;

            public class Source { public string Name { get; set; } = ""; public int Age { get; set; } }
            public record Destination(string Name) { public int Age { get; set; } }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper
            {
                public string Log = "";

                partial void AfterConstructor()
                {
                    OnBeforeMap += (_, args) => Log += $"before {args.Destination} ";
                    OnAfterMap += (_, args) => Log += $"after {args.Destination}";
                }
            }

            public static class Scenario
            {
                public static object? Run()
                {
                    var mapper = new ShopMapper(null!);
                    mapper.Map(new Source { Name = "Ana", Age = 30 });
                    return mapper.Log;
                }
            }
            """).Run(), Is.EqualTo("before Destination { Name = Ana, Age = 0 } after Destination { Name = Ana, Age = 30 }"));
    }

    [Test]
    public void Mapping_over_an_existing_record_returns_an_updated_copy()
    {
        Assert.That(Run("""
            public record Destination(string Name, string Country) { public int Age { get; set; } }

            public static class Scenario
            {
                public static object? Run()
                {
                    var existing = new Destination("Rui", "PT") { Age = 1 };
                    var updated = new ShopMapper(null!).Map(new Source { Name = "Ana", Age = 30 }, existing);
                    return $"{existing} {updated}";
                }
            }
            """), Is.EqualTo("Destination { Name = Rui, Country = PT, Age = 1 } Destination { Name = Ana, Country = PT, Age = 30 }"));
    }

    [Test]
    public void Mapping_over_an_existing_class_changes_what_can_still_change()
    {
        Assert.That(Run("""
            public class Destination
            {
                public required string Name { get; init; }
                public int Age { get; set; }
            }

            public static class Scenario
            {
                public static object? Run()
                {
                    var existing = new Destination { Name = "Rui", Age = 1 };
                    var updated = new ShopMapper(null!).Map(new Source { Name = "Ana", Age = 30 }, existing)!;
                    return $"{ReferenceEquals(existing, updated)} {updated.Name} {updated.Age}";
                }
            }
            """), Is.EqualTo("True Rui 30"));
    }

    [Test]
    public void VerifyNullability_keeps_the_values_of_an_existing_record()
    {
        Assert.That(GeneratedMapper.From("""
            namespace Shop;

            public class Source { public string? Name { get; set; } public int? Age { get; set; } }
            public record Destination(string Name, int Age);

            [Mapper(typeof(Source), typeof(Destination), true)]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() => new ShopMapper(null!)
                    .Map(new Source { Age = 30 }, new Destination("Rui", 1))!.ToString();
            }
            """).Run(), Is.EqualTo("Destination { Name = Rui, Age = 30 }"));
    }

    [Test]
    public void A_bidirectional_mapper_can_have_a_record_on_one_side()
    {
        Assert.That(GeneratedMapper.From("""
            namespace Shop;

            public class Source { public string Name { get; set; } = ""; }
            public record Destination(string Name);

            [Mapper(typeof(Source), typeof(Destination), MapperDirection.Bidirectional)]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run()
                {
                    var mapper = new ShopMapper(null!);
                    return mapper.Map(new Source { Name = "Ana" }) + " " + mapper.Map(new Destination("Rui"))!.Name;
                }
            }
            """).Run(), Is.EqualTo("Destination { Name = Ana } Rui"));
    }

    [Test]
    public void The_context_is_available_while_a_record_is_created()
    {
        Assert.That(GeneratedMapper.From("""
            namespace Shop;

            public class Viewer { public bool IsAdmin { get; set; } }
            public class Source { public string Name { get; set; } = ""; public decimal? Salary { get; set; } }
            public record Destination(string Name, [property: MapWhen("Context?.IsAdmin == true", true)] decimal? Salary);

            [Mapper(typeof(Source), typeof(Destination), typeof(Viewer), true)]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run()
                {
                    var source = new Source { Name = "Ana", Salary = 10 };
                    var anyone = new ShopMapper(null!) { Context = new Viewer() }.Map(source);
                    var admin = new ShopMapper(null!) { Context = new Viewer { IsAdmin = true } }.Map(source);
                    return $"{anyone} {admin}";
                }
            }
            """).Run(), Is.EqualTo("Destination { Name = Ana, Salary =  } Destination { Name = Ana, Salary = 10 }"));
    }

    [TestCase("IMapper", "mapper.Map(source)")]
    [TestCase("IAsyncMapper", "mapper.MapAsync(source).Result")]
    public void Nested_objects_enums_and_lists_reach_a_record(string kind, string call)
    {
        Assert.That(GeneratedMapper.From($$"""
            namespace Shop;

            public enum Status { Open, Paid }
            public class Item { public string Sku { get; set; } = ""; }
            public class Address { public string City { get; set; } = ""; }
            public class Source
            {
                public string? Status { get; set; }
                public Address? Address { get; set; }
                public List<Item> Items { get; set; } = [];
            }

            public record ItemDto(string Sku);
            public record AddressDto(string City);
            public record Destination(Status Status, AddressDto? Address, IReadOnlyList<ItemDto> Items);

            [Mapper(typeof(Item), typeof(ItemDto))] public partial class ItemMapper : IMapper;
            [Mapper(typeof(Address), typeof(AddressDto))] public partial class AddressMapper : IMapper;
            [Mapper(typeof(Source), typeof(Destination))] public partial class ShopMapper : {{kind}};

            public class Services : IServiceProvider
            {
                public object? GetService(Type type) =>
                    type == typeof(IMapper<Item, ItemDto>) ? new ItemMapper(null!) :
                    type == typeof(IMapper<Address, AddressDto>) ? new AddressMapper(null!) : null;
            }

            public static class Scenario
            {
                private static string Text(Destination? o) => $"{o!.Status} {o.Address} {string.Join("+", o.Items)}";

                public static object? Run()
                {
                    var mapper = new ShopMapper(new MapperFactory(new Services()));
                    var source = new Source { Status = "Paid", Address = new() { City = "Porto" }, Items = [new() { Sku = "a" }, new() { Sku = "b" }] };
                    var full = Text({{call}});
                    source = new Source();
                    return full + " | " + Text({{call}});
                }
            }
            """).Run(), Is.EqualTo("Paid AddressDto { City = Porto } ItemDto { Sku = a }+ItemDto { Sku = b } | Open  "));
    }

    [TestCase("List<int>", "IReadOnlyList<int>", ExpectedResult = "1,2")]
    [TestCase("ICollection<int>", "IReadOnlyList<int>", ExpectedResult = "1,2")]
    [TestCase("IEnumerable<int>", "IReadOnlyList<int>", ExpectedResult = "1,2")]
    [TestCase("int[]", "IReadOnlyList<int>", ExpectedResult = "1,2")]
    [TestCase("IReadOnlyList<int>", "IReadOnlyList<int>", ExpectedResult = "1,2")]
    [TestCase("IReadOnlyList<int>", "List<int>", ExpectedResult = "1,2")]
    [TestCase("IReadOnlyList<int>?", "IReadOnlyList<int>", ExpectedResult = "1,2")]
    [TestCase("ICollection<int>?", "IReadOnlyList<int>?", ExpectedResult = "1,2")]
    [TestCase("List<int>", "IReadOnlyCollection<int>", ExpectedResult = "1,2")]
    [TestCase("IEnumerable<int>", "IReadOnlyCollection<int>", ExpectedResult = "1,2")]
    [TestCase("IEnumerable<int>", "IList<int>", ExpectedResult = "1,2")]
    public object? A_list_maps_to_a_read_only_one(string sourceType, string destinationType)
    {
        return RunLists(sourceType, destinationType, "new[] { 1, 2 }.ToList()");
    }

    [TestCase("IReadOnlyList<int>?", "IReadOnlyList<int>", ExpectedResult = "")]
    [TestCase("IReadOnlyList<int>?", "IReadOnlyList<int>?", ExpectedResult = "null")]
    [TestCase("IReadOnlyList<Item>?", "IReadOnlyList<Item>?", ExpectedResult = "null")]
    [TestCase("List<int>?", "IReadOnlyList<int>?", ExpectedResult = "")]
    public object? A_null_list_maps_to_what_the_destination_takes(string sourceType, string destinationType)
    {
        return RunLists(sourceType, destinationType, "null");
    }

    // The default of net6.0 is C# 10, which has no collection expressions
    [TestCase("int[]")]
    [TestCase("List<int>")]
    [TestCase("HashSet<int>")]
    [TestCase("IList<int>")]
    [TestCase("ICollection<int>")]
    [TestCase("IEnumerable<int>")]
    [TestCase("IReadOnlyList<int>")]
    [TestCase("IReadOnlyCollection<int>")]
    public void A_record_starts_with_an_empty_list_in_an_older_CSharp_too(string type)
    {
        var generated = GeneratedMapper.From(LanguageVersion.CSharp10, $$"""
            namespace Shop;

            public class Source { public {{type}}? Values { get; set; } }
            public record Destination({{type}} Values);

            [Mapper(typeof(Source), typeof(Destination), true)]
            public partial class ShopMapper : IMapper { }

            public static class Scenario
            {
                public static object? Run() => new ShopMapper(null!).Map(new Source())!.Values.Count();
            }
            """);

        Assert.That(generated.Run(), Is.Zero);
    }

    private static object? RunLists(string sourceType, string destinationType, string value)
    {
        value = sourceType.StartsWith("int[]") ? "new[] { 1, 2 }" : value;
        return GeneratedMapper.From($$"""
            namespace Shop;

            public class Item;
            public class Source { public {{sourceType}} Values { get; set; } = {{value}}; }
            public class Destination { public {{destinationType}} Values { get; set; } = []; }

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class ShopMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() =>
                    new ShopMapper(null!).Map(new Source())!.Values is { } values ? string.Join(",", values) : "null";
            }
            """).Run();
    }

    private static object? Run(string destination) => GeneratedMapper.From(Source + destination).Run();
}
