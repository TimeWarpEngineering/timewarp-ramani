#region Purpose
// Mutable authoring state the builder freezes into UML types at Build.
#endregion

namespace TimeWarp.Ramani.Interactions;

internal sealed class FragmentDraft
{
  internal FragmentDraft
  (
    string name,
    InteractionOperator interactionOperator,
    int? minimum,
    int? maximum,
    int order,
    string? enclosingOperand
  )
  {
    Name = name;
    InteractionOperator = interactionOperator;
    Minimum = minimum;
    Maximum = maximum;
    Order = order;
    EnclosingOperand = enclosingOperand;
  }

  internal string Name { get; }

  internal InteractionOperator InteractionOperator { get; }

  internal int? Minimum { get; }

  internal int? Maximum { get; }

  internal int Order { get; }

  internal string? EnclosingOperand { get; }

  internal List<string> Operands { get; } = [];
}

internal sealed class OperandDraft
{
  internal OperandDraft(string name, string? guard, string? parentOperand)
  {
    Name = name;
    Guard = guard;
    ParentOperand = parentOperand;
  }

  internal string Name { get; }

  internal string? Guard { get; }

  internal string? ParentOperand { get; }

  internal List<string> Messages { get; } = [];
}
