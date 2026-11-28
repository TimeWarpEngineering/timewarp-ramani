#region Purpose
// UML conformance rules for a built package model.
#endregion
#region Design
// PK001: every parent, dependency end, import end, merge end, and IsolateChildren parent names
// a declared package.
// PK002: the parent links have no cycle.
// PK003: a declared bound name belongs to one package. A merge does not redeclare the name, so
// the receiver claiming it is not a second declaration. Two declarations of the same name fail
// even when one package merges the other.
// PK004: a dependency, import, or merge does not name its own package.
// PK005: a cycle through Depends, Import, or Merge is an error when any edge on it is not marked
// AllowCycle. Only a Depends edge can be marked. An import or a merge is always unmarked, so a
// cycle that contains one cannot be kept. A cycle whose every edge is a marked Depends is kept.
// A self-relationship is PK004 and is left out of this graph.
// Rules after PK001 skip ends that do not resolve, so one bad name is reported once.
#endregion

namespace TimeWarp.Ramani.Packages;

/// <summary>
/// Checks a <see cref="PackageModelDefinition"/> against the package rules.
/// </summary>
public static class DefinitionValidator
{
  /// <summary>
  /// Checks <paramref name="definition"/>. Errors reject the model.
  /// </summary>
  /// <param name="definition">The built model.</param>
  /// <returns>The findings, in rule order.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> is null.</exception>
  public static IReadOnlyList<ConformanceDiagnostic> Validate(PackageModelDefinition definition)
  {
    ArgumentNullException.ThrowIfNull(definition);
    List<ConformanceDiagnostic> diagnostics = [];
    CheckReferences(definition, diagnostics);
    CheckNesting(definition, diagnostics);
    CheckBoundNames(definition, diagnostics);
    CheckSelfRelationships(definition, diagnostics);
    CheckDependencyCycles(definition, diagnostics);
    return diagnostics;
  }

  private static ConformanceDiagnostic Error(string id, string text) =>
    new(id, ConformanceSeverity.Error, id + ": " + text);

  private static void CheckReferences(PackageModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Package package in definition.Packages)
    {
      if (package.Parent is not null && definition.FindPackage(package.Parent) is null)
      {
        diagnostics.Add(Error("PK001", $"Package '{package.Name}' names parent '{package.Parent}', which is not a declared package."));
      }
    }

    foreach (Dependency dependency in definition.Dependencies)
    {
      RequirePackage(definition, diagnostics, dependency.Client, $"Dependency '{dependency.Client}' to '{dependency.Supplier}'");
      RequirePackage(definition, diagnostics, dependency.Supplier, $"Dependency '{dependency.Client}' to '{dependency.Supplier}'");
    }

    foreach (PackageImport import in definition.Imports)
    {
      RequirePackage(definition, diagnostics, import.ImportingPackage, $"Package import '{import.ImportingPackage}' of '{import.ImportedPackage}'");
      RequirePackage(definition, diagnostics, import.ImportedPackage, $"Package import '{import.ImportingPackage}' of '{import.ImportedPackage}'");
    }

    foreach (PackageMerge merge in definition.Merges)
    {
      RequirePackage(definition, diagnostics, merge.ReceivingPackage, $"Package merge of '{merge.MergedPackage}' into '{merge.ReceivingPackage}'");
      RequirePackage(definition, diagnostics, merge.MergedPackage, $"Package merge of '{merge.MergedPackage}' into '{merge.ReceivingPackage}'");
    }

    foreach (string parent in definition.IsolatedParents)
    {
      if (definition.FindPackage(parent) is null)
      {
        diagnostics.Add(Error("PK001", $"IsolateChildren names '{parent}', which is not a declared package."));
      }
    }
  }

  private static void RequirePackage(PackageModelDefinition definition, List<ConformanceDiagnostic> diagnostics, string name, string relationship)
  {
    if (definition.FindPackage(name) is null)
    {
      diagnostics.Add(Error("PK001", $"{relationship} names '{name}', which is not a declared package."));
    }
  }

  private static void CheckNesting(PackageModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Package start in definition.Packages)
    {
      List<string> path = [start.Name];
      HashSet<string> seen = new(StringComparer.Ordinal) { start.Name };
      Package? current = start;
      while (current?.Parent is not null)
      {
        Package? parent = definition.FindPackage(current.Parent);
        if (parent is null)
        {
          break;
        }

        path.Add(parent.Name);
        if (!seen.Add(parent.Name))
        {
          diagnostics.Add(Error("PK002", $"Package nesting is cyclic: {string.Join(" -> ", path)}."));
          break;
        }

        current = parent;
      }
    }
  }

  private static void CheckBoundNames(PackageModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    Dictionary<string, string> owners = new(StringComparer.Ordinal);
    foreach (Package package in definition.Packages)
    {
      if (package.BoundName is null)
      {
        continue;
      }

      if (owners.TryGetValue(package.BoundName, out string? owner))
      {
        diagnostics.Add(Error("PK003", $"Bound name '{package.BoundName}' is declared on '{owner}' and '{package.Name}'."));
        continue;
      }

      owners.Add(package.BoundName, package.Name);
    }
  }

  private static void CheckSelfRelationships(PackageModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Dependency dependency in definition.Dependencies)
    {
      if (dependency.Client == dependency.Supplier)
      {
        diagnostics.Add(Error("PK004", $"Dependency '{dependency.Client}' to '{dependency.Supplier}' names its own package."));
      }
    }

    foreach (PackageImport import in definition.Imports)
    {
      if (import.ImportingPackage == import.ImportedPackage)
      {
        diagnostics.Add(Error("PK004", $"Package import '{import.ImportingPackage}' of '{import.ImportedPackage}' names its own package."));
      }
    }

    foreach (PackageMerge merge in definition.Merges)
    {
      if (merge.ReceivingPackage == merge.MergedPackage)
      {
        diagnostics.Add(Error("PK004", $"Package merge of '{merge.MergedPackage}' into '{merge.ReceivingPackage}' names its own package."));
      }
    }
  }

  private static void CheckDependencyCycles(PackageModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    List<(string From, string To)> edges = [];
    List<(string From, string To)> unmarked = [];
    foreach (Dependency dependency in definition.Dependencies)
    {
      AddAllowanceEdge(definition, edges, unmarked, dependency.Client, dependency.Supplier, dependency.AllowCycle);
    }

    foreach (PackageImport import in definition.Imports)
    {
      AddAllowanceEdge(definition, edges, unmarked, import.ImportingPackage, import.ImportedPackage, allowCycle: false);
    }

    foreach (PackageMerge merge in definition.Merges)
    {
      AddAllowanceEdge(definition, edges, unmarked, merge.ReceivingPackage, merge.MergedPackage, allowCycle: false);
    }

    HashSet<string> reported = new(StringComparer.Ordinal);
    foreach ((string from, string to) in unmarked)
    {
      List<string>? path = PathBetween(to, from, edges);
      if (path is null)
      {
        continue;
      }

      if (!reported.Add(from + "\u001f" + to))
      {
        continue;
      }

      List<string> cycle = [from, .. path];
      diagnostics.Add(Error("PK005", $"Package '{from}' is allowed to depend on itself: {string.Join(" -> ", cycle)}. An edge on the cycle is not marked as allowed."));
    }
  }

  private static void AddAllowanceEdge
  (
    PackageModelDefinition definition,
    List<(string From, string To)> edges,
    List<(string From, string To)> unmarked,
    string from,
    string to,
    bool allowCycle
  )
  {
    if (from == to)
    {
      return;
    }

    if (definition.FindPackage(from) is null || definition.FindPackage(to) is null)
    {
      return;
    }

    edges.Add((from, to));
    if (!allowCycle)
    {
      unmarked.Add((from, to));
    }
  }

  private static List<string>? PathBetween(string start, string goal, List<(string From, string To)> edges)
  {
    Dictionary<string, string?> previous = new(StringComparer.Ordinal) { [start] = null };
    Queue<string> pending = new();
    pending.Enqueue(start);
    while (pending.Count > 0)
    {
      string current = pending.Dequeue();
      foreach ((string from, string to) in edges)
      {
        if (from != current || previous.ContainsKey(to))
        {
          continue;
        }

        previous.Add(to, current);
        if (to == goal)
        {
          return Reconstruct(previous, start, goal);
        }

        pending.Enqueue(to);
      }
    }

    return null;
  }

  private static List<string> Reconstruct(Dictionary<string, string?> previous, string start, string goal)
  {
    List<string> reversed = [];
    string? current = goal;
    while (current is not null)
    {
      reversed.Add(current);
      if (current == start)
      {
        break;
      }

      previous.TryGetValue(current, out current);
    }

    reversed.Reverse();
    return reversed;
  }
}
