# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Repository Overview

eQuantic.Mapper is a .NET library implementing the Mapper Pattern for object-to-object mapping without reflection. It provides both manual mapper implementations and automatic code generation through Roslyn source generators.

## Build Commands

```bash
# Build the solution
dotnet build

# Build in Release mode
dotnet build --configuration Release

# Run all tests
dotnet test

# Run tests with detailed output
dotnet test --logger "console;verbosity=detailed"

# Create the NuGet packages in artifacts/packages, and check that their DLLs are inside
bash .github/scripts/pack.sh
```

## Architecture

### Project Structure
- `src/eQuantic.Mapper/` - Core library with mapper interfaces and base implementations
- `src/eQuantic.Mapper.Generator/` - Roslyn source generator for automatic mapper code generation
- `src/eQuantic.Mapper.Sample/` - Sample WebAPI demonstrating usage
- `tests/` - NUnit test projects for both core library and generator

### Key Interfaces
- `IMapper<TSource, TDestination>` - Basic mapping interface
- `IMapper<TSource, TDestination, TContext>` - Context-aware mapping
- `IAsyncMapper` - Async mapping support
- `IMapperFactory` - Factory for retrieving mapper instances

### Code Generation
`MapperGenerator` finds the classes with `[Mapper]` through `SyntaxReceiver` and writes the other part
of each. There are no templates: the code is written by C# classes in `src/eQuantic.Mapper.Generator/`:
- `MapperWriter` - The whole mapper: class, constructors, events, `Map` methods, both directions
- `DestinationPlan` - How the destination is created: constructor parameters, `init` and `required` members
- `CodeWriter` - Indentation, blocks and XML docs
- `MapperDiagnostics` - The `EQMAP` warnings for what cannot be mapped. A new one also goes in
  `AnalyzerReleases.Unshipped.md`
- `Strategies/` - The code of one property. `PropertyStrategyFactory` takes the first that can handle it:
  - `StringToPrimitivePropertyStrategy` - String to primitive conversions
  - `EnumPropertyStrategy` - Enum conversions
  - `EnumerablePropertyStrategy` - Collection mapping
  - `ObjectPropertyStrategy` - Nested object mapping
  - `DefaultPropertyStrategy` - Everything else

### Important Attributes
- `[Mapper(typeof(Source), typeof(Dest))]` - Marks partial classes for code generation
- `[MapFrom(typeof(Source), "PropertyName")]` - Maps from different property names
- `[NotMapped]` - Excludes properties from mapping

### Dependency Injection
Use `services.AddMappers()` to automatically register all mapper implementations in the assembly.

## Development Guidelines

### When modifying mappers:
1. Check if it's an auto-generated mapper (has `[Mapper]` attribute)
2. For generated mappers, customization should use `OnBeforeMap`/`OnAfterMap` events
3. When modifying the generator, test with the sample project

### When adding new features:
1. Target frameworks of the core library: netstandard2.0, net6.0, net8.0, net10.0. Tests and sample: net10.0
2. Nullable reference types are enabled - handle nulls appropriately
3. The generator must target netstandard2.0 for broad compatibility

### Testing changes:
1. Run unit tests with `dotnet test`
2. Test the generator by building the sample project
3. Verify the generated code of the sample in `src/eQuantic.Mapper.Sample/obj/Generated/`

## CI/CD
- `.github/workflows/ci.yml` runs on every push outside `master` and on pull requests: builds and tests
  on Linux and Windows, then packs with the script the release uses.
- `.github/workflows/release.yml` runs on `master` only: the same tests, then `semantic-release`. It
  computes the version, updates `CHANGELOG.md` and `src/Directory.Build.props`, packs, pushes to
  nuget.org, and creates the `v{version}` tag and the GitHub release.

The version is never changed by hand. The commits that reach `master` decide it, by their title in the
format `emoji type: description`. A squash merge takes the PR title, or the commit's when there is only
one:

| Commit type | Next version |
|---|---|
| `fix:`, `perf:` | patch |
| `feat:` | minor |
| `feat!:`, or a `BREAKING CHANGE:` paragraph | major |
| `docs:`, `chore:`, `refactor:`, `test:`, `ci:` | no release |

Publishing is nuget.org's Trusted Publishing: there is no stored key. The policy there names the owner
`eQuantic`, the repository `core-mapper`, the workflow `release.yml` and the environment `nuget`, so
renaming any of them stops the release at the login step.

Never set `GeneratePackageOnBuild` in the packages: it makes `dotnet pack` skip the build, and the
generator's package then comes out without its DLL and with no error.

## Specs (OpenSpec)

This repository plans in the central store,
[eQuantic/equantic-specs](https://github.com/eQuantic/equantic-specs), as
[the `core` workstream](https://github.com/eQuantic/equantic-specs/blob/main/workstreams/core.md):
its specs live under `openspec/specs/core/`, and its changes under `openspec/changes/`, each named
`core-<what-it-delivers>`.
`openspec/config.yaml` here only points there, so `/opsx:propose`, `/opsx:apply` and the `openspec`
CLI run here act on the store. Pull it before starting (`git -C ../equantic-specs pull --rebase`),
and follow its `CLAUDE.md` for how a change flows. Never create `openspec/specs` or
`openspec/changes` here: a local planning root would quietly take this repository off the store.

Apply a change by its name (`/opsx:apply <change>`): the store holds every product's changes, and an
apply with no name can pick another workstream's.

On a machine without the store, set it up once beside this repository, with OpenSpec 1.14.0 or later
(`npm install -g @fission-ai/openspec@1.14.0`): `git clone git@github.com:eQuantic/equantic-specs.git
../equantic-specs`, then `openspec store register ../equantic-specs`. `openspec doctor` checks the
whole chain and prints the fix for whatever is missing.
