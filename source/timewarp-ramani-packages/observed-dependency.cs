#region Purpose
// One observed dependency between two bound names.
#endregion

namespace TimeWarp.Ramani.Packages;

public readonly record struct ObservedDependency(string From, string To, ObservedDependencyKind ObservedDependencyKind = ObservedDependencyKind.Reference);
