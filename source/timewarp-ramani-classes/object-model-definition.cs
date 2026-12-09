#region Purpose
// The built object model: instance specifications and links bound to one class model.
#endregion
#region Design
// A built definition has passed the structural rules (OM001 to OM008), so every instance can be
// materialized. Diagnostics holds any OM009 invariant violation. Materialize builds the generated
// records afresh on each call, so a test that changes nothing still gets its own graph.
//
// ClassModelDefinition:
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
    ClassModelDefinition classModelDefinition,
    IReadOnlyList<InstanceSpecification> instances,
    IReadOnlyList<InstanceLink> links,
    IReadOnlyList<ConformanceDiagnostic> diagnostics
  )
  {
    ClassModelDefinition = classModelDefinition;
    Instances = instances;
    Links = links;
    Diagnostics = diagnostics;
  }

  public ClassModelDefinition ClassModelDefinition { get; }

  public IReadOnlyList<InstanceSpecification> Instances { get; }

  public IReadOnlyList<InstanceLink> Links { get; }

  public IReadOnlyList<ConformanceDiagnostic> Diagnostics { get; }

  public ObjectGraph Materialize()
  {
    ObjectMaterializer objectMaterializer = new(this);
    foreach (InstanceSpecification instanceSpecification in Instances)
    {
      objectMaterializer.Resolve(instanceSpecification.Name, asShell: false);
    }

    return new ObjectGraph(objectMaterializer);
  }

  public T Materialize<T>(string instanceName) where T : class, IModelRecord<T>
  {
    ArgumentException.ThrowIfNullOrEmpty(instanceName);
    ObjectMaterializer objectMaterializer = new(this);
    InstanceSpecification instanceSpecification = objectMaterializer.Instance(instanceName);
    if (!new ClassHierarchy(ClassModelDefinition).IsA(instanceSpecification.ClassName, T.ClassName))
    {
      throw new InvalidOperationException($"Instance '{instanceName}' is a '{instanceSpecification.ClassName}', not a '{T.ClassName}'.");
    }

    return (T)objectMaterializer.Resolve(instanceName, asShell: false);
  }
}
