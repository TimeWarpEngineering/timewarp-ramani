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

  public PackageDiagram Write(PackageDiagramOptions packageDiagramOptions)
  {
    PackageDiagram packageDiagram = new();
    if (packageDiagramOptions.Direction.Length > 0)
    {
      packageDiagram.Direction = Enum.Parse<TimeWarp.Pele.Direction>(packageDiagramOptions.Direction, ignoreCase: true);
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
}
