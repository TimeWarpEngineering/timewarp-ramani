#region Purpose
// The throw helper a generated guarded operation calls for each condition.
#endregion
#region Design
// The guard itself is generated: the wrapper evaluates each pasted lambda in declaration order and
// passes the result here. This class only turns a false result into a named ContractViolationException,
// so every generated model reports a violation the same way (task 004 Notes).
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Called by generated guarded operations. Not meant for hand-written code.
/// </summary>
public static class ContractGuard
{
  /// <summary>
  /// Throws when a precondition does not hold.
  /// </summary>
  /// <param name="holds">The evaluated precondition.</param>
  /// <param name="className">The class that declares the operation.</param>
  /// <param name="operationName">The operation.</param>
  /// <param name="conditionName">The precondition name.</param>
  /// <exception cref="ContractViolationException">Thrown when <paramref name="holds"/> is false.</exception>
  public static void Require(bool holds, string className, string operationName, string conditionName)
  {
    if (!holds)
    {
      throw new ContractViolationException(className, operationName, conditionName, ConditionKind.Precondition);
    }
  }

  /// <summary>
  /// Throws when a postcondition does not hold.
  /// </summary>
  /// <param name="holds">The evaluated postcondition.</param>
  /// <param name="className">The class that declares the operation.</param>
  /// <param name="operationName">The operation.</param>
  /// <param name="conditionName">The postcondition name.</param>
  /// <exception cref="ContractViolationException">Thrown when <paramref name="holds"/> is false.</exception>
  public static void Ensure(bool holds, string className, string operationName, string conditionName)
  {
    if (!holds)
    {
      throw new ContractViolationException(className, operationName, conditionName, ConditionKind.Postcondition);
    }
  }
}
