#region Purpose
// How serious a use case conformance finding is.
#endregion

#region Design
// Error:
// The model is rejected. UseCaseModelBuilder.Build throws.
//
// Warning:
// The model is usable. UseCaseModelDefinition.Diagnostics carries the finding.
#endregion

namespace TimeWarp.Ramani.UseCases;

public enum ConformanceSeverity
{
  Error,

  Warning,
}
