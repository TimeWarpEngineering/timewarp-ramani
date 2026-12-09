#region Purpose
// A class that is still open while the interpreter reads its attributes, invariants and operations.
#endregion
#region Design
// Operation("Name") without a lambda leaves the operation open until Done(). Closing the class closes
// an open operation too, so a chain that ends inside one still reads every call it made.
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

  public List<ClassModelOperation> Operations { get; } = [];

  public List<ClassModelStereotype> Stereotypes { get; } = [];

  public OpenOperation? OpenOperation { get; set; }

  public void CloseOperation()
  {
    if (OpenOperation is not null)
    {
      Operations.Add(OpenOperation.ToModel());
      OpenOperation = null;
    }
  }

  public ClassModelClass ToModel()
  {
    CloseOperation();
    return new
    (
      Name,
      IsAbstract,
      new EquatableArray<ClassModelAttribute>(Attributes.ToImmutableArray()),
      new EquatableArray<ClassModelInvariant>(Invariants.ToImmutableArray()),
      new EquatableArray<ClassModelOperation>(Operations.ToImmutableArray()),
      new EquatableArray<ClassModelStereotype>(Stereotypes.ToImmutableArray())
    );
  }
}
