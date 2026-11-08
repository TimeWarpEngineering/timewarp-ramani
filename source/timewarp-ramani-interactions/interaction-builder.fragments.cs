#region Purpose
// Combined-fragment clauses on the interaction builder.
#endregion
#region Design
// Alt, par, and critical take a fragment lambda so each operand is named. Opt, break, and loop take
// one operand whose name is the fragment name, so a trace can name that operand. Fragment covers
// the operators that have no shorthand: neg, ref, seq, strict, ignore, and consider.
// A null guard is stored and IN006 rejects it on alt, opt, and break. Loop bounds are stored and
// IN007 rejects a minimum below zero or a maximum below the minimum.
#endregion

namespace TimeWarp.Ramani.Interactions;

public sealed partial class InteractionBuilder
{
  /// <summary>Declares an alt fragment.</summary>
  /// <param name="name">The fragment name.</param>
  /// <param name="configure">Adds operands. Do not call a completion method inside it.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Alt(string name, Action<FragmentBuilder> configure) =>
    Fragment(InteractionOperator.Alt, name, configure);

  /// <summary>Declares a par fragment.</summary>
  /// <param name="name">The fragment name.</param>
  /// <param name="configure">Adds operands.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Par(string name, Action<FragmentBuilder> configure) =>
    Fragment(InteractionOperator.Par, name, configure);

  /// <summary>Declares a critical fragment.</summary>
  /// <param name="name">The fragment name.</param>
  /// <param name="configure">Adds operands. Mermaid draws the rest after the first as <c>option</c>.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Critical(string name, Action<FragmentBuilder> configure) =>
    Fragment(InteractionOperator.Critical, name, configure);

  /// <summary>Declares an opt fragment with one operand.</summary>
  /// <param name="name">The fragment and operand name.</param>
  /// <param name="guard">The guard text, or null when the operand has none.</param>
  /// <param name="configure">Adds the messages of the operand.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Opt(string name, string? guard, Action<OperandBuilder> configure) =>
    AddSingle(InteractionOperator.Opt, name, minimum: null, maximum: null, guard, configure, enclosingOperand: null);

  /// <summary>Declares a break fragment with one operand.</summary>
  /// <param name="name">The fragment and operand name.</param>
  /// <param name="guard">The guard text, or null when the operand has none.</param>
  /// <param name="configure">Adds the messages of the operand.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Break(string name, string? guard, Action<OperandBuilder> configure) =>
    AddSingle(InteractionOperator.Break, name, minimum: null, maximum: null, guard, configure, enclosingOperand: null);

  /// <summary>Declares a loop fragment with one operand.</summary>
  /// <param name="name">The fragment and operand name.</param>
  /// <param name="minimum">The minimum repetitions.</param>
  /// <param name="maximum">The maximum repetitions, or null when the loop is unbounded.</param>
  /// <param name="guard">The guard text, or null.</param>
  /// <param name="configure">Adds the messages of the body.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Loop(string name, int minimum, int? maximum, string? guard, Action<OperandBuilder> configure) =>
    AddSingle(InteractionOperator.Loop, name, minimum, maximum, guard, configure, enclosingOperand: null);

  /// <summary>Declares a combined fragment for any <see cref="InteractionOperator"/>.</summary>
  /// <param name="operator">The operator.</param>
  /// <param name="name">The fragment name.</param>
  /// <param name="configure">Adds operands.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Fragment(InteractionOperator @operator, string name, Action<FragmentBuilder> configure) =>
    AddFragment(@operator, name, minimum: null, maximum: null, enclosingOperand: null, configure);

  internal InteractionBuilder AddSingle
  (
    InteractionOperator @operator,
    string name,
    int? minimum,
    int? maximum,
    string? guard,
    Action<OperandBuilder> configure,
    string? enclosingOperand
  )
  {
    ArgumentNullException.ThrowIfNull(configure);
    return AddFragment
    (
      @operator,
      name,
      minimum,
      maximum,
      enclosingOperand,
      fragment => fragment.Operand(name, guard, configure)
    );
  }

  internal InteractionBuilder AddFragment
  (
    InteractionOperator @operator,
    string name,
    int? minimum,
    int? maximum,
    string? enclosingOperand,
    Action<FragmentBuilder> configure
  )
  {
    RequireIdentifier(name, "fragment");
    ArgumentNullException.ThrowIfNull(configure);
    RequireOpen();
    if (!FragmentNames.Add(name))
    {
      throw new InvalidOperationException($"Combined fragment '{name}' is already declared.");
    }

    Fragments.Add(new FragmentDraft(name, @operator, minimum, maximum, NextOrder++, enclosingOperand));
    FragmentBuilder fragment = new(this, name);
    configure(fragment);
    fragment.Complete();
    return this;
  }

  internal void OpenOperand(string fragmentName, string name, string? guard, Action<OperandBuilder> configure)
  {
    RequireIdentifier(name, "operand");
    ArgumentNullException.ThrowIfNull(configure);
    if (!OperandNames.Add(name))
    {
      throw new InvalidOperationException($"Operand '{name}' is already declared.");
    }

    FragmentDraft? fragment = null;
    foreach (FragmentDraft candidate in Fragments)
    {
      if (candidate.Name == fragmentName)
      {
        fragment = candidate;
        break;
      }
    }

    if (fragment is null)
    {
      throw new InvalidOperationException($"Combined fragment '{fragmentName}' is not declared.");
    }

    OperandDrafts.Add(name, new OperandDraft(name, guard, fragment.EnclosingOperand));
    fragment.Operands.Add(name);
    OperandBuilder operand = new(this, name);
    configure(operand);
    operand.Complete();
  }
}
