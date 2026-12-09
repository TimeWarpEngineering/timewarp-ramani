#region Purpose
// UC002, UC006, and UC007: cycles through include and extend, generalization cycles, and generalization kinds.
#endregion
#region Design
// A cycle is reported once, from the first element in declaration order that lies on it, as the
// path that returns to that element. Every element on a reported cycle is then skipped as a start.
// Edges whose ends do not resolve are left out: UC001 already reports them.
#endregion

namespace TimeWarp.Ramani.UseCases;

public static partial class DefinitionValidator
{
  private enum ElementKind
  {
    None,
    Actor,
    UseCase,
    Subject,
  }

  private static ElementKind KindOf(UseCaseModelDefinition useCaseModelDefinition, string name)
  {
    if (useCaseModelDefinition.FindActor(name) is not null)
    {
      return ElementKind.Actor;
    }

    if (useCaseModelDefinition.FindUseCase(name) is not null)
    {
      return ElementKind.UseCase;
    }

    return useCaseModelDefinition.FindSubject(name) is not null ? ElementKind.Subject : ElementKind.None;
  }

  private static void CheckIncludeExtendCycles(UseCaseModelDefinition useCaseModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    List<(string From, string To)> edges = [];
    foreach (Include include in useCaseModelDefinition.Includes)
    {
      edges.Add((include.IncludingCase, include.Addition));
    }

    foreach (Extend extend in useCaseModelDefinition.Extends)
    {
      edges.Add((extend.Extension, extend.ExtendedCase));
    }

    List<string> nodes = [];
    foreach (UseCase useCase in useCaseModelDefinition.UseCases)
    {
      nodes.Add(useCase.Name);
    }

    foreach (List<string> cycle in Cycles(nodes, edges))
    {
      diagnostics.Add(Error("UC002", $"Use case '{cycle[0]}' reaches itself through include and extend: {string.Join(" -> ", cycle)}."));
    }
  }

  private static void CheckGeneralizationCycles(UseCaseModelDefinition useCaseModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    List<(string From, string To)> edges = [];
    foreach (Generalization generalization in useCaseModelDefinition.Generalizations)
    {
      edges.Add((generalization.Specific, generalization.General));
    }

    List<string> nodes = [];
    foreach (Actor actor in useCaseModelDefinition.Actors)
    {
      nodes.Add(actor.Name);
    }

    foreach (UseCase useCase in useCaseModelDefinition.UseCases)
    {
      nodes.Add(useCase.Name);
    }

    foreach (List<string> cycle in Cycles(nodes, edges))
    {
      diagnostics.Add(Error("UC006", $"'{cycle[0]}' generalizes itself: {string.Join(" -> ", cycle)}."));
    }
  }

  private static void CheckGeneralizationKinds(UseCaseModelDefinition useCaseModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Generalization generalization in useCaseModelDefinition.Generalizations)
    {
      ElementKind specificElementKind = KindOf(useCaseModelDefinition, generalization.Specific);
      ElementKind generalElementKind = KindOf(useCaseModelDefinition, generalization.General);
      if (specificElementKind is not (ElementKind.Actor or ElementKind.UseCase) || generalElementKind is not (ElementKind.Actor or ElementKind.UseCase))
      {
        continue;
      }

      if (specificElementKind != generalElementKind)
      {
        diagnostics.Add
        (
          Error
          (
            "UC007",
            $"Generalization '{generalization.Specific}' to '{generalization.General}' joins {Describe(specificElementKind)} to {Describe(generalElementKind)}. It joins two actors or two use cases."
          )
        );
      }
    }
  }

  private static string Describe(ElementKind elementKind) => elementKind == ElementKind.Actor ? "an actor" : "a use case";

  private static List<List<string>> Cycles(List<string> nodes, List<(string From, string To)> edges)
  {
    HashSet<string> known = new(nodes, StringComparer.Ordinal);
    Dictionary<string, List<string>> next = new(StringComparer.Ordinal);
    foreach ((string from, string to) in edges)
    {
      if (!known.Contains(from) || !known.Contains(to))
      {
        continue;
      }

      if (!next.TryGetValue(from, out List<string>? targets))
      {
        targets = [];
        next.Add(from, targets);
      }

      targets.Add(to);
    }

    List<List<string>> cycles = [];
    HashSet<string> reported = new(StringComparer.Ordinal);
    foreach (string start in nodes)
    {
      if (reported.Contains(start))
      {
        continue;
      }

      List<string> path = [start];
      if (FindPathBack(start, start, next, path, new HashSet<string>(StringComparer.Ordinal)))
      {
        cycles.Add(path);
        reported.UnionWith(path);
      }
    }

    return cycles;
  }

  private static bool FindPathBack
  (
    string start,
    string current,
    Dictionary<string, List<string>> next,
    List<string> path,
    HashSet<string> seen
  )
  {
    if (!next.TryGetValue(current, out List<string>? targets))
    {
      return false;
    }

    foreach (string target in targets)
    {
      if (target == start)
      {
        path.Add(target);
        return true;
      }

      if (!seen.Add(target))
      {
        continue;
      }

      path.Add(target);
      if (FindPathBack(start, target, next, path, seen))
      {
        return true;
      }

      path.RemoveAt(path.Count - 1);
    }

    return false;
  }
}
