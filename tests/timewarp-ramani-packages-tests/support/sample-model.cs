#region Purpose
// A small valid model the conformance fixtures start from.
#endregion

using TimeWarp.Ramani.Packages;

namespace TimeWarp.Ramani.Packages.Tests;

internal static class SampleModel
{
  /// <summary>Packages `A` and `B`, each bound to its own name, with no dependency.</summary>
  internal static PackageModelBuilder Pair(string name = "sample") =>
    PackageModel.Named(name)
      .Package("A").BoundTo("A").Done()
      .Package("B").BoundTo("B").Done();
}
