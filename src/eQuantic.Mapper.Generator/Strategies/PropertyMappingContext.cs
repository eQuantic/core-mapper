using Microsoft.CodeAnalysis;

namespace eQuantic.Mapper.Generator.Strategies;

/// <summary>
/// Context for property mapping containing all necessary information.
/// </summary>
internal class PropertyMappingContext
{
    /// <summary>
    /// Gets the source property symbol.
    /// </summary>
    public IPropertySymbol SourceProperty { get; set; } = null!;

    /// <summary>
    /// Gets the name of the destination member.
    /// </summary>
    public string DestinationName { get; set; } = string.Empty;

    /// <summary>
    /// Gets the type of the destination member.
    /// </summary>
    public ITypeSymbol DestinationType { get; set; } = null!;

    /// <summary>
    /// Gets a value indicating whether to verify nullability.
    /// </summary>
    public bool VerifyNullability { get; set; }

    /// <summary>
    /// Gets a value indicating whether to generate async code.
    /// </summary>
    public bool IsAsync { get; set; }

    /// <summary>
    /// Gets the compilation the types belong to.
    /// </summary>
    public Compilation Compilation { get; set; } = null!;

    /// <summary>
    /// Gets the expression the value is read from (e.g. "source.Name").
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Gets the expression the value is assigned to: a member (e.g. "destination.Name"), or a variable
    /// when the value is needed before the destination exists.
    /// </summary>
    public string Destination { get; set; } = string.Empty;
}
