#region Purpose
// One allowed dependency from a client package to a supplier package.
#endregion
#region Design
// The edge is not transitive. AllowCycle marks one edge of a cycle the author accepts. PK005
// rejects a cycle that still has an unmarked edge. A dependency from a package to itself is
// PK004, so AllowCycle does not apply to that edge.
#endregion

namespace TimeWarp.Ramani.Packages.Uml;

/// <summary>
/// A dependency (UML 2.5.1 Dependency, clause 7). <see cref="Client"/> depends on <see cref="Supplier"/>.
/// </summary>
public sealed class Dependency
{
  internal Dependency(string client, string supplier, bool allowCycle)
  {
    Client = client;
    Supplier = supplier;
    AllowCycle = allowCycle;
  }

  /// <summary>Gets the package that depends on the supplier.</summary>
  public string Client { get; }

  /// <summary>Gets the package the client may depend on.</summary>
  public string Supplier { get; }

  /// <summary>Gets whether this edge may sit on a dependency cycle.</summary>
  public bool AllowCycle { get; }
}
