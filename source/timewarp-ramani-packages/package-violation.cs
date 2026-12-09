#region Purpose
// One observed dependency the package model refuses.
#endregion

namespace TimeWarp.Ramani.Packages;

public sealed record PackageViolation(string FromPackage, string ToPackage, string RuleId, string Message)
{
  public override string ToString() => Message;
}
