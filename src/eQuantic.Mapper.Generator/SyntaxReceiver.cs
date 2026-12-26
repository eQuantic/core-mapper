using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.Mapper.Generator.Extensions;

namespace eQuantic.Mapper.Generator;

/// <summary>
/// Syntax receiver that collects mapper class declarations during compilation.
/// </summary>
internal class SyntaxReceiver : ISyntaxContextReceiver
{
    private readonly HashSet<ISymbol> _mapperClasses = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// Gets the log of processing messages.
    /// </summary>
    public List<string> Log { get; } = new();
    
    /// <summary>
    /// Gets the collected mapper information.
    /// </summary>
    public List<MapperInfo> Infos { get; } = new();

    /// <summary>
    /// Visits syntax nodes to identify mapper classes.
    /// </summary>
    /// <param name="context">The generator syntax context.</param>
    public void OnVisitSyntaxNode(GeneratorSyntaxContext context)
    {
        try
        {
            if (context.Node is not ClassDeclarationSyntax)
            {
                return;
            }

            var anyClass = (INamedTypeSymbol?)context.SemanticModel.GetDeclaredSymbol(context.Node);

            if (anyClass?.BaseType == null ||
                anyClass.AllInterfaces.Any(o => o.FullName() == "eQuantic.Mapper.IMapper") != true)
            {
                return;
            }

            var generatedAttr = anyClass.GetAttributes()
                .FirstOrDefault(o => o.AttributeClass?.FullName() == "eQuantic.Mapper.Attributes.MapperAttribute");
            if (generatedAttr == null)
            {
                return;
            }

            // Read by parameter name: the position of an argument depends on the constructor that was used
            var arguments = (generatedAttr.AttributeConstructor?.Parameters ?? [])
                .Zip(generatedAttr.ConstructorArguments, (parameter, argument) => (parameter.Name, argument.Value))
                .ToDictionary(o => o.Name, o => o.Value);

            if (Argument("sourceType") is not INamedTypeSymbol source ||
                Argument("destinationType") is not INamedTypeSymbol destination)
            {
                return;
            }

            var mapperContext = Argument("context") as INamedTypeSymbol;
            var direction = Argument("direction") is uint value ? value : 0;
            var verifyNullability = Argument("verifyNullability") is true;
            var omitConstructor = Argument("omitConstructor") is true;
            var location = generatedAttr.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? context.Node.GetLocation();

            // A partial class is visited once for each of its declarations
            if (!_mapperClasses.Add(anyClass))
            {
                return;
            }

            Infos.Add(new MapperInfo(anyClass, source, destination, mapperContext, direction, verifyNullability, omitConstructor, location));
            return;

            // A property set by name wins, since the attribute sets it after its constructor
            object? Argument(string name) =>
                generatedAttr.GetNamedArgument(char.ToUpperInvariant(name[0]) + name.Substring(1)) ??
                (arguments.TryGetValue(name, out var argument) ? argument : null);
        }
        catch (Exception ex)
        {
            Log.Add("Error parsing syntax: " + ex);
        }
    }
}