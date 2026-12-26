#region Purpose
// One allowed dependency from a client package to a supplier package.
#endregion
#region Design
// The edge is not transitive. AllowCycle marks this edge when the author accepts it on a cycle.
// PK005 also walks import and merge edges, and those cannot be marked, so a cycle that contains
// one is still an error. A dependency from a package to itself is PK004, so AllowCycle does not
// apply to that edge.
//
// Client:
// Gets the package that depends on the supplier.
//
// Supplier:
// Gets the package the client may depend on.
//
// AllowCycle:
// Gets whether this edge may sit on a dependency cycle.
//
// Because:
// Gets the reason the model allows this dependency, when supplied.
#endregion

namespace TimeWarp.Ramani.Packages.Uml;

public sealed class Dependency
{
  internal Dependency(string client, string supplier, bool allowCycle, string? because)
  {
    Client = client;
    Supplier = supplier;
    AllowCycle = allowCycle;
    Because = because;
  }

  public string Client { get; }

  public string Supplier { get; }

  public bool AllowCycle { get; }

  public string? Because { get; }
}
