#region Purpose
// Fills a Pele PackageDiagram from a built package model, so PeleRenderer.RenderPackage draws it.
#endregion
#region Design
// The definition is mapped onto Pele's model. Mermaid text is not an intermediate: Pele has no package
// diagram text.
// - A package is a node. The id and the label are the package name (the builder only takes C# identifiers),
//   the parent is the In(...) parent. Pele draws a package with children as a group with its name in the tab.
// - A parent named by IsolateChildren gets the stereotype «isolated», so the drawing shows that its children
//   may not depend on each other. PackageDiagramOptions.Stereotypes adds or replaces stereotypes by name.
// - Depends is a dependency edge from the client to the supplier. AllowCycle labels it "cycle allowed".
// - Import is a public import («import») or, when its visibility is Private, an access («access»): UML 2.5.1
//   12.4.4 draws a private package import with the keyword access.
// - Merge runs from the receiving package to the merged package, the direction Pele expects.
// - Every declared edge has status Allowed: the model lists what is allowed.
// - The observed overlay maps each observed edge's bound names to packages. An edge between two claimed
//   packages is Observed, or Violation when PackageConformance refuses it. An edge inside one package, or with
//   an end no package claims, has no package pair to draw and is left out. Each pair is drawn once.
#endregion

namespace TimeWarp.Ramani.Packages.Pele;

internal sealed class PackageDiagramWriter
{
  internal const string IsolatedStereotype = "isolated";
  internal const string CycleAllowedLabel = "cycle allowed";

  private readonly PackageModelDefinition PackageModelDefinition;

  public PackageDiagramWriter(PackageModelDefinition packageModelDefinition)
  {
    PackageModelDefinition = packageModelDefinition;
  }

  public PackageDiagram Write(PackageDiagramOptions packageDiagramOptions, IReadOnlyList<ObservedDependency>? observed)
  {
    PackageDiagram packageDiagram = new();
    if (packageDiagramOptions.Direction.Length > 0)
    {
      packageDiagram.Direction = packageDiagramOptions.Direction;
    }

    if (packageDiagramOptions.ShowTitle)
    {
      packageDiagram.Title = packageDiagramOptions.Title ?? PackageModelDefinition.Name;
    }

    HashSet<string> isolated = new(PackageModelDefinition.IsolatedParents, StringComparer.Ordinal);
    foreach (Package package in PackageModelDefinition.Packages)
    {
      packageDiagram.Packages.Add(new PackageNode
      {
        Id = package.Name,
        Label = package.Name,
        ParentId = package.Parent,
        Stereotype = Stereotype(package.Name, isolated, packageDiagramOptions),
      });
    }

    foreach (Dependency dependency in PackageModelDefinition.Dependencies)
    {
      packageDiagram.Edges.Add(new PackageEdge
      {
        FromId = dependency.Client,
        ToId = dependency.Supplier,
        PackageEdgeKind = PackageEdgeKind.Dependency,
        Label = dependency.AllowCycle ? CycleAllowedLabel : null,
      });
    }

    foreach (PackageImport packageImport in PackageModelDefinition.Imports)
    {
      packageDiagram.Edges.Add(new PackageEdge
      {
        FromId = packageImport.ImportingPackage,
        ToId = packageImport.ImportedPackage,
        PackageEdgeKind = packageImport.PackageImportVisibility == PackageImportVisibility.Private ? PackageEdgeKind.Access : PackageEdgeKind.Import,
      });
    }

    foreach (PackageMerge packageMerge in PackageModelDefinition.Merges)
    {
      packageDiagram.Edges.Add(new PackageEdge
      {
        FromId = packageMerge.ReceivingPackage,
        ToId = packageMerge.MergedPackage,
        PackageEdgeKind = PackageEdgeKind.Merge,
      });
    }

    if (observed is not null)
    {
      AddObserved(packageDiagram, observed);
    }

    return packageDiagram;
  }

  private static string? Stereotype(string name, HashSet<string> isolated, PackageDiagramOptions packageDiagramOptions)
  {
    if (packageDiagramOptions.Stereotypes is not null && packageDiagramOptions.Stereotypes.TryGetValue(name, out string? stereotype))
    {
      return string.IsNullOrEmpty(stereotype) ? null : stereotype;
    }

    return isolated.Contains(name) ? IsolatedStereotype : null;
  }

  private void AddObserved(PackageDiagram packageDiagram, IReadOnlyList<ObservedDependency> observed)
  {
    PackageConformanceResult packageConformanceResult = PackageConformance.Check(PackageModelDefinition, observed);
    HashSet<string> refused = new(StringComparer.Ordinal);
    foreach (PackageViolation packageViolation in packageConformanceResult.Violations)
    {
      refused.Add(Key(packageViolation.FromPackage, packageViolation.ToPackage));
    }

    HashSet<string> drawn = new(StringComparer.Ordinal);
    foreach (ObservedDependency observedDependency in observed)
    {
      Package? fromPackage = PackageModelDefinition.FindPackageByBoundName(observedDependency.From);
      Package? toPackage = PackageModelDefinition.FindPackageByBoundName(observedDependency.To);
      if (fromPackage is null || toPackage is null || fromPackage.Name == toPackage.Name)
      {
        continue;
      }

      string key = Key(fromPackage.Name, toPackage.Name);
      if (!drawn.Add(key))
      {
        continue;
      }

      packageDiagram.Edges.Add(new PackageEdge
      {
        FromId = fromPackage.Name,
        ToId = toPackage.Name,
        PackageEdgeKind = PackageEdgeKind.Dependency,
        PackageEdgeStatus = refused.Contains(key) ? PackageEdgeStatus.Violation : PackageEdgeStatus.Observed,
      });
    }
  }

  private static string Key(string from, string to) => from + "\u001f" + to;
}
