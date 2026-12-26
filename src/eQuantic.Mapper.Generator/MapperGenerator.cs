using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using eQuantic.Mapper.Generator.Extensions;

namespace eQuantic.Mapper.Generator;

/// <summary>
/// Source generator for creating mapper implementations.
/// </summary>
[Generator]
public sealed class MapperGenerator : ISourceGenerator
{
    /// <summary>
    /// Initializes the generator by registering syntax receivers.
    /// </summary>
    /// <param name="context">The generator initialization context.</param>
    public void Initialize(GeneratorInitializationContext context)
    {
        context.RegisterForSyntaxNotifications(() => new SyntaxReceiver());
    }

    /// <summary>
    /// Executes the source generation process.
    /// </summary>
    /// <param name="context">The generator execution context.</param>
    public void Execute(GeneratorExecutionContext context)
    {
        // retrieve the populated receiver 
        if (context.SyntaxContextReceiver is not SyntaxReceiver receiver)
        {
            return;
        }

        var reported = new HashSet<(Location, string)>();
        // The compiler ignores the case when it compares the names of the generated files
        var fileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var mapperInfo in receiver.Infos)
        {
            WriteMapper(mapperInfo, context, reported, fileNames);
        }
    }
    
    /// <summary>
    /// Writes the mapper source code for the specified mapper information.
    /// </summary>
    /// <param name="mapperInfo">The mapper information.</param>
    /// <param name="context">The generator execution context.</param>
    /// <param name="reported">What was already reported: two mappers can share a destination, and its problems.</param>
    /// <param name="fileNames">The names of the files generated so far.</param>
    private static void WriteMapper(MapperInfo mapperInfo, GeneratorExecutionContext context,
        HashSet<(Location, string)> reported, HashSet<string> fileNames)
    {
        var asynchronous = mapperInfo.IsAsyncMode();
        var fileName = GetFileName(mapperInfo.MapperClass, fileNames);
        var mapperWriter = new MapperWriter(mapperInfo, asynchronous, context.Compilation);
        
        context.AddSource(fileName, SourceText.From(mapperWriter.GenerateMapper(), new UTF8Encoding(false)));

        foreach (var diagnostic in mapperWriter.Diagnostics.Where(o => reported.Add((o.Location, o.ToString()))))
        {
            context.ReportDiagnostic(diagnostic);
        }
    }

    /// <summary>
    /// Gets a file name that no other mapper has: a repeated one throws, and then no mapper at all is generated.
    /// </summary>
    /// <param name="mapperClass">The mapper class.</param>
    /// <param name="fileNames">The names of the files generated so far, which the new one is added to.</param>
    private static string GetFileName(INamedTypeSymbol mapperClass, HashSet<string> fileNames)
    {
        // The number of type parameters tells M<T> from M
        var name = string.Join(".", mapperClass.ContainingTypes().Append(mapperClass)
            .Select(o => o.Arity == 0 ? o.Name : $"{o.Name}`{o.Arity}"));
        var mapperNamespace = mapperClass.FullNamespace();
        if (!string.IsNullOrEmpty(mapperNamespace))
        {
            name = $"{mapperNamespace}.{name}";
        }

        var fileName = $"{name}.g.cs";

        // The full name is not always enough, e.g. for two names that differ only by case
        for (var number = 2; !fileNames.Add(fileName); number++)
        {
            fileName = $"{name}.{number}.g.cs";
        }

        return fileName;
    }
}