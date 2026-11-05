#region Purpose
// How serious a class-model conformance finding is.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Whether a conformance finding rejects the model or only warns.
/// </summary>
public enum ConformanceSeverity
{
  /// <summary>The model is rejected. <see cref="ClassModelBuilder.Build"/> throws.</summary>
  Error,

  /// <summary>The model is usable. <see cref="ClassModelDefinition.Diagnostics"/> carries the finding.</summary>
  Warning,
}
