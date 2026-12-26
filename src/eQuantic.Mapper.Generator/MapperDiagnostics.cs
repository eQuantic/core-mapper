using eQuantic.Mapper.Generator.Extensions;
using Microsoft.CodeAnalysis;

namespace eQuantic.Mapper.Generator;

/// <summary>
/// What the generator reports when it leaves out something the mapper seems to ask for.
/// </summary>
internal static class MapperDiagnostics
{
    private const string Category = "eQuantic.Mapper";

    private static readonly DiagnosticDescriptor NoConversion = new(
        "EQMAP001",
        "The property types cannot be converted",
        "'{0}' is not mapped from '{1}': the generator has no conversion from '{2}' to '{3}'. Set it in an after-map event, or mark it with [NotMapped].",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor UnknownSourceProperty = new(
        "EQMAP002",
        "[MapFrom] names a property the source does not have",
        "The [MapFrom] of '{0}' names '{1}', which is ignored: '{2}' has no such property to map. It must exist, have a getter and a setter, and not be marked with [NotMapped].",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor NoSource = new(
        "EQMAP003",
        "The destination needs a value the source does not have",
        "'{0}' of '{1}' gets the default value of its type: a new '{1}' cannot be created without it, and '{2}' has no property for it. Point a [MapFrom] at one, or mark it with [NotMapped].",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>
    /// The two properties have types that no strategy converts.
    /// </summary>
    public static Diagnostic CannotConvert(Location location, IPropertySymbol source, INamedTypeSymbol destination,
        string destinationName, ITypeSymbol destinationType)
    {
        var sourceTypeName = source.Type.ToDisplayString(ShortFormat);
        var destinationTypeName = destinationType.ToDisplayString(ShortFormat);
        if (sourceTypeName == destinationTypeName)
        {
            sourceTypeName = source.Type.ToDisplayString();
            destinationTypeName = destinationType.ToDisplayString();
        }

        return Diagnostic.Create(NoConversion, location, $"{destination.Name}.{destinationName}",
            $"{source.ContainingType.Name}.{source.Name}", sourceTypeName, destinationTypeName);
    }

    /// <summary>
    /// A <c>[MapFrom]</c> names a property that cannot be found on the source.
    /// </summary>
    public static Diagnostic CannotFind(Location location, string sourceName, INamedTypeSymbol source,
        INamedTypeSymbol destination, string destinationName) =>
        Diagnostic.Create(UnknownSourceProperty, location, $"{destination.Name}.{destinationName}", sourceName, source.Name);

    /// <summary>
    /// A constructor parameter or a required member has no counterpart on the source.
    /// </summary>
    public static Diagnostic CannotFill(Location location, INamedTypeSymbol source, INamedTypeSymbol destination,
        string destinationName) =>
        Diagnostic.Create(NoSource, location, destinationName, destination.Name, source.Name);

    /// <summary>
    /// Where an attribute is, when it is written in the project being compiled.
    /// </summary>
    public static Location? LocationIn(this AttributeData attribute, Compilation compilation) =>
        attribute.ApplicationSyntaxReference is { } reference && compilation.ContainsSyntaxTree(reference.SyntaxTree)
            ? reference.GetSyntax().GetLocation()
            : null;

    private static readonly SymbolDisplayFormat ShortFormat = SymbolDisplayFormat.MinimallyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);
}
