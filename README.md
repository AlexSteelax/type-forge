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

TypeForge turns the classic fluent-builder boilerplate (a growing chain of typed argument carrier structs) into a
**declarative definition**. Instead of hand-writing `PartitionBy<TValue, TKey>`, `WithHasher<THasher>()`,
`Prefetch<TWarm>(...)`, `Accumulate<TGroup>(...)` and their carrier types, you annotate
one (or several) `[ConstructFor]` methods. They may be **static** or **instance**:

```csharp
using Steelax.TypeForge;

[TypeForgeBuilder]
public partial struct WarmingBuilder
{
    enum StepNames { PartitionBy, WithHasher, Prefetch, Accumulate }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PartitionBy))]
    [StepWith(1, nameof(StepNames.WithHasher))]
    [StepWith(2, nameof(StepNames.Prefetch))]
    [StepWith(3, nameof(StepNames.Accumulate))]
    static Fuse<(TKey, TValue, TGroup, TWarm)> Build<TKey, TValue, TGroup, TWarm, [StepFor(1), Preset(typeof(DefaultHasher<>))] THasher>(
        Fuse<TValue> left,
        [StepFor(0)] MapSelector<TValue, TKey> keySelector,
        WarmOptions options,
        [StepFor(2)] IWarmPolicy<TKey> policy,
        [StepFor(2)] IJobFactory<TKey, TWarm> jobFactory,
        [StepFor(3)] IWarmAccumulatorFactory<TKey, TValue, TGroup> accumulatorFactory)
        where THasher : struct, IHashProvider<TKey>
    {
        var pipe = WarmProcessor<TKey, TValue, TGroup, TWarm, THasher>.Configure(
            keySelector, options, policy, jobFactory, accumulatorFactory);
        return left.Next(pipe);
    }

    // A second terminal path that reuses the same stage chain: it declares every chain member and
    // supplies its own argument (warmAccumulatorFactory) at the terminal; the terminal methods are
    // named after the [ConstructFor] methods themselves.
    [ConstructFor(inherit = true)]
    static Fuse<(TKey, TValue, TWarm)> Build<TKey, TValue, TGroup, TWarm, THasher>(
        Fuse<TValue> left, MapSelector<TValue, TKey> keySelector, WarmOptions options,
        IWarmPolicy<TKey> policy, IJobFactory<TKey, TWarm> jobFactory,
        IWarmAccumulatorFactory<TKey, TValue, TGroup> accumulatorFactory,
        IWarmAccumulatorFactory<TKey, TValue, TWarm> warmAccumulatorFactory)
        where THasher : struct, IHashProvider<TKey>
    {
        // ...
    }
}
```

An **instance** `[ConstructFor]` method can use the builder's own state — the builder instance is threaded through
the whole chain. The builder may be declared as a `class`, `struct`, `record`, `record struct` or `ref struct`:

```csharp
[TypeForgeBuilder]
public partial class ContextBuilder<T>(T context)   // or: struct / record / record struct / ref struct
{
    [ConstructFor]
    Fuse<(TValue, TKey)> Build<TValue, TKey>(
        Fuse<TValue> left,
        CustomOptions options,
        MapSelector<TValue, TKey> keySelector)
    {
        _ = context;              // instance state is available at the terminal call
        return new Fuse<(TValue, TKey)>(true);
    }
}
```

> Note: parameters **without** `[StepFor]` (`left`, `options`) form the trailing "undefined" stage,
> which by default is the terminal build stage; the terminal method is named after the `[ConstructFor]`
> method itself (`Build`). Parameters tagged with `[StepFor(n)]`
> form `Stage{n}Args` (order `0` is a legitimate explicit stage, emitted as `StageArgs`).

### Generated API

From that definition the generator emits a `partial` type (`class`, `struct`, `record`, `record struct` or
`ref struct`, matching the declaration) with the typed chain. The entry method is **instance**, so the builder can
be created in one place and handed out:

```csharp
public partial struct WarmingBuilder
{
    public StageArgs<TValue, TKey> PartitionBy<TValue, TKey>(MapSelector<TValue, TKey> keySelector) => /* ... */;

    public readonly ref struct StageArgs<TValue, TKey> { /* ... */ public Stage1Args<TValue, TKey, THasher> WithHasher<THasher>() ... public Stage2Args<TValue, TKey, DefaultHasher<TKey>, TWarm> Prefetch<TWarm>(...) }
    public readonly ref struct Stage1Args<TValue, TKey, THasher> { /* ... */ public Stage2Args<TValue, TKey, THasher, TWarm> Prefetch<TWarm>(...) }
    public readonly ref struct Stage2Args<TValue, TKey, THasher, TWarm> { /* ... */ public Stage3Args<TValue, TKey, THasher, TWarm, TGroup> Accumulate<TGroup>(IFactory<TKey, TValue, TGroup> accumulatorFactory) }
    public readonly ref struct Stage3Args<TValue, TKey, THasher, TWarm, TGroup> { /* ... */ public ... Build(Fuse<TValue> left, WarmOptions options) }
}
```

Usage — the chain starts from a `new` builder instance; `left` and `options` are supplied on the
trailing terminal stage:

```csharp
var pipe = new WarmingBuilder()
    .PartitionBy(selector)
    .Prefetch(policy, jobFactory)
    .Accumulate(accumulatorFactory)
    .Build(left, options);
```

Because the chain is encoded in **generic parameters**, an invalid sequence fails to compile: you cannot call
`Prefetch` before `PartitionBy`, and the types of `jobFactory` and `keySelector` are forced to agree on `TKey`
(the hasher generic stays threaded through the chain, pre-applied to its default when `[Preset]` skips
the `WithHasher` stage).

---

## 🏗️ The Model

The generator infers the chain from the primary `[ConstructFor]` method's signature.

### Stage derivation

- A **parameter without `[StepFor]`** forms the trailing "undefined" stage, one order above the max
  `[StepFor]` order (e.g. `PartitionBy(...).Accumulate(...).Build(left, options)`); by default it
  is the terminal build stage. A parameter tagged `[StepFor(order)]` belongs to `Stage{order}Args`
  (order `0` is a legitimate explicit stage, emitted as `StageArgs`).
- A **generic parameter** tagged `[StepFor(order)]` is introduced by that stage.
- An **untagged generic parameter** is introduced by the first stage in which it appears in any parameter type
  (first-appearance order). So `TKey` in `MapSelector<TValue, TKey>` at `order 0` is introduced by `PartitionBy`.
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

Stage names come from `[StepWith(order, name)]` on the build method — every `[StepWith]` **must match a
`[StepFor(order)]`** (parameter or generic); an unmatched order is `TFG0001` (error) and the name is
ignored. Otherwise they are derived: parameter names
are **pascal-cased and concatenated** (`policy, jobFactory` → `PolicyJobFactory`); if a stage has no parameters, the names of
its **introduced generic parameters** are used with a leading `T` stripped (`THasher` → `Hasher`). If both are
absent, the fallback is `Next`.

> **TFG0001 (error).** A `[StepWith(order, name)]` whose `order` has neither `[StepFor]`-tagged parameters
> nor `[StepFor]`-tagged generic parameters refers to a nonexistent stage. The generator reports the error
> and ignores that name, connecting the neighbouring stages directly.

### Terminal build calls

Exactly one plain `[ConstructFor]` method (the **primary**) defines the stage chain. Any number of
`[ConstructFor(inherit = true)]` methods reuse that chain and differ only in the terminal call: their
own return type, terminal arguments and new generic parameters. They inherit the whole stage markup —
`[StepFor]`, `[StepWith]` and `[Preset]` on a generic declared by the primary may only be declared on
the primary.

`[StepWith]` is **forbidden on inherited methods** (`TFG0004` enforces this).

A `[ConstructFor]` method may be `async` and return a `Task` (or `Task<T>`): the generated terminal
method simply forwards the returned task, so no special handling is needed.

`[Preset(name)]` on a `[StepFor]` parameter is a **value preset**: the transition is generated with
the parameter explicit and without it — the preset flavour substitutes the named builder member
(`const`/`static readonly`/`readonly` field, or a parameterless `static`/instance method invoked
for a dynamic default), e.g. `.PickName()` instead of `.PickName("Mixed")`. On a **generic
parameter** the same string target closes the type directly from the factory's return type
(`DefaultHasher<TKey> GetDefaultHasher()` closes `THasher`), avoiding the constraint-driven
resolution of `[Preset(typeof(...))]`. A stage that only swaps in presets — a type-preset-only
stage (like `WithHasher`) or a stage whose every member is a preset value — is skipped by the
preset flavour, which jumps straight to the next useful step.

Every `[ConstructFor]` method produces a terminal method on the last stage, **named after the method
itself** — so `[ConstructFor]` method names are arbitrary and meaningful (`Build`, `AsCat`, `AsDog`),
and alternative paths end under their own names. The terminal arguments and generics come from the
method's signature (two terminal methods when a terminal generic carries `[Preset]`: the free
flavour and the pre-applied one). The generated call mirrors the
**user method declaration order** for both generic arguments and parameters — so there is no risk of the generator
guessing a different type order than the one the `Build` implementation expects.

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
  (`TValue → TKey → THasher → TWarm`), progressively refining what the later steps accept.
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

### Pattern: polymorphic terminals (AsDog / AsCat)

Alternative paths share the same stage chain and end on the same last stage, each terminal method
named after its own `[ConstructFor]` method:

```csharp
public sealed record Pet(string Nickname, string Breed, int Temperament, bool IsTailDocked);

[TypeForgeBuilder]
public partial struct PetBuilder
{
    enum StepNames { PickName, PickTemper }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    static Pet AsCat(string nickname, [StepFor(0)] string breed, [StepFor(1)] int temperament)
    {
        return new Pet(nickname, breed, temperament, IsTailDocked: false);
    }

    [ConstructFor(inherit = true)]
    static Pet AsDog(string nickname, string breed, int temperament, bool isTailDocked)
    {
        return new Pet(nickname, breed, temperament, isTailDocked);
    }
}
```

The cat path keeps only the shared parts; the dog path ends under its own name with its own argument
(only dogs have their tails docked):

```csharp
var cat = new PetBuilder()
    .PickName("Siamese")
    .PickTemper(5)
    .AsCat("Murka");

var dog = new PetBuilder()
    .PickName("Doberman")
    .PickTemper(8)
    .AsDog("Rex", true);
```

---

## 🧩 Attributes Reference

| Attribute                | Target                          | Description                                                                                      |
|--------------------------|---------------------------------|--------------------------------------------------------------------------------------------------|
| `[TypeForgeBuilder]`     | `class` / `struct` / `record` / `record struct` / `ref struct` | Marks the (partial) type that will receive the generated chain. |
| `[ConstructFor(inherit)]` | `method` (static or instance) | Marks a build method as a terminal path. Exactly one plain `[ConstructFor]` (`inherit: false`, the default) defines the stage chain; additional `[ConstructFor(inherit = true)]` methods reuse it as alternative terminal paths. |
| `[StepFor(order)]`       | `parameter` / `generic parameter` | Assigns the element to an explicit stage `Stage{order}Args` (`uint`). Parameters without it form the trailing "undefined" stage (order `0` is emitted as `StageArgs`). |
| `[StepWith(order, name)]`| `method` (repeatable, primary only) | Overrides the derived stage method name for stage `order`. Forbidden on inherited methods. |
| `[Preset(typeof(...))]` | `generic parameter`           | Splits the owning transition into two flavours: a free generic one and one substituting the preset type. On a build-stage generic (or an inheritor's own new generic) it splits the terminal method instead. A `typeof(...)` target on a parameter cannot provide a value and is an error (`TFG0009`). |
| `[Preset(name)]`      | `parameter` / `generic parameter` | Splits the owning transition into two flavours: one with the member explicit, and one using the named builder member's value — a `const`/`static readonly`/`readonly` field or a parameterless `static`/instance method. On a `[StepFor]` parameter it substitutes the value; on a generic parameter it closes the type directly from the factory's return type (no constraint-driven resolution). Must not be combined with an explicit default value (`TFG0008`). |

---

## 🔎 Diagnostics

| Rule ID | Severity | Description |
|---------|----------|-------------|
| `TFG0001` | Error | `[StepWith(order, name)]` does not match any `[StepFor(order)]` — every `[StepWith]` must name an explicitly declared stage; the name is ignored. |
| `TFG0002` | Error | The builder declares only `[ConstructFor(inherit = true)]` methods — a plain `[ConstructFor]` primary is required. |
| `TFG0003` | Error | More than one plain `[ConstructFor]` method — exactly one primary defines the stage chain. |
| `TFG0004` | Error | An inherited `[ConstructFor(inherit = true)]` method declares stage markup — `[StepWith]`, `[StepFor]`, or `[Preset]` on a generic declared by the primary. |
| `TFG0005` | Error | An inherited `[ConstructFor(inherit = true)]` method omits a primary chain member (stage parameter or stage generic) by name. |
| `TFG0006` | Error | An inherited `[ConstructFor(inherit = true)]` method declares a chain member with a different type or constraint — it must match the primary by name and type. |
| `TFG0007` | Error | The `[Preset]` target is not a field or a parameterless method of the builder type. |
| `TFG0008` | Error | A parameter has both `[Preset]` and an explicit default value — competing ways to omit the argument; keep only one. |
| `TFG0009` | Error | A `[Preset(typeof(...))]` target cannot provide a value for a parameter — use a member name, or put the type target on a generic parameter. |

---

## 🔌 How It Works

1. **Define.** Annotate a `partial` type (`class`, `struct`, `record`, `record struct` or `ref struct`) with
   `[TypeForgeBuilder]` and declare one plain `[ConstructFor]` method (static or instance) whose signature
   carries the stage information, plus any number of `[ConstructFor(inherit = true)]` alternative terminal
   paths. The type may itself be generic and carry its own state (e.g. via a primary constructor).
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
   such as `TKey` must keep the same name across every stage where it is reused (`MapSelector<TValue, TKey>` →
   `IWarmPolicy<TKey>` → `IJobFactory<TKey, TWarm>` → ...). There is no separate "alias" concept in the model.

2. **Type-based `[Preset(typeof(...))]` closure is constraint-driven.** An open preset type
   (e.g. `DefaultHasher<>`) is closed by matching the constraint interface of the owning generic parameter
   (`IHashProvider<TKey>`) against the interfaces
   the preset implements. The preset stays open — and the generated code does not compile — when the owning
   parameter's constraint is not a matching interface (a `class`/`new()`/concrete-type constraint only), or when
   no constraint interface has the same arity as the preset. A **member-based** `[Preset(nameof(Factory))]` on a
   generic parameter bypasses this: it closes the type directly from the factory's return type, so no constraint
   interface is required.

3. **Stages accumulate identically across terminals.** Alternative build paths are declared as
   `[ConstructFor(inherit = true)]` and fully inherit the primary chain: they must keep the primary's
   stage parameter names (`keySelector`, `policy`, `jobFactory`, ...) and stage generics, and may not
   re-declare any stage markup (`TFG0004`–`TFG0006` catch violations). The chain itself is shared; only
   the terminal call differs — and each terminal method is named after its own `[ConstructFor]` method.
   Richer terminal-specific chains are out of scope.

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
