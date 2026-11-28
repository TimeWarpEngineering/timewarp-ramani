#region Purpose
// PackageConformance.Check: inheritance, transitivity, supplier nesting, isolation, merge, and unclaimed names.
#endregion

using TimeWarp.Ramani.Packages;

namespace TimeWarp.Ramani.Packages.Tests;

[TestTag("Conformance")]
public class Check_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Check_Given_>();

  public static async Task ChildWithoutDependencies_Should_InheritTheParentAllowances()
  {
    PackageModelDefinition definition = PackageModel.Named("m")
      .Package("Parent").BoundTo("Parent").Done()
      .Package("Child").In("Parent").BoundTo("Child").Done()
      .Package("Domain").BoundTo("Domain").Done()
      .Depends("Parent", "Domain")
      .Build();

    PackageConformance.Check(definition, [new ObservedDependency("Child", "Domain")]).IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task ChildThatDeclaresADependency_Should_NotInherit()
  {
    PackageModelDefinition definition = PackageModel.Named("m")
      .Package("Parent").BoundTo("Parent").Done()
      .Package("Child").In("Parent").BoundTo("Child").Done()
      .Package("Domain").BoundTo("Domain").Done()
      .Package("Other").BoundTo("Other").Done()
      .Depends("Parent", "Domain")
      .Depends("Parent", "Other")
      .Depends("Child", "Domain")
      .Build();

    PackageConformanceResult result = PackageConformance.Check
    (
      definition,
      [new ObservedDependency("Child", "Domain"), new ObservedDependency("Child", "Other")]
    );

    result.UnclaimedNames.ShouldBeEmpty();
    result.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK010");
    result.Violations[0].FromPackage.ShouldBe("Child");
    result.Violations[0].ToPackage.ShouldBe("Other");
    await Task.CompletedTask;
  }

  public static async Task Dependency_Should_NotBeTransitive()
  {
    PackageModelDefinition definition = PackageModel.Named("m")
      .Package("A").BoundTo("A").Done()
      .Package("B").BoundTo("B").Done()
      .Package("C").BoundTo("C").Done()
      .Depends("A", "B")
      .Depends("B", "C")
      .Build();

    PackageConformanceResult result = PackageConformance.Check
    (
      definition,
      [new ObservedDependency("A", "B"), new ObservedDependency("B", "C"), new ObservedDependency("A", "C")]
    );

    result.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK010");
    result.Violations[0].FromPackage.ShouldBe("A");
    result.Violations[0].ToPackage.ShouldBe("C");
    await Task.CompletedTask;
  }

  public static async Task DependsOnAPackage_Should_NotCoverItsNestedPackages()
  {
    PackageModelDefinition definition = PackageModel.Named("m")
      .Package("Client").BoundTo("App.Client").Done()
      .Package("Application").BoundTo("App.Application").Done()
      .Package("Commands").In("Application").BoundTo("App.Application.Commands").Done()
      .Depends("Client", "Application")
      .Build();

    PackageConformance.Check(definition, [new ObservedDependency("App.Client", "App.Application")]).IsConforming.ShouldBeTrue();

    PackageConformanceResult nested = PackageConformance.Check
    (
      definition,
      [new ObservedDependency("App.Client", "App.Application.Commands")]
    );
    nested.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK010");
    nested.Violations[0].FromPackage.ShouldBe("Client");
    nested.Violations[0].ToPackage.ShouldBe("Commands");
    await Task.CompletedTask;
  }

  public static async Task PublicImport_Should_NotAllowAFurtherPackage()
  {
    PackageModelDefinition definition = PackageModel.Named("m")
      .Package("A").BoundTo("A").Done()
      .Package("B").BoundTo("B").Done()
      .Package("C").BoundTo("C").Done()
      .Import("A", "B")
      .Depends("C", "A")
      .Build();

    PackageConformanceResult result = PackageConformance.Check
    (
      definition,
      [new ObservedDependency("A", "B"), new ObservedDependency("C", "B")]
    );

    result.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK010");
    result.Violations[0].FromPackage.ShouldBe("C");
    result.Violations[0].ToPackage.ShouldBe("B");
    await Task.CompletedTask;
  }

  public static async Task EdgeInsideOnePackage_Should_BeAllowed()
  {
    PackageModelDefinition definition = PackageModel.Named("m").Package("A").BoundTo("A").Done().Build();

    PackageConformance.Check(definition, [new ObservedDependency("A", "A")]).IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task UnclaimedName_Should_BeListedOnce()
  {
    PackageModelDefinition definition = SampleModel.Pair().Build();
    PackageConformanceResult result = PackageConformance.Check
    (
      definition,
      [
        new ObservedDependency("Unknown", "A"),
        new ObservedDependency("Unknown", "B"),
        new ObservedDependency("Missing", "A"),
      ]
    );

    result.Violations.ShouldBeEmpty();
    result.UnclaimedNames.ShouldBe(["Unknown", "Missing"]);
    await Task.CompletedTask;
  }

  public static async Task Merge_Should_LetTheReceiverDependOnTheMergedPackage()
  {
    PackageModelDefinition definition = PackageModel.Named("m")
      .Package("Host").BoundTo("App.Host").Done()
      .Package("DevCli").BoundTo("App.DevCli").Done()
      .Merge("Host", "DevCli")
      .Build();

    PackageConformanceResult result = PackageConformance.Check
    (
      definition,
      [
        new ObservedDependency("App.Host", "App.DevCli"),
        new ObservedDependency("App.Host", "App.DevCli", ObservedDependencyKind.SourcePackage),
      ]
    );

    result.IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task TransitiveMerge_Should_ClaimTheMergedBoundName()
  {
    PackageModelDefinition definition = PackageModel.Named("m")
      .Package("Host").BoundTo("App.Host").Done()
      .Package("Mid").BoundTo("App.Mid").Done()
      .Package("DevCli").BoundTo("App.DevCli").Done()
      .Merge("Host", "Mid")
      .Merge("Mid", "DevCli")
      .Build();

    PackageConformance.Check
    (
      definition,
      [new ObservedDependency("App.Host", "App.DevCli", ObservedDependencyKind.SourcePackage)]
    ).IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task SourcePackageWithoutAMerge_Should_FailPk011()
  {
    PackageModelDefinition definition = PackageModel.Named("m")
      .Package("Host").BoundTo("App.Host").Done()
      .Package("DevCli").BoundTo("App.DevCli").Done()
      .Depends("Host", "DevCli")
      .Build();

    PackageConformanceResult reference = PackageConformance.Check
    (
      definition,
      [new ObservedDependency("App.Host", "App.DevCli")]
    );
    reference.IsConforming.ShouldBeTrue();

    PackageConformanceResult source = PackageConformance.Check
    (
      definition,
      [new ObservedDependency("App.Host", "App.DevCli", ObservedDependencyKind.SourcePackage)]
    );
    source.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK011");
    source.Violations[0].FromPackage.ShouldBe("Host");
    source.Violations[0].ToPackage.ShouldBe("DevCli");
    await Task.CompletedTask;
  }

  public static async Task Child_Should_NotInheritASourcePackageMerge()
  {
    PackageModelDefinition definition = PackageModel.Named("m")
      .Package("Parent").BoundTo("Parent").Done()
      .Package("Child").In("Parent").BoundTo("Child").Done()
      .Package("DevCli").BoundTo("DevCli").Done()
      .Merge("Parent", "DevCli")
      .Build();

    PackageConformance.Check(definition, [new ObservedDependency("Child", "DevCli")]).IsConforming.ShouldBeTrue();
    PackageConformanceResult source = PackageConformance.Check
    (
      definition,
      [new ObservedDependency("Child", "DevCli", ObservedDependencyKind.SourcePackage)]
    );
    source.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK011");
    await Task.CompletedTask;
  }

  public static async Task Isolation_Should_RefuseASiblingEdgeInheritanceWouldAllow()
  {
    PackageModelDefinition isolated = Slices(isolate: true);
    PackageConformanceResult refused = PackageConformance.Check(isolated, [new ObservedDependency("Orders", "Billing")]);
    refused.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK012");
    refused.Violations[0].Message.ShouldContain("children of 'Features'");

    PackageModelDefinition open = Slices(isolate: false);
    PackageConformance.Check(open, [new ObservedDependency("Orders", "Billing")]).IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task ExplicitDependency_Should_ExceptASiblingFromIsolation()
  {
    PackageModelDefinition definition = PackageModel.Named("m")
      .Package("Features").Done()
      .Package("Orders").In("Features").BoundTo("Orders").Done()
      .Package("Billing").In("Features").BoundTo("Billing").Done()
      .Depends("Features", "Orders")
      .Depends("Features", "Billing")
      .Depends("Orders", "Billing")
      .IsolateChildren("Features")
      .Build();

    PackageConformance.Check(definition, [new ObservedDependency("Orders", "Billing")]).IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task NestedPackagesUnderDifferentChildren_Should_FailPk012()
  {
    PackageModelDefinition definition = PackageModel.Named("m")
      .Package("Features").Done()
      .Package("Orders").In("Features").BoundTo("Orders").Done()
      .Package("OrdersCore").In("Orders").BoundTo("OrdersCore").Done()
      .Package("Billing").In("Features").BoundTo("Billing").Done()
      .Depends("Features", "Billing")
      .IsolateChildren("Features")
      .Build();

    PackageConformanceResult result = PackageConformance.Check(definition, [new ObservedDependency("OrdersCore", "Billing")]);
    result.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK012");
    result.Violations[0].FromPackage.ShouldBe("OrdersCore");
    result.Violations[0].ToPackage.ShouldBe("Billing");
    await Task.CompletedTask;
  }

  private static PackageModelDefinition Slices(bool isolate)
  {
    PackageModelBuilder builder = PackageModel.Named("m")
      .Package("Features").Done()
      .Package("Orders").In("Features").BoundTo("Orders").Done()
      .Package("Billing").In("Features").BoundTo("Billing").Done()
      .Depends("Features", "Orders")
      .Depends("Features", "Billing");
    if (isolate)
    {
      builder.IsolateChildren("Features");
    }

    return builder.Build();
  }
}
