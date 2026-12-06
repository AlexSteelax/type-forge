namespace Steelax.TypeForge.Tests.Stages;

/// <summary>
///     A multi-stage builder that carries its own state (<c>context</c>) and uses an instance
///     <c>[ConstructFor]</c> method: the builder instance must be threaded through every stage struct
///     so the terminal call can invoke <c>_builder.Build(...)</c> with the context on hand.
/// </summary>
[TypeForgeBuilder]
public partial struct MultiStageContextBuilder<T>(T context)
{
    enum StepNames
    {
        PickName,
        PickTemper
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    string Build(string nickname, [StepFor(0)] string breed, [StepFor(1)] int temperament)
    {
        return $"{context}|{nickname}:{breed}:{temperament}";
    }
}
