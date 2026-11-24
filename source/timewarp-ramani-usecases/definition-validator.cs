#region Purpose
// UML conformance rules for a built use case model.
#endregion
#region Design
// UC001: every relationship end and every subject a use case names resolves to an element of the
// right kind. An association joins an actor and a use case. Include and extend join use cases.
// A generalization end is an actor or a use case. UC007 checks that both ends are the same kind.
// UC002: the include and extend edges together have no cycle. An include runs from the including
// case to the addition, and an extend from the extension to the extended case.
// UC003: an extend names at least one extension point, and each is declared on the extended case.
// UC004: a use case belongs to at most one subject.
// UC005: an actor is not the subject of a use case it is associated with. The subject's classifier
// names the actor.
// UC006: the generalization edges have no cycle.
// UC007: a generalization joins two actors or two use cases.
// UC008 (warning): a use case with no associated actor that no include or extend reaches. A use case
// is reached when it is the addition of an include, the extension of an extend, or specializes a
// use case that passes.
// Rules after UC001 skip ends that do not resolve, so one bad name is reported once.
#endregion

namespace TimeWarp.Ramani.UseCases;

/// <summary>
/// Checks a <see cref="UseCaseModelDefinition"/> against the use case rules.
/// </summary>
public static partial class DefinitionValidator
{
  /// <summary>
  /// Checks <paramref name="definition"/>. Errors reject the model.
  /// </summary>
  /// <param name="definition">The built model.</param>
  /// <returns>The findings, in rule order.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> is null.</exception>
  public static IReadOnlyList<ConformanceDiagnostic> Validate(UseCaseModelDefinition definition)
  {
    ArgumentNullException.ThrowIfNull(definition);
    List<ConformanceDiagnostic> diagnostics = [];
    CheckReferences(definition, diagnostics);
    CheckIncludeExtendCycles(definition, diagnostics);
    CheckExtensionPoints(definition, diagnostics);
    CheckSubjectCount(definition, diagnostics);
    CheckActorSubjects(definition, diagnostics);
    CheckGeneralizationCycles(definition, diagnostics);
    CheckGeneralizationKinds(definition, diagnostics);
    CheckReach(definition, diagnostics);
    return diagnostics;
  }

  private static ConformanceDiagnostic Error(string id, string text) =>
    new(id, ConformanceSeverity.Error, id + ": " + text);

  private static ConformanceDiagnostic Warning(string id, string text) =>
    new(id, ConformanceSeverity.Warning, id + ": " + text);

  private static void CheckReferences(UseCaseModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (UseCase useCase in definition.UseCases)
    {
      foreach (string subject in useCase.Subjects)
      {
        if (definition.FindSubject(subject) is null)
        {
          diagnostics.Add(Error("UC001", $"Use case '{useCase.Name}' names subject '{subject}', which is not a declared subject."));
        }
      }
    }

    foreach (Association association in definition.Associations)
    {
      if (definition.FindActor(association.Actor) is null)
      {
        diagnostics.Add(Error("UC001", $"Association '{association.Actor}' to '{association.UseCase}' names '{association.Actor}', which is not a declared actor."));
      }

      if (definition.FindUseCase(association.UseCase) is null)
      {
        diagnostics.Add(Error("UC001", $"Association '{association.Actor}' to '{association.UseCase}' names '{association.UseCase}', which is not a declared use case."));
      }
    }

    foreach (Include include in definition.Includes)
    {
      RequireUseCase(definition, diagnostics, include.IncludingCase, $"Include '{include.IncludingCase}' of '{include.Addition}'");
      RequireUseCase(definition, diagnostics, include.Addition, $"Include '{include.IncludingCase}' of '{include.Addition}'");
    }

    foreach (Extend extend in definition.Extends)
    {
      RequireUseCase(definition, diagnostics, extend.Extension, $"Extend '{extend.Extension}' of '{extend.ExtendedCase}'");
      RequireUseCase(definition, diagnostics, extend.ExtendedCase, $"Extend '{extend.Extension}' of '{extend.ExtendedCase}'");
    }

    foreach (Generalization generalization in definition.Generalizations)
    {
      foreach (string end in new[] { generalization.Specific, generalization.General })
      {
        if (KindOf(definition, end) is not (ElementKind.Actor or ElementKind.UseCase))
        {
          diagnostics.Add(Error("UC001", $"Generalization '{generalization.Specific}' to '{generalization.General}' names '{end}', which is not a declared actor or use case."));
        }
      }
    }
  }

  private static void RequireUseCase(UseCaseModelDefinition definition, List<ConformanceDiagnostic> diagnostics, string name, string relationship)
  {
    if (definition.FindUseCase(name) is null)
    {
      diagnostics.Add(Error("UC001", $"{relationship} names '{name}', which is not a declared use case."));
    }
  }

  private static void CheckExtensionPoints(UseCaseModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Extend extend in definition.Extends)
    {
      UseCase? extended = definition.FindUseCase(extend.ExtendedCase);
      if (extended is null || definition.FindUseCase(extend.Extension) is null)
      {
        continue;
      }

      if (extend.ExtensionPoints.Count == 0)
      {
        diagnostics.Add(Error("UC003", $"Extend '{extend.Extension}' of '{extend.ExtendedCase}' names no extension point."));
        continue;
      }

      foreach (string point in extend.ExtensionPoints)
      {
        if (!extended.ExtensionPoints.Any(declared => declared.Name == point))
        {
          diagnostics.Add(Error("UC003", $"Extend '{extend.Extension}' of '{extend.ExtendedCase}' names extension point '{point}', which '{extend.ExtendedCase}' does not declare."));
        }
      }
    }
  }

  private static void CheckSubjectCount(UseCaseModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (UseCase useCase in definition.UseCases)
    {
      if (useCase.Subjects.Count > 1)
      {
        diagnostics.Add(Error("UC004", $"Use case '{useCase.Name}' belongs to {useCase.Subjects.Count} subjects ({string.Join(", ", useCase.Subjects)}). A use case belongs to at most one."));
      }
    }
  }

  private static void CheckActorSubjects(UseCaseModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Association association in definition.Associations)
    {
      UseCase? useCase = definition.FindUseCase(association.UseCase);
      if (useCase is null || definition.FindActor(association.Actor) is null)
      {
        continue;
      }

      foreach (string subjectName in useCase.Subjects)
      {
        Subject? subject = definition.FindSubject(subjectName);
        if (subject?.Classifier == association.Actor)
        {
          diagnostics.Add(Error("UC005", $"Actor '{association.Actor}' is associated with use case '{useCase.Name}' and is also its subject '{subject.Name}'."));
        }
      }
    }
  }

  private static void CheckReach(UseCaseModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    Dictionary<string, bool> reached = new(StringComparer.Ordinal);
    foreach (UseCase useCase in definition.UseCases)
    {
      if (!IsReached(definition, useCase.Name, reached, []))
      {
        diagnostics.Add(Warning("UC008", $"Use case '{useCase.Name}' has no associated actor, and no include or extend reaches it."));
      }
    }
  }

  private static bool IsReached(UseCaseModelDefinition definition, string name, Dictionary<string, bool> reached, HashSet<string> visiting)
  {
    if (reached.TryGetValue(name, out bool known))
    {
      return known;
    }

    if (!visiting.Add(name))
    {
      return false;
    }

    bool result =
      definition.Associations.Any(association => association.UseCase == name && definition.FindActor(association.Actor) is not null)
      || definition.Includes.Any(include => include.Addition == name && definition.FindUseCase(include.IncludingCase) is not null)
      || definition.Extends.Any(extend => extend.Extension == name && definition.FindUseCase(extend.ExtendedCase) is not null);
    if (!result)
    {
      foreach (Generalization generalization in definition.Generalizations)
      {
        if (generalization.Specific == name
          && definition.FindUseCase(generalization.General) is not null
          && IsReached(definition, generalization.General, reached, visiting))
        {
          result = true;
          break;
        }
      }
    }

    visiting.Remove(name);
    reached[name] = result;
    return result;
  }
}
