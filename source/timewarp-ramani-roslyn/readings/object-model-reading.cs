#region Purpose
// An ObjectModel.Of(...)...Build() chain read from source, as object diagram parts, and its object diagram.
#endregion
#region Design
// Instance<T> names a record the class-model generator emits, which a source-only host may not have, so the
// chain is read from syntax and drawn through RamaniObjectDiagram's part overloads: Instances and Links are the
// same parts a built ObjectModelDefinition maps to. ClassModelName is the class model the Of argument was
// followed to, or null when the reader could not follow it (RMR007). Name is that class model's name, or the
// argument as written. The run-time object rules (OM001 to OM009) need the generated records and are not run
// here; the reader reports a link with no association end or no target instead (RMR008).
//
// ToStateDb:
// The object model as a Pele StateDb, through RamaniObjectDiagram.
#endregion

namespace TimeWarp.Ramani.Roslyn;

public sealed class ObjectModelReading : RamaniModelReading
{
  private readonly bool IsRead;

  internal ObjectModelReading
  (
    string name,
    RamaniSourceSpan ramaniSourceSpan,
    IReadOnlyList<RamaniModelElement> elements,
    IReadOnlyList<RamaniReadDiagnostic> diagnostics,
    string? classModelName,
    IReadOnlyList<ObjectDiagramInstance> instances,
    IReadOnlyList<ObjectDiagramLink> links,
    bool isRead
  ) : base(RamaniModelKind.ObjectModel, name, ramaniSourceSpan, elements, diagnostics)
  {
    ClassModelName = classModelName;
    Instances = instances;
    Links = links;
    IsRead = isRead;
  }

  public string? ClassModelName { get; }

  public IReadOnlyList<ObjectDiagramInstance> Instances { get; }

  public IReadOnlyList<ObjectDiagramLink> Links { get; }

  public override bool CanRender => IsRead;

  public StateDb ToStateDb(ObjectDiagramOptions? objectDiagramOptions = null)
  {
    RequireModel();
    return RamaniObjectDiagram.ToStateDb(Name, Instances, Links, objectDiagramOptions);
  }

  public RenderResult Render(ObjectDiagramOptions? objectDiagramOptions, RenderOptions? renderOptions = null)
  {
    RequireModel();
    return RamaniObjectDiagram.Render(Name, Instances, Links, objectDiagramOptions, renderOptions);
  }

  private protected override RenderResult RenderModel(RenderOptions? renderOptions) =>
    RamaniObjectDiagram.Render(Name, Instances, Links, objectDiagramOptions: null, renderOptions);
}
