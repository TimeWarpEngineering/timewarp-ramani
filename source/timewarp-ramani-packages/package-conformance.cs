#region Purpose
// Judges package references and observed bound-name edges against the dependencies a package model allows.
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
// AllowedTargets excludes inherited allowances that cross an isolated boundary (PK012) and
// keeps direct declarations. PK005 builds its cycle graph from the same allow set.
// A SourcePackage edge conforms only when a merge makes one package claim both names. A Depends
// or Import does not allow it, and the allowance is not inherited.
// A name no package declares is unclaimed. An edge with an unclaimed end has no package pair, so
// it is listed there and not as a violation.
// PK010: the allow-list omits the edge. PK011: a SourcePackage edge has no merge. PK012: isolation.
//
// AllowsReference:
// Checks UML package names without requiring bound names. Equal names need no declaration.
//
// Check:
// Checks observed against the dependencies definition allows.
#endregion

namespace TimeWarp.Ramani.Packages;

public static class PackageConformance
{
  public static bool AllowsReference(PackageModelDefinition packageModelDefinition, string fromPackage, string toPackage)
  {
    ArgumentNullException.ThrowIfNull(packageModelDefinition);
    ArgumentException.ThrowIfNullOrEmpty(fromPackage);
    ArgumentException.ThrowIfNullOrEmpty(toPackage);

    if (fromPackage == toPackage)
    {
      return true;
    }

    Dictionary<string, Package> byName = new(StringComparer.Ordinal);
    foreach (Package package in packageModelDefinition.Packages)
    {
      byName.Add(package.Name, package);
    }

    return byName.TryGetValue(fromPackage, out Package? clientPackage)
      && byName.TryGetValue(toPackage, out Package? supplierPackage)
      && IsAllowed(packageModelDefinition, byName, clientPackage, supplierPackage);
  }

  public static PackageConformanceResult Check(PackageModelDefinition packageModelDefinition, IReadOnlyList<ObservedDependency> observed)
  {
    ArgumentNullException.ThrowIfNull(packageModelDefinition);
    ArgumentNullException.ThrowIfNull(observed);

    Dictionary<string, Package> byName = new(StringComparer.Ordinal);
    Dictionary<string, Package> declaredByBoundName = new(StringComparer.Ordinal);
    foreach (Package package in packageModelDefinition.Packages)
    {
      byName.Add(package.Name, package);
      if (package.BoundName is not null)
      {
        declaredByBoundName.Add(package.BoundName, package);
      }
    }

    Dictionary<string, HashSet<string>> claimants = Claimants(packageModelDefinition, declaredByBoundName);
    List<PackageViolation> violations = [];
    List<string> unclaimedNames = [];
    HashSet<string> seenUnclaimed = new(StringComparer.Ordinal);

    foreach (ObservedDependency edgeObservedDependency in observed)
    {
      if (string.IsNullOrEmpty(edgeObservedDependency.From) || string.IsNullOrEmpty(edgeObservedDependency.To))
      {
        throw new ArgumentException("An observed dependency names an empty bound name.", nameof(observed));
      }

      bool fromKnown = declaredByBoundName.ContainsKey(edgeObservedDependency.From);
      bool toKnown = declaredByBoundName.ContainsKey(edgeObservedDependency.To);
      if (!fromKnown)
      {
        AddUnclaimed(unclaimedNames, seenUnclaimed, edgeObservedDependency.From);
      }

      if (!toKnown && edgeObservedDependency.To != edgeObservedDependency.From)
      {
        AddUnclaimed(unclaimedNames, seenUnclaimed, edgeObservedDependency.To);
      }

      if (!fromKnown || !toKnown)
      {
        continue;
      }

      Package fromPackage = declaredByBoundName[edgeObservedDependency.From];
      Package toPackage = declaredByBoundName[edgeObservedDependency.To];
      if (ShareClaim(claimants, edgeObservedDependency.From, edgeObservedDependency.To))
      {
        continue;
      }

      if (edgeObservedDependency.ObservedDependencyKind == ObservedDependencyKind.SourcePackage)
      {
        violations.Add(Refuse(fromPackage, toPackage, edgeObservedDependency, "PK011", $"SourcePackage edge '{fromPackage.Name}' to '{toPackage.Name}' ({edgeObservedDependency.From} -> {edgeObservedDependency.To}) has no package merge."));
        continue;
      }

      string? isolatedParent = IsolatedBoundary(packageModelDefinition, byName, fromPackage, toPackage);
      if (isolatedParent is not null && !HasExplicitAllowance(packageModelDefinition, fromPackage.Name, toPackage.Name))
      {
        violations.Add(Refuse(fromPackage, toPackage, edgeObservedDependency, "PK012", $"Package '{fromPackage.Name}' must not depend on '{toPackage.Name}' ({edgeObservedDependency.From} -> {edgeObservedDependency.To}). The children of '{isolatedParent}' are isolated."));
        continue;
      }

      if (!IsAllowed(packageModelDefinition, byName, fromPackage, toPackage))
      {
        violations.Add(Refuse(fromPackage, toPackage, edgeObservedDependency, "PK010", $"Package '{fromPackage.Name}' is not allowed to depend on '{toPackage.Name}' ({edgeObservedDependency.From} -> {edgeObservedDependency.To})."));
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

  private static PackageViolation Refuse(Package fromPackage, Package toPackage, ObservedDependency observedDependency, string ruleId, string text) =>
    new(fromPackage.Name, toPackage.Name, ruleId, ruleId + ": " + text, observedDependency);

  private static Dictionary<string, HashSet<string>> Claimants
  (
    PackageModelDefinition packageModelDefinition,
    Dictionary<string, Package> declaredByBoundName
  )
  {
    Dictionary<string, HashSet<string>> claimants = new(StringComparer.Ordinal);
    foreach ((string boundName, Package ownerPackage) in declaredByBoundName)
    {
      HashSet<string> names = new(StringComparer.Ordinal) { ownerPackage.Name };
      AddReceivers(ownerPackage.Name, packageModelDefinition.Merges, names);
      claimants.Add(boundName, names);
    }

    return claimants;
  }

  private static void AddReceivers(string mergedName, IReadOnlyList<PackageMerge> merges, HashSet<string> receivers)
  {
    foreach (PackageMerge packageMerge in merges)
    {
      if (packageMerge.MergedPackage != mergedName)
      {
        continue;
      }

      if (receivers.Add(packageMerge.ReceivingPackage))
      {
        AddReceivers(packageMerge.ReceivingPackage, merges, receivers);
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

  private static bool HasExplicitAllowance(PackageModelDefinition packageModelDefinition, string fromPackage, string toPackage)
  {
    foreach (Dependency dependency in packageModelDefinition.Dependencies)
    {
      if (dependency.Client == fromPackage && dependency.Supplier == toPackage)
      {
        return true;
      }
    }

    foreach (PackageImport packageImport in packageModelDefinition.Imports)
    {
      if (packageImport.ImportingPackage == fromPackage && packageImport.ImportedPackage == toPackage)
      {
        return true;
      }
    }

    foreach (PackageMerge packageMerge in packageModelDefinition.Merges)
    {
      if (packageMerge.ReceivingPackage == fromPackage && packageMerge.MergedPackage == toPackage)
      {
        return true;
      }
    }

    return false;
  }

  private static string? IsolatedBoundary
  (
    PackageModelDefinition packageModelDefinition,
    Dictionary<string, Package> byName,
    Package fromPackage,
    Package toPackage
  )
  {
    foreach (string parent in packageModelDefinition.IsolatedParents)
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
    Package currentPackage = package;
    while (true)
    {
      if (currentPackage.Parent == isolatedParent)
      {
        return currentPackage.Name;
      }

      if (currentPackage.Parent is null || !byName.TryGetValue(currentPackage.Parent, out Package? parentPackage))
      {
        return null;
      }

      currentPackage = parentPackage;
    }
  }

  private static bool IsAllowed
  (
    PackageModelDefinition packageModelDefinition,
    Dictionary<string, Package> byName,
    Package fromPackage,
    Package toPackage
  )
  {
    if (fromPackage.Name == toPackage.Name)
    {
      return true;
    }

    foreach ((string target, _) in AllowedTargets(packageModelDefinition, byName, fromPackage))
    {
      if (target == toPackage.Name)
      {
        return true;
      }
    }

    return false;
  }

  internal static IEnumerable<(string Target, bool AllowCycle)> AllowedTargets
  (
    PackageModelDefinition packageModelDefinition,
    Dictionary<string, Package> byName,
    Package package
  )
  {
    Package clientPackage = package;
    bool CanInherit(string target) =>
      package == clientPackage || !byName.TryGetValue(target, out Package? targetPackage)
      || IsolatedBoundary(packageModelDefinition, byName, clientPackage, targetPackage) is null;

    while (true)
    {
      foreach (PackageImport packageImport in packageModelDefinition.Imports)
      {
        if (packageImport.ImportingPackage == package.Name && CanInherit(packageImport.ImportedPackage))
        {
          yield return (packageImport.ImportedPackage, false);
        }
      }

      foreach (PackageMerge packageMerge in packageModelDefinition.Merges)
      {
        if (packageMerge.ReceivingPackage == package.Name && CanInherit(packageMerge.MergedPackage))
        {
          yield return (packageMerge.MergedPackage, false);
        }
      }

      bool declaresDependency = false;
      foreach (Dependency dependency in packageModelDefinition.Dependencies)
      {
        if (dependency.Client == package.Name)
        {
          declaresDependency = true;
          if (CanInherit(dependency.Supplier))
          {
            yield return (dependency.Supplier, dependency.AllowCycle);
          }
        }
      }

      if (declaresDependency || package.Parent is null || !byName.TryGetValue(package.Parent, out Package? parentPackage))
      {
        yield break;
      }

      package = parentPackage;
    }
  }
}
