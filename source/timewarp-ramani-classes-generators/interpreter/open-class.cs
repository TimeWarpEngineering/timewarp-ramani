#region Purpose
// A class that is still open while the interpreter reads its attributes and invariants.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed class OpenClass
{
  public OpenClass(string name, bool isAbstract)
  {
    Name = name;
    IsAbstract = isAbstract;
  }

  public string Name { get; }

  public bool IsAbstract { get; }

  public List<ClassModelAttribute> Attributes { get; } = [];

  public List<ClassModelInvariant> Invariants { get; } = [];

  public ClassModelClass ToModel() =>
    new(Name, IsAbstract, new EquatableArray<ClassModelAttribute>(Attributes.ToImmutableArray()), new EquatableArray<ClassModelInvariant>(Invariants.ToImmutableArray()));
}
