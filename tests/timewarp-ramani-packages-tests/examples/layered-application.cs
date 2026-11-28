#region Purpose
// The three-layer application: the target the package DSL must express.
#endregion
#region Design
// Domain has no outward dependency. Application may depend on Domain. Infrastructure may depend
// on Application and on Domain; the Domain edge is declared because a dependency is not transitive.
// Features may depend on Application and Domain. Orders, Billing, and Shipping declare no
// dependency of their own, so they inherit that allow set. IsolateChildren("Features") refuses
// an edge between those slices. Features itself has no bound name: it is the group, not an
// observed end.
#endregion

using TimeWarp.Ramani.Packages;

namespace TimeWarp.Ramani.Packages.Examples;

/// <summary>
/// A three-layer application whose Features slices do not reference each other.
/// </summary>
public static class LayeredApplication
{
  /// <summary>
  /// The layered package model.
  /// </summary>
  /// <returns>The built definition.</returns>
  public static PackageModelDefinition Definition() =>
    PackageModel.Named("layered-application")
      .Package("Domain").BoundTo("App.Domain").Done()
      .Package("Application").BoundTo("App.Application").Done()
      .Package("Infrastructure").BoundTo("App.Infrastructure").Done()
      .Package("Features").Done()
      .Package("Orders").In("Features").BoundTo("App.Features.Orders").Done()
      .Package("Billing").In("Features").BoundTo("App.Features.Billing").Done()
      .Package("Shipping").In("Features").BoundTo("App.Features.Shipping").Done()
      .Depends("Application", "Domain")
      .Depends("Infrastructure", "Application")
      .Depends("Infrastructure", "Domain")
      .Depends("Features", "Application")
      .Depends("Features", "Domain")
      .IsolateChildren("Features")
      .Build();

  /// <summary>
  /// Observed edges the layered model allows, including one edge inside Domain.
  /// </summary>
  /// <returns>The conforming edges.</returns>
  public static IReadOnlyList<ObservedDependency> Conforming() =>
  [
    new ObservedDependency("App.Application", "App.Domain"),
    new ObservedDependency("App.Infrastructure", "App.Application"),
    new ObservedDependency("App.Infrastructure", "App.Domain"),
    new ObservedDependency("App.Features.Orders", "App.Domain"),
    new ObservedDependency("App.Features.Orders", "App.Application"),
    new ObservedDependency("App.Features.Billing", "App.Application"),
    new ObservedDependency("App.Features.Shipping", "App.Domain"),
    new ObservedDependency("App.Domain", "App.Domain"),
  ];

  /// <summary>
  /// Observed edges the layered model refuses: a slice-to-slice edge, two edges the allow-list
  /// omits, and one bound name no package claims.
  /// </summary>
  /// <returns>The violating edges.</returns>
  public static IReadOnlyList<ObservedDependency> Violating() =>
  [
    new ObservedDependency("App.Features.Orders", "App.Features.Billing"),
    new ObservedDependency("App.Domain", "App.Infrastructure"),
    new ObservedDependency("App.Features.Orders", "App.Infrastructure"),
    new ObservedDependency("App.Unknown", "App.Domain"),
  ];
}
