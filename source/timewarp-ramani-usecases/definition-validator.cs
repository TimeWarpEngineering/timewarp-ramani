#region Purpose
// UML conformance rules for a built use case model.
#endregion
#region Design
// UC001: every relationship end and every subject a use case names resolves to an element of the
// right kind. An association joins an actor and a use case. Include and extend join use cases.
// A generalization end is an actor or a use case. UC007 checks that both ends are the same kind.
// UC002: the include and extend edges together have no cycle. An include runs from the including
// case to the addition, and an extend runs from the extended case to the extension, as in playback.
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
//
// Validate:
// Checks definition. Errors reject the model.
#endregion

namespace TimeWarp.Ramani.UseCases;

public static partial class DefinitionValidator
{
  public static IReadOnlyList<ConformanceDiagnostic> Validate(UseCaseModelDefinition useCaseModelDefinition)
  {
    ArgumentNullException.ThrowIfNull(useCaseModelDefinition);
    List<ConformanceDiagnostic> diagnostics = [];
    CheckReferences(useCaseModelDefinition, diagnostics);
    CheckIncludeExtendCycles(useCaseModelDefinition, diagnostics);
    CheckExtensionPoints(useCaseModelDefinition, diagnostics);
    CheckSubjectCount(useCaseModelDefinition, diagnostics);
    CheckActorSubjects(useCaseModelDefinition, diagnostics);
    CheckGeneralizationCycles(useCaseModelDefinition, diagnostics);
    CheckGeneralizationKinds(useCaseModelDefinition, diagnostics);
    CheckReach(useCaseModelDefinition, diagnostics);
    return diagnostics;
  }

  private static ConformanceDiagnostic Error(string id, string text) =>
    new(id, ConformanceSeverity.Error, id + ": " + text);

  private static ConformanceDiagnostic Warning(string id, string text) =>
    new(id, ConformanceSeverity.Warning, id + ": " + text);

  private static void CheckReferences(UseCaseModelDefinition useCaseModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (UseCase useCase in useCaseModelDefinition.UseCases)
    {
      foreach (string subject in useCase.Subjects)
      {
        if (useCaseModelDefinition.FindSubject(subject) is null)
        {
          diagnostics.Add(Error("UC001", $"Use case '{useCase.Name}' names subject '{subject}', which is not a declared subject."));
        }
      }
    }

    foreach (Association association in useCaseModelDefinition.Associations)
    {
      if (useCaseModelDefinition.FindActor(association.Actor) is null)
      {
        diagnostics.Add(Error("UC001", $"Association '{association.Actor}' to '{association.UseCase}' names '{association.Actor}', which is not a declared actor."));
      }

      if (useCaseModelDefinition.FindUseCase(association.UseCase) is null)
      {
        diagnostics.Add(Error("UC001", $"Association '{association.Actor}' to '{association.UseCase}' names '{association.UseCase}', which is not a declared use case."));
      }
    }

    foreach (Include include in useCaseModelDefinition.Includes)
    {
      RequireUseCase(useCaseModelDefinition, diagnostics, include.IncludingCase, $"Include '{include.IncludingCase}' of '{include.Addition}'");
      RequireUseCase(useCaseModelDefinition, diagnostics, include.Addition, $"Include '{include.IncludingCase}' of '{include.Addition}'");
    }

    foreach (Extend extend in useCaseModelDefinition.Extends)
    {
      RequireUseCase(useCaseModelDefinition, diagnostics, extend.Extension, $"Extend '{extend.Extension}' of '{extend.ExtendedCase}'");
      RequireUseCase(useCaseModelDefinition, diagnostics, extend.ExtendedCase, $"Extend '{extend.Extension}' of '{extend.ExtendedCase}'");
    }

    foreach (Generalization generalization in useCaseModelDefinition.Generalizations)
    {
      foreach (string end in new[] { generalization.Specific, generalization.General })
      {
        if (KindOf(useCaseModelDefinition, end) is not (ElementKind.Actor or ElementKind.UseCase))
        {
          diagnostics.Add(Error("UC001", $"Generalization '{generalization.Specific}' to '{generalization.General}' names '{end}', which is not a declared actor or use case."));
        }
      }
    }
  }

  private static void RequireUseCase(UseCaseModelDefinition useCaseModelDefinition, List<ConformanceDiagnostic> diagnostics, string name, string relationship)
  {
    if (useCaseModelDefinition.FindUseCase(name) is null)
    {
      diagnostics.Add(Error("UC001", $"{relationship} names '{name}', which is not a declared use case."));
    }
  }

  private static void CheckExtensionPoints(UseCaseModelDefinition useCaseModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Extend extend in useCaseModelDefinition.Extends)
    {
      UseCase? extendedUseCase = useCaseModelDefinition.FindUseCase(extend.ExtendedCase);
      if (extendedUseCase is null || useCaseModelDefinition.FindUseCase(extend.Extension) is null)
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
        if (!extendedUseCase.ExtensionPoints.Any(declaredExtensionPoint => declaredExtensionPoint.Name == point))
        {
          diagnostics.Add(Error("UC003", $"Extend '{extend.Extension}' of '{extend.ExtendedCase}' names extension point '{point}', which '{extend.ExtendedCase}' does not declare."));
        }
      }
    }
  }

  private static void CheckSubjectCount(UseCaseModelDefinition useCaseModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (UseCase useCase in useCaseModelDefinition.UseCases)
    {
      if (useCase.Subjects.Count > 1)
      {
        diagnostics.Add(Error("UC004", $"Use case '{useCase.Name}' belongs to {useCase.Subjects.Count} subjects ({string.Join(", ", useCase.Subjects)}). A use case belongs to at most one."));
      }
    }
  }

  private static void CheckActorSubjects(UseCaseModelDefinition useCaseModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Association association in useCaseModelDefinition.Associations)
    {
      UseCase? useCase = useCaseModelDefinition.FindUseCase(association.UseCase);
      if (useCase is null || useCaseModelDefinition.FindActor(association.Actor) is null)
      {
        continue;
      }

      foreach (string subjectName in useCase.Subjects)
      {
        Subject? subject = useCaseModelDefinition.FindSubject(subjectName);
        if (subject?.Classifier == association.Actor)
        {
          diagnostics.Add(Error("UC005", $"Actor '{association.Actor}' is associated with use case '{useCase.Name}' and is also its subject '{subject.Name}'."));
        }
      }
    }
  }

  private static void CheckReach(UseCaseModelDefinition useCaseModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    Dictionary<string, bool> reached = new(StringComparer.Ordinal);
    foreach (UseCase useCase in useCaseModelDefinition.UseCases)
    {
      if (!IsReached(useCaseModelDefinition, useCase.Name, reached, []))
      {
        diagnostics.Add(Warning("UC008", $"Use case '{useCase.Name}' has no associated actor, and no include or extend reaches it."));
      }
    }
  }

  private static bool IsReached(UseCaseModelDefinition useCaseModelDefinition, string name, Dictionary<string, bool> reached, HashSet<string> visiting)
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
      useCaseModelDefinition.Associations.Any(association => association.UseCase == name && useCaseModelDefinition.FindActor(association.Actor) is not null)
      || useCaseModelDefinition.Includes.Any(include => include.Addition == name && useCaseModelDefinition.FindUseCase(include.IncludingCase) is not null)
      || useCaseModelDefinition.Extends.Any(extend => extend.Extension == name && useCaseModelDefinition.FindUseCase(extend.ExtendedCase) is not null);
    if (!result)
    {
      foreach (Generalization generalization in useCaseModelDefinition.Generalizations)
      {
        if (generalization.Specific == name
          && useCaseModelDefinition.FindUseCase(generalization.General) is not null
          && IsReached(useCaseModelDefinition, generalization.General, reached, visiting))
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
