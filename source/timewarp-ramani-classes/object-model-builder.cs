#region Purpose
// Top-level fluent builder: `ObjectModel.Of(classModel).Instance<T>(...) ... .Build()`.
#endregion
#region Design
// Implements TimeWarp.Builder IBuilder<ObjectModelDefinition>. Instance<T> takes the generated record
// as T and captures its IModelRecord statics, so the class name is the one the generator emitted and
// the runtime can build and check the record without reflection.
// Build resolves each link's association, then runs ObjectModelValidator. A structural error
// (OM001 to OM008) throws, the way ClassModelBuilder.Build throws on a CM error: the instances could
// not be materialized. An invariant violation (OM009) does not throw. It is kept on Diagnostics,
// because a fixture that breaks an invariant on purpose is a negative example worth keeping.
// Build copies every list, so a later Instance call cannot change a built definition.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Builds an <see cref="ObjectModelDefinition"/> from a fluent chain.
/// </summary>
public sealed class ObjectModelBuilder : IBuilder<ObjectModelDefinition>
{
  private readonly ClassModelDefinition Model;
  private readonly List<InstanceSpecification> Instances = [];
  private readonly List<(string Source, string Role, string Target)> Links = [];

  internal ObjectModelBuilder(ClassModelDefinition model)
  {
    Model = model;
  }

  /// <summary>
  /// Starts an instance of the generated record <typeparamref name="T"/>. Call <see cref="InstanceBuilder.Done"/> to return here.
  /// </summary>
  /// <typeparam name="T">The generated record. Its model class is the instance's classifier.</typeparam>
  /// <param name="name">The instance name, unique in the object model.</param>
  /// <returns>The nested instance builder.</returns>
  public InstanceBuilder Instance<T>(string name) where T : class, IModelRecord<T>
  {
    RequireName(name);
    return Start<T>(name, configuredByLambda: false);
  }

  /// <summary>
  /// Declares an instance of the generated record <typeparamref name="T"/> configured by <paramref name="configure"/>.
  /// </summary>
  /// <typeparam name="T">The generated record.</typeparam>
  /// <param name="name">The instance name, unique in the object model.</param>
  /// <param name="configure">Adds slots and links. Do not call <see cref="InstanceBuilder.Done"/> inside it.</param>
  /// <returns>This builder.</returns>
  public ObjectModelBuilder Instance<T>(string name, Action<InstanceBuilder> configure) where T : class, IModelRecord<T>
  {
    ArgumentNullException.ThrowIfNull(configure);
    RequireName(name);
    InstanceBuilder instance = Start<T>(name, configuredByLambda: true);
    configure(instance);
    instance.Complete();
    return this;
  }

  /// <summary>
  /// Builds the object model. Throws when an instance breaks a structural conformance rule.
  /// </summary>
  /// <returns>The immutable definition. Invariant violations (<c>OM009</c>) are on <see cref="ObjectModelDefinition.Diagnostics"/>.</returns>
  /// <exception cref="InvalidOperationException">Thrown on the first finding from <c>OM001</c> to <c>OM008</c>.</exception>
  public ObjectModelDefinition Build()
  {
    IReadOnlyList<InstanceSpecification> instances = Instances.ToArray();
    IReadOnlyList<InstanceLink> links = ResolveLinks(instances);
    ObjectModelDefinition draft = new(Model, instances, links, []);
    IReadOnlyList<ConformanceDiagnostic> diagnostics = ObjectModelValidator.Validate(draft);
    foreach (ConformanceDiagnostic diagnostic in diagnostics)
    {
      if (diagnostic.Severity == ConformanceSeverity.Error && diagnostic.Id != ObjectModelValidator.InvariantId)
      {
        throw new InvalidOperationException(diagnostic.Message);
      }
    }

    return new ObjectModelDefinition(Model, instances, links, diagnostics.ToArray());
  }

  internal void AddInstance(InstanceSpecification instance, IReadOnlyList<(string Role, string Target)> links)
  {
    Instances.Add(instance);
    foreach ((string role, string target) in links)
    {
      Links.Add((instance.Name, role, target));
    }
  }

  private InstanceBuilder Start<T>(string name, bool configuredByLambda) where T : class, IModelRecord<T> =>
    new
    (
      this,
      name,
      T.ClassName,
      configuredByLambda,
      static reader => T.Materialize(reader),
      static record => T.Violations((T)record)
    );

  private IReadOnlyList<InstanceLink> ResolveLinks(IReadOnlyList<InstanceSpecification> instances)
  {
    ClassHierarchy hierarchy = new(Model);
    Dictionary<string, string> classes = new(StringComparer.Ordinal);
    foreach (InstanceSpecification instance in instances)
    {
      classes[instance.Name] = instance.ClassName;
    }

    List<InstanceLink> resolved = [];
    foreach ((string source, string role, string target) in Links)
    {
      Association? association = hierarchy.FindEnd(classes[source], role, out bool isEnd1);
      resolved.Add(new InstanceLink(source, role, target, association, isEnd1));
    }

    return resolved.ToArray();
  }

  private void RequireName(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    foreach (InstanceSpecification instance in Instances)
    {
      if (instance.Name == name)
      {
        throw new InvalidOperationException($"Object model of '{Model.Name}': instance '{name}' is already declared.");
      }
    }
  }
}
