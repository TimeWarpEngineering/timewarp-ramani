#region Purpose
// Plays a built use case model: what an actor may start, and which use cases one run reaches.
#endregion
#region Design
// Available follows actor generalization: a specific actor inherits the associations of every
// general actor above it (UML 2.5.1 clause 18.1.3). The result is in association order, without
// repeats.
// Play has no behavior steps to order against, so it fixes one order: the use case, then each
// include in declaration order (played in turn), then each extension point of the use case in
// declaration order, running the extends that name that point. An extend fires once, at the first
// of its points in that order. An extend without a condition always fires. An extend with a
// condition fires only when its extension use case is in conditionsHold.
// Build refuses include and extend cycles (UC002), so the walk ends. The visiting set is a guard
// for a definition that skipped Build.
#endregion

namespace TimeWarp.Ramani.UseCases;

/// <summary>
/// Plays a <see cref="UseCaseModelDefinition"/> for trace tests.
/// </summary>
public static class UseCaseTrace
{
  /// <summary>
  /// Lists the use cases an actor may start, including those of its general actors.
  /// </summary>
  /// <param name="definition">The built model.</param>
  /// <param name="actor">The actor name.</param>
  /// <returns>The use case names, in association order, without repeats.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> is null.</exception>
  /// <exception cref="ArgumentException">Thrown when <paramref name="actor"/> is not a declared actor.</exception>
  public static IReadOnlyList<string> Available(UseCaseModelDefinition definition, string actor)
  {
    ArgumentNullException.ThrowIfNull(definition);
    if (definition.FindActor(actor) is null)
    {
      throw new ArgumentException($"'{actor}' is not an actor of use case model '{definition.Name}'.", nameof(actor));
    }

    HashSet<string> roles = new(StringComparer.Ordinal) { actor };
    Queue<string> pending = new();
    pending.Enqueue(actor);
    while (pending.Count > 0)
    {
      string current = pending.Dequeue();
      foreach (Generalization generalization in definition.Generalizations)
      {
        if (generalization.Specific == current && definition.FindActor(generalization.General) is not null && roles.Add(generalization.General))
        {
          pending.Enqueue(generalization.General);
        }
      }
    }

    List<string> useCases = [];
    foreach (Association association in definition.Associations)
    {
      if (roles.Contains(association.Actor) && !useCases.Contains(association.UseCase))
      {
        useCases.Add(association.UseCase);
      }
    }

    return useCases;
  }

  /// <summary>
  /// Plays one run of a use case and lists every use case it reaches, in run order.
  /// </summary>
  /// <param name="definition">The built model.</param>
  /// <param name="useCase">The use case to start.</param>
  /// <param name="conditionsHold">The extension use cases whose extend condition holds in this run, or null for none.</param>
  /// <returns>The use case names, starting with <paramref name="useCase"/>.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> is null.</exception>
  /// <exception cref="ArgumentException">Thrown when <paramref name="useCase"/> is not a declared use case.</exception>
  public static IReadOnlyList<string> Play
  (
    UseCaseModelDefinition definition,
    string useCase,
    IReadOnlyCollection<string>? conditionsHold = null
  )
  {
    ArgumentNullException.ThrowIfNull(definition);
    if (definition.FindUseCase(useCase) is null)
    {
      throw new ArgumentException($"'{useCase}' is not a use case of use case model '{definition.Name}'.", nameof(useCase));
    }

    HashSet<string> holds = new(conditionsHold ?? [], StringComparer.Ordinal);
    List<string> trace = [];
    Run(definition, useCase, holds, trace, new HashSet<string>(StringComparer.Ordinal));
    return trace;
  }

  private static void Run(UseCaseModelDefinition definition, string name, HashSet<string> holds, List<string> trace, HashSet<string> visiting)
  {
    UseCase? useCase = definition.FindUseCase(name);
    if (useCase is null || !visiting.Add(name))
    {
      return;
    }

    trace.Add(name);
    foreach (Include include in definition.Includes)
    {
      if (include.IncludingCase == name)
      {
        Run(definition, include.Addition, holds, trace, visiting);
      }
    }

    HashSet<Extend> fired = [];
    foreach (ExtensionPoint point in useCase.ExtensionPoints)
    {
      foreach (Extend extend in definition.Extends)
      {
        if (extend.ExtendedCase != name || !extend.ExtensionPoints.Contains(point.Name) || !fired.Add(extend))
        {
          continue;
        }

        if (extend.Condition is null || holds.Contains(extend.Extension))
        {
          Run(definition, extend.Extension, holds, trace, visiting);
        }
      }
    }

    visiting.Remove(name);
  }
}
