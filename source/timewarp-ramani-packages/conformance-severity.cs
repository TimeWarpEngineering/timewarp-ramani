#region Purpose
// How serious a package conformance finding is.
#endregion

namespace TimeWarp.Ramani.Packages;

/// <summary>
/// Whether a conformance finding rejects the model.
/// </summary>
public enum ConformanceSeverity
{
  /// <summary>The model is rejected. <see cref="PackageModelBuilder.Build"/> throws.</summary>
  Error,

  /// <summary>The model is usable. <see cref="PackageModelDefinition.Diagnostics"/> carries the finding.</summary>
  Warning,
}
