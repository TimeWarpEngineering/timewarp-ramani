#region Purpose
// The package models the demo page can draw.
#endregion
#region Design
// layered-application is the conformance model under the package tests, compiled from that source so
// the page cannot drift from it. plugin-host is local to the demo: it shows a private import and a
// package merge. The list is fixed. The page does not discover models by reflection.
//
// DemoPackageModel:
// One package model the package page can draw.
//
// Name:
// Gets the name shown in the list. It is the model name.
//
// Build:
// Gets the builder for this model's definition.
//
// DemoPackageModels:
// The package models the package page lists.
//
// All:
// Gets the models in list order.
#endregion

namespace RamaniBlazorDemo;

public sealed class DemoPackageModel
{
  public required string Name { get; init; }

  public required Func<PackageModelDefinition> Build { get; init; }
}

public static class DemoPackageModels
{
  public static IReadOnlyList<DemoPackageModel> All { get; } =
  [
    Model("layered-application", LayeredApplication.Definition),
    Model("plugin-host", PluginHost),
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

  private static DemoPackageModel Model(string name, Func<PackageModelDefinition> build)
  {
    return new DemoPackageModel
    {
      Name = name,
      Build = build,
    };
  }
}
