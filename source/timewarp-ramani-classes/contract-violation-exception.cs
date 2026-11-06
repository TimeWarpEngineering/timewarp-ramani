#region Purpose
// Thrown by a guarded operation when a precondition or postcondition does not hold.
#endregion
#region Design
// The condition is named as declared with Pre or Post, so a caller can tell "the entry is not
// balanced" from "the period is closed" without parsing the message. The standard constructors exist
// for the exception conventions. They leave the names empty.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// A guarded operation's precondition or postcondition did not hold.
/// </summary>
public sealed class ContractViolationException : InvalidOperationException
{
  /// <summary>Initializes a new instance with no condition named.</summary>
  public ContractViolationException()
  {
  }

  /// <summary>Initializes a new instance with a message and no condition named.</summary>
  /// <param name="message">The message.</param>
  public ContractViolationException(string message)
    : base(message)
  {
  }

  /// <summary>Initializes a new instance with a message, an inner exception and no condition named.</summary>
  /// <param name="message">The message.</param>
  /// <param name="innerException">The exception that caused this one.</param>
  public ContractViolationException(string message, Exception innerException)
    : base(message, innerException)
  {
  }

  /// <summary>
  /// Initializes a new instance for the named condition.
  /// </summary>
  /// <param name="className">The class that declares the operation.</param>
  /// <param name="operationName">The operation.</param>
  /// <param name="conditionName">The condition that did not hold.</param>
  /// <param name="kind">Whether it is a precondition or a postcondition.</param>
  public ContractViolationException(string className, string operationName, string conditionName, ConditionKind kind)
    : base(Describe(className, operationName, conditionName, kind))
  {
    ClassName = className;
    OperationName = operationName;
    ConditionName = conditionName;
    Kind = kind;
  }

  /// <summary>Gets the class that declares the operation.</summary>
  public string ClassName { get; } = "";

  /// <summary>Gets the operation name.</summary>
  public string OperationName { get; } = "";

  /// <summary>Gets the name of the condition that did not hold, as passed to <c>Pre</c> or <c>Post</c>.</summary>
  public string ConditionName { get; } = "";

  /// <summary>Gets whether the failed condition is a precondition or a postcondition.</summary>
  public ConditionKind Kind { get; }

  private static string Describe(string className, string operationName, string conditionName, ConditionKind kind)
  {
    string role = kind == ConditionKind.Precondition ? "precondition" : "postcondition";
    return $"{className}.{operationName}: {role} '{conditionName}' does not hold.";
  }
}
