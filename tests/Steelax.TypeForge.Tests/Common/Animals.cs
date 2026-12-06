namespace Steelax.TypeForge.Tests.Common;

/// <summary>The base of the inheritance examples: each terminal path returns its own animal type.</summary>
public abstract record Animal(string Nickname, string Breed);

public sealed record Cat(string Nickname, string Breed, int Temperament) : Animal(Nickname, Breed);

public sealed record Dog(string Nickname, string Breed, int Temperament, bool IsTailDocked) : Animal(Nickname, Breed);

public sealed record Rat(string Nickname, string Breed, int Temperament) : Animal(Nickname, Breed);

public sealed record Chicken(string Nickname, string Breed, int Temperament) : Animal(Nickname, Breed);
