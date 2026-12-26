using System.Diagnostics.CodeAnalysis;
using eQuantic.Mapper.Generator.Extensions;
using Microsoft.CodeAnalysis;

namespace eQuantic.Mapper.Generator;

[ExcludeFromCodeCoverage]
internal class MapperInfo(
    INamedTypeSymbol mapperClass,
    INamedTypeSymbol sourceClass,
    INamedTypeSymbol destinationClass,
    INamedTypeSymbol? contextClass,
    uint mapperDirection,
    bool verifyNullability,
    bool omitConstructor,
    Location location)
{
    // The values of eQuantic.Mapper.Enums.MapperDirection, which the generator does not reference
    private const uint Reverse = 2;
    private const uint Bidirectional = 3;

    public INamedTypeSymbol MapperClass { get; } = mapperClass;

    public INamedTypeSymbol SourceClass { get; } = sourceClass;
    public INamedTypeSymbol DestinationClass { get; } = destinationClass;
    public INamedTypeSymbol? ContextClass { get; } = contextClass;

    /// <summary>
    /// Whether the mapper goes from the source to the destination, which is what an attribute without a direction asks for.
    /// </summary>
    public bool MapsForward { get; } = (mapperDirection & Bidirectional) != Reverse;

    /// <summary>
    /// Whether the mapper goes from the destination back to the source.
    /// </summary>
    public bool MapsReverse { get; } = (mapperDirection & Reverse) != 0;

    public bool VerifyNullability { get; } = verifyNullability;
    public bool OmitConstructor { get; } = omitConstructor;

    /// <summary>
    /// Where the <c>[Mapper]</c> attribute is, to report problems at.
    /// </summary>
    public Location Location { get; } = location;

    public bool IsAsyncMode() => MapperClass.AllInterfaces.Any(o => o.FullName() == "eQuantic.Mapper.IAsyncMapper");
}
