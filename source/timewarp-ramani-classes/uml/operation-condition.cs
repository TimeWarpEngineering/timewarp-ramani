#region Purpose
// A named precondition or postcondition of an operation.
#endregion
#region Design
// Unlike ClassInvariant, the predicate is a compiled C# lambda over the generated record. The lambda is
// in the chain that generates the record, which compiles because the generator adds the record to the
// same compilation. The generator pastes the lambda text into the guarded wrapper, and the definition
// keeps the compiled delegate so a test can evaluate a condition against any record (task 004).
// A precondition reads the pre-state. A postcondition reads the pre-state and the post-state, the way
// OCL @pre reads the value before the call. The delegate is stored untyped and checks the record type.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// An operation constraint (UML 2.5.1 Constraint in Operation::precondition or Operation::postcondition).
/// </summary>
public sealed class OperationCondition
{
  private readonly Func<object, object, bool> Predicate;

  internal OperationCondition(string name, ConditionKind kind, Func<object, object, bool> predicate)
  {
    Name = name;
    Kind = kind;
    Predicate = predicate;
  }

  /// <summary>Gets the condition name. A <see cref="ContractViolationException"/> reports it.</summary>
  public string Name { get; }

  /// <summary>Gets whether the condition is a precondition or a postcondition.</summary>
  public ConditionKind Kind { get; }

  /// <summary>
  /// Evaluates the condition on one state. A postcondition sees that state as both the pre-state and the post-state.
  /// </summary>
  /// <param name="state">A record of the operation's class.</param>
  /// <returns>Whether the condition holds.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="state"/> is null.</exception>
  /// <exception cref="ArgumentException">Thrown when <paramref name="state"/> is not a record of the operation's class.</exception>
  public bool Holds(object state) => Holds(state, state);

  /// <summary>
  /// Evaluates the condition. A precondition reads only <paramref name="before"/>.
  /// </summary>
  /// <param name="before">The pre-state, the record the operation was called on.</param>
  /// <param name="after">The post-state, the record the operation produced.</param>
  /// <returns>Whether the condition holds.</returns>
  /// <exception cref="ArgumentNullException">Thrown when either state is null.</exception>
  /// <exception cref="ArgumentException">Thrown when a state is not a record of the operation's class.</exception>
  public bool Holds(object before, object after)
  {
    ArgumentNullException.ThrowIfNull(before);
    ArgumentNullException.ThrowIfNull(after);
    return Predicate(before, after);
  }
}
