#region Purpose
// One observed dependency between two bound names.
#endregion

namespace TimeWarp.Ramani.Packages;

/// <summary>
/// An observed dependency from one bound name to another.
/// </summary>
/// <param name="From">The bound name that depends on <paramref name="To"/>.</param>
/// <param name="To">The bound name that is depended on.</param>
/// <param name="Kind">Which kind of edge this is. The default is <see cref="ObservedDependencyKind.Reference"/>.</param>
public readonly record struct ObservedDependency(string From, string To, ObservedDependencyKind Kind = ObservedDependencyKind.Reference);
