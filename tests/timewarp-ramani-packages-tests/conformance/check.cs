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
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Parent").BoundTo("Parent").Done()
      .Package("Child").In("Parent").BoundTo("Child").Done()
      .Package("Domain").BoundTo("Domain").Done()
      .Depends("Parent", "Domain")
      .Build();

    PackageConformance.Check(packageModelDefinition, [new ObservedDependency("Child", "Domain")]).IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task ChildThatDeclaresADependency_Should_NotInherit()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Parent").BoundTo("Parent").Done()
      .Package("Child").In("Parent").BoundTo("Child").Done()
      .Package("Domain").BoundTo("Domain").Done()
      .Package("Other").BoundTo("Other").Done()
      .Depends("Parent", "Domain")
      .Depends("Parent", "Other")
      .Depends("Child", "Domain")
      .Build();

    PackageConformanceResult packageConformanceResult = PackageConformance.Check
    (
      packageModelDefinition,
      [new ObservedDependency("Child", "Domain"), new ObservedDependency("Child", "Other")]
    );

    packageConformanceResult.UnclaimedNames.ShouldBeEmpty();
    packageConformanceResult.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK010");
    packageConformanceResult.Violations[0].FromPackage.ShouldBe("Child");
    packageConformanceResult.Violations[0].ToPackage.ShouldBe("Other");
    await Task.CompletedTask;
  }

  public static async Task Dependency_Should_NotBeTransitive()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("A").BoundTo("A").Done()
      .Package("B").BoundTo("B").Done()
      .Package("C").BoundTo("C").Done()
      .Depends("A", "B")
      .Depends("B", "C")
      .Build();

    PackageConformanceResult packageConformanceResult = PackageConformance.Check
    (
      packageModelDefinition,
      [new ObservedDependency("A", "B"), new ObservedDependency("B", "C"), new ObservedDependency("A", "C")]
    );

    packageConformanceResult.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK010");
    packageConformanceResult.Violations[0].FromPackage.ShouldBe("A");
    packageConformanceResult.Violations[0].ToPackage.ShouldBe("C");
    await Task.CompletedTask;
  }

  public static async Task DependsOnAPackage_Should_NotCoverItsNestedPackages()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Client").BoundTo("App.Client").Done()
      .Package("Application").BoundTo("App.Application").Done()
      .Package("Commands").In("Application").BoundTo("App.Application.Commands").Done()
      .Depends("Client", "Application")
      .Build();

    PackageConformance.Check(packageModelDefinition, [new ObservedDependency("App.Client", "App.Application")]).IsConforming.ShouldBeTrue();

    PackageConformanceResult nestedPackageConformanceResult = PackageConformance.Check
    (
      packageModelDefinition,
      [new ObservedDependency("App.Client", "App.Application.Commands")]
    );
    nestedPackageConformanceResult.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK010");
    nestedPackageConformanceResult.Violations[0].FromPackage.ShouldBe("Client");
    nestedPackageConformanceResult.Violations[0].ToPackage.ShouldBe("Commands");
    await Task.CompletedTask;
  }

  public static async Task PublicImport_Should_NotAllowAFurtherPackage()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("A").BoundTo("A").Done()
      .Package("B").BoundTo("B").Done()
      .Package("C").BoundTo("C").Done()
      .Import("A", "B")
      .Depends("C", "A")
      .Build();

    PackageConformanceResult packageConformanceResult = PackageConformance.Check
    (
      packageModelDefinition,
      [new ObservedDependency("A", "B"), new ObservedDependency("C", "B")]
    );

    packageConformanceResult.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK010");
    packageConformanceResult.Violations[0].FromPackage.ShouldBe("C");
    packageConformanceResult.Violations[0].ToPackage.ShouldBe("B");
    await Task.CompletedTask;
  }

  public static async Task EdgeInsideOnePackage_Should_BeAllowed()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m").Package("A").BoundTo("A").Done().Build();

    PackageConformance.Check(packageModelDefinition, [new ObservedDependency("A", "A")]).IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task UnclaimedName_Should_BeListedOnce()
  {
    PackageModelDefinition packageModelDefinition = SampleModel.Pair().Build();
    PackageConformanceResult packageConformanceResult = PackageConformance.Check
    (
      packageModelDefinition,
      [
        new ObservedDependency("Unknown", "A"),
        new ObservedDependency("Unknown", "B"),
        new ObservedDependency("Missing", "A"),
      ]
    );

    packageConformanceResult.Violations.ShouldBeEmpty();
    packageConformanceResult.UnclaimedNames.ShouldBe(["Unknown", "Missing"]);
    await Task.CompletedTask;
  }

  public static async Task Merge_Should_LetTheReceiverDependOnTheMergedPackage()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Host").BoundTo("App.Host").Done()
      .Package("DevCli").BoundTo("App.DevCli").Done()
      .Merge("Host", "DevCli")
      .Build();

    PackageConformanceResult packageConformanceResult = PackageConformance.Check
    (
      packageModelDefinition,
      [
        new ObservedDependency("App.Host", "App.DevCli"),
        new ObservedDependency("App.Host", "App.DevCli", ObservedDependencyKind.SourcePackage),
      ]
    );

    packageConformanceResult.IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task TransitiveMerge_Should_ClaimTheMergedBoundName()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Host").BoundTo("App.Host").Done()
      .Package("Mid").BoundTo("App.Mid").Done()
      .Package("DevCli").BoundTo("App.DevCli").Done()
      .Merge("Host", "Mid")
      .Merge("Mid", "DevCli")
      .Build();

    PackageConformance.Check
    (
      packageModelDefinition,
      [new ObservedDependency("App.Host", "App.DevCli", ObservedDependencyKind.SourcePackage)]
    ).IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task SourcePackageWithoutAMerge_Should_FailPk011()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Host").BoundTo("App.Host").Done()
      .Package("DevCli").BoundTo("App.DevCli").Done()
      .Depends("Host", "DevCli")
      .Build();

    PackageConformanceResult referencePackageConformanceResult = PackageConformance.Check
    (
      packageModelDefinition,
      [new ObservedDependency("App.Host", "App.DevCli")]
    );
    referencePackageConformanceResult.IsConforming.ShouldBeTrue();

    PackageConformanceResult sourcePackageConformanceResult = PackageConformance.Check
    (
      packageModelDefinition,
      [new ObservedDependency("App.Host", "App.DevCli", ObservedDependencyKind.SourcePackage)]
    );
    sourcePackageConformanceResult.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK011");
    sourcePackageConformanceResult.Violations[0].ObservedDependency.ShouldBe(new ObservedDependency("App.Host", "App.DevCli", ObservedDependencyKind.SourcePackage));
    sourcePackageConformanceResult.Violations[0].FromPackage.ShouldBe("Host");
    sourcePackageConformanceResult.Violations[0].ToPackage.ShouldBe("DevCli");
    await Task.CompletedTask;
  }

  public static async Task Child_Should_NotInheritASourcePackageMerge()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Parent").BoundTo("Parent").Done()
      .Package("Child").In("Parent").BoundTo("Child").Done()
      .Package("DevCli").BoundTo("DevCli").Done()
      .Merge("Parent", "DevCli")
      .Build();

    PackageConformance.Check(packageModelDefinition, [new ObservedDependency("Child", "DevCli")]).IsConforming.ShouldBeTrue();
    PackageConformanceResult sourcePackageConformanceResult = PackageConformance.Check
    (
      packageModelDefinition,
      [new ObservedDependency("Child", "DevCli", ObservedDependencyKind.SourcePackage)]
    );
    sourcePackageConformanceResult.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK011");
    await Task.CompletedTask;
  }

  public static async Task Isolation_Should_RefuseASiblingEdgeInheritanceWouldAllow()
  {
    PackageModelDefinition isolatedPackageModelDefinition = Slices(isolate: true);
    PackageConformanceResult refusedPackageConformanceResult = PackageConformance.Check(isolatedPackageModelDefinition, [new ObservedDependency("Orders", "Billing")]);
    refusedPackageConformanceResult.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK012");
    refusedPackageConformanceResult.Violations[0].Message.ShouldContain("children of 'Features'");

    PackageModelDefinition openPackageModelDefinition = Slices(isolate: false);
    PackageConformance.Check(openPackageModelDefinition, [new ObservedDependency("Orders", "Billing")]).IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task ExplicitDependency_Should_ExceptASiblingFromIsolation()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Features").Done()
      .Package("Orders").In("Features").BoundTo("Orders").Done()
      .Package("Billing").In("Features").BoundTo("Billing").Done()
      .Depends("Features", "Orders")
      .Depends("Features", "Billing")
      .Depends("Orders", "Billing")
      .IsolateChildren("Features")
      .Build();

    PackageConformance.Check(packageModelDefinition, [new ObservedDependency("Orders", "Billing")]).IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task NestedPackagesUnderDifferentChildren_Should_FailPk012()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Features").Done()
      .Package("Orders").In("Features").BoundTo("Orders").Done()
      .Package("OrdersCore").In("Orders").BoundTo("OrdersCore").Done()
      .Package("Billing").In("Features").BoundTo("Billing").Done()
      .Depends("Features", "Billing")
      .IsolateChildren("Features")
      .Build();

    PackageConformanceResult packageConformanceResult = PackageConformance.Check(packageModelDefinition, [new ObservedDependency("OrdersCore", "Billing")]);
    packageConformanceResult.Violations.ShouldHaveSingleItem().RuleId.ShouldBe("PK012");
    packageConformanceResult.Violations[0].FromPackage.ShouldBe("OrdersCore");
    packageConformanceResult.Violations[0].ToPackage.ShouldBe("Billing");
    await Task.CompletedTask;
  }

  private static PackageModelDefinition Slices(bool isolate)
  {
    PackageModelBuilder packageModelBuilder = PackageModel.Named("m")
      .Package("Features").Done()
      .Package("Orders").In("Features").BoundTo("Orders").Done()
      .Package("Billing").In("Features").BoundTo("Billing").Done()
      .Depends("Features", "Orders", allowCycle: !isolate)
      .Depends("Features", "Billing", allowCycle: !isolate);
    if (isolate)
    {
      packageModelBuilder.IsolateChildren("Features");
    }

    return packageModelBuilder.Build();
  }
}
