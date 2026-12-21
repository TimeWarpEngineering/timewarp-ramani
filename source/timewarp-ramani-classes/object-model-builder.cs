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
//
// Instance:
// Starts an instance of the generated record T. Call InstanceBuilder.Done to return here.
// Declares an instance of the generated record T configured by configure.
//
// Build:
// Builds the object model. Throws when an instance breaks a structural conformance rule.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class ObjectModelBuilder : IBuilder<ObjectModelDefinition>
{
  private readonly ClassModelDefinition ModelClassModelDefinition;
  private readonly List<InstanceSpecification> Instances = [];
  private readonly List<(string Source, string Role, string Target)> Links = [];

  internal ObjectModelBuilder(ClassModelDefinition classModelDefinition)
  {
    ModelClassModelDefinition = classModelDefinition;
  }

  public InstanceBuilder Instance<T>(string name) where T : class, IModelRecord<T>
  {
    RequireName(name);
    return Start<T>(name, configuredByLambda: false);
  }

  public ObjectModelBuilder Instance<T>(string name, Action<InstanceBuilder> configure) where T : class, IModelRecord<T>
  {
    ArgumentNullException.ThrowIfNull(configure);
    RequireName(name);
    InstanceBuilder instanceBuilder = Start<T>(name, configuredByLambda: true);
    configure(instanceBuilder);
    instanceBuilder.Complete();
    return this;
  }

  public ObjectModelDefinition Build()
  {
    IReadOnlyList<InstanceSpecification> instances = Instances.ToArray();
    IReadOnlyList<InstanceLink> links = ResolveLinks(instances);
    ObjectModelDefinition draftObjectModelDefinition = new(ModelClassModelDefinition, instances, links, []);
    IReadOnlyList<ConformanceDiagnostic> diagnostics = ObjectModelValidator.Validate(draftObjectModelDefinition);
    foreach (ConformanceDiagnostic conformanceDiagnostic in diagnostics)
    {
      if (conformanceDiagnostic.ConformanceSeverity == ConformanceSeverity.Error && conformanceDiagnostic.Id != ObjectModelValidator.InvariantId)
      {
        throw new InvalidOperationException(conformanceDiagnostic.Message);
      }
    }

    return new ObjectModelDefinition(ModelClassModelDefinition, instances, links, diagnostics.ToArray());
  }

  internal void AddInstance(InstanceSpecification instanceSpecification, IReadOnlyList<(string Role, string Target)> links)
  {
    Instances.Add(instanceSpecification);
    foreach ((string role, string target) in links)
    {
      Links.Add((instanceSpecification.Name, role, target));
    }
  }

  private InstanceBuilder Start<T>(string name, bool configuredByLambda) where T : class, IModelRecord<T> =>
    new
    (
      this,
      name,
      T.ClassName,
      configuredByLambda,
      static instanceReader => T.Materialize(instanceReader),
      static record => T.Violations((T)record)
    );

  private IReadOnlyList<InstanceLink> ResolveLinks(IReadOnlyList<InstanceSpecification> instances)
  {
    ClassHierarchy classHierarchy = new(ModelClassModelDefinition);
    Dictionary<string, string> classes = new(StringComparer.Ordinal);
    foreach (InstanceSpecification instanceSpecification in instances)
    {
      classes[instanceSpecification.Name] = instanceSpecification.ClassName;
    }

    List<InstanceLink> resolved = [];
    foreach ((string source, string role, string target) in Links)
    {
      Association? association = classHierarchy.FindEnd(classes[source], role, out bool isEnd1);
      resolved.Add(new InstanceLink(source, role, target, association, isEnd1));
    }

    return resolved.ToArray();
  }

  private void RequireName(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    foreach (InstanceSpecification instanceSpecification in Instances)
    {
      if (instanceSpecification.Name == name)
      {
        throw new InvalidOperationException($"Object model of '{ModelClassModelDefinition.Name}': instance '{name}' is already declared.");
      }
    }
  }
}
