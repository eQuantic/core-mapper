using eQuantic.Mapper.Generator.Extensions;
using Microsoft.CodeAnalysis;

namespace eQuantic.Mapper.Generator.Strategies;

/// <summary>
/// Property mapping strategy for enumerable types (lists, arrays, collections).
/// </summary>
internal class EnumerablePropertyStrategy : IPropertyMappingStrategy
{
    public bool CanHandle(PropertyMappingContext context)
    {
        var srcType = context.SourceProperty.Type;
        var destType = context.DestinationType;
        var srcItemType = srcType.GetFirstTypeArgument();
        var destItemType = destType.GetFirstTypeArgument();

        if (srcItemType == null || destItemType == null ||
            (!srcType.IsAnyEnumerable() && !destType.IsAnyEnumerable()) ||
            !srcType.IsSequenceOf(srcItemType))
        {
            return false;
        }

        return IsSameItem(srcItemType, destItemType)
            ? GetCastMethod(context) != null
            : GetCastMethod(destType) != null &&
              ObjectPropertyStrategy.CanHaveMapper(srcItemType) && ObjectPropertyStrategy.CanHaveMapper(destItemType);
    }

    public void GenerateMapping(PropertyMappingContext context, CodeWriter writer)
    {
        var srcItemType = context.SourceProperty.Type.GetFirstTypeArgument()!;
        var destItemType = context.DestinationType.GetFirstTypeArgument()!;

        if (IsSameItem(srcItemType, destItemType))
        {
            GenerateSimpleEnumerableMapping(context, writer);
        }
        else
        {
            GenerateComplexEnumerableMapping(context, writer, srcItemType, destItemType);
        }
    }

    private static bool IsSameItem(ITypeSymbol srcItemType, ITypeSymbol destItemType) =>
        srcItemType.TryFullName() == destItemType.TryFullName();

    private void GenerateSimpleEnumerableMapping(PropertyMappingContext context, CodeWriter writer)
    {
        var srcProperty = context.SourceProperty;
        var castMethod = GetCastMethod(context);

        if (srcProperty.Type.IsNullable())
        {
            if (context.VerifyNullability)
            {
                using (writer.BeginScope($"if ({context.Source} != null)"))
                {
                    // Inside the check a "?." would say that the value can still be null
                    writer.AppendLine($"{context.Destination} = {context.Source}{castMethod?.TrimStart('?')};");
                }
            }
            else
            {
                // Between two list interfaces a null goes through when the destination takes it
                var fallback = srcProperty.Type.IsListView() && context.DestinationType.IsListView() &&
                               context.DestinationType.IsNullable()
                    ? string.Empty
                    : " ?? []";
                writer.AppendLine($"{context.Destination} = {context.Source}{castMethod}{fallback};");
            }
        }
        else
        {
            writer.AppendLine($"{context.Destination} = {context.Source}{castMethod};");
        }
    }

    private void GenerateComplexEnumerableMapping(PropertyMappingContext context, CodeWriter writer, ITypeSymbol srcType, ITypeSymbol destType)
    {
        var srcProperty = context.SourceProperty;

        string condition;
        if (srcProperty.Type.IsArray())
        {
            condition = $"if ({context.Source}?.Length > 0)";
        }
        else
        {
            condition = $"if ({context.Source}?.Any() == true)";
        }

        using (writer.BeginScope(condition))
        {
            writer.AppendLine($"var mapper = MapperFactory?.GetAnyMapper<{srcType.GetName()}, {destType.GetName()}>();");
            using (writer.BeginScope("if (mapper != null)"))
            {
                if (context.IsAsync)
                {
                    GenerateAsyncMapping(context, writer);
                }
                else
                {
                    GenerateSyncMapping(context, writer);
                }
            }
        }
    }

    private void GenerateAsyncMapping(PropertyMappingContext context, CodeWriter writer)
    {
        var srcProperty = context.SourceProperty;
        var destElementType = context.DestinationType.GetFirstTypeArgument()?.Name ?? "";
        // The list built here already is what a list interface asks for
        var castMethod = context.DestinationType.IsListView() ? string.Empty : GetCastMethod(context.DestinationType);

        writer.AppendLine($"var listOf{context.DestinationName} = new List<{destElementType}>();");
        using (writer.BeginScope($"foreach(var srcItemOf{srcProperty.Name} in {context.Source})"))
        {
            writer.AppendLine($"var mappedItemOf{context.DestinationName} = await mapper.MapAsync(srcItemOf{srcProperty.Name}, cancellationToken);");
            writer.AppendLine($"listOf{context.DestinationName}.Add(mappedItemOf{context.DestinationName}!);");
        }
        writer.AppendLine($"{context.Destination} = listOf{context.DestinationName}{castMethod};");
    }

    private void GenerateSyncMapping(PropertyMappingContext context, CodeWriter writer)
    {
        var castMethod = GetCastMethod(context.DestinationType);
        writer.AppendLine($"{context.Destination} = {context.Source}.Select(o => mapper.Map(o)!){castMethod};");
    }

    /// <summary>
    /// What turns the source into the destination when both hold the same items, or null when nothing does.
    /// </summary>
    private static string? GetCastMethod(PropertyMappingContext context)
    {
        var srcType = context.SourceProperty.Type;
        var destType = context.DestinationType;
        var prefix = srcType.IsNullable() ? "?" : "";
        var isAssignable = context.Compilation.HasImplicitConversion(srcType, destType);

        if (destType.IsCollection() || destType.IsList())
        {
            return isAssignable && (srcType.IsCollection() || srcType.IsList()) ? string.Empty : $"{prefix}.ToList()";
        }

        if (destType.IsListView())
        {
            return isAssignable ? string.Empty : $"{prefix}.ToList()";
        }

        if (destType.IsEnumerable())
        {
            return srcType.IsEnumerable() ? string.Empty : $"{prefix}.AsEnumerable()";
        }

        if (destType.IsArray())
        {
            return srcType.IsArray() ? string.Empty : $"{prefix}.ToArray()";
        }

        return isAssignable ? string.Empty : null;
    }

    /// <summary>
    /// What turns a sequence of mapped items into the destination, or null when nothing does.
    /// </summary>
    private static string? GetCastMethod(ITypeSymbol destType)
    {
        if (destType.IsCollection() || destType.IsList() || destType.IsListView())
        {
            return ".ToList()";
        }

        if (destType.IsEnumerable())
        {
            return string.Empty;
        }

        return destType.IsArray() ? ".ToArray()" : null;
    }
}
