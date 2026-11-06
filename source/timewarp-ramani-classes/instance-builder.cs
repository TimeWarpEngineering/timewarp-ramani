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
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Builds one instance specification inside an <see cref="ObjectModelBuilder"/>.
/// </summary>
public sealed class InstanceBuilder
{
  private readonly ObjectModelBuilder Parent;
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
    ObjectModelBuilder parent,
    string name,
    string className,
    bool configuredByLambda,
    Func<InstanceReader, object> materialize,
    Func<object, IReadOnlyList<InvariantViolation>> violations
  )
  {
    Parent = parent;
    Name = name;
    ClassName = className;
    ConfiguredByLambda = configuredByLambda;
    Materialize = materialize;
    Violations = violations;
  }

  /// <summary>
  /// Gives <paramref name="attribute"/> its values.
  /// </summary>
  /// <param name="attribute">The attribute name, declared on the class or a general.</param>
  /// <param name="values">The values. Pass <see cref="ObjectModel.Ref"/> to refer to another instance.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="attribute"/> is empty.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the instance is complete or already has a slot for <paramref name="attribute"/>.</exception>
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

  /// <summary>
  /// Links this instance to <paramref name="targets"/> through <paramref name="role"/>. The opposite end is implied.
  /// </summary>
  /// <param name="role">The association end on this instance's class or a general.</param>
  /// <param name="targets">The linked instance names.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="role"/> or a target is empty.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the instance is complete.</exception>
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

  /// <summary>
  /// Finishes the instance and returns to the object model builder.
  /// </summary>
  /// <returns>The object model builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the instance was opened with a lambda, or Done was already called.</exception>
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
    return Parent;
  }

  internal void Complete()
  {
    RequireOpen();
    Completed = true;
    Parent.AddInstance(new InstanceSpecification(Name, ClassName, Slots.ToArray(), Materialize, Violations), Links.ToArray());
  }

  private void RequireOpen()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Instance '{Name}' is already complete.");
    }
  }
}
