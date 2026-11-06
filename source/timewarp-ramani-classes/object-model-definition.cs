#region Purpose
// The built object model: instance specifications and links bound to one class model.
#endregion
#region Design
// A built definition has passed the structural rules (OM001 to OM008), so every instance can be
// materialized. Diagnostics holds any OM009 invariant violation. Materialize builds the generated
// records afresh on each call, so a test that changes nothing still gets its own graph.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// A built object model (UML 2.5.1 instance specifications and links) that conforms to <see cref="ClassModel"/>.
/// </summary>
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

  /// <summary>Gets the class model the instances conform to.</summary>
  public ClassModelDefinition ClassModel { get; }

  /// <summary>Gets the instances, in declaration order.</summary>
  public IReadOnlyList<InstanceSpecification> Instances { get; }

  /// <summary>Gets the links, in declaration order.</summary>
  public IReadOnlyList<InstanceLink> Links { get; }

  /// <summary>Gets the invariant violations (<c>OM009</c>). Structural errors never appear here: <see cref="ObjectModelBuilder.Build"/> throws first.</summary>
  public IReadOnlyList<ConformanceDiagnostic> Diagnostics { get; }

  /// <summary>
  /// Builds the generated record for every instance, sharing one record per instance.
  /// </summary>
  /// <returns>The records, looked up by instance name.</returns>
  public ObjectGraph Materialize()
  {
    ObjectMaterializer materializer = new(this);
    foreach (InstanceSpecification instance in Instances)
    {
      materializer.Resolve(instance.Name, asShell: false);
    }

    return new ObjectGraph(materializer);
  }

  /// <summary>
  /// Builds the generated record for <paramref name="instanceName"/>, with that instance as the root of the graph.
  /// </summary>
  /// <typeparam name="T">The generated record, the instance's class or a general of it.</typeparam>
  /// <param name="instanceName">The instance to build.</param>
  /// <returns>The record.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the instance is not declared or is not a <typeparamref name="T"/>.</exception>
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
