#region Purpose
// Nested builder for one class: attributes, invariants and operations, then Done returns to the model.
#endregion
#region Design
// Same shape as StateBuilder. The lambda form completes the class when the lambda returns, and Done
// is not called inside it. The nested form returns this builder, and Done hands the class to the parent.
// An attribute or invariant that never reaches the class is not in the model.
// Complete copies the lists. Attribute and Invariant throw once the class is complete, so a later
// call cannot change the class that was handed to the model.
// Operation<T> takes the generated record of this class so its conditions are typed lambdas (task 004).
// T names the record by IModelRecord.ClassName, so a different class throws here. Operation names are
// not checked for duplicates here: DefinitionValidator reports CM008 against every member and general.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Builds one class inside a <see cref="ClassModelBuilder"/>.
/// </summary>
public sealed class ClassBuilder
{
  private readonly ClassModelBuilder Parent;
  private readonly string Name;
  private readonly bool IsAbstract;
  private readonly bool ConfiguredByLambda;
  private readonly List<ModelAttribute> Attributes = [];
  private readonly List<ClassInvariant> Invariants = [];
  private readonly List<ModelOperation> Operations = [];
  private bool Completed;

  internal ClassBuilder(ClassModelBuilder parent, string name, bool isAbstract, bool configuredByLambda)
  {
    Parent = parent;
    Name = name;
    IsAbstract = isAbstract;
    ConfiguredByLambda = configuredByLambda;
  }

  /// <summary>
  /// Adds an attribute.
  /// </summary>
  /// <param name="name">The attribute name. It becomes the generated property name.</param>
  /// <param name="typeName">The type name, a model classifier or a C# type.</param>
  /// <param name="multiplicity">The multiplicity literal. The default is <c>1</c>.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> or <paramref name="typeName"/> is empty.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the class is already complete, or when <paramref name="name"/> is not a C# identifier or is already used on this class.</exception>
  public ClassBuilder Attribute(string name, string typeName, string multiplicity = "1")
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentException.ThrowIfNullOrEmpty(typeName);
    ArgumentException.ThrowIfNullOrEmpty(multiplicity);
    RequireOpen();
    RequireIdentifier(name, "attribute");
    if (Attributes.Exists(attribute => attribute.Name == name) || Invariants.Exists(invariant => invariant.Name == name))
    {
      throw new InvalidOperationException($"Class '{Name}' already has a member named '{name}'.");
    }

    Attributes.Add(new ModelAttribute(name, typeName, multiplicity));
    return this;
  }

  /// <summary>
  /// Adds an invariant whose predicate is a C# boolean expression over the generated record.
  /// </summary>
  /// <param name="name">The invariant name.</param>
  /// <param name="predicate">The expression, reading the generated properties. <c>this</c> is the record.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> or <paramref name="predicate"/> is empty.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the class is already complete, or when <paramref name="name"/> is already used on this class.</exception>
  public ClassBuilder Invariant(string name, string predicate)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentException.ThrowIfNullOrEmpty(predicate);
    RequireOpen();
    RequireIdentifier(name, "invariant");
    if (Attributes.Exists(attribute => attribute.Name == name) || Invariants.Exists(invariant => invariant.Name == name))
    {
      throw new InvalidOperationException($"Class '{Name}' already has a member named '{name}'.");
    }

    Invariants.Add(new ClassInvariant(name, predicate));
    return this;
  }

  /// <summary>
  /// Starts an operation. Call <see cref="OperationBuilder{T}.Done"/> to return here.
  /// </summary>
  /// <typeparam name="T">The generated record of this class.</typeparam>
  /// <param name="name">The operation name. It becomes the generated method name.</param>
  /// <returns>The nested operation builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is empty.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the class is already complete, <paramref name="name"/> is not a C# identifier, or <typeparamref name="T"/> is not this class's record.</exception>
  public OperationBuilder<T> Operation<T>(string name) where T : class, IModelRecord<T>
  {
    StartOperation<T>(name);
    return new OperationBuilder<T>(this, name, configuredByLambda: false);
  }

  /// <summary>
  /// Declares an operation configured by <paramref name="configure"/>.
  /// </summary>
  /// <typeparam name="T">The generated record of this class.</typeparam>
  /// <param name="name">The operation name.</param>
  /// <param name="configure">Adds parameters, the return type and conditions. Do not call <see cref="OperationBuilder{T}.Done"/> inside it.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is empty.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the class is already complete, <paramref name="name"/> is not a C# identifier, or <typeparamref name="T"/> is not this class's record.</exception>
  public ClassBuilder Operation<T>(string name, Action<OperationBuilder<T>> configure) where T : class, IModelRecord<T>
  {
    ArgumentNullException.ThrowIfNull(configure);
    StartOperation<T>(name);
    OperationBuilder<T> operation = new(this, name, configuredByLambda: true);
    configure(operation);
    AddOperation(operation.Complete());
    return this;
  }

  /// <summary>
  /// Finishes the class and returns to the model builder.
  /// </summary>
  /// <returns>The model builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the class was opened with a lambda, or Done was already called.</exception>
  public ClassModelBuilder Done()
  {
    if (ConfiguredByLambda)
    {
      throw new InvalidOperationException
      (
        $"Class '{Name}' is configured by a lambda. Do not call Done inside the lambda."
      );
    }

    Parent.AddClass(Complete());
    return Parent;
  }

  internal ModelClass Complete()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Class '{Name}' is already complete.");
    }

    Completed = true;
    return new ModelClass(Name, IsAbstract, Attributes.ToArray(), Invariants.ToArray(), Operations.ToArray());
  }

  internal void AddOperation(ModelOperation operation)
  {
    RequireOpen();
    Operations.Add(operation);
  }

  private void StartOperation<T>(string name) where T : class, IModelRecord<T>
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    RequireOpen();
    RequireIdentifier(name, "operation");
    if (T.ClassName != Name)
    {
      throw new InvalidOperationException
      (
        $"Class '{Name}': operation '{name}' names the record of '{T.ClassName}'. Use Operation<{Name}>."
      );
    }
  }

  private void RequireOpen()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Class '{Name}' is already complete.");
    }
  }

  private void RequireIdentifier(string name, string kind)
  {
    if (!CSharpNames.IsIdentifier(name))
    {
      throw new InvalidOperationException($"Class '{Name}': {kind} '{name}' is not a C# identifier.");
    }
  }
}
