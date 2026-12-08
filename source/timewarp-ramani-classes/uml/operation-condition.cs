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
//
// Name:
// Gets the condition name. A ContractViolationException reports it.
//
// Kind:
// Gets whether the condition is a precondition or a postcondition.
//
// Holds:
// Evaluates the condition on one state. A postcondition sees that state as both the pre-state and
// the post-state.
// Evaluates the condition. A precondition reads only before.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class OperationCondition
{
  private readonly Func<object, object, bool> Predicate;

  internal OperationCondition(string name, ConditionKind conditionKind, Func<object, object, bool> predicate)
  {
    Name = name;
    ConditionKind = conditionKind;
    Predicate = predicate;
  }

  public string Name { get; }

  public ConditionKind ConditionKind { get; }

  public bool Holds(object state) => Holds(state, state);

  public bool Holds(object before, object after)
  {
    ArgumentNullException.ThrowIfNull(before);
    ArgumentNullException.ThrowIfNull(after);
    return Predicate(before, after);
  }
}
