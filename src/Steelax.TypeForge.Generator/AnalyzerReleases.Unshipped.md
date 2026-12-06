; Unshipped analyzer release
; https://github.com/dotnet/roslyn/blob/main/docs/analyzers/README.md#release-tracking

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
TFG0001 | Steelax.TypeForge.Generator | Error | StepWith does not match any StepFor order
TFG0002 | Steelax.TypeForge.Generator | Error | Missing primary [ConstructFor] method
TFG0003 | Steelax.TypeForge.Generator | Error | Multiple primary [ConstructFor] methods
TFG0004 | Steelax.TypeForge.Generator | Error | Stage markup on an inherited [ConstructFor] method
TFG0005 | Steelax.TypeForge.Generator | Error | Inherited [ConstructFor] method misses a chain member
TFG0006 | Steelax.TypeForge.Generator | Error | Chain member type mismatch on an inherited method
TFG0007 | Steelax.TypeForge.Generator | Error | Preset target not found
TFG0008 | Steelax.TypeForge.Generator | Error | Preset combined with a default value
TFG0009 | Steelax.TypeForge.Generator | Error | Preset type target on a parameter
