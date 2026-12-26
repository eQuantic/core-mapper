using eQuantic.Mapper.Generator.Extensions;
using Microsoft.CodeAnalysis;

namespace eQuantic.Mapper.Generator.Strategies;

/// <summary>
/// Default property mapping strategy for simple type assignments.
/// </summary>
internal class DefaultPropertyStrategy : IPropertyMappingStrategy
{
    public bool CanHandle(PropertyMappingContext context)
    {
        var srcType = context.SourceProperty.Type.WithoutNullable();
        var destType = context.DestinationType.WithoutNullable();

        // Types of the same name in different namespaces are not the same type
        return srcType.Name == destType.Name && context.Compilation.HasImplicitConversion(srcType, destType);
    }

    public void GenerateMapping(PropertyMappingContext context, CodeWriter writer)
    {
        var srcProperty = context.SourceProperty;

        if (srcProperty.Type.IsNullable())
        {
            var srcType = srcProperty.Type.WithoutNullable();
            if (srcType.IsString())
            {
                GenerateNullableStringMapping(context, writer, srcType);
            }
            else if (srcType.IsNumeric() || srcType.IsBoolean() || srcType.Is<Guid>() || srcType.Is<DateTime>() ||
                     (srcType.IsValueType && !context.DestinationType.IsNullable()))
            {
                GenerateNullableValueTypeMapping(context, writer, srcType);
            }
            else
            {
                GenerateNullableReferenceTypeMapping(context, writer);
            }
        }
        else
        {
            // Handle non-nullable source properties
            if (srcProperty.Type.IsString() && context.VerifyNullability)
            {
                // For strings, even if not nullable, we should check IsNullOrEmpty when VerifyNullability is true
                using (writer.BeginScope($"if (!string.IsNullOrEmpty({context.Source}))"))
                {
                    writer.AppendLine($"{context.Destination} = {context.Source};");
                }
            }
            else
            {
                // Simple assignment for other non-nullable types
                writer.AppendLine($"{context.Destination} = {context.Source};");
            }
        }
    }

    private void GenerateNullableStringMapping(PropertyMappingContext context, CodeWriter writer, ITypeSymbol srcType)
    {
        if (context.VerifyNullability)
        {
            // Always use !string.IsNullOrEmpty() check when VerifyNullability is true for strings
            using (writer.BeginScope($"if (!string.IsNullOrEmpty({context.Source}))"))
            {
                writer.AppendLine($"{context.Destination} = {context.Source};");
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
                writer.AppendLine($"{context.Destination} = string.IsNullOrEmpty({context.Source}) ? string.Empty : {context.Source};");
            }
        }
    }

    private void GenerateNullableValueTypeMapping(PropertyMappingContext context, CodeWriter writer, ITypeSymbol srcType)
    {
        if (context.VerifyNullability)
        {
            writer.AppendLine();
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
                writer.AppendLine($"{context.Destination} = {context.Source} ?? {srcType.GetDefaultValue()};");
            }
        }
    }

    private void GenerateNullableReferenceTypeMapping(PropertyMappingContext context, CodeWriter writer)
    {
        if (context.VerifyNullability)
        {
            writer.AppendLine();
            using (writer.BeginScope($"if ({context.Source} != null)"))
            {
                writer.AppendLine($"{context.Destination} = {context.Source};");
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
                writer.AppendLine($"{context.Destination} = {context.Source} != null ? {context.Source} : default!;");
            }
        }
    }
}