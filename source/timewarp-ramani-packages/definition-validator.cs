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
// PK005: a cycle through direct or inherited allowances is an error when any edge on it is not marked
// AllowCycle. Only a Depends edge can be marked. An import or a merge is always unmarked, so a
// cycle that contains one cannot be kept. A cycle whose every edge is a marked Depends is kept.
// A self-relationship is PK004 and is left out of this graph.
// Skip PK005 when PK002 fails because tracing inherited allowances requires an acyclic parent chain.
// Rules after PK001 skip ends that do not resolve, so one bad name is reported once.
//
// Validate:
// Checks definition. Errors reject the model.
#endregion

namespace TimeWarp.Ramani.Packages;

public static class DefinitionValidator
{
  public static IReadOnlyList<ConformanceDiagnostic> Validate(PackageModelDefinition packageModelDefinition)
  {
    ArgumentNullException.ThrowIfNull(packageModelDefinition);
    List<ConformanceDiagnostic> diagnostics = [];
    CheckReferences(packageModelDefinition, diagnostics);
    bool acyclic = CheckNesting(packageModelDefinition, diagnostics);
    CheckBoundNames(packageModelDefinition, diagnostics);
    CheckSelfRelationships(packageModelDefinition, diagnostics);
    if (acyclic)
    {
      CheckDependencyCycles(packageModelDefinition, diagnostics);
    }

    return diagnostics;
  }

  private static ConformanceDiagnostic Error(string id, string text) =>
    new(id, id + ": " + text);

  private static void CheckReferences(PackageModelDefinition packageModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Package package in packageModelDefinition.Packages)
    {
      if (package.Parent is not null && packageModelDefinition.FindPackage(package.Parent) is null)
      {
        diagnostics.Add(Error("PK001", $"Package '{package.Name}' names parent '{package.Parent}', which is not a declared package."));
      }
    }

    foreach (Dependency dependency in packageModelDefinition.Dependencies)
    {
      RequirePackage(packageModelDefinition, diagnostics, dependency.Client, $"Dependency '{dependency.Client}' to '{dependency.Supplier}'");
      RequirePackage(packageModelDefinition, diagnostics, dependency.Supplier, $"Dependency '{dependency.Client}' to '{dependency.Supplier}'");
    }

    foreach (PackageImport packageImport in packageModelDefinition.Imports)
    {
      RequirePackage(packageModelDefinition, diagnostics, packageImport.ImportingPackage, $"Package import '{packageImport.ImportingPackage}' of '{packageImport.ImportedPackage}'");
      RequirePackage(packageModelDefinition, diagnostics, packageImport.ImportedPackage, $"Package import '{packageImport.ImportingPackage}' of '{packageImport.ImportedPackage}'");
    }

    foreach (PackageMerge packageMerge in packageModelDefinition.Merges)
    {
      RequirePackage(packageModelDefinition, diagnostics, packageMerge.ReceivingPackage, $"Package merge of '{packageMerge.MergedPackage}' into '{packageMerge.ReceivingPackage}'");
      RequirePackage(packageModelDefinition, diagnostics, packageMerge.MergedPackage, $"Package merge of '{packageMerge.MergedPackage}' into '{packageMerge.ReceivingPackage}'");
    }

    foreach (string parent in packageModelDefinition.IsolatedParents)
    {
      if (packageModelDefinition.FindPackage(parent) is null)
      {
        diagnostics.Add(Error("PK001", $"IsolateChildren names '{parent}', which is not a declared package."));
      }
    }
  }

  private static void RequirePackage(PackageModelDefinition packageModelDefinition, List<ConformanceDiagnostic> diagnostics, string name, string relationship)
  {
    if (packageModelDefinition.FindPackage(name) is null)
    {
      diagnostics.Add(Error("PK001", $"{relationship} names '{name}', which is not a declared package."));
    }
  }

  private static bool CheckNesting(PackageModelDefinition packageModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    int before = diagnostics.Count;
    foreach (Package startPackage in packageModelDefinition.Packages)
    {
      List<string> path = [startPackage.Name];
      HashSet<string> seen = new(StringComparer.Ordinal) { startPackage.Name };
      Package? currentPackage = startPackage;
      while (currentPackage?.Parent is not null)
      {
        Package? parentPackage = packageModelDefinition.FindPackage(currentPackage.Parent);
        if (parentPackage is null)
        {
          break;
        }

        path.Add(parentPackage.Name);
        if (!seen.Add(parentPackage.Name))
        {
          diagnostics.Add(Error("PK002", $"Package nesting is cyclic: {string.Join(" -> ", path)}."));
          break;
        }

        currentPackage = parentPackage;
      }
    }

    return diagnostics.Count == before;
  }

  private static void CheckBoundNames(PackageModelDefinition packageModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    Dictionary<string, string> owners = new(StringComparer.Ordinal);
    foreach (Package package in packageModelDefinition.Packages)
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

  private static void CheckSelfRelationships(PackageModelDefinition packageModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Dependency dependency in packageModelDefinition.Dependencies)
    {
      if (dependency.Client == dependency.Supplier)
      {
        diagnostics.Add(Error("PK004", $"Dependency '{dependency.Client}' to '{dependency.Supplier}' names its own package."));
      }
    }

    foreach (PackageImport packageImport in packageModelDefinition.Imports)
    {
      if (packageImport.ImportingPackage == packageImport.ImportedPackage)
      {
        diagnostics.Add(Error("PK004", $"Package import '{packageImport.ImportingPackage}' of '{packageImport.ImportedPackage}' names its own package."));
      }
    }

    foreach (PackageMerge packageMerge in packageModelDefinition.Merges)
    {
      if (packageMerge.ReceivingPackage == packageMerge.MergedPackage)
      {
        diagnostics.Add(Error("PK004", $"Package merge of '{packageMerge.MergedPackage}' into '{packageMerge.ReceivingPackage}' names its own package."));
      }
    }
  }

  private static void CheckDependencyCycles(PackageModelDefinition packageModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    List<(string From, string To)> edges = [];
    List<(string From, string To)> unmarked = [];
    Dictionary<string, Package> byName = new(StringComparer.Ordinal);
    foreach (Package package in packageModelDefinition.Packages)
    {
      byName.Add(package.Name, package);
    }

    foreach (Package package in packageModelDefinition.Packages)
    {
      foreach ((string target, bool allowCycle) in PackageConformance.AllowedTargets(packageModelDefinition, byName, package))
      {
        AddAllowanceEdge(packageModelDefinition, edges, unmarked, package.Name, target, allowCycle);
      }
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
    PackageModelDefinition packageModelDefinition,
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

    if (packageModelDefinition.FindPackage(from) is null || packageModelDefinition.FindPackage(to) is null)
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
