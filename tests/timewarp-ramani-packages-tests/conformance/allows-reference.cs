#region Purpose
// PackageConformance.AllowsReference checks UML package names even when no package is bound.
#endregion

namespace TimeWarp.Ramani.Packages.Tests;

[TestTag("Conformance")]
public class AllowsReference_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<AllowsReference_Given_>();

  public static async Task Dependencies_Should_AllowOnlyExactSuppliers()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Client").Done()
      .Package("Service").Done()
      .Package("Commands").In("Service").Done()
      .Package("Domain").Done()
      .Depends("Client", "Service")
      .Depends("Service", "Domain")
      .Build();

    PackageConformance.AllowsReference(packageModelDefinition, "Client", "Service").ShouldBeTrue();
    PackageConformance.AllowsReference(packageModelDefinition, "Service", "Client").ShouldBeFalse();
    PackageConformance.AllowsReference(packageModelDefinition, "Client", "Commands").ShouldBeFalse();
    PackageConformance.AllowsReference(packageModelDefinition, "Client", "Domain").ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task IsolatedChildren_Should_InheritOnlyOutsideTheirBoundary()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Features").Done()
      .Package("Orders").In("Features").Done()
      .Package("Billing").In("Features").Done()
      .Package("Domain").Done()
      .Depends("Features", "Billing")
      .Depends("Features", "Domain")
      .IsolateChildren("Features")
      .Build();

    PackageConformance.AllowsReference(packageModelDefinition, "Orders", "Domain").ShouldBeTrue();
    PackageConformance.AllowsReference(packageModelDefinition, "Orders", "Billing").ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task ImportAndMerge_Should_AllowDirectReferences()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Host").Done()
      .Package("Library").Done()
      .Package("Extension").Done()
      .Import("Host", "Library")
      .Merge("Host", "Extension")
      .Build();

    PackageConformance.AllowsReference(packageModelDefinition, "Host", "Library").ShouldBeTrue();
    PackageConformance.AllowsReference(packageModelDefinition, "Host", "Extension").ShouldBeTrue();
    PackageConformance.AllowsReference(packageModelDefinition, "Extension", "Host").ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task MissingPackage_Should_AllowOnlyEqualNames()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m").Package("Known").Done().Build();

    PackageConformance.AllowsReference(packageModelDefinition, "Known", "Known").ShouldBeTrue();
    PackageConformance.AllowsReference(packageModelDefinition, "Missing", "Missing").ShouldBeTrue();
    PackageConformance.AllowsReference(packageModelDefinition, "Known", "Missing").ShouldBeFalse();
    PackageConformance.AllowsReference(packageModelDefinition, "Missing", "Known").ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task NullOrEmptyNames_Should_ThrowBeforeComparing()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m").Package("Known").Done().Build();

    Should.Throw<ArgumentNullException>(() => PackageConformance.AllowsReference(packageModelDefinition, null!, "Known"));
    Should.Throw<ArgumentNullException>(() => PackageConformance.AllowsReference(packageModelDefinition, "Known", null!));
    Should.Throw<ArgumentException>(() => PackageConformance.AllowsReference(packageModelDefinition, string.Empty, string.Empty));
    Should.Throw<ArgumentException>(() => PackageConformance.AllowsReference(packageModelDefinition, "Known", string.Empty));
    await Task.CompletedTask;
  }
}
