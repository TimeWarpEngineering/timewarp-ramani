#region Purpose
// Nested builder for one operation: parameters, return type, named pre and postconditions, the guard.
#endregion
#region Design
// Same shape as ClassBuilder. The lambda form completes the operation when the lambda returns; the
// nested form returns this builder and Done hands the operation to the class.
// T is the generated record of the declaring class, so Pre and Post take typed C# lambdas. The lambda
// names the record emitted from this chain, which compiles because the generator adds that record to
// the same compilation. ClassBuilder.Operation checks T against the class name.
// Names that are not C# identifiers throw here, like Attribute. Duplicate names are left to
// DefinitionValidator (CM008) so the rule has one home. Types and multiplicities are the attribute
// vocabulary and are checked at Build (CM009, CM001).
// The generator reads the same calls. A condition lambda has to be static, because the generator pastes
// its text into the generated record, where a captured local does not exist (CM010 otherwise).
//
// Returns:
// Declares the return type. An operation without one returns nothing.
//
// Pre:
// Adds a named precondition over the record the operation is called on.
//
// Post:
// Adds a named postcondition over the pre-state and the post-state.
//
// Guarded:
// Opts in to the contract guard: the generated method checks every condition and throws a
// ContractViolationException that names the first one that does not hold.
//
// Done:
// Finishes the operation and returns to the class builder.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class OperationBuilder<T> where T : class, IModelRecord<T>
{
  private readonly ClassBuilder ParentClassBuilder;
  private readonly string Name;
  private readonly bool ConfiguredByLambda;
  private readonly List<OperationParameter> Parameters = [];
  private readonly List<OperationCondition> Preconditions = [];
  private readonly List<OperationCondition> Postconditions = [];
  private string? ReturnTypeName;
  private string ReturnMultiplicity = "1";
  private bool IsGuarded;
  private bool Completed;

  internal OperationBuilder(ClassBuilder parentClassBuilder, string name, bool configuredByLambda)
  {
    ParentClassBuilder = parentClassBuilder;
    Name = name;
    ConfiguredByLambda = configuredByLambda;
  }

  public OperationBuilder<T> Parameter(string name, string typeName, string multiplicity = "1")
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentException.ThrowIfNullOrEmpty(typeName);
    ArgumentException.ThrowIfNullOrEmpty(multiplicity);
    RequireOpen();
    RequireIdentifier(name, "parameter");
    Parameters.Add(new OperationParameter(name, typeName, multiplicity));
    return this;
  }

  public OperationBuilder<T> Returns(string typeName, string multiplicity = "1")
  {
    ArgumentException.ThrowIfNullOrEmpty(typeName);
    ArgumentException.ThrowIfNullOrEmpty(multiplicity);
    RequireOpen();
    if (ReturnTypeName is not null)
    {
      throw new InvalidOperationException($"Operation '{T.ClassName}.{Name}' already returns '{ReturnTypeName}'.");
    }

    ReturnTypeName = typeName;
    ReturnMultiplicity = multiplicity;
    return this;
  }

  public OperationBuilder<T> Pre(string name, Func<T, bool> predicate)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentNullException.ThrowIfNull(predicate);
    RequireOpen();
    RequireIdentifier(name, "precondition");
    Preconditions.Add(new OperationCondition(name, ConditionKind.Precondition, (before, _) => predicate(Record(before))));
    return this;
  }

  public OperationBuilder<T> Post(string name, Func<T, T, bool> predicate)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentNullException.ThrowIfNull(predicate);
    RequireOpen();
    RequireIdentifier(name, "postcondition");
    Postconditions.Add(new OperationCondition(name, ConditionKind.Postcondition, (before, after) => predicate(Record(before), Record(after))));
    return this;
  }

  public OperationBuilder<T> Guarded()
  {
    RequireOpen();
    IsGuarded = true;
    return this;
  }

  public ClassBuilder Done()
  {
    if (ConfiguredByLambda)
    {
      throw new InvalidOperationException
      (
        $"Operation '{T.ClassName}.{Name}' is configured by a lambda. Do not call Done inside the lambda."
      );
    }

    ParentClassBuilder.FinishOperation(Complete());
    return ParentClassBuilder;
  }

  internal ModelOperation Complete()
  {
    RequireOpen();
    Completed = true;
    return new ModelOperation
    (
      Name,
      Parameters.ToArray(),
      ReturnTypeName,
      ReturnMultiplicity,
      Preconditions.ToArray(),
      Postconditions.ToArray(),
      IsGuarded,
      isUntyped: false
    );
  }

  private static T Record(object state) =>
    state as T ?? throw new ArgumentException($"'{state.GetType().Name}' is not a '{T.ClassName}' record.", nameof(state));

  private void RequireOpen()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Operation '{T.ClassName}.{Name}' is already complete.");
    }
  }

  private void RequireIdentifier(string name, string kind)
  {
    if (!CSharpNames.IsIdentifier(name))
    {
      throw new InvalidOperationException($"Operation '{T.ClassName}.{Name}': {kind} '{name}' is not a C# identifier.");
    }
  }
}
