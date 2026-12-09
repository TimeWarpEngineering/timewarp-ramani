#region Purpose
// How serious an interaction conformance finding is.
#endregion

#region Design
// Error:
// The interaction is rejected. InteractionBuilder.Build throws.
//
// Warning:
// The interaction is usable. InteractionDefinition.Diagnostics carries the finding.
#endregion

namespace TimeWarp.Ramani.Interactions;

public enum ConformanceSeverity
{
  Error,

  Warning,
}
