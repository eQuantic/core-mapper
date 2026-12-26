using eQuantic.Mapper.Generator.Extensions;
using Microsoft.CodeAnalysis;

namespace eQuantic.Mapper.Generator;

/// <summary>
/// A property of the destination, or a parameter of its constructor.
/// </summary>
internal sealed class DestinationMember(string name, ITypeSymbol type, IPropertySymbol? property)
{
    public string Name { get; } = name;

    public ITypeSymbol Type { get; } = type;

    /// <summary>
    /// The property, which holds the mapping attributes. A constructor parameter may have none.
    /// </summary>
    public IPropertySymbol? Property { get; } = property;
}

/// <summary>
/// A member of the destination and the code that gives it a value.
/// </summary>
internal sealed class MemberMapping(DestinationMember member, Action<CodeWriter, string> write)
{
    public DestinationMember Member { get; } = member;

    /// <summary>
    /// Writes the code that assigns the value to the target, which is an expression.
    /// </summary>
    public void Write(CodeWriter writer, string target) => write(writer, target);
}

/// <summary>
/// A value that has to be there before the destination is: a constructor argument, or a member of the
/// object initializer.
/// </summary>
internal sealed class CreationValue(string target, DestinationMember member, MemberMapping? mapping)
{
    /// <summary>
    /// The name of the parameter or of the member.
    /// </summary>
    public string Target { get; } = target;

    public DestinationMember Member { get; } = member;

    /// <summary>
    /// The code that gives the value, or null for the default value of the type.
    /// </summary>
    public MemberMapping? Mapping { get; } = mapping;
}

/// <summary>
/// How a new destination is created when <c>new Destination()</c> followed by assignments is not enough:
/// a positional record, an <c>init</c> member, a <c>required</c> member.
/// </summary>
internal sealed class DestinationCreation(IReadOnlyList<CreationValue> arguments, IReadOnlyList<CreationValue> initializers)
{
    public IReadOnlyList<CreationValue> Arguments { get; } = arguments;

    public IReadOnlyList<CreationValue> Initializers { get; } = initializers;

    public IEnumerable<CreationValue> Values => Arguments.Concat(Initializers);

    /// <summary>
    /// Whether the member already has its value once the destination is created.
    /// </summary>
    public bool Sets(MemberMapping mapping) =>
        Values.Any(o => o.Mapping != null && o.Member.Name == mapping.Member.Name);
}

/// <summary>
/// Everything one direction of a mapper does to its destination, worked out before any code is written.
/// </summary>
internal sealed class DestinationPlan(IReadOnlyList<MemberMapping> mappings, DestinationCreation? creation)
{
    public static readonly DestinationPlan Empty = new([], null);

    /// <summary>
    /// The mapped properties.
    /// </summary>
    public IReadOnlyList<MemberMapping> Mappings { get; } = mappings;

    /// <summary>
    /// How a new destination is created, or null when <c>new Destination()</c> is enough.
    /// </summary>
    public DestinationCreation? Creation { get; } = creation;

    /// <summary>
    /// Works out the plan. The resolver finds the code for a member, or gives null and says why.
    /// </summary>
    public static DestinationPlan Create(
        INamedTypeSymbol destination,
        INamedTypeSymbol mapper,
        Compilation compilation,
        IEnumerable<IPropertySymbol> properties,
        Func<DestinationMember, ICollection<Diagnostic>, MemberMapping?> resolve,
        Func<string, Diagnostic> cannotFill,
        ICollection<Diagnostic> diagnostics)
    {
        var mappings = properties
            .Select(o => resolve(new DestinationMember(o.Name, o.Type, o), diagnostics))
            .OfType<MemberMapping>()
            .ToList();

        if (destination.TypeKind != TypeKind.Class || destination.IsAbstract)
        {
            return new DestinationPlan(mappings, null);
        }

        var allMembers = destination.MembersWithInherited();
        var allProperties = allMembers.OfType<IPropertySymbol>().Where(o => !o.HasParameters()).ToList();
        var constructor = ChooseConstructor();
        if (constructor == null)
        {
            return new DestinationPlan(mappings, null);
        }

        var arguments = constructor.Parameters
            .Select(parameter => (Parameter: parameter, Value: Resolve(parameter.Name, ToMember(parameter), diagnostics,
                isOptional: parameter.HasExplicitDefaultValue)))
            // An argument is passed by name, so one that has nothing to pass can be left out
            .Where(o => o.Value.Mapping != null || !o.Parameter.HasExplicitDefaultValue)
            .Select(o => o.Value)
            .ToList();

        var setByConstructor = new HashSet<string>(arguments.Where(o => o.Mapping != null).Select(o => o.Member.Name));
        var required = constructor.SetsRequiredMembers() ? [] : allMembers.Where(o => o.IsRequired()).ToList();
        var initializers = required
            .Select(o => o is IPropertySymbol property
                ? Resolve(o.Name, new DestinationMember(o.Name, property.Type, property), diagnostics)
                : Resolve(o.Name, new DestinationMember(o.Name, ((IFieldSymbol)o).Type, null), diagnostics))
            .Concat(mappings
                .Where(o => o.IsInitOnly() && !setByConstructor.Contains(o.Member.Name) &&
                            required.All(r => r.Name != o.Member.Name))
                .Select(o => new CreationValue(o.Member.Name, o.Member, o)))
            .ToList();

        return new DestinationPlan(mappings, constructor.Parameters.IsEmpty && initializers.Count == 0
            ? null
            : new DestinationCreation(arguments, initializers));

        IMethodSymbol? ChooseConstructor()
        {
            var constructors = destination.InstanceConstructors
                .Where(o => compilation.IsSymbolAccessibleWithin(o, mapper) &&
                            o.Parameters.All(p => p.RefKind is RefKind.None or RefKind.In) &&
                            !(o.Parameters.Length == 1 && SymbolEqualityComparer.Default.Equals(o.Parameters[0].Type, destination)))
                .ToList();

            // The one that leaves the fewest parameters without a value, then the one that takes the most
            return constructors.FirstOrDefault(o => o.Parameters.IsEmpty) ??
                   constructors
                       .OrderBy(o => o.Parameters.Count(p => !p.HasExplicitDefaultValue && resolve(ToMember(p), []) == null))
                       .ThenByDescending(o => o.Parameters.Length)
                       .FirstOrDefault();
        }

        DestinationMember ToMember(IParameterSymbol parameter)
        {
            var property = allProperties.FirstOrDefault(o => o.Name == parameter.Name) ??
                           allProperties.FirstOrDefault(o => o.Name.Equals(parameter.Name, StringComparison.OrdinalIgnoreCase));
            var name = property?.Name ?? char.ToUpperInvariant(parameter.Name[0]) + parameter.Name.Substring(1);
            return new DestinationMember(name, parameter.Type, property);
        }

        CreationValue Resolve(string target, DestinationMember member, ICollection<Diagnostic> sink, bool isOptional = false)
        {
            if (member.Property.IsNotMapped())
            {
                return new CreationValue(target, member, null);
            }

            var problems = new List<Diagnostic>();
            var mapping = resolve(member, problems);
            if (mapping == null && problems.Count == 0 && !isOptional)
            {
                problems.Add(cannotFill(member.Name));
            }

            problems.ForEach(sink.Add);
            return new CreationValue(target, member, mapping);
        }
    }
}

/// <summary>
/// Questions about the members of a destination.
/// </summary>
internal static class DestinationMemberExtensions
{
    public static bool IsInitOnly(this MemberMapping mapping) => mapping.Member.Property?.SetMethod?.IsInitOnly == true;

    public static bool IsRequired(this ISymbol member) =>
        member is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true };

    public static bool SetsRequiredMembers(this IMethodSymbol constructor) => constructor.GetAttributes()
        .Any(o => o.AttributeClass.FullName() == "System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute");

    /// <summary>
    /// The instance members of the type and of its base types. One that is overridden or hidden counts once.
    /// </summary>
    public static List<ISymbol> MembersWithInherited(this INamedTypeSymbol type)
    {
        var members = new Dictionary<string, ISymbol>();
        for (var current = type; current != null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers().Where(o => !o.IsStatic && o is IPropertySymbol or IFieldSymbol))
            {
                if (!members.ContainsKey(member.Name))
                {
                    members.Add(member.Name, member);
                }
            }
        }

        return members.Values.ToList();
    }
}
