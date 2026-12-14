#region Purpose
// RamaniPackageDiagram maps a package model to Pele's PackageDiagram and renders it as SVG.
#endregion
#region Design
// The mapping is checked on the PackageDiagram model (ids, parents, stereotypes, edge kinds and statuses), and
// Render is checked on the SVG for the class names Pele puts on nodes and edges. The layered application is
// the model the package DSL was written for, so it is the main fixture.
#endregion

using TimeWarp.Pele;
using TimeWarp.Pele.Diagrams.Package;
using TimeWarp.Ramani.Packages;
using TimeWarp.Ramani.Packages.Examples;
using TimeWarp.Ramani.Packages.Pele;
using TimeWarp.Ramani.Packages.Uml;

namespace TimeWarp.Ramani.Packages.Tests;

[TestTag("Pele")]
public class RamaniPackageDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RamaniPackageDiagram_Given_>();

  public static async Task LayeredApplication_Should_MapPackagesWithTheirParents()
  {
    PackageDiagram packageDiagram = RamaniPackageDiagram.ToPackageDiagram(LayeredApplication.Definition());

    packageDiagram.Title.ShouldBe("layered-application");
    packageDiagram.Direction.ShouldBe("TB");
    packageDiagram.Packages.Select(static packageNode => packageNode.Id).ShouldBe(["Domain", "Application", "Infrastructure", "Features", "Orders", "Billing", "Shipping"]);
    packageDiagram.Packages.Single(static packageNode => packageNode.Id == "Orders").ParentId.ShouldBe("Features");
    packageDiagram.Packages.Single(static packageNode => packageNode.Id == "Domain").ParentId.ShouldBeNull();
    packageDiagram.Packages.Single(static packageNode => packageNode.Id == "Orders").Label.ShouldBe("Orders");
    await Task.CompletedTask;
  }

  public static async Task IsolatedParent_Should_CarryTheIsolatedStereotype()
  {
    PackageDiagram packageDiagram = RamaniPackageDiagram.ToPackageDiagram(LayeredApplication.Definition());

    packageDiagram.Packages.Single(static packageNode => packageNode.Id == "Features").Stereotype.ShouldBe("isolated");
    packageDiagram.Packages.Single(static packageNode => packageNode.Id == "Domain").Stereotype.ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task StereotypeOption_Should_AddAndReplaceStereotypes()
  {
    PackageDiagramOptions packageDiagramOptions = new()
    {
      Stereotypes = new Dictionary<string, string> { ["Domain"] = "layer", ["Features"] = "" },
    };

    PackageDiagram packageDiagram = RamaniPackageDiagram.ToPackageDiagram(LayeredApplication.Definition(), packageDiagramOptions);

    packageDiagram.Packages.Single(static packageNode => packageNode.Id == "Domain").Stereotype.ShouldBe("layer");
    packageDiagram.Packages.Single(static packageNode => packageNode.Id == "Features").Stereotype.ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task Relationships_Should_MapToTheirEdgeKinds()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("kinds")
      .Package("A").Done()
      .Package("B").Done()
      .Package("C").Done()
      .Package("D").Done()
      .Depends("A", "B", allowCycle: true)
      .Depends("B", "A", allowCycle: true)
      .Import("A", "C")
      .Import("B", "C", PackageImportVisibility.Private)
      .Merge("D", "C")
      .Build();

    PackageDiagram packageDiagram = RamaniPackageDiagram.ToPackageDiagram(packageModelDefinition, new PackageDiagramOptions { ShowTitle = false, Direction = "LR" });

    packageDiagram.Title.ShouldBeNull();
    packageDiagram.Direction.ShouldBe("LR");
    packageDiagram.Edges.Count.ShouldBe(5);
    packageDiagram.Edges[0].ShouldSatisfyAllConditions
    (
      static packageEdge => packageEdge.FromId.ShouldBe("A"),
      static packageEdge => packageEdge.ToId.ShouldBe("B"),
      static packageEdge => packageEdge.PackageEdgeKind.ShouldBe(PackageEdgeKind.Dependency),
      static packageEdge => packageEdge.Label.ShouldBe("cycle allowed")
    );
    packageDiagram.Edges[2].PackageEdgeKind.ShouldBe(PackageEdgeKind.Import);
    packageDiagram.Edges[3].PackageEdgeKind.ShouldBe(PackageEdgeKind.Access);
    packageDiagram.Edges[4].ShouldSatisfyAllConditions
    (
      static packageEdge => packageEdge.FromId.ShouldBe("D"),
      static packageEdge => packageEdge.ToId.ShouldBe("C"),
      static packageEdge => packageEdge.PackageEdgeKind.ShouldBe(PackageEdgeKind.Merge)
    );
    packageDiagram.Edges.ShouldAllBe(static packageEdge => packageEdge.PackageEdgeStatus == PackageEdgeStatus.Allowed);
    await Task.CompletedTask;
  }

  public static async Task Observed_Should_MarkViolationsAndConformingEdges()
  {
    PackageDiagram packageDiagram = RamaniPackageDiagram.ToPackageDiagram(LayeredApplication.Definition(), LayeredApplication.Violating());

    PackageEdge[] overlay = [.. packageDiagram.Edges.Where(static packageEdge => packageEdge.PackageEdgeStatus != PackageEdgeStatus.Allowed)];
    overlay.Select(static packageEdge => packageEdge.FromId + "->" + packageEdge.ToId).ShouldBe(["Orders->Billing", "Domain->Infrastructure", "Orders->Infrastructure"]);
    overlay.ShouldAllBe(static packageEdge => packageEdge.PackageEdgeStatus == PackageEdgeStatus.Violation);

    PackageDiagram conformingPackageDiagram = RamaniPackageDiagram.ToPackageDiagram(LayeredApplication.Definition(), LayeredApplication.Conforming());
    PackageEdge[] observed = [.. conformingPackageDiagram.Edges.Where(static packageEdge => packageEdge.PackageEdgeStatus != PackageEdgeStatus.Allowed)];
    observed.Length.ShouldBe(7);
    observed.ShouldAllBe(static packageEdge => packageEdge.PackageEdgeStatus == PackageEdgeStatus.Observed);
    await Task.CompletedTask;
  }

  public static async Task Render_Should_DrawTheSvg()
  {
    RenderResult renderResult = RamaniPackageDiagram.Render(LayeredApplication.Definition());

    renderResult.Svg.ShouldContain("<svg");
    renderResult.Svg.ShouldContain("layered-application");
    renderResult.Svg.ShouldContain(">Domain<");
    renderResult.Svg.ShouldContain(">Features<");
    renderResult.Svg.ShouldContain("«isolated»");
    renderResult.Svg.ShouldContain("pele-edge-allowed");
    renderResult.Svg.ShouldContain(RamaniPackageDiagram.FontFamily);
    renderResult.Width.ShouldBeGreaterThan(0);
    renderResult.Height.ShouldBeGreaterThan(0);

    RenderResult overlayRenderResult = RamaniPackageDiagram.Render(LayeredApplication.Definition(), LayeredApplication.Violating());
    overlayRenderResult.Svg.ShouldContain("pele-edge-violation");
    await Task.CompletedTask;
  }

  public static async Task RenderOptions_Should_KeepTheFontPinWhenAnotherOptionIsSet()
  {
    RenderOptions pinnedRenderOptions = RamaniPackageDiagram.PinFont(new RenderOptions { FontSize = 20 });
    pinnedRenderOptions.FontFamily.ShouldBe(RamaniPackageDiagram.FontFamily);
    pinnedRenderOptions.FontSize.ShouldBe(20);
    RamaniPackageDiagram.PinFont(new RenderOptions { FontFamily = "serif" }).FontFamily.ShouldBe("serif");
    await Task.CompletedTask;
  }

  public static async Task OutputLimit_Should_ThrowPeleException()
  {
    Should.Throw<PeleException>(() => RamaniPackageDiagram.Render(LayeredApplication.Definition(), renderOptions: new RenderOptions { OutputLimit = 10 }));
    await Task.CompletedTask;
  }
}
