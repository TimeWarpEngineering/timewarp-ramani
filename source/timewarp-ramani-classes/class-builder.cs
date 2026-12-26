#region Purpose
// Nested builder for one class: attributes, invariants and operations, then Done returns to the model.
#endregion
#region Design
// Same shape as StateBuilder. The lambda form completes the class when the lambda returns, and Done
// is not called inside it. The nested form returns this builder, and Done hands the class to the parent.
// An attribute or invariant that never reaches the class is not in the model.
// If a nested operation lacks Done(), completing the class or starting another nested operation throws CM010.
// Complete copies the lists. Attribute and Invariant throw once the class is complete, so a later
// call cannot change the class that was handed to the model.
// Operation<T> takes the generated record of this class so its conditions are typed lambdas.
// T names the record by IModelRecord.ClassName, so a different class throws here. Operation names are
// not checked for duplicates here: DefinitionValidator reports CM008 against every member and general.
//
// Attribute:
// Adds an attribute. The overloads with a configure lambda let it apply stereotypes and mark the attribute
// Derived (AttributeBuilder).
//
// Invariant:
// Adds an invariant whose predicate is a C# boolean expression over the generated record.
//
// Operation:
// Starts an operation. Call OperationBuilder{T}.Done to return here.
// Declares an operation configured by configure.
// Declares an untyped operation configured by configure: a signature with no record type argument, so no
// conditions. Use it on a model whose records are off (CM018 otherwise). It cannot be called as
// Operation(name) without a lambda, because that form would need Done and a second builder type.
//
// Done:
// Finishes the class and returns to the model builder.
//
// Apply:
// Applies a stereotype to the class. Pass `new X(...)`: the generator reads the tags from that expression.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class ClassBuilder
{
  private readonly ClassModelBuilder ParentClassModelBuilder;
  private readonly string Name;
  private readonly bool IsAbstract;
  private readonly bool ConfiguredByLambda;
  private readonly List<ModelAttribute> Attributes = [];
  private readonly List<ClassInvariant> Invariants = [];
  private readonly List<ModelOperation> Operations = [];
  private readonly List<AppliedStereotype> Stereotypes = [];
  private string? OpenOperationName;
  private bool Completed;

  internal ClassBuilder(ClassModelBuilder parentClassModelBuilder, string name, bool isAbstract, bool configuredByLambda)
  {
    ParentClassModelBuilder = parentClassModelBuilder;
    Name = name;
    IsAbstract = isAbstract;
    ConfiguredByLambda = configuredByLambda;
  }

  public ClassBuilder Attribute(string name, string typeName, string multiplicity = "1") =>
    AddAttribute(name, typeName, multiplicity, configure: null);

  public ClassBuilder Attribute(string name, string typeName, Action<AttributeBuilder> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    return AddAttribute(name, typeName, "1", configure);
  }

  public ClassBuilder Attribute(string name, string typeName, string multiplicity, Action<AttributeBuilder> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    return AddAttribute(name, typeName, multiplicity, configure);
  }

  public ClassBuilder Invariant(string name, string predicate)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentException.ThrowIfNullOrEmpty(predicate);
    RequireOpen();
    RequireIdentifier(name, "invariant");
    if (Attributes.Exists(modelAttribute => modelAttribute.Name == name) || Invariants.Exists(classInvariant => classInvariant.Name == name))
    {
      throw new InvalidOperationException($"Class '{Name}' already has a member named '{name}'.");
    }

    Invariants.Add(new ClassInvariant(name, predicate));
    return this;
  }

  public OperationBuilder<T> Operation<T>(string name) where T : class, IModelRecord<T>
  {
    StartOperation<T>(name);
    RequireFinishedOperation();
    OpenOperationName = name;
    return new OperationBuilder<T>(this, name, configuredByLambda: false);
  }

  public ClassBuilder Operation<T>(string name, Action<OperationBuilder<T>> configure) where T : class, IModelRecord<T>
  {
    ArgumentNullException.ThrowIfNull(configure);
    StartOperation<T>(name);
    OperationBuilder<T> operationBuilder = new(this, name, configuredByLambda: true);
    configure(operationBuilder);
    AddOperation(operationBuilder.Complete());
    return this;
  }

  public ClassBuilder Operation(string name, Action<OperationSignatureBuilder> configure)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentNullException.ThrowIfNull(configure);
    RequireOpen();
    RequireIdentifier(name, "operation");
    OperationSignatureBuilder operationSignatureBuilder = new($"{Name}.{name}");
    configure(operationSignatureBuilder);
    AddOperation(operationSignatureBuilder.Complete(name));
    return this;
  }

  public ClassBuilder Apply<[DynamicallyAccessedMembers(StereotypeReader.StereotypeDynamicallyAccessedMemberTypes)] TStereotype>(TStereotype stereotype)
    where TStereotype : Stereotype
  {
    RequireOpen();
    Stereotypes.Add(StereotypeReader.Apply(stereotype, $"Class '{Name}'"));
    return this;
  }

  public ClassModelBuilder Done()
  {
    if (ConfiguredByLambda)
    {
      throw new InvalidOperationException
      (
        $"Class '{Name}' is configured by a lambda. Do not call Done inside the lambda."
      );
    }

    ParentClassModelBuilder.AddClass(Complete());
    return ParentClassModelBuilder;
  }

  internal ModelClass Complete()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Class '{Name}' is already complete.");
    }

    RequireFinishedOperation();
    Completed = true;
    return new ModelClass(Name, IsAbstract, Attributes.ToArray(), Invariants.ToArray(), Operations.ToArray(), Stereotypes.ToArray());
  }

  private void RequireFinishedOperation()
  {
    if (OpenOperationName is not null)
    {
      throw new InvalidOperationException($"CM010: Operation '{Name}.{OpenOperationName}' needs Done().");
    }
  }

  internal void FinishOperation(ModelOperation modelOperation)
  {
    AddOperation(modelOperation);
    OpenOperationName = null;
  }

  private void AddOperation(ModelOperation modelOperation)
  {
    RequireOpen();
    Operations.Add(modelOperation);
  }

  private ClassBuilder AddAttribute(string name, string typeName, string multiplicity, Action<AttributeBuilder>? configure)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentException.ThrowIfNullOrEmpty(typeName);
    ArgumentException.ThrowIfNullOrEmpty(multiplicity);
    RequireOpen();
    RequireIdentifier(name, "attribute");
    if (Attributes.Exists(modelAttribute => modelAttribute.Name == name) || Invariants.Exists(classInvariant => classInvariant.Name == name))
    {
      throw new InvalidOperationException($"Class '{Name}' already has a member named '{name}'.");
    }

    bool isDerived = false;
    IReadOnlyList<AppliedStereotype> stereotypes = [];
    if (configure is not null)
    {
      AttributeBuilder attributeBuilder = new($"Attribute '{Name}.{name}'");
      configure(attributeBuilder);
      (isDerived, stereotypes) = attributeBuilder.Complete();
    }

    Attributes.Add(new ModelAttribute(name, typeName, multiplicity, isDerived, stereotypes));
    return this;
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
