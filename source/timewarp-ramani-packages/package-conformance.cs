#region Purpose
// Judges observed bound-name edges against the dependencies a package model allows.
#endregion
#region Design
// An edge is (from, to) bound names. The package that declares a name is its owner. A merge
// receiver also claims the merged package's bound names, transitively along merge edges, so an
// edge whose ends one package claims is inside that package and is allowed.
// A Reference edge is otherwise allowed when the owning package may depend on the other: by its
// own Depends, Import, or Merge, or, when it declares no Depends, by the allow set it inherits
// from its parent. The allow set names exact packages. It is not transitive through a supplier's
// own allowances, and it does not cover packages nested under the named supplier. Depends on
// Application does not allow an edge to Application.Commands.
// IsolateChildren refuses an edge between different children of that parent, and between packages
// nested under different children, unless the depending package itself declares a Depends, Import,
// or Merge to the other. That check runs before the allow-list, so the refusal names PK012.
// A SourcePackage edge conforms only when a merge makes one package claim both names. A Depends
// or Import does not allow it, and the allowance is not inherited.
// A name no package declares is unclaimed. An edge with an unclaimed end has no package pair, so
// it is listed there and not as a violation.
// PK010: the allow-list omits the edge. PK011: a SourcePackage edge has no merge. PK012: isolation.
#endregion

namespace TimeWarp.Ramani.Packages;

/// <summary>
/// Judges observed dependencies against a <see cref="PackageModelDefinition"/>.
/// </summary>
public static class PackageConformance
{
  /// <summary>
  /// Checks <paramref name="observed"/> against the dependencies <paramref name="definition"/> allows.
  /// </summary>
  /// <param name="definition">The built package model.</param>
  /// <param name="observed">The observed edges, each a pair of bound names.</param>
  /// <returns>The refused edges and the bound names no package claims.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> or <paramref name="observed"/> is null.</exception>
  /// <exception cref="ArgumentException">Thrown when an observed bound name is null or empty.</exception>
  public static PackageConformanceResult Check(PackageModelDefinition definition, IReadOnlyList<ObservedDependency> observed)
  {
    ArgumentNullException.ThrowIfNull(definition);
    ArgumentNullException.ThrowIfNull(observed);

    Dictionary<string, Package> byName = new(StringComparer.Ordinal);
    Dictionary<string, Package> declaredByBoundName = new(StringComparer.Ordinal);
    foreach (Package package in definition.Packages)
    {
      byName.Add(package.Name, package);
      if (package.BoundName is not null)
      {
        declaredByBoundName.Add(package.BoundName, package);
      }
    }

    Dictionary<string, HashSet<string>> claimants = Claimants(definition, declaredByBoundName);
    List<PackageViolation> violations = [];
    List<string> unclaimedNames = [];
    HashSet<string> seenUnclaimed = new(StringComparer.Ordinal);

    foreach (ObservedDependency edge in observed)
    {
      if (string.IsNullOrEmpty(edge.From) || string.IsNullOrEmpty(edge.To))
      {
        throw new ArgumentException("An observed dependency names an empty bound name.", nameof(observed));
      }

      bool fromKnown = declaredByBoundName.ContainsKey(edge.From);
      bool toKnown = declaredByBoundName.ContainsKey(edge.To);
      if (!fromKnown)
      {
        AddUnclaimed(unclaimedNames, seenUnclaimed, edge.From);
      }

      if (!toKnown && edge.To != edge.From)
      {
        AddUnclaimed(unclaimedNames, seenUnclaimed, edge.To);
      }

      if (!fromKnown || !toKnown)
      {
        continue;
      }

      Package fromPackage = declaredByBoundName[edge.From];
      Package toPackage = declaredByBoundName[edge.To];
      if (ShareClaim(claimants, edge.From, edge.To))
      {
        continue;
      }

      if (edge.Kind == ObservedDependencyKind.SourcePackage)
      {
        violations.Add(Refuse(fromPackage, toPackage, "PK011", $"SourcePackage edge '{fromPackage.Name}' to '{toPackage.Name}' ({edge.From} -> {edge.To}) has no package merge."));
        continue;
      }

      string? isolatedParent = IsolatedBoundary(definition, byName, fromPackage, toPackage);
      if (isolatedParent is not null && !HasExplicitAllowance(definition, fromPackage.Name, toPackage.Name))
      {
        violations.Add(Refuse(fromPackage, toPackage, "PK012", $"Package '{fromPackage.Name}' must not depend on '{toPackage.Name}' ({edge.From} -> {edge.To}). The children of '{isolatedParent}' are isolated."));
        continue;
      }

      if (!IsAllowed(definition, byName, fromPackage, toPackage))
      {
        violations.Add(Refuse(fromPackage, toPackage, "PK010", $"Package '{fromPackage.Name}' is not allowed to depend on '{toPackage.Name}' ({edge.From} -> {edge.To})."));
      }
    }

    return new PackageConformanceResult(violations, unclaimedNames);
  }

  private static void AddUnclaimed(List<string> unclaimedNames, HashSet<string> seenUnclaimed, string boundName)
  {
    if (seenUnclaimed.Add(boundName))
    {
      unclaimedNames.Add(boundName);
    }
  }

  private static PackageViolation Refuse(Package fromPackage, Package toPackage, string ruleId, string text) =>
    new(fromPackage.Name, toPackage.Name, ruleId, ruleId + ": " + text);

  private static Dictionary<string, HashSet<string>> Claimants
  (
    PackageModelDefinition definition,
    Dictionary<string, Package> declaredByBoundName
  )
  {
    Dictionary<string, HashSet<string>> claimants = new(StringComparer.Ordinal);
    foreach ((string boundName, Package owner) in declaredByBoundName)
    {
      HashSet<string> names = new(StringComparer.Ordinal) { owner.Name };
      AddReceivers(owner.Name, definition.Merges, names);
      claimants.Add(boundName, names);
    }

    return claimants;
  }

  private static void AddReceivers(string mergedName, IReadOnlyList<PackageMerge> merges, HashSet<string> receivers)
  {
    foreach (PackageMerge merge in merges)
    {
      if (merge.MergedPackage != mergedName)
      {
        continue;
      }

      if (receivers.Add(merge.ReceivingPackage))
      {
        AddReceivers(merge.ReceivingPackage, merges, receivers);
      }
    }
  }

  private static bool ShareClaim(Dictionary<string, HashSet<string>> claimants, string from, string to)
  {
    if (!claimants.TryGetValue(from, out HashSet<string>? fromClaims) || !claimants.TryGetValue(to, out HashSet<string>? toClaims))
    {
      return false;
    }

    foreach (string name in fromClaims)
    {
      if (toClaims.Contains(name))
      {
        return true;
      }
    }

    return false;
  }

  private static bool HasExplicitAllowance(PackageModelDefinition definition, string fromPackage, string toPackage)
  {
    foreach (Dependency dependency in definition.Dependencies)
    {
      if (dependency.Client == fromPackage && dependency.Supplier == toPackage)
      {
        return true;
      }
    }

    foreach (PackageImport import in definition.Imports)
    {
      if (import.ImportingPackage == fromPackage && import.ImportedPackage == toPackage)
      {
        return true;
      }
    }

    foreach (PackageMerge merge in definition.Merges)
    {
      if (merge.ReceivingPackage == fromPackage && merge.MergedPackage == toPackage)
      {
        return true;
      }
    }

    return false;
  }

  private static string? IsolatedBoundary
  (
    PackageModelDefinition definition,
    Dictionary<string, Package> byName,
    Package fromPackage,
    Package toPackage
  )
  {
    foreach (string parent in definition.IsolatedParents)
    {
      string? fromSlice = Slice(byName, fromPackage, parent);
      string? toSlice = Slice(byName, toPackage, parent);
      if (fromSlice is not null && toSlice is not null && fromSlice != toSlice)
      {
        return parent;
      }
    }

    return null;
  }

  private static string? Slice(Dictionary<string, Package> byName, Package package, string isolatedParent)
  {
    Package? current = package;
    HashSet<string> seen = new(StringComparer.Ordinal);
    while (current is not null && seen.Add(current.Name))
    {
      if (current.Parent == isolatedParent)
      {
        return current.Name;
      }

      if (current.Parent is null || !byName.TryGetValue(current.Parent, out Package? parent))
      {
        return null;
      }

      current = parent;
    }

    return null;
  }

  private static bool IsAllowed
  (
    PackageModelDefinition definition,
    Dictionary<string, Package> byName,
    Package fromPackage,
    Package toPackage
  )
  {
    if (fromPackage.Name == toPackage.Name)
    {
      return true;
    }

    HashSet<string> targets = AllowedTargets(definition, byName, fromPackage, new HashSet<string>(StringComparer.Ordinal));
    return targets.Contains(toPackage.Name);
  }

  private static HashSet<string> AllowedTargets
  (
    PackageModelDefinition definition,
    Dictionary<string, Package> byName,
    Package package,
    HashSet<string> visiting
  )
  {
    HashSet<string> targets = new(StringComparer.Ordinal);
    if (!visiting.Add(package.Name))
    {
      return targets;
    }

    foreach (PackageImport import in definition.Imports)
    {
      if (import.ImportingPackage == package.Name)
      {
        targets.Add(import.ImportedPackage);
      }
    }

    foreach (PackageMerge merge in definition.Merges)
    {
      if (merge.ReceivingPackage == package.Name)
      {
        targets.Add(merge.MergedPackage);
      }
    }

    bool declaresDependency = false;
    foreach (Dependency dependency in definition.Dependencies)
    {
      if (dependency.Client != package.Name)
      {
        continue;
      }

      declaresDependency = true;
      targets.Add(dependency.Supplier);
    }

    if (!declaresDependency && package.Parent is not null && byName.TryGetValue(package.Parent, out Package? parent))
    {
      foreach (string inherited in AllowedTargets(definition, byName, parent, visiting))
      {
        targets.Add(inherited);
      }
    }

    visiting.Remove(package.Name);
    return targets;
  }
}
