using eQuantic.Mapper.Generator.Extensions;
using Microsoft.CodeAnalysis;

namespace eQuantic.Mapper.Generator.Strategies;

/// <summary>
/// Property mapping strategy for complex object types that require nested mapping.
/// </summary>
internal class ObjectPropertyStrategy : IPropertyMappingStrategy
{
    public bool CanHandle(PropertyMappingContext context)
    {
        var srcProperty = context.SourceProperty;

        return !srcProperty.Type.IsPrimitive() && 
               !srcProperty.Type.IsArray() &&
               srcProperty.Type is { IsValueType: false, IsReferenceType: true } &&
               !context.DestinationType.IsPrimitive() && 
               !context.DestinationType.IsArray() &&
               context.DestinationType is { IsValueType: false, IsReferenceType: true } &&
               srcProperty.Type.ToString() != context.DestinationType.ToString() &&
               CanHaveMapper(srcProperty.Type) && CanHaveMapper(context.DestinationType);
    }

    /// <summary>
    /// Whether a nested mapper can be asked for by the name of the type, which leaves out its type arguments.
    /// </summary>
    public static bool CanHaveMapper(ITypeSymbol type) => type is INamedTypeSymbol { IsGenericType: false };

    public void GenerateMapping(PropertyMappingContext context, CodeWriter writer)
    {
        var srcProperty = context.SourceProperty;

        using (writer.BeginScope($"if ({context.Source} != null)"))
        {
            writer.AppendLine($"var mapper = MapperFactory?.GetAnyMapper<{srcProperty.Type.GetName()}, {context.DestinationType.GetName()}>();");
            using (writer.BeginScope("if (mapper != null)"))
            {
                if (context.IsAsync)
                {
                    writer.AppendLine($"var mapped{context.DestinationName} = await mapper.MapAsync({context.Source}, cancellationToken);");
                }
                else
                {
                    writer.AppendLine($"var mapped{context.DestinationName} = mapper.Map({context.Source});");
                }

                if (context.VerifyNullability)
                {
                    using (writer.BeginScope($"if (mapped{context.DestinationName} != null)"))
                    {
                        writer.AppendLine($"{context.Destination} = mapped{context.DestinationName};");
                    }
                }
                else
                {
                    writer.AppendLine($"{context.Destination} = mapped{context.DestinationName}!;");
                }
            }
        }
    }
}