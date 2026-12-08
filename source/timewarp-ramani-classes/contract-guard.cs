#region Purpose
// The throw helper a generated guarded operation calls for each condition.
#endregion
#region Design
// The guard itself is generated: the wrapper evaluates each pasted lambda in declaration order and
// passes the result here. This class only turns a false result into a named ContractViolationException,
// so every generated model reports a violation the same way (task 004 Notes).
//
// Require:
// Throws when a precondition does not hold.
//
// Ensure:
// Throws when a postcondition does not hold.
#endregion

namespace TimeWarp.Ramani.Classes;

public static class ContractGuard
{
  public static void Require(bool holds, string className, string operationName, string conditionName)
  {
    if (!holds)
    {
      throw new ContractViolationException(className, operationName, conditionName, ConditionKind.Precondition);
    }
  }

  public static void Ensure(bool holds, string className, string operationName, string conditionName)
  {
    if (!holds)
    {
      throw new ContractViolationException(className, operationName, conditionName, ConditionKind.Postcondition);
    }
  }
}
