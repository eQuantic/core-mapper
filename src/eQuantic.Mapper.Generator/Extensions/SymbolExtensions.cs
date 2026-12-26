using System.Collections;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Microsoft.CodeAnalysis;

namespace eQuantic.Mapper.Generator.Extensions;

/// <summary>
/// Extension methods for working with Roslyn symbols.
/// </summary>
[ExcludeFromCodeCoverage]
public static class SymbolExtensions
{
    private const int DocLines = 3;

    private static readonly SymbolDisplayFormat ReferenceFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    private static readonly SymbolDisplayFormat DeclarationFormat = new(
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers);

    public static string? FullMetadataName(this ISymbol? symbol)
    {
        if (symbol == null)
        {
            return null;
        }

        var prefix = FullNamespace(symbol);

        if (!string.IsNullOrEmpty(prefix))
        {
            return prefix + "." + symbol.MetadataName;
        }

        return symbol.MetadataName;
    }

    public static string? TryFullName(this ISymbol? symbol)
    {
        return symbol switch
        {
            null => null,
            IArrayTypeSymbol ats => $"{ats.ElementType.TryFullName()}[{(new string(',', ats.Rank - 1))}]",
            INamedTypeSymbol nts => FullName(nts),
            _ => symbol.Name
        };
    }

    public static string? TryFullName(this IArrayTypeSymbol? symbol)
    {
        if (symbol == null)
        {
            return null;
        }

        return $"{symbol.ElementType.TryFullName()}[{(new string(',', symbol.Rank - 1))}]";
    }

    public static string? GetXmlDocs(this ISymbol? symbol)
    {
        var xml = symbol?.GetDocumentationCommentXml();
        if (xml == null)
        {
            return null;
        }

        var lines = xml.Split(new[] { "\r\n" }, StringSplitOptions.None);
        return string.Join("\r\n", lines.Skip(1).Take(lines.Length - DocLines).Select(l => @"/// " + l.Trim()));
    }

    private static string NullableToken(this ITypeSymbol symbol)
    {
        return symbol.IsNullable() ? "?" : string.Empty;
    }

    public static string GetName(this ITypeSymbol symbol)
    {
        var fullName = TryFullName(symbol);
        var names = fullName?.Split('.');
        return names?.Count(n => n == symbol.Name) > 1 ? fullName! : symbol.Name;
    }

    public static string? FullName(this INamedTypeSymbol? symbol)
    {
        if (symbol == null)
        {
            return null;
        }

        var prefix = FullNamespace(symbol);
        var suffix = "";
        if (symbol.Arity > 0)
        {
            suffix = CollectTypeArguments(symbol.TypeArguments);
        }

        if (!string.IsNullOrEmpty(prefix))
        {
            return prefix + "." + symbol.Name + suffix + symbol.NullableToken();
        }

        return symbol.Name + suffix + symbol.NullableToken();
    }

    public static string? FullName(this IMethodSymbol? symbol)
    {
        if (symbol == null)
        {
            return null;
        }

        var prefix = FullNamespace(symbol);

        if (!string.IsNullOrEmpty(prefix))
        {
            return prefix + "." + symbol.Name;
        }

        return symbol.Name;
    }

    private static string CollectTypeArguments(ImmutableArray<ITypeSymbol> typeArguments)
    {
        var sb = new StringBuilder();
        sb.Append('<');
        for (var i = 0; i < typeArguments.Length; i++)
        {
            if (i > 0)
                sb.Append(", ");
            sb.Append(typeArguments[i].TryFullName());
        }

        sb.Append('>');
        return sb.ToString();
    }

    public static string? FullNamespace(this ISymbol? symbol)
    {
        if (symbol?.ContainingNamespace == null)
        {
            return null;
        }

        var parts = new List<string>();
        var iterator = symbol.ContainingNamespace;
        while (iterator != null && !iterator.IsGlobalNamespace)
        {
            parts.Add(iterator.Name);
            iterator = iterator.ContainingNamespace;
        }

        if (parts.Count == 0)
        {
            return null;
        }

        parts.Reverse();

        return string.Join(".", parts);
    }

    public static bool HasDefaultConstructor(this INamedTypeSymbol? symbol)
    {
        return symbol?.Constructors.Any(c => !c.Parameters.Any()) == true;
    }

    public static IEnumerable<IPropertySymbol> ReadWriteScalarProperties(this ITypeSymbol? symbol)
    {
        return symbol?.GetMembers().OfType<IPropertySymbol>()
                   .Where(p => p.CanRead() && p.CanWrite() && !p.HasParameters() && !p.IsNotMapped()) ??
               Array.Empty<IPropertySymbol>();
    }

    public static IEnumerable<IPropertySymbol> ReadableScalarProperties(this ITypeSymbol? symbol)
    {
        return symbol?.GetMembers().OfType<IPropertySymbol>()
                   .Where(p => p.CanRead() && !p.HasParameters() && !p.IsNotMapped()) ??
               Array.Empty<IPropertySymbol>();
    }

    public static IEnumerable<IPropertySymbol> WritableScalarProperties(this ITypeSymbol? symbol)
    {
        return symbol?.GetMembers().OfType<IPropertySymbol>()
                   .Where(p => p.CanWrite() && !p.HasParameters() && !p.IsNotMapped()) ??
               Array.Empty<IPropertySymbol>();
    }

    public static bool CanRead(this IPropertySymbol? symbol) => symbol?.GetMethod != null;
    public static bool CanWrite(this IPropertySymbol? symbol) => symbol?.SetMethod != null;
    public static bool HasParameters(this IPropertySymbol? symbol) => symbol?.Parameters.Any() == true;

    public static bool IsNotMapped(this IPropertySymbol? symbol)
    {
        return symbol?.GetAttributes()
            .Any(attr => attr.AttributeClass?.FullName() == "eQuantic.Mapper.Attributes.NotMappedAttribute") == true;
    }

    public static IEnumerable<AttributeData> GetAttributes<TAttribute>(this ISymbol? symbol)
    {
        var fullName = typeof(TAttribute).FullName;
        return symbol?.GetAttributes().Where(att => att.AttributeClass.FullName() == fullName) ??
               Array.Empty<AttributeData>();
    }

    public static AttributeData? GetAttribute<TAttribute>(this ISymbol? symbol)
    {
        var fullName = typeof(TAttribute).FullName;
        return symbol?.GetAttributes().SingleOrDefault(att => att.AttributeClass.FullName() == fullName);
    }

    public static bool HasAttribute<TAttribute>(this ISymbol? symbol)
    {
        var fullName = typeof(TAttribute).FullName;
        return symbol?.GetAttributes().Any(att => att.AttributeClass.FullName() == fullName) == true;
    }

    public static string? TypeConstraintString(this IMethodSymbol? symbol)
    {
        return symbol?.IsGenericMethod != true
            ? null
            : string.Join("\r\n", symbol.TypeParameters.Select(TypeConstraintString).Where(tp => tp != null));
    }

    public static string? TypeConstraintString(this ITypeParameterSymbol? symbol)
    {
        if (symbol == null)
        {
            return null;
        }

        var factors = new List<string>();
        if (symbol.HasValueTypeConstraint)
        {
            factors.Add("struct");
        }
        else if (symbol.HasReferenceTypeConstraint)
        {
            factors.Add("class");
        }
        else if (symbol.HasNotNullConstraint)
        {
            factors.Add("notnull");
        }
        else if (symbol.HasUnmanagedTypeConstraint)
        {
            factors.Add("unmanaged");
        }

        if (symbol.HasConstructorConstraint)
        {
            factors.Add("new()");
        }

        factors.AddRange(symbol.ConstraintTypes.Select(item => item.TryFullName())!);

        if (factors.Count == 0)
        {
            return null;
        }

        return "where " + symbol.Name + " : " + string.Join(", ", factors);
    }

    public static bool Is<T>(this ITypeSymbol? type)
    {
        var expectedType = typeof(T);
        return type.TryFullName() == expectedType.FullName;
    }

    public static bool IsString(this ITypeSymbol? type)
    {
        if (type == null)
        {
            return false;
        }

        return type.SpecialType == SpecialType.System_String;
    }

    public static bool IsEnum(this ITypeSymbol? type)
    {
        if (type == null)
        {
            return false;
        }

        return type.TypeKind == TypeKind.Enum ||
               (type.IsNullable() && type.GetFirstTypeArgument()?.TypeKind == TypeKind.Enum);
    }

    public static bool IsArray(this ITypeSymbol? type)
    {
        return type is IArrayTypeSymbol || type?.SpecialType == SpecialType.System_Array;
    }

    public static bool IsEnumerable(this ISymbol? type) => type.IsOriginalDefinitionFrom(typeof(IEnumerable<>));
    public static bool IsCollection(this ISymbol? type) => type.IsOriginalDefinitionFrom(typeof(ICollection<>));
    public static bool IsList(this ISymbol? type) => type.IsOriginalDefinitionFrom(typeof(List<>));
    public static bool IsHashSet(this ISymbol? type) => type.IsOriginalDefinitionFrom(typeof(HashSet<>));
    public static bool IsListInterface(this ISymbol? type) => type.IsOriginalDefinitionFrom(typeof(IList<>));
    public static bool IsReadOnlyList(this ISymbol? type) => type.IsOriginalDefinitionFrom(typeof(IReadOnlyList<>));
    public static bool IsReadOnlyCollection(this ISymbol? type) => type.IsOriginalDefinitionFrom(typeof(IReadOnlyCollection<>));

    public static bool IsTypeOf(this ISymbol? type, Type typeOf)
    {
        if (type == null)
        {
            return false;
        }

        return type.ToString() == typeOf.FullName;
    }

    public static bool IsOriginalDefinitionFrom(this ISymbol? type, Type definitionType)
    {
        if (type == null)
        {
            return false;
        }

        return type.OriginalDefinition.ToString() == definitionType.CSharpName(true);
    }

    public static bool IsAnyEnumerable(this ITypeSymbol? type)
    {
        if (type == null)
        {
            return false;
        }

        return type.IsArray() || type.IsEnumerable() || type.IsCollection() || type.IsList() || type.IsHashSet() ||
               type.IsListView();
    }

    /// <summary>
    /// Whether the type is one of the list interfaces a <see cref="List{T}"/> is handed out as.
    /// </summary>
    public static bool IsListView(this ITypeSymbol? type)
    {
        return type.IsListInterface() || type.IsReadOnlyList() || type.IsReadOnlyCollection();
    }

    /// <summary>
    /// Whether enumerating the type gives items of the given type.
    /// </summary>
    public static bool IsSequenceOf(this ITypeSymbol type, ITypeSymbol itemType)
    {
        return type.AllInterfaces.Concat(type is INamedTypeSymbol namedType ? [namedType] : [])
            .Any(o => o.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T &&
                      SymbolEqualityComparer.Default.Equals(o.TypeArguments[0], itemType));
    }

    /// <summary>
    /// The <c>T</c> of a <c>T?</c> over a value type, or the type itself.
    /// </summary>
    public static ITypeSymbol WithoutNullable(this ITypeSymbol type)
    {
        return type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : type;
    }

    /// <summary>
    /// The type written so that it compiles in any file, whatever the file imports.
    /// </summary>
    public static string ToReference(this ITypeSymbol type) => type.ToDisplayString(ReferenceFormat);

    /// <summary>
    /// The types that the type is nested in, starting from the outermost.
    /// </summary>
    public static IEnumerable<INamedTypeSymbol> ContainingTypes(this INamedTypeSymbol type)
    {
        return type.ContainingType is { } containingType ? containingType.ContainingTypes().Append(containingType) : [];
    }

    /// <summary>
    /// The start of one more part of a partial type. The accessibility, the other modifiers and the constraints
    /// are left out: the compiler takes them from the part that has them.
    /// </summary>
    public static string ToPartialDeclaration(this INamedTypeSymbol type)
    {
        var keyword = type switch
        {
            { TypeKind: TypeKind.Interface } => "interface",
            { TypeKind: TypeKind.Struct, IsRecord: true } => "record struct",
            { TypeKind: TypeKind.Struct } => "struct",
            { IsRecord: true } => "record",
            _ => "class"
        };

        return $"partial {keyword} {type.ToDisplayString(DeclarationFormat)}";
    }

    public static bool IsBoolean(this ITypeSymbol? type)
    {
        if (type == null)
        {
            return false;
        }

        return type.SpecialType == SpecialType.System_Boolean;
    }

    public static bool IsPrimitive(this ITypeSymbol? type)
    {
        if (type == null)
        {
            return false;
        }

        return type.IsNumeric() || type.SpecialType switch
        {
            SpecialType.System_Boolean => true,
            SpecialType.System_Char => true,
            SpecialType.System_String => true,
            SpecialType.System_Object => true,
            _ => false
        };
    }

    public static bool IsNullableBoolean(this ITypeSymbol? type)
    {
        if (type is not INamedTypeSymbol
            {
                IsGenericType: true, OriginalDefinition.SpecialType: SpecialType.System_Nullable_T
            } namedType) return false;
        var underlyingType = namedType.TypeArguments[0];
        return underlyingType.SpecialType == SpecialType.System_Boolean;
    }

    public static bool IsNumeric(this ITypeSymbol? type)
    {
        if (type == null)
        {
            return false;
        }

        return type.SpecialType switch
        {
            SpecialType.System_SByte => true,
            SpecialType.System_Int16 => true,
            SpecialType.System_Int32 => true,
            SpecialType.System_Int64 => true,
            SpecialType.System_Byte => true,
            SpecialType.System_UInt16 => true,
            SpecialType.System_UInt32 => true,
            SpecialType.System_UInt64 => true,
            SpecialType.System_Single => true,
            SpecialType.System_Double => true,
            SpecialType.System_Decimal => true,
            _ => false
        };
    }

    public static string GetDefaultValue(this ITypeSymbol? type)
    {
        if (type == null)
        {
            return "default";
        }

        if (type.IsNumeric())
            return "0";

        if (type.IsBoolean())
            return "false";

        if (type.Is<Guid>())
            return "Guid.Empty";

        if (type.Is<DateTime>())
            return "new DateTime()";

        return "default";
    }

    public static ITypeSymbol? GetUnderlyingType(this ITypeSymbol? type)
    {
        return !IsNullable(type) ? null : type!.GetFirstTypeArgument();
    }

    public static bool IsNullable(this ITypeSymbol? type)
    {
        return type is
            { IsValueType: false, NullableAnnotation: NullableAnnotation.Annotated } or
            INamedTypeSymbol { Name: nameof(Nullable), TypeArguments.Length: > 0 };
    }

    public static ITypeSymbol? GetFirstTypeArgument(this ITypeSymbol? type)
    {
        return type switch
        {
            IArrayTypeSymbol arrayType => arrayType.ElementType,
            INamedTypeSymbol { TypeArguments.Length: > 0 } srcType => srcType.TypeArguments.First(),
            _ => null
        };
    }

    public static string CSharpName(this Type type, bool fullName = false)
    {
        var sb = new StringBuilder();
        var name = fullName ? type.FullName! : type.Name;
        if (!type.IsGenericType)
            return name;
        sb.Append(name.Substring(0, name.IndexOf('`')));
        sb.Append("<");
        sb.Append(string.Join(", ", type.GetGenericArguments()
            .Select(t => t.CSharpName())));
        sb.Append(">");
        return sb.ToString();
    }
}