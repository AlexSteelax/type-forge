namespace Steelax.TypeForge.Tests.Common;

/// <summary>The shared domain type used by the value-preset and default-value examples.</summary>
public sealed record Pet(string Nickname, string Breed, int Temperament, bool IsTailDocked);
