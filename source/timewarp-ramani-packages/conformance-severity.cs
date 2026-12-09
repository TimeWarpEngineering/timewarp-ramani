#region Purpose
// How serious a package conformance finding is.
#endregion

#region Design
// Error:
// The model is rejected. PackageModelBuilder.Build throws.
//
// Warning:
// The model is usable. PackageModelDefinition.Diagnostics carries the finding.
#endregion

namespace TimeWarp.Ramani.Packages;

public enum ConformanceSeverity
{
  Error,

  Warning,
}
