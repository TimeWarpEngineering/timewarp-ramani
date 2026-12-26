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
// because records are immutable and a changing operation returns the new state. Otherwise it is this. The interpreter qualifies names in each static lambda
// before the wrapper casts it to its Func type.
//
// AppendGuarded:
// TypeOf yields the bare class name only for one required value (1, 1..1, 01), not 0..1 or a list.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class OperationEmitter
{
  private const string Guard = "global::TimeWarp.Ramani.Classes.ContractGuard";

  public static void Append(StringBuilder codeStringBuilder, ClassModelClass classModelClass)
  {
    foreach (ClassModelOperation classModelOperation in classModelClass.OperationsEquatableArray)
    {
      AppendOperation(codeStringBuilder, classModelClass.Name, classModelOperation);
    }
  }

  private static void AppendOperation(StringBuilder codeStringBuilder, string self, ClassModelOperation classModelOperation)
  {
    string returnType = classModelOperation.ReturnType is string declared
      ? ClassModelEmitter.TypeOf(declared, classModelOperation.ReturnClassModelMultiplicity)
      : "void";
    string parameters = string.Join(", ", classModelOperation.ParametersEquatableArray.Select(static classModelParameter => ClassModelEmitter.TypeOf(classModelParameter.TypeName, classModelParameter.ClassModelMultiplicity) + " " + classModelParameter.Name));
    string arguments = string.Join(", ", classModelOperation.ParametersEquatableArray.Select(static classModelParameter => classModelParameter.Name));
    string signature = classModelOperation.Name + "(" + parameters + ")";
    string core = classModelOperation.Name + "Core(" + arguments + ")";
    bool returns = returnType != "void";

    if (codeStringBuilder[codeStringBuilder.Length - 2] != '{')
    {
      codeStringBuilder.Append('\n');
    }

    codeStringBuilder.Append("  /// <summary>Operation <c>").Append(classModelOperation.Name).Append("</c> of the model. Implement <c>").Append(classModelOperation.Name).Append("Core</c>.</summary>\n");
    codeStringBuilder.Append("  public ").Append(returnType).Append(' ').Append(signature);
    if (!classModelOperation.IsGuarded || classModelOperation.ConditionsEquatableArray.Length == 0)
    {
      codeStringBuilder.Append(" => ").Append(core).Append(";\n");
    }
    else
    {
      AppendGuarded(codeStringBuilder, self, classModelOperation, returnType, returns, core);
    }

    codeStringBuilder.Append("\n  private partial ").Append(returnType).Append(' ').Append(classModelOperation.Name).Append("Core(").Append(parameters).Append(");\n");
  }

  private static void AppendGuarded(StringBuilder codeStringBuilder, string self, ClassModelOperation classModelOperation, string returnType, bool returns, string core)
  {
    codeStringBuilder.Append("\n  {\n");
    foreach (ClassModelCondition classModelCondition in classModelOperation.ConditionsEquatableArray)
    {
      if (classModelCondition.ClassModelConditionKind == ClassModelConditionKind.Pre)
      {
        codeStringBuilder.Append("    ").Append(Guard).Append(".Require(((global::System.Func<").Append(self).Append(", bool>)(");
        codeStringBuilder.Append(classModelCondition.Lambda).Append("))(this), ");
        AppendNames(codeStringBuilder, self, classModelOperation.Name, classModelCondition.Name);
      }
    }

    bool hasPost = classModelOperation.ConditionsEquatableArray.Any(static classModelCondition => classModelCondition.ClassModelConditionKind == ClassModelConditionKind.Post);
    codeStringBuilder.Append("    ");
    if (returns)
    {
      codeStringBuilder.Append(returnType).Append(" ramaniResult = ");
    }

    codeStringBuilder.Append(core).Append(";\n");
    if (hasPost)
    {
      bool selfIsAfter = returns && returnType == self;
      string after = selfIsAfter ? "ramaniResult" : "this";
      foreach (ClassModelCondition classModelCondition in classModelOperation.ConditionsEquatableArray)
      {
        if (classModelCondition.ClassModelConditionKind == ClassModelConditionKind.Post)
        {
          codeStringBuilder.Append("    ").Append(Guard).Append(".Ensure(((global::System.Func<").Append(self).Append(", ").Append(self).Append(", bool>)(");
          codeStringBuilder.Append(classModelCondition.Lambda).Append("))(this, ").Append(after).Append("), ");
          AppendNames(codeStringBuilder, self, classModelOperation.Name, classModelCondition.Name);
        }
      }
    }

    if (returns)
    {
      codeStringBuilder.Append("    return ramaniResult;\n");
    }

    codeStringBuilder.Append("  }\n");
  }

  private static void AppendNames(StringBuilder codeStringBuilder, string self, string operation, string condition) =>
    codeStringBuilder.Append('"').Append(self).Append("\", \"").Append(operation).Append("\", \"").Append(condition).Append("\");\n");
}
