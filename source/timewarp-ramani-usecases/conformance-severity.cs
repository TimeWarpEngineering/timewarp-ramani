#region Purpose
// How serious a use case conformance finding is.
#endregion

namespace TimeWarp.Ramani.UseCases;

/// <summary>
/// Whether a conformance finding rejects the model.
/// </summary>
public enum ConformanceSeverity
{
  /// <summary>The model is rejected. <see cref="UseCaseModelBuilder.Build"/> throws.</summary>
  Error,

  /// <summary>The model is usable. <see cref="UseCaseModelDefinition.Diagnostics"/> carries the finding.</summary>
  Warning,
}
