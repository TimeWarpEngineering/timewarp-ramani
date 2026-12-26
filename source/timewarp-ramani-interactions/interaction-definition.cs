#region Purpose
// The built interaction: lifelines, messages, fragments, and uses.
#endregion
#region Design
// Names are strings rather than object cycles so an ill-formed model can still be handed to
// DefinitionValidator. Build copies every list. The definition does not share the builder's storage.
// Occurrences and executions are derived from the messages. Collaborators are the interactions
// declared with Also, which an InteractionUse may name.
//
// Name:
// Gets the interaction name given to Interaction.Named.
//
// ClassModelDefinition:
// Gets the class model bound with InteractionBuilder.BoundTo, or null.
//
// Lifelines:
// Gets the lifelines, in declaration order.
//
// Messages:
// Gets the messages, in declaration order.
//
// Occurrences:
// Gets the send and receive events, in trace order.
//
// Executions:
// Gets the activation bars derived from synchronous calls and their replies.
//
// Fragments:
// Gets the combined fragments, in declaration order.
//
// Uses:
// Gets the interaction uses, in declaration order.
//
// Invariants:
// Gets the state invariants, in declaration order.
//
// Gates:
// Gets the gates, in declaration order.
//
// Collaborators:
// Gets the interactions declared with InteractionBuilder.Also.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Interactions;

public sealed class InteractionDefinition
{
  internal InteractionDefinition
  (
    string name,
    ClassModelDefinition? classModelDefinition,
    IReadOnlyList<Lifeline> lifelines,
    IReadOnlyList<Message> messages,
    IReadOnlyList<MessageOccurrence> occurrences,
    IReadOnlyList<ExecutionSpecification> executions,
    IReadOnlyList<CombinedFragment> fragments,
    IReadOnlyList<InteractionUse> uses,
    IReadOnlyList<StateInvariant> invariants,
    IReadOnlyList<Gate> gates,
    IReadOnlyList<InteractionDefinition> collaborators
  )
  {
    Name = name;
    ClassModelDefinition = classModelDefinition;
    Lifelines = lifelines;
    Messages = messages;
    Occurrences = occurrences;
    Executions = executions;
    Fragments = fragments;
    Uses = uses;
    Invariants = invariants;
    Gates = gates;
    Collaborators = collaborators;
  }

  public string Name { get; }

  public ClassModelDefinition? ClassModelDefinition { get; }

  public IReadOnlyList<Lifeline> Lifelines { get; }

  public IReadOnlyList<Message> Messages { get; }

  public IReadOnlyList<MessageOccurrence> Occurrences { get; }

  public IReadOnlyList<ExecutionSpecification> Executions { get; }

  public IReadOnlyList<CombinedFragment> Fragments { get; }

  public IReadOnlyList<InteractionUse> Uses { get; }

  public IReadOnlyList<StateInvariant> Invariants { get; }

  public IReadOnlyList<Gate> Gates { get; }

  public IReadOnlyList<InteractionDefinition> Collaborators { get; }

  internal Dictionary<string, InteractionDefinition> CreateCatalog()
  {
    Dictionary<string, InteractionDefinition> catalog = new(StringComparer.Ordinal)
    {
      [Name] = this,
    };
    foreach (InteractionDefinition collaboratorInteractionDefinition in Collaborators)
    {
      catalog[collaboratorInteractionDefinition.Name] = collaboratorInteractionDefinition;
    }

    return catalog;
  }
}
