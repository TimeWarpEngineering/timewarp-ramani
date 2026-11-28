#region Purpose
// One observed dependency the package model refuses.
#endregion

namespace TimeWarp.Ramani.Packages;

/// <summary>
/// An observed edge <see cref="PackageConformance.Check"/> refused.
/// </summary>
/// <param name="FromPackage">The package that declares the source bound name.</param>
/// <param name="ToPackage">The package that declares the target bound name.</param>
/// <param name="RuleId">The rule that refuses the edge, such as <c>PK010</c>.</param>
/// <param name="Message">The finding, including the rule id.</param>
public sealed record PackageViolation(string FromPackage, string ToPackage, string RuleId, string Message)
{
  /// <summary>The finding as <c>PK0NN: message</c>.</summary>
  public override string ToString() => Message;
}
