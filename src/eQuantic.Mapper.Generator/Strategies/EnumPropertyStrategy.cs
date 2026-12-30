using eQuantic.Mapper.Generator.Extensions;
using Microsoft.CodeAnalysis;

namespace eQuantic.Mapper.Generator.Strategies;

/// <summary>
/// Property mapping strategy for enum conversions.
/// </summary>
internal class EnumPropertyStrategy : IPropertyMappingStrategy
{
    public bool CanHandle(PropertyMappingContext context)
    {
        var srcType = context.SourceProperty.Type;
        var destType = context.DestinationType;

        return destType.IsEnum()
            ? srcType.IsEnum() || srcType.IsNumeric() || srcType.IsString()
            : srcType.IsEnum() && (destType.IsNumeric() || destType.IsString());
    }

    public void GenerateMapping(PropertyMappingContext context, CodeWriter writer)
    {
        var srcProperty = context.SourceProperty;

        if (context.DestinationType.IsEnum() && srcProperty.Type.IsEnum())
        {
            GenerateEnumToEnumMapping(context, writer);
        }
        else if ((context.DestinationType.IsEnum() && srcProperty.Type.IsNumeric()) ||
                 (srcProperty.Type.IsEnum() && context.DestinationType.IsNumeric()))
        {
            GenerateEnumToNumericMapping(context, writer);
        }
        else if (context.DestinationType.IsEnum() && srcProperty.Type.IsString())
        {
            GenerateStringToEnumMapping(context, writer);
        }
        else if (srcProperty.Type.IsEnum() && context.DestinationType.IsString())
        {
            GenerateEnumToStringMapping(context, writer);
        }
    }

    private void GenerateEnumToEnumMapping(PropertyMappingContext context, CodeWriter writer)
    {
        var srcProperty = context.SourceProperty;
        var srcPropertyType = srcProperty.Type.GetUnderlyingType() ?? srcProperty.Type;
        var destPropertyType = context.DestinationType.GetUnderlyingType() ?? context.DestinationType;
        var destTypeName = GetCastName(destPropertyType);

        // Same type
        if (destPropertyType.TryFullName() == srcPropertyType.TryFullName())
        {
            if (srcProperty.Type.IsNullable())
            {
                if (context.VerifyNullability)
                {
                    using (writer.BeginScope($"if ({context.Source}.HasValue)"))
                    {
                        writer.AppendLine($"{context.Destination} = {context.Source}.Value;");
                    }
                }
                else
                {
                    if (context.DestinationType.IsNullable())
                    {
                        writer.AppendLine($"{context.Destination} = {context.Source};");
                    }
                    else
                    {
                        writer.AppendLine($"{context.Destination} = {context.Source} ?? default;");
                    }
                }
            }
            else
            {
                writer.AppendLine($"{context.Destination} = {context.Source};");
            }
        }
        else // Different types
        {
            if (srcProperty.Type.IsNullable()) // Nullable source
            {
                if (context.VerifyNullability)
                {
                    using (writer.BeginScope($"if ({context.Source}.HasValue)"))
                    {
                        writer.AppendLine($"{context.Destination} = ({destTypeName})(int){context.Source}.Value;");
                    }
                }
                else
                {
                    if (context.DestinationType.IsNullable())
                    {
                        writer.AppendLine($"{context.Destination} = {context.Source}.HasValue ? ({destTypeName})(int){context.Source}.Value : null;");
                    }
                    else
                    {
                        writer.AppendLine($"{context.Destination} = {context.Source}.HasValue ? ({destTypeName})(int){context.Source}.Value : default;");
                    }
                }
            }
            else
            {
                writer.AppendLine($"{context.Destination} = ({destTypeName})(int){context.Source};");
            }
        }
    }

    private void GenerateEnumToNumericMapping(PropertyMappingContext context, CodeWriter writer)
    {
        var destTypeName = GetCastName(context.DestinationType.WithoutNullable());
        writer.AppendLine($"{context.Destination} = ({destTypeName}){context.Source};");
    }

    /// <summary>
    /// The type as a cast names it. One declared inside another type needs that type in front.
    /// </summary>
    private static string GetCastName(ITypeSymbol type) => type.ContainingType == null ? type.Name : type.ToReference();

    private void GenerateStringToEnumMapping(PropertyMappingContext context, CodeWriter writer)
    {
        var destType = context.DestinationType.WithoutNullable().ToReference();
        var variable = $"dest{context.DestinationName}";
        var parse = $"Enum.TryParse({context.Source}, out {destType} {variable})";

        if (context.DestinationType.IsNullable() && !context.VerifyNullability)
        {
            writer.AppendLine($"{context.Destination} = {parse} ? {variable} : ({destType}?)null;");
            return;
        }

        using (writer.BeginScope($"if ({parse})"))
        {
            writer.AppendLine($"{context.Destination} = {variable};");
        }
    }

    private void GenerateEnumToStringMapping(PropertyMappingContext context, CodeWriter writer)
    {
        writer.AppendLine($"{context.Destination} = {context.Source}.ToString();");
    }
}