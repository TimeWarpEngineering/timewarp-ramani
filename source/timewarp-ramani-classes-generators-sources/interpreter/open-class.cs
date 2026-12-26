#region Purpose
// A class that is still open while the interpreter reads its attributes, invariants and operations.
#endregion
#region Design
// Operation("Name") without a lambda leaves the operation open until Done(). Only Done() commits it.
// Starting another operation or closing the class with one still open is CM010.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed class OpenClass
{
  private readonly List<DiagnosticInfo> Diagnostics;

  public OpenClass(string name, bool isAbstract, List<DiagnosticInfo> diagnostics)
  {
    Diagnostics = diagnostics;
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

  public void RejectUnfinishedOperation()
  {
    if (OpenOperation is not null)
    {
      Diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, OpenOperation.LocationInfo, $"Operation '{Name}.{OpenOperation.Name}' needs Done()."));
      OpenOperation = null;
    }
  }

  public ClassModelClass ToModel()
  {
    RejectUnfinishedOperation();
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
