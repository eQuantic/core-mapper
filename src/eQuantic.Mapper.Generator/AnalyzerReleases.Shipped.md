; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 2.3.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
EQMAP001 | eQuantic.Mapper | Warning | The property types cannot be converted
EQMAP002 | eQuantic.Mapper | Warning | [MapFrom] names a property the source does not have
EQMAP003 | eQuantic.Mapper | Warning | The destination needs a value the source does not have
EQMAP004 | eQuantic.Mapper | Warning | [MapWhen] has a condition that cannot be checked
