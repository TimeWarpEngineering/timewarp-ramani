#region Purpose
// Nested builder for one instance specification: slots and links, then Done returns to the object model.
#endregion
#region Design
// Same shape as ClassBuilder. The lambda form completes the instance when the lambda returns. The nested
// form returns this builder, and Done hands the instance to the parent. An instance that never reaches
// the parent is not in the model, and neither are its links.
// Slot takes params values. A lone null is an empty slot, because C# passes a null literal as a null array.
// The builder only rejects what makes the chain ambiguous: a second slot for one attribute. Whether the
// attribute exists, and whether the value fits, is ObjectModelValidator's job at Build.
//
// Link:
// Links this instance to targets through role. The opposite end is implied.
//
// Done:
// Finishes the instance and returns to the object model builder.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class InstanceBuilder
{
  private readonly ObjectModelBuilder ParentObjectModelBuilder;
  private readonly string Name;
  private readonly string ClassName;
  private readonly bool ConfiguredByLambda;
  private readonly Func<InstanceReader, object> Materialize;
  private readonly Func<object, IReadOnlyList<InvariantViolation>> Violations;
  private readonly List<Slot> Slots = [];
  private readonly List<(string Role, string Target)> Links = [];
  private bool Completed;

  internal InstanceBuilder
  (
    ObjectModelBuilder parentObjectModelBuilder,
    string name,
    string className,
    bool configuredByLambda,
    Func<InstanceReader, object> materialize,
    Func<object, IReadOnlyList<InvariantViolation>> violations
  )
  {
    ParentObjectModelBuilder = parentObjectModelBuilder;
    Name = name;
    ClassName = className;
    ConfiguredByLambda = configuredByLambda;
    Materialize = materialize;
    Violations = violations;
  }

  public InstanceBuilder Slot(string attribute, params object?[]? values)
  {
    ArgumentException.ThrowIfNullOrEmpty(attribute);
    RequireOpen();
    if (Slots.Exists(slot => slot.AttributeName == attribute))
    {
      throw new InvalidOperationException($"Instance '{Name}' already has a slot for '{attribute}'.");
    }

    object?[] copied = values is null ? [null] : [.. values];
    Slots.Add(new Slot(attribute, copied));
    return this;
  }

  public InstanceBuilder Link(string role, params string[] targets)
  {
    ArgumentException.ThrowIfNullOrEmpty(role);
    ArgumentNullException.ThrowIfNull(targets);
    RequireOpen();
    foreach (string target in targets)
    {
      ArgumentException.ThrowIfNullOrEmpty(target, nameof(targets));
      Links.Add((role, target));
    }

    return this;
  }

  public ObjectModelBuilder Done()
  {
    if (ConfiguredByLambda)
    {
      throw new InvalidOperationException
      (
        $"Instance '{Name}' is configured by a lambda. Do not call Done inside the lambda."
      );
    }

    Complete();
    return ParentObjectModelBuilder;
  }

  internal void Complete()
  {
    RequireOpen();
    Completed = true;
    ParentObjectModelBuilder.AddInstance(new InstanceSpecification(Name, ClassName, Slots.ToArray(), Materialize, Violations), Links.ToArray());
  }

  private void RequireOpen()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Instance '{Name}' is already complete.");
    }
  }
}
