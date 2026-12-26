using eQuantic.Mapper.Generator.Extensions;
using Microsoft.CodeAnalysis;

namespace eQuantic.Mapper.Generator.Strategies;

/// <summary>
/// Property mapping strategy for converting string properties to primitive types.
/// </summary>
internal class StringToPrimitivePropertyStrategy : IPropertyMappingStrategy
{
    public bool CanHandle(PropertyMappingContext context)
    {
        var destType = context.DestinationType.WithoutNullable();

        // The types System.Convert has a method for
        return context.SourceProperty.Type.IsString() &&
               (destType.IsNumeric() || destType.IsBoolean() ||
                destType.SpecialType is SpecialType.System_Char or SpecialType.System_DateTime);
    }

    public void GenerateMapping(PropertyMappingContext context, CodeWriter writer)
    {
        var destTypeName = context.DestinationType.Name;
        var isNullable = false;

        if (destTypeName == nameof(Nullable) &&
            context.DestinationType is INamedTypeSymbol { TypeArguments.Length: > 0 } destType)
        {
            destTypeName = destType.TypeArguments.First().Name;
            isNullable = true;
        }
        
        switch (destTypeName)
        {
            case nameof(DateTime):
                GenerateDateTimeMapping(context, writer, isNullable);
                break;
            default:
                GenerateDefaultConversionMapping(context, writer, destTypeName, isNullable);
                break;
        }
    }

    private void GenerateDateTimeMapping(PropertyMappingContext context, CodeWriter writer, bool isNullable)
    {
        if (isNullable)
        {
            writer.AppendLine($"{context.Destination} = !string.IsNullOrEmpty({context.Source}) ? DateTime.Parse({context.Source}) : null;");
        }
        else
        {
            writer.AppendLine($"{context.Destination} = DateTime.Parse({context.Source});");
        }
    }

    private void GenerateDefaultConversionMapping(PropertyMappingContext context, CodeWriter writer, string destTypeName, bool isNullable)
    {
        if (isNullable)
        {
            writer.AppendLine($"{context.Destination} = !string.IsNullOrEmpty({context.Source}) ? Convert.To{destTypeName}({context.Source}) : null;");
        }
        else
        {
            writer.AppendLine($"{context.Destination} = Convert.To{destTypeName}({context.Source});");
        }
    }
}