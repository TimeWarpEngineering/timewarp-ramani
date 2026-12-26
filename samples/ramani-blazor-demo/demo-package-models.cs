#region Purpose
// The package models the demo page can draw.
#endregion
#region Design
// layered-application is the conformance model under the package tests, compiled from that source so
// the page cannot drift from it. plugin-host is local to the demo: it shows a private import and a
// package merge. The list is fixed. The page does not discover models by reflection.
//
// DemoPackageModels:
// The package models the package page lists.
//
// All:
// Gets the models in list order.
#endregion

namespace RamaniBlazorDemo;

public static class DemoPackageModels
{
  public static IReadOnlyList<DemoExample<PackageModelDefinition>> All { get; } =
  [
    new("layered-application", LayeredApplication.Definition),
    new("plugin-host", PluginHost),
  ];

  private static PackageModelDefinition PluginHost() =>
    PackageModel.Named("plugin-host")
      .Package("Host").BoundTo("Plugins.Host").Done()
      .Package("Contracts").BoundTo("Plugins.Contracts").Done()
      .Package("Shared").BoundTo("Plugins.Shared").Done()
      .Package("DevCli").BoundTo("Plugins.DevCli").Done()
      .Depends("Host", "Contracts")
      .Import("Host", "Shared", PackageImportVisibility.Private)
      .Import("DevCli", "Contracts")
      .Merge("Host", "DevCli")
      .Build();
}
