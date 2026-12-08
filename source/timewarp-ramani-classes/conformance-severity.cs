#region Purpose
// How serious a class-model conformance finding is.
#endregion

#region Design
// Error:
// The model is rejected. ClassModelBuilder.Build throws.
//
// Warning:
// The model is usable. ClassModelDefinition.Diagnostics carries the finding.
#endregion

namespace TimeWarp.Ramani.Classes;

public enum ConformanceSeverity
{
  Error,

  Warning,
}
