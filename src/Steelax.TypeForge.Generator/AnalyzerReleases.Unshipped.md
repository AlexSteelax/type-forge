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
TFG0010 | Steelax.TypeForge.Generator | Error | Single-step [ConstructFor] method needs the 'Internal' prefix
TFG0011 | Steelax.TypeForge.Generator | Error | The 'Internal' prefix must be followed by a name
TFG0012 | Steelax.TypeForge.Generator | Error | StepFor order needs a StepWith name
TFG0013 | Steelax.TypeForge.Generator | Error | Factory builder requires static [ConstructFor] methods
TFG0014 | Steelax.TypeForge.Generator | Error | Generic preset collides with stage arguments
TFG0015 | Steelax.TypeForge.Generator | Error | Generic [StepFor] collides with stage arguments
