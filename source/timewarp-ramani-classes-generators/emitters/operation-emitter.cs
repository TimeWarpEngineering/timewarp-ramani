#region Purpose
// Emits each operation of a class: the public method with the model's signature and its NameCore partial.
#endregion
#region Design
// The guard is a generated wrapper, not a runtime helper (task 004 Notes). The public method has the
// declared parameters and return type, and calls a private partial NameCore with the same signature,
// which the author implements in a hand-written partial of the record. Without Guarded the method only
// forwards. With Guarded it evaluates each precondition on this, in declaration order, calls NameCore,
// then evaluates each postcondition on (this, post-state) and throws through ContractGuard, which
// names the condition. The post-state is the returned record when the emitted return type is the
// record itself, that is, the operation returns its own class with one required value (1, 1..1),
// because records are immutable and a changing operation returns the new state. Otherwise it is this. Each condition is the author's static lambda, pasted and cast to its Func type,
// so its text compiles here exactly as it did in the chain.
//
// AppendGuarded:
// TypeOf yields the bare class name only for one required value (1, 1..1, 01), not 0..1 or a list.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class OperationEmitter
{
  private const string Guard = "global::TimeWarp.Ramani.Classes.ContractGuard";

  public static void Append(StringBuilder code, ClassModelClass modelClass)
  {
    foreach (ClassModelOperation operation in modelClass.Operations)
    {
      AppendOperation(code, modelClass.Name, operation);
    }
  }

  private static void AppendOperation(StringBuilder code, string self, ClassModelOperation operation)
  {
    string returnType = operation.ReturnType is string declared
      ? ClassModelEmitter.TypeOf(declared, operation.ReturnMultiplicity)
      : "void";
    string parameters = string.Join(", ", operation.Parameters.Select(static parameter => ClassModelEmitter.TypeOf(parameter.TypeName, parameter.Multiplicity) + " " + parameter.Name));
    string arguments = string.Join(", ", operation.Parameters.Select(static parameter => parameter.Name));
    string signature = operation.Name + "(" + parameters + ")";
    string core = operation.Name + "Core(" + arguments + ")";
    bool returns = returnType != "void";

    if (code[code.Length - 2] != '{')
    {
      code.Append('\n');
    }

    code.Append("  /// <summary>Operation <c>").Append(operation.Name).Append("</c> of the model. Implement <c>").Append(operation.Name).Append("Core</c>.</summary>\n");
    code.Append("  public ").Append(returnType).Append(' ').Append(signature);
    if (!operation.IsGuarded || operation.Conditions.Length == 0)
    {
      code.Append(" => ").Append(core).Append(";\n");
    }
    else
    {
      AppendGuarded(code, self, operation, returnType, returns, core);
    }

    code.Append("\n  private partial ").Append(returnType).Append(' ').Append(operation.Name).Append("Core(").Append(parameters).Append(");\n");
  }

  private static void AppendGuarded(StringBuilder code, string self, ClassModelOperation operation, string returnType, bool returns, string core)
  {
    code.Append("\n  {\n");
    foreach (ClassModelCondition condition in operation.Conditions)
    {
      if (condition.Kind == "Pre")
      {
        code.Append("    ").Append(Guard).Append(".Require(((global::System.Func<").Append(self).Append(", bool>)(");
        code.Append(condition.Lambda).Append("))(this), ");
        AppendNames(code, self, operation.Name, condition.Name);
      }
    }

    bool hasPost = operation.Conditions.Any(static condition => condition.Kind == "Post");
    code.Append("    ");
    if (returns)
    {
      code.Append(returnType).Append(" ramaniResult = ");
    }

    code.Append(core).Append(";\n");
    if (hasPost)
    {
      bool selfIsAfter = returns && returnType == self;
      string after = selfIsAfter ? "ramaniResult" : "this";
      foreach (ClassModelCondition condition in operation.Conditions)
      {
        if (condition.Kind == "Post")
        {
          code.Append("    ").Append(Guard).Append(".Ensure(((global::System.Func<").Append(self).Append(", ").Append(self).Append(", bool>)(");
          code.Append(condition.Lambda).Append("))(this, ").Append(after).Append("), ");
          AppendNames(code, self, operation.Name, condition.Name);
        }
      }
    }

    if (returns)
    {
      code.Append("    return ramaniResult;\n");
    }

    code.Append("  }\n");
  }

  private static void AppendNames(StringBuilder code, string self, string operation, string condition) =>
    code.Append('"').Append(self).Append("\", \"").Append(operation).Append("\", \"").Append(condition).Append("\");\n");
}
