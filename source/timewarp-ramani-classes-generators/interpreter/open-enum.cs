#region Purpose
// An enumeration that is still open while the interpreter reads its literals.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed class OpenEnum
{
  public OpenEnum(string name)
  {
    Name = name;
  }

  public string Name { get; }

  public List<string> Literals { get; } = [];

  public List<ClassModelStereotype> Stereotypes { get; } = [];

  public ClassModelEnum ToModel() =>
    new(Name, new EquatableArray<string>(Literals.ToImmutableArray()), new EquatableArray<ClassModelStereotype>(Stereotypes.ToImmutableArray()));
}
