namespace eQuantic.Mapper.Generator.Tests;

/// <summary>
/// The generated part only completes the mapper when it declares the same class: the compiler takes one with
/// another container or other type parameters for an unrelated class, and says nothing.
/// </summary>
public class MapperDeclarationTests
{
    private const string Models = """
        public class Source { public string Name { get; set; } = ""; }
        public class Destination { public string Name { get; set; } = ""; }

        """;

    [TestCase("public")]
    [TestCase("internal")]
    [TestCase("")]
    public void A_top_level_mapper_keeps_its_accessibility(string accessibility)
    {
        var generated = GeneratedMapper.From(Models + $$"""
            [Mapper(typeof(Source), typeof(Destination))]
            {{accessibility}} partial class NameMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() =>
                    $"{new NameMapper(null!).Map(new Source { Name = "Ana" })!.Name} {typeof(NameMapper).IsPublic}";
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo($"Ana {accessibility == "public"}"));
    }

    [Test]
    public void An_internal_mapper_can_map_internal_models()
    {
        var generated = GeneratedMapper.From("""
            internal class Source { public string Name { get; set; } = ""; }
            internal class Destination { public string Name { get; set; } = ""; }

            [Mapper(typeof(Source), typeof(Destination), MapperDirection.Bidirectional)]
            internal partial class NameMapper : IMapper;

            public static class Scenario
            {
                public static object? Run()
                {
                    var mapper = new NameMapper(null!);
                    return mapper.Map(mapper.Map(new Source { Name = "Ana" }))!.Name;
                }
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana"));
    }

    [TestCase("public")]
    [TestCase("internal")]
    [TestCase("protected")]
    [TestCase("protected internal")]
    [TestCase("private protected")]
    [TestCase("private")]
    [TestCase("")]
    public void A_nested_mapper_keeps_its_accessibility(string accessibility)
    {
        var generated = GeneratedMapper.From(Models + $$"""
            namespace Shop
            {
                public partial class Orders
                {
                    [Mapper(typeof(Source), typeof(Destination))]
                    {{accessibility}} partial class NameMapper : IMapper;

                    public static string Map(string name) => new NameMapper(null!).Map(new Source { Name = name })!.Name;
                }
            }

            public static class Scenario
            {
                public static object? Run() => Shop.Orders.Map("Ana");
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana"));
    }

    [TestCase("partial class")]
    [TestCase("static partial class")]
    [TestCase("abstract partial class")]
    [TestCase("sealed partial class")]
    [TestCase("partial struct")]
    [TestCase("readonly partial struct")]
    [TestCase("ref partial struct")]
    [TestCase("partial record")]
    [TestCase("partial record struct")]
    [TestCase("readonly partial record struct")]
    [TestCase("partial interface")]
    public void A_mapper_can_be_nested_in_any_type(string declaration)
    {
        var generated = GeneratedMapper.From(Models + $$"""
            namespace Shop
            {
                public {{declaration}} Orders
                {
                    [Mapper(typeof(Source), typeof(Destination))]
                    public partial class NameMapper : IMapper;
                }
            }

            public static class Scenario
            {
                public static object? Run() => new Shop.Orders.NameMapper(null!).Map(new Source { Name = "Ana" })!.Name;
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana"));
    }

    [Test]
    public void A_mapper_can_be_nested_in_several_types_and_map_what_they_declare()
    {
        var generated = GeneratedMapper.From("""
            public partial class Shop
            {
                private class Source { public string Name { get; set; } = ""; }

                internal static partial class Orders
                {
                    public class Destination { public string Name { get; set; } = ""; }

                    [Mapper(typeof(Source), typeof(Destination))]
                    private partial class NameMapper : IMapper
                    {
                        partial void AfterConstructor() => OnAfterMap += (_, args) => args.Destination!.Name += "!";
                    }

                    public static string Map(string name) => new NameMapper(null!).Map(new Source { Name = name })!.Name;
                }
            }

            public static class Scenario
            {
                public static object? Run() => Shop.Orders.Map("Ana");
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana!"));
    }

    [Test]
    public void Mappers_nested_in_different_types_can_have_the_same_name()
    {
        var generated = GeneratedMapper.From(Models + """
            namespace Shop
            {
                public partial class Orders
                {
                    [Mapper(typeof(Source), typeof(Destination))]
                    public partial class NameMapper : IMapper;
                }

                public partial class Invoices
                {
                    [Mapper(typeof(Destination), typeof(Source))]
                    public partial class NameMapper : IMapper;
                }

                [Mapper(typeof(Source), typeof(Destination))]
                public partial class NameMapper : IMapper;
            }

            public static class Scenario
            {
                public static object? Run() => string.Join(" ",
                    new Shop.Orders.NameMapper(null!).Map(new Source { Name = "Ana" })!.Name,
                    new Shop.Invoices.NameMapper(null!).Map(new Destination { Name = "Bia" })!.Name,
                    new Shop.NameMapper(null!).Map(new Source { Name = "Caio" })!.Name);
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana Bia Caio"));
        Assert.That(generated.FileNames, Is.EquivalentTo(new[]
        {
            "Shop.Orders.NameMapper.g.cs", "Shop.Invoices.NameMapper.g.cs", "Shop.NameMapper.g.cs"
        }));
    }

    [Test]
    public void A_generic_mapper_keeps_its_type_parameters()
    {
        var generated = GeneratedMapper.From(Models + """
            [Mapper(typeof(Source), typeof(Destination))]
            public partial class NameMapper<TSuffix, @event> : IMapper
                where TSuffix : IFormattable, new()
                where @event : class
            {
                partial void AfterConstructor() => OnAfterMap += (_, args) => args.Destination!.Name += new TSuffix();
            }

            public static class Scenario
            {
                public static object? Run() => new NameMapper<int, string>(null!).Map(new Source { Name = "Ana" })!.Name;
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana0"));
    }

    [Test]
    public void Mappers_can_differ_only_by_their_type_parameters()
    {
        var generated = GeneratedMapper.From(Models + """
            [Mapper(typeof(Source), typeof(Destination))]
            public partial class NameMapper : IMapper;

            [Mapper(typeof(Destination), typeof(Source))]
            public partial class NameMapper<T> : IMapper;

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class NameMapper<T1, T2> : IAsyncMapper;

            public static class Scenario
            {
                public static object? Run() => string.Join(" ",
                    new NameMapper(null!).Map(new Source { Name = "Ana" })!.Name,
                    new NameMapper<int>(null!).Map(new Destination { Name = "Bia" })!.Name,
                    new NameMapper<int, int>(null!).MapAsync(new Source { Name = "Caio" }).Result!.Name);
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana Bia Caio"));
        Assert.That(generated.FileNames, Is.EquivalentTo(new[]
        {
            "NameMapper.g.cs", "NameMapper`1.g.cs", "NameMapper`2.g.cs"
        }));
    }

    [Test]
    public void A_mapper_can_be_nested_in_a_generic_type()
    {
        var generated = GeneratedMapper.From(Models + """
            namespace Shop
            {
                public partial record Orders<TKey>(TKey Key) where TKey : notnull
                {
                    [Mapper(typeof(Source), typeof(Destination))]
                    public partial class NameMapper<TSuffix> : IMapper where TSuffix : new()
                    {
                        partial void AfterConstructor() =>
                            OnAfterMap += (_, args) => args.Destination!.Name += $" {typeof(TKey).Name} {new TSuffix()}";
                    }
                }
            }

            public static class Scenario
            {
                public static object? Run() =>
                    new Shop.Orders<string>.NameMapper<int>(null!).Map(new Source { Name = "Ana" })!.Name;
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana String 0"));
    }

    [Test]
    public void A_mapper_nested_in_a_type_that_is_not_partial_is_a_compiler_error_on_that_type()
    {
        var generated = GeneratedMapper.From(Models + """
            public class Orders
            {
                [Mapper(typeof(Source), typeof(Destination))]
                public partial class NameMapper : IMapper;
            }
            """);

        Assert.That(generated.Problems, Has.Count.EqualTo(1));
        Assert.That(generated.Problems[0], Does.StartWith("Consumer1.cs").And.Contain("CS0260").And.Contain("'Orders'"));
    }

    [TestCase("public sealed")]
    [TestCase("internal sealed")]
    public void A_sealed_mapper_has_no_members_for_a_subclass(string modifiers)
    {
        var generated = GeneratedMapper.From($$"""
            public class Item { public string Name { get; set; } = ""; }
            public class ItemDto { public string Name { get; set; } = ""; }
            public class Source { public Item? Item { get; set; } }
            public class Destination { public ItemDto? Item { get; set; } }

            [Mapper(typeof(Source), typeof(Destination))]
            {{modifiers}} partial class SyncMapper : IMapper;

            [Mapper(typeof(Source), typeof(Destination), MapperDirection.Bidirectional)]
            {{modifiers}} partial class AsyncMapper : IAsyncMapper;

            public static class Scenario
            {
                public static object? Run() =>
                    $"{new SyncMapper(null!).Map(new Source())!.Item == null} {new AsyncMapper(null!).MapAsync(new Source()).Result!.Item == null}";
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("True True"));
    }

    [TestCase("public")]
    [TestCase("public sealed")]
    [TestCase("internal")]
    [TestCase("internal sealed")]
    public void A_mapper_with_its_own_constructor_can_leave_the_factory_out(string modifiers)
    {
        var generated = GeneratedMapper.From(Models + $$"""
            [Mapper(typeof(Source), typeof(Destination), OmitConstructor = true)]
            {{modifiers}} partial class NameMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() => new NameMapper().Map(new Source { Name = "Ana" })!.Name;
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana"));
    }

    [Test]
    public void A_mapper_that_only_its_file_can_see_does_not_stop_the_others()
    {
        // No other file can add a part to it, so it stays empty
        var generated = GeneratedMapper.From(Models + """
            [Mapper(typeof(Source), typeof(Destination))]
            file partial class FileMapper : IMapper;

            [Mapper(typeof(Source), typeof(Destination))]
            public partial class NameMapper : IMapper;

            public static class Scenario
            {
                public static object? Run() => new NameMapper(null!).Map(new Source { Name = "Ana" })!.Name;
            }
            """);

        Assert.That(generated.Run(), Is.EqualTo("Ana"));
    }
}
