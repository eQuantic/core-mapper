# 🎯 eQuantic.Mapper

[![NuGet Version](https://img.shields.io/nuget/v/eQuantic.Mapper.svg)](https://www.nuget.org/packages/eQuantic.Mapper/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/eQuantic.Mapper.svg)](https://www.nuget.org/packages/eQuantic.Mapper/)
[![License](https://img.shields.io/github/license/eQuantic/core-mapper.svg)](https://github.com/eQuantic/core-mapper/blob/master/LICENSE)
[![Build Status](https://img.shields.io/github/actions/workflow/status/eQuantic/core-mapper/dotnetcore.yml?branch=master)](https://github.com/eQuantic/core-mapper/actions)

> **Object mapping library for .NET with source generation and property aggregation.**

The **eQuantic Mapper** is an object mapping library that writes the mapping code at build time, so mapping an object uses no reflection. It supports complex property mappings, aggregations, and custom transformations.

## 🚀 Features

- ✨ **No Reflection While Mapping** - The mapping code is generated at compile time
- 🔄 **Source Generation** - Uses a Roslyn source generator
- 📊 **Property Aggregation** - Combine multiple source properties into single destination properties
- 🔁 **Bidirectional Mapping** - Support for forward, reverse, and bidirectional mappings
- 🎯 **Conditional Mapping** - MapWhen attribute for condition-based property mapping
- 🧊 **Immutable Destinations** - Positional records, and `init` and `required` members
- ✅ **Type Safety** - The generated code is compiled with yours, and what cannot be mapped is a [compiler warning](#compiler-diagnostics)
- 🔧 **Customizable** - Easy to extend and customize mapping behavior
- 📝 **Rich Attributes** - Declarative mapping configuration
- ⚡ **Plain Code** - The generated mapper reads like one written by hand
- 🧩 **Dependency Injection** - Built-in DI container support

## 📦 Installation

Install the main package:

```bash
dotnet add package eQuantic.Mapper
```

For auto-generated mappers, also install the generator:

```bash
dotnet add package eQuantic.Mapper.Generator
```

Or via Package Manager Console:

```powershell
Install-Package eQuantic.Mapper
Install-Package eQuantic.Mapper.Generator
```

## 🎯 Quick Start

### Basic Usage

```csharp
using eQuantic.Mapper;
using eQuantic.Mapper.Attributes;
using eQuantic.Mapper.Enums;

// Source model
public class UserSource
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int Age { get; set; }
    public decimal Salary { get; set; }
    public decimal Bonus { get; set; }
}

// Destination model with aggregation
public class UserDestination
{
    [MapFrom(typeof(UserSource), new[] { nameof(UserSource.FirstName), nameof(UserSource.LastName) },
             MapperPropertyAggregation.ConcatenateWithSpace)]
    public string FullName { get; set; } = string.Empty;

    [MapFrom(typeof(UserSource), new[] { nameof(UserSource.Salary), nameof(UserSource.Bonus) },
             MapperPropertyAggregation.Sum)]
    public decimal TotalIncome { get; set; }

    public int Age { get; set; } // Auto-mapped by name
}

// Auto-generated mapper
[Mapper(typeof(UserSource), typeof(UserDestination))]
public partial class UserMapper : IMapper
{
}
```

The other examples leave out the `using` lines. A property is mapped when it has a public getter and setter on the source and is not marked with `[NotMapped]`.

### Dependency Injection Setup

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register all mappers
builder.Services.AddMappers();

var app = builder.Build();

app.MapGet("/users/{id}", async (int id, IMapperFactory mapperFactory) =>
{
    var mapper = mapperFactory.GetMapper<UserSource, UserDestination>();
    var user = await GetUserAsync(id); // Your data access logic
    return mapper.Map(user);
});

app.Run();
```

`AddMappers()` looks for mappers in every loaded assembly, once, at startup. To look only where they are, name the assembly: `AddMappers(options => options.FromAssembly(typeof(UserMapper).Assembly))`.

A mapper is registered under each `IMapper<TSource, TDestination>` it implements, so it can also be injected directly. One with a context is registered only as `IMapper<TSource, TDestination, TContext>`. Asking the factory for a mapper that is not registered throws `MapperNotFoundException`.

### Dynamic Mapping (Non-Generic)

If the types are only known at runtime, resolve the mapper from `Type` instances and call it with the `InvokeMap` and `InvokeMapAsync` extensions. They find the method of the mapper by reflection:

```csharp
object source = new UserSource { FirstName = "John", LastName = "Doe" };

var mapper = mapperFactory.GetMapper(source.GetType(), typeof(UserDestination));
object? result = mapper.InvokeMap(source);

// Or async
var asyncMapper = mapperFactory.GetAsyncMapper(source.GetType(), typeof(UserDestination));
object? asyncResult = await asyncMapper.InvokeMapAsync(source);
```

## 🔧 Advanced Features

### Property Aggregation

The `MapFromAttribute` supports multiple aggregation types for combining source properties:

#### Available Aggregation Types

| Aggregation                | Description                | Example                  |
| -------------------------- | -------------------------- | ------------------------ |
| `None`                     | No aggregation (default)   | Simple property mapping  |
| `Concatenate`              | Join without separator     | "JohnDoe"                |
| `ConcatenateWithSpace`     | Join with space            | "John Doe"               |
| `ConcatenateWithComma`     | Join with comma            | "John, Doe"              |
| `ConcatenateWithSeparator` | Join with custom separator | "John-Doe"               |
| `Sum`                      | Numeric sum                | 5000 + 1000 = 6000       |
| `Max`                      | Maximum value              | Max(5000, 1000) = 5000   |
| `Min`                      | Minimum value              | Min(5000, 1000) = 1000   |
| `Average`                  | Average value              | (5000 + 1000) / 2 = 3000 |
| `FirstNonEmpty`            | First non-null/empty value | "John"                   |
| `LastNonEmpty`             | Last non-null/empty value  | "Doe"                    |
| `Count`                    | Count of non-null values   | 2                        |

### Complex Aggregation Examples

```csharp
public class PersonSource
{
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public decimal Salary { get; set; }
    public decimal Bonus { get; set; }
    public decimal Commission { get; set; }
    public int WorkHours { get; set; }
    public int OvertimeHours { get; set; }
}

public class PersonDestination
{
    // String concatenation with space
    [MapFrom(typeof(PersonSource),
             new[] { nameof(PersonSource.FirstName), nameof(PersonSource.LastName) },
             MapperPropertyAggregation.ConcatenateWithSpace)]
    public string FullName { get; set; } = string.Empty;

    // Custom separator concatenation
    [MapFrom(typeof(PersonSource),
             new[] { nameof(PersonSource.Department), nameof(PersonSource.Position) },
             MapperPropertyAggregation.ConcatenateWithSeparator, " - ")]
    public string JobTitle { get; set; } = string.Empty;

    // Numeric aggregation - Sum
    [MapFrom(typeof(PersonSource),
             new[] { nameof(PersonSource.Salary), nameof(PersonSource.Bonus), nameof(PersonSource.Commission) },
             MapperPropertyAggregation.Sum)]
    public decimal TotalIncome { get; set; }

    // Numeric aggregation - Average
    [MapFrom(typeof(PersonSource),
             new[] { nameof(PersonSource.Salary), nameof(PersonSource.Bonus), nameof(PersonSource.Commission) },
             MapperPropertyAggregation.Average)]
    public decimal AverageIncome { get; set; }

    // Get maximum value
    [MapFrom(typeof(PersonSource),
             new[] { nameof(PersonSource.Salary), nameof(PersonSource.Bonus) },
             MapperPropertyAggregation.Max)]
    public decimal HighestPayComponent { get; set; }

    // Count non-null fields
    [MapFrom(typeof(PersonSource),
             new[] { nameof(PersonSource.FirstName), nameof(PersonSource.Department), nameof(PersonSource.Position) },
             MapperPropertyAggregation.Count)]
    public int NonNullFieldsCount { get; set; }

    // First non-empty value
    [MapFrom(typeof(PersonSource),
             new[] { nameof(PersonSource.FirstName), nameof(PersonSource.LastName), nameof(PersonSource.MiddleName) },
             MapperPropertyAggregation.FirstNonEmpty)]
    public string? PreferredName { get; set; }
}

// Generated mapper
[Mapper(typeof(PersonSource), typeof(PersonDestination))]
public partial class PersonAggregationMapper : IMapper
{
}
```

### Async Mapping Support

```csharp
[Mapper(typeof(UserSource), typeof(UserDestination))]
public partial class AsyncUserMapper : IAsyncMapper
{
}

// Usage
var mapper = mapperFactory.GetAsyncMapper<UserSource, UserDestination>();
var result = await mapper.MapAsync(source, cancellationToken);
```

### Context-Aware Mapping

```csharp
public class MappingContext
{
    public string TenantId { get; set; } = string.Empty;
    public bool IncludeSensitiveData { get; set; }
}

[Mapper(typeof(UserSource), typeof(UserDestination), typeof(MappingContext))]
public partial class ContextUserMapper : IMapper
{
    partial void AfterConstructor()
    {
        OnAfterMap += (sender, args) =>
        {
            if (Context?.IncludeSensitiveData != true && args.Destination != null)
            {
                args.Destination.TotalIncome = 0;
            }
        };
    }
}

// Usage
var context = new MappingContext { TenantId = "acme" };
var mapper = mapperFactory.GetMapper<UserSource, UserDestination, MappingContext>(context);
var result = mapper.Map(source);
```

### Custom Mapping Logic

```csharp
[Mapper(typeof(UserSource), typeof(UserDestination))]
public partial class CustomUserMapper : IMapper
{
    partial void AfterConstructor()
    {
        OnBeforeMap += (sender, args) =>
        {
            // Pre-processing logic
            Console.WriteLine($"Mapping user: {args.Source?.FirstName}");
        };

        OnAfterMap += (sender, args) =>
        {
            // Post-processing logic
            if (args.Destination is { Age: < 18 } user)
            {
                user.FullName = $"Minor: {user.FullName}";
            }
        };
    }
}
```

### Bidirectional Mapping

The `MapperDirection` of a mapper says which way it maps. A single class can map both ways:

```csharp
// Forward mapping only (default)
[Mapper(typeof(UserSource), typeof(UserDestination))]
public partial class ForwardUserMapper : IMapper
{
    // Generates: IMapper<UserSource, UserDestination>
}

// Reverse mapping only
[Mapper(typeof(UserSource), typeof(UserDestination), MapperDirection.Reverse)]
public partial class ReverseUserMapper : IMapper
{
    // Generates: IMapper<UserDestination, UserSource>
}

// Bidirectional mapping - both directions in one class
[Mapper(typeof(UserSource), typeof(UserDestination), MapperDirection.Bidirectional)]
public partial class BidirectionalUserMapper : IMapper
{
    // Generates: IMapper<UserSource, UserDestination>, IMapper<UserDestination, UserSource>
}

// Usage with dependency injection
var mapperFactory = serviceProvider.GetRequiredService<IMapperFactory>();

// Forward mapping
var destination = mapperFactory.GetMapper<UserSource, UserDestination>().Map(userSource);

// Reverse mapping
var source = mapperFactory.GetMapper<UserDestination, UserSource>().Map(userDestination);
```

#### Direction Options

| Direction       | Description                               | Generated Interfaces                                                  |
| --------------- | ----------------------------------------- | --------------------------------------------------------------------- |
| `Forward`       | Maps from source to destination (default) | `IMapper<TSource, TDestination>`                                      |
| `Reverse`       | Maps from destination to source           | `IMapper<TDestination, TSource>`                                      |
| `Bidirectional` | Maps in both directions                   | `IMapper<TSource, TDestination>` and `IMapper<TDestination, TSource>` |

#### Bidirectional with Context

```csharp
[Mapper(typeof(UserSource), typeof(UserDestination), typeof(MappingContext), Direction = MapperDirection.Bidirectional)]
public partial class BidirectionalContextMapper : IMapper
{
    partial void AfterConstructor()
    {
        // A bidirectional mapper has its own events for each direction
        OnBeforeForwardMap += (sender, args) =>
        {
            // Logic for forward mapping
        };

        OnBeforeReverseMap += (sender, args) =>
        {
            // Logic for reverse mapping
        };
    }
}
```

### Custom Constructor

```csharp
[Mapper(typeof(UserSource), typeof(UserDestination), OmitConstructor = true)]
public partial class CustomConstructorMapper : IMapper
{
    private readonly ILogger<CustomConstructorMapper> _logger;

    public CustomConstructorMapper(IMapperFactory mapperFactory, ILogger<CustomConstructorMapper> logger)
    {
        MapperFactory = mapperFactory;
        _logger = logger;

        OnAfterMap += (sender, args) =>
        {
            _logger.LogInformation("Mapped user: {FullName}", args.Destination?.FullName);
        };
    }
}
```

### Internal, Nested and Generic Mappers

The generator writes one more part of the class you declare, so a mapper can be `internal` or `sealed`, be nested in another type, and have type parameters. The types around a nested mapper must be `partial` too:

```csharp
public static partial class UserEndpoints
{
    [Mapper(typeof(UserSource), typeof(UserDestination))]
    private sealed partial class UserMapper : IMapper
    {
    }
}

[Mapper(typeof(UserSource), typeof(UserDestination))]
internal partial class AuditedUserMapper<TAudit> : IMapper where TAudit : IAudit, new()
{
    partial void AfterConstructor() => OnAfterMap += (sender, args) => new TAudit().Record(args.Destination);
}
```

`AddMappers()` registers a mapper whatever its accessibility, nested or not. It leaves out the generic ones, and those nested in a generic type, because only you know their type arguments:

```csharp
builder.Services.AddMappers();
builder.Services.AddTransient<IMapper<UserSource, UserDestination>, AuditedUserMapper<DatabaseAudit>>();
```

A mapper cannot be a `file` class: the generated part is in another file.

### Conditional Mapping

The `MapWhenAttribute` maps a property only when a condition is met. Otherwise the destination keeps the value it has:

#### Basic Conditional Mapping

```csharp
public class UserSource
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public decimal Salary { get; set; }
    public int Age { get; set; }
    public bool IsEmailVisible { get; set; }
    public bool HasPremiumAccount { get; set; }
    public string SensitiveData { get; set; } = string.Empty;
}

public class UserDestination
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    // Map email only if IsEmailVisible is true
    [MapFrom(typeof(UserSource), nameof(UserSource.Email))]
    [MapWhen(nameof(UserSource.IsEmailVisible))]
    public string? PublicEmail { get; set; }

    // Map phone only if user has premium account
    [MapFrom(typeof(UserSource), nameof(UserSource.PhoneNumber))]
    [MapWhen(nameof(UserSource.HasPremiumAccount))]
    public string? Phone { get; set; }

    // Map age only if adult
    [MapFrom(typeof(UserSource), nameof(UserSource.Age))]
    [MapWhen("source.Age >= 18", true)]
    public int? DisplayAge { get; set; }
}
```

#### Context-Aware Conditional Mapping

An expression can also read the `Context` of the mapper:

```csharp
public class UserContext
{
    public bool IncludeSensitiveData { get; set; }
    public bool ShowContactInfo { get; set; }
    public string UserRole { get; set; } = "User";
}

public class UserDestination
{
    // Map salary only if context allows sensitive data
    [MapFrom(typeof(UserSource), nameof(UserSource.Salary))]
    [MapWhen("Context?.IncludeSensitiveData == true", true)]
    public decimal? Salary { get; set; }

    // Map sensitive data only if context user is admin
    [MapFrom(typeof(UserSource), nameof(UserSource.SensitiveData))]
    [MapWhen("Context?.UserRole == \"Admin\"", true)]
    public string? RestrictedInfo { get; set; }

    // Conditional aggregation - show full name only if contact info is allowed
    [MapFrom(typeof(UserSource), new[] { nameof(UserSource.FirstName), nameof(UserSource.LastName) },
             MapperPropertyAggregation.ConcatenateWithSpace)]
    [MapWhen("Context?.ShowContactInfo == true", true)]
    public string? FullName { get; set; }
}

// Context-aware mapper
[Mapper(typeof(UserSource), typeof(UserDestination), typeof(UserContext))]
public partial class ConditionalUserMapper : IMapper
{
    partial void AfterConstructor()
    {
        OnBeforeMap += (sender, args) =>
        {
            // Example: Log when sensitive data is being accessed
            if (Context?.IncludeSensitiveData == true)
            {
                Console.WriteLine($"Sensitive data access for user: {args.Source?.Email}");
            }
        };
    }
}
```

#### Conditional Mapping Options

| Condition              | Example                                             | The property is mapped when                                                             |
| ---------------------- | --------------------------------------------------- | --------------------------------------------------------------------------------------- |
| **Property name**      | `[MapWhen("IsActive")]`                             | The `bool` is true. For a `string`: it is not empty. For any other type: it is not null |
| **Expression**         | `[MapWhen("source.Age >= 18", true)]`               | The C# expression is true. `source` is the object being mapped                          |
| **Context expression** | `[MapWhen("Context?.UserRole == \"Admin\"", true)]` | The C# expression is true. The mapper must have a context type                          |

The expression is copied into the generated mapper and runs each time an object is mapped. One that is not valid C# is a compilation error.

> ⚠️ A condition that cannot be used is dropped, and **the property is then always mapped**. This happens to a property name the source does not have, and to a `Context` expression on a mapper declared without a context type. Don't let `[MapWhen]` alone guard sensitive data on a destination that more than one mapper fills.

### Immutable Destinations

A destination can be a positional record, or have `init` or `required` members. The generated mapper hands their values over while it creates the object:

```csharp
public class OrderSource
{
    public int Id { get; set; }
    public string Customer { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public string? Note { get; set; }
}

public record OrderSummary(int Id, string Customer, IReadOnlyList<string> Tags)
{
    public string? Note { get; init; }
}

[Mapper(typeof(OrderSource), typeof(OrderSummary))]
public partial class OrderSummaryMapper : IMapper
{
}
```

- A public parameterless constructor is used when there is one. Otherwise it is the constructor whose parameters the source can fill, matched by name.
- These values are set when the object is created, before `OnBeforeMap` runs.
- `Map(source, destination)` cannot change them on an existing object. For a record with such members it returns an updated copy and leaves `destination` as it was, so use what it returns. For a class they keep their values, and the other members are updated.

### Supported Conversions

| From                                 | To                                                            | How                                                                            |
| ------------------------------------ | ------------------------------------------------------------- | ------------------------------------------------------------------------------ |
| A value or a `string`                | The same type, nullable or not                                | Assigned. A null becomes the default value where the destination takes no null |
| `string`                             | A number, `bool`, `char` or `DateTime`                        | `Convert` or `DateTime.Parse`, which throw when the text is not valid          |
| `string`                             | An enum                                                       | By name or number. Any other text leaves the default value                     |
| An enum                              | `string`                                                      | Its name                                                                       |
| An enum or a number                  | An enum or a number, one of them being an enum                | By numeric value, not by name                                                  |
| A class                              | The same class                                                | Assigned: both objects share it                                                |
| A class                              | Another class, or the same one when only one side is nullable | Through the mapper registered for the pair                                     |
| A list, an array or another sequence | `List<T>`, an array, or a collection interface                | Copied when the types differ. Items of another class go through their mapper   |

Between any other pair, such as `int` to `string` or `decimal` to `double`, the property is not mapped and the build warns with `EQMAP001`. Set it in an after-map event.

### Compiler Diagnostics

| Id         | Warns that                                                                                                                                 |
| ---------- | ------------------------------------------------------------------------------------------------------------------------------------------ |
| `EQMAP001` | Source and destination have a property to match, but the generator has no conversion between the types. The property is not mapped         |
| `EQMAP002` | A `[MapFrom]` names a property the source does not have                                                                                    |
| `EQMAP003` | The destination cannot be created without a value (a constructor parameter or a `required` member) that the source lacks. It gets a default |

Mark the property with `[NotMapped]` when leaving it out is intended. To change the severity for a whole project, use `.editorconfig`:

```ini
[*.cs]
dotnet_diagnostic.EQMAP001.severity = error
dotnet_diagnostic.EQMAP002.severity = error
```

## 🔍 Generated Code Example

For the aggregation example above, the generator writes (line breaks added):

```csharp
public virtual PersonDestination? Map(PersonSource? source, PersonDestination? destination)
{
    if (source == null) return null;
    if (destination == null) return Map(source);

    InvokeHandler(OnBeforeMap, new MapEventArgs<PersonSource, PersonDestination>(source, destination));

    destination.FullName = string.Join(" ", new object?[] { source.FirstName, source.LastName }
        .Where(x => x != null && !string.IsNullOrEmpty(x.ToString()))
        .Select(x => x!.ToString()));

    destination.JobTitle = string.Join(" - ", new object?[] { source.Department, source.Position }
        .Where(x => x != null && !string.IsNullOrEmpty(x.ToString()))
        .Select(x => x!.ToString()));

    destination.TotalIncome = new[] { source.Salary, source.Bonus, source.Commission }.Sum();
    destination.AverageIncome = new[] { source.Salary, source.Bonus, source.Commission }.Average();
    destination.HighestPayComponent = new[] { source.Salary, source.Bonus }.Max();
    destination.NonNullFieldsCount = new object?[] { source.FirstName, source.Department, source.Position }.Count(x => x != null);
    destination.PreferredName = new object?[] { source.FirstName, source.LastName, source.MiddleName }
        .Where(x => x != null && !string.IsNullOrEmpty(x.ToString()))
        .FirstOrDefault()?.ToString();

    InvokeHandler(OnAfterMap, new MapEventArgs<PersonSource, PersonDestination>(source, destination));
    return destination;
}
```

## 📋 Single-Property Mapping

`[MapFrom]` with a single name maps from a property with another name. A path such as `"Address.Street"` reads a nested one:

```csharp
public class ContactDestination
{
    [MapFrom(typeof(UserSource), nameof(UserSource.FirstName))]
    public string Name { get; set; } = string.Empty;
}
```

## 🛠️ Development & Debugging

To debug the source generator, add this to `MapperGenerator.Initialize` and attach to the compiler process:

```csharp
#if DEBUG
    SpinWait.SpinUntil(() => Debugger.IsAttached);
#endif
```

## 📊 Performance

The generated mapper is made of plain assignments and uses no reflection. What costs more than an assignment:

- **Aggregations** put the values in an array first.
- **Nested objects and lists of them** get their mapper from the dependency injection container each time.
- **`AddMappers()`** scans assemblies by reflection, once at startup, and **`InvokeMap`** calls the mapper by reflection.

## 🤝 Contributing

Contributions are welcome! Please feel free to submit a Pull Request. For major changes, please open an issue first to discuss what you would like to change.

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🔗 Links

- [NuGet Package - Core](https://www.nuget.org/packages/eQuantic.Mapper/)
- [NuGet Package - Generator](https://www.nuget.org/packages/eQuantic.Mapper.Generator/)
- [GitHub Repository](https://github.com/eQuantic/core-mapper)
- [Issues & Support](https://github.com/eQuantic/core-mapper/issues)

---

⭐ **If you find this library useful, please give it a star!** ⭐
