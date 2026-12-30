#region Purpose
// Entry point for one model shared across diagram kinds.
#endregion

#region Design
// The assembly is TimeWarp.Ramani.Model. The plural namespace keeps Model.Named
// unambiguous inside sibling TimeWarp.Ramani namespaces.
#endregion

namespace TimeWarp.Ramani.Models;

public static class Model
{
  public static ModelBuilder Named(string name) => new(name);
}
