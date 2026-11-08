#region Purpose
// How serious an interaction conformance finding is.
#endregion

namespace TimeWarp.Ramani.Interactions;

/// <summary>
/// Whether a conformance finding rejects the interaction.
/// </summary>
public enum ConformanceSeverity
{
  /// <summary>The interaction is rejected. <see cref="InteractionBuilder.Build"/> throws.</summary>
  Error,

  /// <summary>The interaction is usable. <see cref="InteractionDefinition.Diagnostics"/> carries the finding.</summary>
  Warning,
}
