#region Purpose
// The built interaction: lifelines, messages, fragments, uses, and conformance findings.
#endregion
#region Design
// Names are strings rather than object cycles so an ill-formed model can still be handed to
// DefinitionValidator. Build copies every list. The definition does not share the builder's storage.
// Occurrences and executions are derived from the messages. Collaborators are the interactions
// declared with Also, which an InteractionUse may name.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Interactions;

/// <summary>
/// A built interaction (UML 2.5.1 Interaction).
/// </summary>
public sealed class InteractionDefinition
{
  internal InteractionDefinition
  (
    string name,
    ClassModelDefinition? classModel,
    IReadOnlyList<Lifeline> lifelines,
    IReadOnlyList<Message> messages,
    IReadOnlyList<MessageOccurrence> occurrences,
    IReadOnlyList<ExecutionSpecification> executions,
    IReadOnlyList<CombinedFragment> fragments,
    IReadOnlyList<InteractionUse> uses,
    IReadOnlyList<StateInvariant> invariants,
    IReadOnlyList<Gate> gates,
    IReadOnlyList<InteractionDefinition> collaborators,
    IReadOnlyList<ConformanceDiagnostic> diagnostics
  )
  {
    Name = name;
    ClassModel = classModel;
    Lifelines = lifelines;
    Messages = messages;
    Occurrences = occurrences;
    Executions = executions;
    Fragments = fragments;
    Uses = uses;
    Invariants = invariants;
    Gates = gates;
    Collaborators = collaborators;
    Diagnostics = diagnostics;
  }

  /// <summary>Gets the interaction name given to <see cref="Interaction.Named"/>.</summary>
  public string Name { get; }

  /// <summary>Gets the class model bound with <see cref="InteractionBuilder.BoundTo"/>, or null.</summary>
  public ClassModelDefinition? ClassModel { get; }

  /// <summary>Gets the lifelines, in declaration order.</summary>
  public IReadOnlyList<Lifeline> Lifelines { get; }

  /// <summary>Gets the messages, in declaration order.</summary>
  public IReadOnlyList<Message> Messages { get; }

  /// <summary>Gets the send and receive events, in trace order.</summary>
  public IReadOnlyList<MessageOccurrence> Occurrences { get; }

  /// <summary>Gets the activation bars derived from synchronous calls and their replies.</summary>
  public IReadOnlyList<ExecutionSpecification> Executions { get; }

  /// <summary>Gets the combined fragments, in declaration order.</summary>
  public IReadOnlyList<CombinedFragment> Fragments { get; }

  /// <summary>Gets the interaction uses, in declaration order.</summary>
  public IReadOnlyList<InteractionUse> Uses { get; }

  /// <summary>Gets the state invariants, in declaration order.</summary>
  public IReadOnlyList<StateInvariant> Invariants { get; }

  /// <summary>Gets the gates, in declaration order.</summary>
  public IReadOnlyList<Gate> Gates { get; }

  /// <summary>Gets the interactions declared with <see cref="InteractionBuilder.Also"/>.</summary>
  public IReadOnlyList<InteractionDefinition> Collaborators { get; }

  /// <summary>Gets the conformance findings. Errors never appear here: <see cref="InteractionBuilder.Build"/> throws first.</summary>
  public IReadOnlyList<ConformanceDiagnostic> Diagnostics { get; }
}
