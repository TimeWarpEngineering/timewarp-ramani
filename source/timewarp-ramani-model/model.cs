#region Purpose
// Entry point for one model shared across diagram kinds.
#endregion

namespace TimeWarp.Ramani.Models;

public static class Model
{
  public static ModelBuilder Named(string name) => new(name);
}
