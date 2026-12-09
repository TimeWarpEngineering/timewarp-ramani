#region Purpose
// Thrown by a guarded operation when a precondition or postcondition does not hold.
#endregion
#region Design
// The condition is named as declared with Pre or Post, so a caller can tell "the entry is not
// balanced" from "the period is closed" without parsing the message. The standard constructors exist
// for the exception conventions. They leave the names empty.
//
// ContractViolationException constructor:
// Initializes a new instance with no condition named.
// Initializes a new instance with a message and no condition named.
// Initializes a new instance with a message, an inner exception and no condition named.
// Initializes a new instance for the named condition.
//
// ClassName:
// Gets the class that declares the operation.
//
// ConditionName:
// Gets the name of the condition that did not hold, as passed to `Pre` or `Post`.
//
// ConditionKind:
// Gets whether the failed condition is a precondition or a postcondition.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class ContractViolationException : InvalidOperationException
{
  public ContractViolationException()
  {
  }

  public ContractViolationException(string message)
    : base(message)
  {
  }

  public ContractViolationException(string message, Exception innerException)
    : base(message, innerException)
  {
  }

  public ContractViolationException(string className, string operationName, string conditionName, ConditionKind conditionKind)
    : base(Describe(className, operationName, conditionName, conditionKind))
  {
    ClassName = className;
    OperationName = operationName;
    ConditionName = conditionName;
    ConditionKind = conditionKind;
  }

  public string ClassName { get; } = "";

  public string OperationName { get; } = "";

  public string ConditionName { get; } = "";

  public ConditionKind ConditionKind { get; }

  private static string Describe(string className, string operationName, string conditionName, ConditionKind conditionKind)
  {
    string role = conditionKind == ConditionKind.Precondition ? "precondition" : "postcondition";
    return $"{className}.{operationName}: {role} '{conditionName}' does not hold.";
  }
}
