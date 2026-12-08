#region Purpose
// The built object model: instance specifications and links bound to one class model.
#endregion
#region Design
// A built definition has passed the structural rules (OM001 to OM008), so every instance can be
// materialized. Diagnostics holds any OM009 invariant violation. Materialize builds the generated
// records afresh on each call, so a test that changes nothing still gets its own graph.
//
// ClassModel:
// Gets the class model the instances conform to.
//
// Instances:
// Gets the instances, in declaration order.
//
// Links:
// Gets the links, in declaration order.
//
// Diagnostics:
// Gets the invariant violations (`OM009`). Structural errors never appear here:
// ObjectModelBuilder.Build throws first.
//
// Materialize:
// Builds the generated record for every instance, sharing one record per instance.
// Builds the generated record for instanceName, with that instance as the root of the graph.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class ObjectModelDefinition
{
  internal ObjectModelDefinition
  (
    ClassModelDefinition classModel,
    IReadOnlyList<InstanceSpecification> instances,
    IReadOnlyList<InstanceLink> links,
    IReadOnlyList<ConformanceDiagnostic> diagnostics
  )
  {
    ClassModel = classModel;
    Instances = instances;
    Links = links;
    Diagnostics = diagnostics;
  }

  public ClassModelDefinition ClassModel { get; }

  public IReadOnlyList<InstanceSpecification> Instances { get; }

  public IReadOnlyList<InstanceLink> Links { get; }

  public IReadOnlyList<ConformanceDiagnostic> Diagnostics { get; }

  public ObjectGraph Materialize()
  {
    ObjectMaterializer materializer = new(this);
    foreach (InstanceSpecification instance in Instances)
    {
      materializer.Resolve(instance.Name, asShell: false);
    }

    return new ObjectGraph(materializer);
  }

  public T Materialize<T>(string instanceName) where T : class, IModelRecord<T>
  {
    ArgumentException.ThrowIfNullOrEmpty(instanceName);
    ObjectMaterializer materializer = new(this);
    InstanceSpecification instance = materializer.Instance(instanceName);
    if (!new ClassHierarchy(ClassModel).IsA(instance.ClassName, T.ClassName))
    {
      throw new InvalidOperationException($"Instance '{instanceName}' is a '{instance.ClassName}', not a '{T.ClassName}'.");
    }

    return (T)materializer.Resolve(instanceName, asShell: false);
  }
}
