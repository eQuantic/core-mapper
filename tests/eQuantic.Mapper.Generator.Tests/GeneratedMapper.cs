using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.Mapper.Generator.Tests;

/// <summary>
/// Runs the generator over a piece of source the way a consumer's build does, compiles the result and,
/// when a test asks for it, loads and executes it: a generated file that reads well can still not compile.
/// </summary>
internal sealed class GeneratedMapper
{
    private const string Usings = """
        global using System;
        global using System.Collections.Generic;
        global using System.Linq;
        global using System.Threading;
        global using System.Threading.Tasks;
        global using eQuantic.Mapper;
        global using eQuantic.Mapper.Attributes;
        global using eQuantic.Mapper.Enums;
        """;

    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Where(path => Path.GetFileName(path) is var name &&
                       (name.StartsWith("System.", StringComparison.Ordinal) || name is "netstandard.dll" or "mscorlib.dll"))
        .Append(typeof(IMapper<,>).Assembly.Location)
        .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
        .ToArray();

    private readonly Compilation _compilation;

    private GeneratedMapper(Compilation compilation, GeneratorRunResult result)
    {
        _compilation = compilation;
        Exception = result.Exception;
        Diagnostics = result.Diagnostics.Where(o => !o.IsSuppressed).ToArray();
        Sources = result.GeneratedSources.IsDefault
            ? []
            : result.GeneratedSources.Select(o => o.SourceText.ToString()).ToArray();
        FileNames = result.GeneratedSources.IsDefault
            ? []
            : result.GeneratedSources.Select(o => o.HintName).ToArray();
        Problems = compilation.GetDiagnostics()
            .Where(o => o.Severity is DiagnosticSeverity.Error ||
                        (o.Severity is DiagnosticSeverity.Warning && o.Location.SourceTree?.FilePath.EndsWith(".g.cs") == true))
            .Select(o => o.ToString())
            .ToArray();
    }

    /// <summary>What the generator threw, which a build shows only as warning CS8785.</summary>
    public Exception? Exception { get; }

    /// <summary>What the generator reported and the source did not silence.</summary>
    public IReadOnlyList<Diagnostic> Diagnostics { get; }

    /// <summary>The generated files.</summary>
    public IReadOnlyList<string> Sources { get; }

    /// <summary>The names of the generated files.</summary>
    public IReadOnlyList<string> FileNames { get; }

    /// <summary>Every compiler error, and every compiler warning inside a generated file.</summary>
    public IReadOnlyList<string> Problems { get; }

    /// <summary>Runs the generator over a project made of these files.</summary>
    public static GeneratedMapper From(params string[] files)
    {
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp12);
        var compilation = CSharpCompilation.Create(
            $"consumer_{Guid.NewGuid():N}",
            [
                CSharpSyntaxTree.ParseText(Usings, parseOptions, "Usings.cs"),
                .. files.Select((source, index) => CSharpSyntaxTree.ParseText(source, parseOptions, $"Consumer{index + 1}.cs"))
            ],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var driver = CSharpGeneratorDriver
            .Create([new MapperGenerator()], parseOptions: parseOptions)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);

        return new GeneratedMapper(output, driver.GetRunResult().Results[0]);
    }

    /// <summary>
    /// Asserts that the generated code compiles without a problem, then calls the static <c>Scenario.Run()</c>
    /// of the source and returns what it returned.
    /// </summary>
    public object? Run()
    {
        AssertCompiles();

        using var stream = new MemoryStream();
        var emitted = _compilation.Emit(stream);
        Assert.That(emitted.Success, Is.True, string.Join(Environment.NewLine, emitted.Diagnostics));

        stream.Position = 0;
        var assembly = new AssemblyLoadContext(null, isCollectible: true).LoadFromStream(stream);
        var run = assembly.GetTypes().Single(o => o.Name == "Scenario")
            .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!;
        return run.Invoke(null, null);
    }

    public void AssertCompiles()
    {
        Assert.That(Exception, Is.Null, "the generator threw");
        Assert.That(Problems, Is.Empty, string.Join(Environment.NewLine, Problems.Concat(Sources)));
    }

    /// <summary>The generic mapper interfaces the generated class ends up with, e.g. <c>IMapper&lt;A, B&gt;</c>.</summary>
    public string[] InterfacesOf(string mapperName) => _compilation.GetSymbolsWithName(mapperName, SymbolFilter.Type)
        .OfType<INamedTypeSymbol>()
        .Single()
        .Interfaces
        .Where(o => o.IsGenericType)
        .Select(o => o.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat))
        .ToArray();
}
