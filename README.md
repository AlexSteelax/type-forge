# <img src="icon.svg" alt="" width="48" style="vertical-align: middle;" /> Steelax.TypeForge

> 🔨 **TypeForge. Forge your type yourself**

[![Steelax.TypeForge.Generator](https://img.shields.io/nuget/v/Steelax.TypeForge.Generator.svg)](https://www.nuget.org/packages/Steelax.TypeForge.Generator)

**TypeForge** is a Roslyn source generator that derives a **type-safe fluent builder chain** from annotated
`Build` methods. Stages, their names, argument accumulation and terminal build calls are all inferred at
compile time — the user writes the "what" (the build logic), the generator writes the "how" (the `Stage{n}Args`
chain that prevents invalid call sequences from compiling).

The builder itself is threaded through every stage: its **instance** (and the generic parameters of the builder) is
carried automatically, so an instance `Build` method can use the builder's own state (e.g. a primary-constructor
context) at the terminal call.

The builder can be declared as a `class`, `struct`, `record`, `record struct` or `ref struct` — the generator emits
the matching `partial` declaration.

---

## 📦 Installation

```
dotnet add package Steelax.TypeForge.Generator
```

The generator ships as an analyzer and emits its marker attributes into the consuming compilation, so no runtime
package is required.

---

## 🧠 Concept

Without TypeForge, creating such a `Box<T1, T2, T3, T4>` is plain procedural code — collect the values,
apply the final function, and pass everything to the constructor:

```csharp
var first = 1;
var second = "two";
var third = first * 1.5;               // SetThird's Func, applied by hand
var fourth = second.Length > first;    // SetFourth's Func, applied by hand

var box = new Box<int, string, double, bool>(first, second, third, fourth);
```

Can you do it this way? Yes, you can. But why would you — when the whole chain is nothing but the signature
of your `Build` method? TypeForge turns that into a **declarative definition**: annotate one (or several)
`[ConstructFor]` methods, which may be **static** or **instance**, and the generator derives the entire typed
chain — carrier structs, stage wiring and type agreements — from their signatures:

```csharp
using Steelax.TypeForge;

public sealed record Box<T1, T2, T3, T4>(T1 First, T2 Second, T3 Third, T4 Fourth);

[TypeForgeBuilder]
public partial struct BoxBuilder
{
    enum StepNames { SetFirst, SetSecond, SetThird, SetFourth }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.SetFirst))]
    [StepWith(1, nameof(StepNames.SetSecond))]
    [StepWith(2, nameof(StepNames.SetThird))]
    [StepWith(3, nameof(StepNames.SetFourth))]
    static Box<T1, T2, T3, T4> Build<T1, T2, T3, T4>(
        [StepFor(0)] T1 first,
        [StepFor(1)] T2 second,
        [StepFor(2)] Func<T1, T3> third,
        [StepFor(3)] Func<T1, T2, T4> fourth)
    {
        return new Box<T1, T2, T3, T4>(first, second, third(first), fourth(first, second));
    }
}
```

An **instance** `[ConstructFor]` method can use the builder's own state — the builder instance is threaded
through the whole chain, so a primary-constructor context is available at the terminal call:

```csharp
[TypeForgeBuilder]
public readonly partial struct ContextBuilder<T>(T context) where T : class
{
    [ConstructFor]
    void InternalDoSomething()
    {
        _ = context;              // the carried instance is available at the terminal call
    }
}

new ContextBuilder<Service>(service).DoSomething();
```

The builder may be declared as a `class`, `struct`, `record`, `record struct` or `ref struct`.

The builder may also be **nested inside other types** (classes, structs, records): the generator
re-declares the whole containing chain as `partial` — so every containing type must itself be
`partial` — and emits the builder and its stages inside it. Generated file names follow
`TypeForge.{namespace}.{containing path}.{name}.g.cs`, with a `-{arity}` suffix after **every generic
type** in the path (`Outer<T>.AsyncSpooler<A, B>` → `TypeForge.NS.Outer-1.AsyncSpooler-2.g.cs`), so
same-named generic hosts of different arity never collide.

> Note: parameters **without** `[StepFor]` form the trailing "undefined" stage,
> which is the terminal build stage; the terminal method is named after the `[ConstructFor]`
> method itself (`Build`). Parameters tagged with `[StepFor(n)]`
> form `Stage{n}Args` (order `0` is a legitimate explicit stage, emitted as `StageArgs`).

### Generated API

From that definition the generator emits a `partial` type (`class`, `struct`, `record`, `record struct` or
`ref struct`, matching the declaration) with the typed chain. The entry method is **instance**, so the builder can
be created in one place and handed out:

```csharp
public partial struct BoxBuilder
{
    public StageArgs<T1> SetFirst<T1>(T1 first) => /* ... */;

    public readonly ref struct StageArgs<T1> { /* ... */ public Stage1Args<T1, T2> SetSecond<T2>(T2 second) }
    public readonly ref struct Stage1Args<T1, T2> { /* ... */ public Stage2Args<T1, T2, T3> SetThird<T3>(Func<T1, T3> third) }
    public readonly ref struct Stage2Args<T1, T2, T3> { /* ... */ public Stage3Args<T1, T2, T3, T4> SetFourth<T4>(Func<T1, T2, T4> fourth) }
    public readonly ref struct Stage3Args<T1, T2, T3, T4> { /* ... */ public Box<T1, T2, T3, T4> Build() }
}
```

Usage — the chain starts from a `new` builder instance; every generic is inferred from the value you pass on
its step:

```csharp
var box = new BoxBuilder()
    .SetFirst(1)
    .SetSecond("two")
    .SetThird(n => n * 1.5)
    .SetFourth((n, s) => s.Length > n)
    .Build();
```

Because the chain is encoded in **generic parameters**, the compiler tracks exactly which values have been
collected: `SetThird` only exists once `T1` is fixed and its function is forced to agree with it
(`Func<T1, T3>`), `SetFourth`'s function must agree with `T1` and `T2` (`Func<T1, T2, T4>`), and the terminal
`Build()` can only be reached with all four generics on the stack — so an invalid or incomplete sequence fails
to compile.

---

## 🏗️ The Model

The generator infers the chain from the primary `[ConstructFor]` method's signature.

### Stage derivation

- A **parameter without `[StepFor]`** forms the trailing "undefined" stage, one order above the max
  `[StepFor]` order (e.g. `PickName(breed).PickTemper(temperament).Build(nickname)`); it is
  the terminal build stage. A parameter tagged `[StepFor(order)]` belongs to `Stage{order}Args`
  (order `0` is a legitimate explicit stage, emitted as `StageArgs`). When there are no
  non-`[StepFor]` parameters at all, an argument-less terminal stage is still appended one order
  above the last explicit stage, so the last `[StepFor]` parameter remains a regular step (e.g.
  `...SetPriority(3).Configure()`).
- A **generic parameter** tagged `[StepFor(order)]` is introduced by that stage.
- An **untagged generic parameter** is introduced by the first stage in which it appears in any parameter type
  (first-appearance order). So `T3` in `Func<T1, T3>` at `order 2` is introduced by `SetThird`.
- A generic parameter referenced **only by another stage generic's constraint** (never by a parameter
  type) is **hoisted** into the stage that needs it, so the `where` clause stays in scope — the caller
  then supplies it explicitly at that step (C# does not infer type arguments from constraints).
- There is no default stage: the first stage is the one with the lowest explicit order.
- The **terminal build stage** is the trailing "undefined" stage; its non-`[StepFor]` parameters
  become the arguments of the generated build methods.
- Parameters may carry ordinary C# default values (`int retries = 3`); the literal is copied verbatim
  onto the generated stage methods, so callers can omit the argument and the declared default is used.
  Combining a default with `[Preset]` on the same parameter is an error (`TFG0008`).

### The builder is carried through the chain

Every stage struct stores the builder instance (`_builder`) and forwards it to the next stage. Consequences:

- The **generic parameters of the builder type** (and its constraints) stay in scope for every stage — they are
  **not** re-declared on the stage types (stages are nested, so the outer type parameters are visible).
- An **instance** `[ConstructFor]` method is invoked on the carried builder at the terminal call
  (`_builder.Build<...>(...)` / `this.Build<...>(...)` on the builder type).
- A **static** `[ConstructFor]` method is invoked as `Builder<...>.Build<...>(...)`; the carried instance is then
  just unused scaffolding, which is harmless.
- The builder type may be a `class`, `struct`, `record`, `record struct` or `ref struct`; the generator emits the
  matching `partial` declaration (`partial class`, `partial struct`, `partial record`, `partial record struct`,
  `ref partial struct`). Stages are emitted as nested `readonly ref struct` regardless — a `ref struct` may be
  nested in a class, and the carried builder reference is simply a class/reference-typed value inside it. The
  generator does not touch the user-declared primary constructor.

### Stage names

Stage transition method names come exclusively from `[StepWith(order, name)]` on the build method —
`[StepFor]` and `[StepWith]` require each other: every `[StepWith]` **must match a `[StepFor(order)]`**
(parameter or generic), and every `[StepFor]` order **must carry a `[StepWith]` name** — the generator
never derives names from generic or argument names.

> **TFG0001 (error).** A `[StepWith(order, name)]` whose `order` has neither `[StepFor]`-tagged parameters
> nor `[StepFor]`-tagged generic parameters refers to a nonexistent stage. The generator reports the error
> and ignores that name, connecting the neighbouring stages directly.

> **TFG0012 (error).** A `[StepFor(order)]` stage without a matching `[StepWith(order, name)]` has no
> transition method name.

### Terminal build calls

The `[ConstructFor]` method that carries stage markup — `[StepWith]` on the method or `[StepFor]` on a
parameter/generic — defines the stage chain (the **primary**), and there may be at most one. Any number
of additional plain `[ConstructFor]` methods (without markup) reuse that chain and differ only in the
terminal call: their own return type, terminal arguments and new generic parameters. They inherit the
whole stage markup — `[StepFor]`, `[StepWith]` and `[Preset]` on a generic declared by the primary may
only be declared on the primary.

`[Preset]` on a generic the primary declares is **forbidden on alternative terminals** (`TFG0004`
enforces this). Stage markup on a second `[ConstructFor]` method makes it a second chain-defining
method (`TFG0003`). When no `[ConstructFor]` method carries markup, every method is its own standalone
single-step terminal emitted directly on the struct.

A `[ConstructFor]` method may be `async` and return a `Task` (or `Task<T>`): the generated terminal
method simply forwards the returned task, so no special handling is needed.

`[Preset(name)]` on a `[StepFor]` parameter is a **value preset**: the transition is generated with
the parameter explicit and without it — the preset flavour substitutes the named builder member
(`const`/`static readonly`/`readonly` field, or a parameterless `static`/instance method invoked
for a dynamic default), e.g. `.PickName()` instead of `.PickName("Mixed")`. On a **generic
parameter** the same string target closes the type directly from the factory's return type
(`RestrictedStruct<int> GetDefaultHasher()` closes `THasher`), avoiding the constraint-driven
resolution of `[Preset(typeof(...))]`. A stage that only swaps in presets — a type-preset-only
stage (like `Level1` in the skip-chain example) or a stage whose every member is a preset value —
is skipped by the preset flavour, which jumps straight to the next useful step.

Every `[ConstructFor]` method produces a terminal method on the last stage, **named after the method
itself** — so `[ConstructFor]` method names are arbitrary and meaningful (`Build`, `AsCat`, `AsDog`),
and alternative paths end under their own names. The terminal arguments and generics come from the
method's signature (two terminal methods when a terminal generic carries `[Preset]`: the free
flavour and the pre-applied one). The generated call mirrors the
**user method declaration order** for both generic arguments and parameters — so there is no risk of the generator
guessing a different type order than the one the `Build` implementation expects.

`Internal` is a reserved **service prefix** that is always stripped from the generated public terminal
name (`InternalBuild` → `Build`). A builder with no `[StepFor]` markup at all collapses to a single
terminal build stage emitted directly on the struct; there the prefix is **required**, because a public
terminal named like the user's private `[ConstructFor]` method would collide with it (`TFG0010`).

---

## 🧭 Design Philosophy & Patterns

TypeForge does not remove the manual creation of an instance or the assignment of its fields — that
happens **once**, in your `Build` method. What it removes is the routine around it: you work by hand
exactly once, and enjoy the convenience of type-building all the rest of the time — every carrier
struct, every stage wiring and every type agreement is generated and enforced by the compiler.

And there is **no magic**: the result is your own code — you write the `Build` method yourself, so
what it produces is fully under your control and visible; the generator only ever moves arguments
between the stage stacks and calls back into your method.

TypeForge is **signature-first**, not DTO-first: instead of generating `WithX()` mutators on a mutable
carrier, it turns the `Build` method's signature into a typed, zero-allocation currying chain of
`readonly ref struct` stages.

- **Make illegal states unrepresentable.** Until the chain reaches the terminal order there is no
  materialization method at all, and once it does, every argument is physically on the stack with its
  type. Forgetting a step or a value does not fail at runtime — it fails to compile.
- **Type-level currying.** Stages accumulate and thread the generic environment
  (`T1 → T2 → T3 → T4`), progressively refining what the later steps accept.
- **The generator stays dumb about business logic.** It only moves arguments between stage stacks and
  calls `Build`; every invariant lives in user code.
- **The chain is cheap.** Each step is a stack store, so heavy or resourceful objects can be passed as
  factory delegates on their step and instantiated only inside `Build`, after validation — a failed
  validation never pays for the expensive construction.

### Pattern: configuring and validating an existing instance

Pass an existing object to the builder's primary constructor — it travels inside `_builder` through
the whole chain. The terminal step validates the collected values, writes them into the context, and
returns the very same instance — the mutation only ever happens after every check passed. One
mechanism closes both worlds: pure factories *and* classic mutable configurators.

```csharp
public interface IPet
{
    string Nickname { get; set; }
    int Age { get; set; }
}

[TypeForgeBuilder]
public partial struct PetConfigurator<T>(T pet) where T : IPet
{
    [ConstructFor]
    [StepWith(0, "Nickname")]
    [StepWith(1, "Age")]
    T Configure([StepFor(0)] string nickname, [StepFor(1)] int age)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nickname);   // one field is validated first
        ArgumentOutOfRangeException.ThrowIfNegative(age);

        pet.Nickname = nickname;
        pet.Age = age;

        return pet;                                            // the same, now configured instance
    }
}

var pet = new PetConfigurator<Pet>(existingPet)
    .Nickname("Buddy")
    .Age(3);
```

### Pattern: self-configuring DTO

The builder does not have to be a dedicated struct — the DTO itself can carry `[TypeForgeBuilder]`.
Properties keep private setters, and the chain fills them through a void terminal on the carried
instance. When every parameter is tagged `[StepFor]` (there is no trailing "undefined" stage), an
argument-less terminal stage is still appended one order above the last explicit step, so the last
parameter remains a regular step:

```csharp
[TypeForgeBuilder]
public partial class OptionsDto
{
    public string Name { get; private set; } = "";
    public int Priority { get; private set; }

    [ConstructFor]
    [StepWith(0, "SetName")]
    [StepWith(1, "SetPriority")]
    void Configure([StepFor(0)] string name, [StepFor(1)] int priority)
    {
        Name = name;
        Priority = priority;
    }
}

var dto = new OptionsDto();
dto.SetName("Worker").SetPriority(3).Configure();   // fills the private setters
```

### Pattern: polymorphic terminals (AsDog / AsCat)

Alternative paths share the same stage chain and end on the same last stage, each terminal method
named after its own `[ConstructFor]` method:

```csharp
public abstract record Animal(string Nickname, string Breed);
public sealed record Cat(string Nickname, string Breed, int Temperament) : Animal(Nickname, Breed);
public sealed record Dog(string Nickname, string Breed, int Temperament, bool IsTailDocked) : Animal(Nickname, Breed);

[TypeForgeBuilder]
public partial struct PolymorphicBuilder
{
    enum StepNames { PickName, PickTemper }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    static Cat AsCat(string nickname, [StepFor(0)] string breed, [StepFor(1)] int temperament)
    {
        return new Cat(nickname, breed, temperament);
    }

    [ConstructFor]
    static Dog AsDog(string nickname, string breed, int temperament, bool isTailDocked)
    {
        return new Dog(nickname, breed, temperament, isTailDocked);
    }
}
```

The cat path keeps only the shared parts; the dog path ends under its own name with its own argument
and its own return type (only dogs have their tails docked):

```csharp
var cat = new PolymorphicBuilder()
    .PickName("Siamese")
    .PickTemper(5)
    .AsCat("Murka");           // Cat

var dog = new PolymorphicBuilder()
    .PickName("Doberman")
    .PickTemper(8)
    .AsDog("Rex", true);       // Dog
```

---

## 🧩 Attributes Reference

| Attribute                | Target                          | Description                                                                                      |
|--------------------------|---------------------------------|--------------------------------------------------------------------------------------------------|
| `[TypeForgeBuilder]`     | `class` / `struct` / `record` / `record struct` / `ref struct` | Marks the (partial) type that will receive the generated chain. |
| `[ConstructFor]` | `method` (static or instance) | Marks a build method as a terminal path. The method carrying stage markup (`[StepWith]`/`[StepFor]`) defines the stage chain — at most one; additional plain `[ConstructFor]` methods (no markup) reuse it as alternative terminal paths. With no markup anywhere, every method is a standalone single-step terminal. |
| `[StepFor(order)]`       | `parameter` / `generic parameter` | Assigns the element to an explicit stage `Stage{order}Args` (`uint`). Parameters without it form the trailing "undefined" stage (order `0` is emitted as `StageArgs`). |
| `[StepWith(order, name)]`| `method` (repeatable, primary only) | Names the transition method for stage `order`. Every `[StepFor]` order must carry one. |
| `[Preset(typeof(...))]` | `generic parameter`           | Splits the owning transition into two flavours: a free generic one and one substituting the preset type. On a build-stage generic (or an alternative terminal's own new generic) it splits the terminal method instead. A `typeof(...)` target on a parameter cannot provide a value and is an error (`TFG0009`). |
| `[Preset(name)]`      | `parameter` / `generic parameter` | Splits the owning transition into two flavours: one with the member explicit, and one using the named builder member's value — a `const`/`static readonly`/`readonly` field or a parameterless `static`/instance method. On a `[StepFor]` parameter it substitutes the value; on a generic parameter it closes the type directly from the factory's return type — or, when the name matches the builder's own generic parameter (`[Preset(nameof(T))] T2`), pins the generic to that type parameter (no constraint-driven resolution). Must not be combined with an explicit default value (`TFG0008`). |

---

## 🔎 Diagnostics

| Rule ID | Severity | Description |
|---------|----------|-------------|
| `TFG0001` | Error | `[StepWith(order, name)]` does not match any `[StepFor(order)]` — every `[StepWith]` must name an explicitly declared stage; the name is ignored. |
| `TFG0003` | Error | More than one `[ConstructFor]` method carries stage markup — exactly one method defines the stage chain. |
| `TFG0004` | Error | An alternative `[ConstructFor]` method applies `[Preset]` to a generic parameter declared by the primary. |
| `TFG0005` | Error | An alternative `[ConstructFor]` method omits a primary chain member (stage parameter or stage generic) by name. |
| `TFG0006` | Error | An alternative `[ConstructFor]` method declares a chain member with a different type or constraint — it must match the primary by name and type. |
| `TFG0007` | Error | The `[Preset]` target is not a field or a parameterless method of the builder type. |
| `TFG0008` | Error | A parameter has both `[Preset]` and an explicit default value — competing ways to omit the argument; keep only one. |
| `TFG0009` | Error | A `[Preset(typeof(...))]` target cannot provide a value for a parameter — use a member name, or put the type target on a generic parameter. |
| `TFG0010` | Error | A single-step `[ConstructFor]` method (no `[StepFor]` markup) must carry the `Internal` service prefix — the generated public terminal is emitted directly on the struct under the stripped name (`InternalBuild` → `Build`), and without the prefix no public terminal is generated. |
| `TFG0011` | Error | A `[ConstructFor]` method named exactly `Internal` would strip to an empty public terminal name — append a name (`InternalBuild`). |
| `TFG0012` | Error | A `[StepFor(order)]` stage without a matching `[StepWith(order, name)]` — transition method names are never derived from generic or argument names. |

---

## 🔌 How It Works

1. **Define.** Annotate a `partial` type (`class`, `struct`, `record`, `record struct` or `ref struct`) with
   `[TypeForgeBuilder]` and declare one `[ConstructFor]` method (static or instance) whose signature
   carries the stage information, plus any number of plain alternative terminal paths. The type may itself be
   generic and carry its own state (e.g. via a primary constructor).
2. **Generate.** `TypeForgeGenerator` analyzes the primary method, builds a stage model, and emits the `partial`
   type (matching `class`/`struct`/`record`/`record struct`/`ref struct`) with the typed `StageArgs`/`Stage{n}Args`
   chain, the instance entry method (named after the first stage), transitions and terminal build calls. The
   builder instance is threaded through every stage.
3. **Use.** `new Builder()...` — call the chain; the compiler enforces the order and the type agreement.

---

## ⚠️ Assumptions & Limitations

These are the current, documented bounds of the model. They are **assumptions**, not bugs — the generator is
deliberately minimal and refuses to guess beyond them.

1. **Generic naming cannot diverge.** The generator matches generic parameters **by name**. A stage-typed generic
   such as `T1` must keep the same name across every stage where it is reused (`Func<T1, T3>` →
   `Func<T1, T2, T4>` → ...). There is no separate "alias" concept in the model.

2. **Type-based `[Preset(typeof(...))]` closure is constraint-driven.** An open preset type
   (e.g. `RestrictedStruct<>`) is closed by matching the constraint interface of the owning generic parameter
   (`IRestrictedStruct<int>`) against the interfaces
   the preset implements. The preset stays open — and the generated code does not compile — when the owning
   parameter's constraint is not a matching interface (a `class`/`new()`/concrete-type constraint only), or when
   no constraint interface has the same arity as the preset. A **member-based** `[Preset(nameof(Factory))]` on a
   generic parameter bypasses this: it closes the type directly from the factory's return type, so no constraint
   interface is required.

3. **Stages accumulate identically across terminals.** Alternative build paths are declared as plain
   `[ConstructFor]` methods (without stage markup) and fully inherit the primary chain: they must keep the
   primary's stage parameter names (`breed`, `temperament`, ...) and stage generics, and may not
   apply `[Preset]` to a generic declared by the primary (`TFG0004`–`TFG0006` catch violations). The chain
   itself is shared; only the terminal call differs — and each terminal method is named after its own
   `[ConstructFor]` method. Richer terminal-specific chains are out of scope.

4. **The builder instance is always carried, even for static `Build`.** For a static `[ConstructFor]` method the
   carried instance is unused scaffolding (the call is `Builder<...>.Build<...>`); only an **instance**
   `[ConstructFor]` method can actually consume the builder's own state.

---

## 📋 Requirements

- **Consuming:** any project targeting `netstandard2.0` or later. The generator runs as an analyzer and
  emits plain C# (attributes without primary constructors, `readonly ref struct` stages, `#nullable`), so
  a consuming project only needs C# 8.0+ (`LangVersion`) — no netstandard-specific or newer syntax is
  required from the emitted code.
- **Building this repository:** .NET 10 SDK+ / C# 14+.

---

## 🛠️ Build

```
dotnet build
dotnet test
```
