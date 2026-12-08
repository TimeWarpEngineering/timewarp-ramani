#region Purpose
// Top-level fluent builder: `Interaction.Named(name) ... .Build()`.
#endregion
#region Design
// Implements TimeWarp.Builder IBuilder<InteractionDefinition>. Nested fragment and operand builders
// throw once their lambda returns, so a later message cannot change the fragment that was closed.
// Build copies the lists and derives occurrences and executions. The definition does not share the
// builder's storage. Build runs DefinitionValidator. An error throws.
// Also registers a collaborator interaction an InteractionUse can name. Collaborators are declared
// on the root builder. A collaborator that calls Also throws.
// A lifeline name is an identifier so Mermaid can use it as a participant id. Guards and note text
// are free text and are escaped at export.
//
// BoundTo:
// Binds a class model. A typed lifeline must name a class in this model.
//
// Lifeline:
// Declares an untyped lifeline drawn as a participant.
//
// Actor:
// Declares a lifeline drawn as an actor.
//
// Participant:
// Declares a lifeline drawn as a participant.
//
// Note:
// Declares a state invariant. Mermaid draws it as a note on the lifeline.
//
// Gate:
// Declares a gate. A lost or found message with this message name uses the gate as its missing
// end.
//
// Use:
// Refers to another interaction. The target is this interaction or one declared with Also.
//
// Also:
// Declares a collaborator interaction that an Use may name.
//
// Build:
// Builds the interaction. Throws when DefinitionValidator reports an error.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Interactions;

public sealed partial class InteractionBuilder : IBuilder<InteractionDefinition>
{
  private readonly string Name;
  private readonly bool Collaborator;
  private readonly List<Lifeline> Lifelines = [];
  private readonly List<Message> Messages = [];
  private readonly List<FragmentDraft> Fragments = [];
  private readonly Dictionary<string, OperandDraft> OperandDrafts = new(StringComparer.Ordinal);
  private readonly List<InteractionUse> Uses = [];
  private readonly List<StateInvariant> Invariants = [];
  private readonly List<Gate> Gates = [];
  private readonly List<InteractionBuilder> Collaborators = [];
  private readonly HashSet<string> LifelineNames = new(StringComparer.Ordinal);
  private readonly HashSet<string> MessageNames = new(StringComparer.Ordinal);
  private readonly HashSet<string> FragmentNames = new(StringComparer.Ordinal);
  private readonly HashSet<string> OperandNames = new(StringComparer.Ordinal);
  private readonly HashSet<string> UseNames = new(StringComparer.Ordinal);
  private readonly HashSet<string> InvariantNames = new(StringComparer.Ordinal);
  private readonly HashSet<string> GateNames = new(StringComparer.Ordinal);
  private readonly HashSet<string> CollaboratorNames = new(StringComparer.Ordinal);
  private ClassModelDefinition? ClassModelDefinition;
  private int NextOrder;
  private bool Completed;

  internal InteractionBuilder(string name, bool collaborator)
  {
    Name = name;
    Collaborator = collaborator;
  }

  public InteractionBuilder BoundTo(ClassModelDefinition classModelDefinition)
  {
    ArgumentNullException.ThrowIfNull(classModelDefinition);
    RequireOpen();
    ClassModelDefinition = classModelDefinition;
    return this;
  }

  public InteractionBuilder Lifeline(string name) => Lifeline(name, className: null, actor: false);

  public InteractionBuilder Lifeline(string name, string? className, bool actor = false)
  {
    RequireIdentifier(name, "lifeline");
    if (className is not null)
    {
      RequireIdentifier(className, "class");
    }

    RequireOpen();
    if (!LifelineNames.Add(name))
    {
      throw new InvalidOperationException($"Lifeline '{name}' is already declared.");
    }

    Lifelines.Add(new Lifeline(name, className, actor));
    return this;
  }

  public InteractionBuilder Actor(string name, string? className = null) => Lifeline(name, className, actor: true);

  public InteractionBuilder Participant(string name, string? className = null) => Lifeline(name, className, actor: false);

  public InteractionBuilder Note(string name, string lifeline, string constraint) =>
    AddNote(name, lifeline, constraint, enclosingOperand: null);

  public InteractionBuilder Gate(string name, string? messageName = null)
  {
    RequireIdentifier(name, "gate");
    if (messageName is not null)
    {
      RequireIdentifier(messageName, "message");
    }

    RequireOpen();
    if (!GateNames.Add(name))
    {
      throw new InvalidOperationException($"Gate '{name}' is already declared.");
    }

    Gates.Add(new Gate(name, messageName));
    return this;
  }

  public InteractionBuilder Use(string name, string refersTo, params string[] lifelines) =>
    AddUse(name, refersTo, lifelines, enclosingOperand: null);

  public InteractionBuilder Also(string name, Action<InteractionBuilder> configure)
  {
    RequireIdentifier(name, "interaction");
    ArgumentNullException.ThrowIfNull(configure);
    RequireOpen();
    if (Collaborator)
    {
      throw new InvalidOperationException("Declare a referred interaction on the root Interaction.Named builder.");
    }

    if (name == Name || !CollaboratorNames.Add(name))
    {
      throw new InvalidOperationException($"Interaction '{name}' is already declared.");
    }

    InteractionBuilder collaboratorInteractionBuilder = new(name, collaborator: true);
    configure(collaboratorInteractionBuilder);
    collaboratorInteractionBuilder.Completed = true;
    Collaborators.Add(collaboratorInteractionBuilder);
    return this;
  }

  public InteractionDefinition Build()
  {
    RequireOpen();
    Dictionary<string, InteractionDefinition> catalog = new(StringComparer.Ordinal);
    InteractionDefinition[] bareCollaborators = new InteractionDefinition[Collaborators.Count];
    for (int index = 0; index < Collaborators.Count; index++)
    {
      bareCollaborators[index] = Collaborators[index].Materialize([], []);
      catalog.Add(bareCollaborators[index].Name, bareCollaborators[index]);
    }

    InteractionDefinition bareSelfInteractionDefinition = Materialize([], []);
    catalog.Add(bareSelfInteractionDefinition.Name, bareSelfInteractionDefinition);

    IReadOnlyList<ConformanceDiagnostic> selfDiagnostics = DefinitionValidator.Validate(bareSelfInteractionDefinition, catalog);
    ConformanceDiagnostic? errorConformanceDiagnostic = FirstError(selfDiagnostics);
    InteractionDefinition[] collaborators = new InteractionDefinition[Collaborators.Count];
    for (int index = 0; index < Collaborators.Count; index++)
    {
      IReadOnlyList<ConformanceDiagnostic> diagnostics = DefinitionValidator.Validate(bareCollaborators[index], catalog);
      errorConformanceDiagnostic ??= FirstError(diagnostics);
      collaborators[index] = Collaborators[index].Materialize([], diagnostics);
    }

    if (errorConformanceDiagnostic is not null)
    {
      throw new InvalidOperationException(errorConformanceDiagnostic.Message);
    }

    return Materialize(collaborators, selfDiagnostics);
  }

  internal InteractionBuilder AddNote(string name, string lifeline, string constraint, string? enclosingOperand)
  {
    RequireIdentifier(name, "invariant");
    RequireIdentifier(lifeline, "lifeline");
    ArgumentException.ThrowIfNullOrEmpty(constraint);
    RequireOpen();
    if (!InvariantNames.Add(name))
    {
      throw new InvalidOperationException($"State invariant '{name}' is already declared.");
    }

    Invariants.Add(new StateInvariant(name, lifeline, constraint, NextOrder++, enclosingOperand));
    return this;
  }

  internal InteractionBuilder AddUse(string name, string refersTo, string[] lifelines, string? enclosingOperand)
  {
    RequireIdentifier(name, "interaction use");
    RequireIdentifier(refersTo, "interaction");
    ArgumentNullException.ThrowIfNull(lifelines);
    RequireOpen();
    if (!UseNames.Add(name))
    {
      throw new InvalidOperationException($"Interaction use '{name}' is already declared.");
    }

    foreach (string lifeline in lifelines)
    {
      RequireIdentifier(lifeline, "lifeline");
    }

    Uses.Add(new InteractionUse(name, refersTo, lifelines.ToArray(), NextOrder++, enclosingOperand));
    return this;
  }

  internal void Cover(string operandName, string messageName)
  {
    string? current = operandName;
    while (current is not null)
    {
      if (!OperandDrafts.TryGetValue(current, out OperandDraft? operandDraft))
      {
        throw new InvalidOperationException($"Operand '{current}' is not declared.");
      }

      if (!operandDraft.Messages.Contains(messageName))
      {
        operandDraft.Messages.Add(messageName);
      }

      current = operandDraft.ParentOperand;
    }
  }

  internal bool HasMessage(string messageName) => MessageNames.Contains(messageName);

  internal static void RequireIdentifier(string name, string role)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    if (!IsIdentifier(name))
    {
      throw new ArgumentException($"The {role} name '{name}' must be an identifier.", nameof(name));
    }
  }

  private InteractionDefinition Materialize
  (
    IReadOnlyList<InteractionDefinition> collaborators,
    IReadOnlyList<ConformanceDiagnostic> diagnostics
  )
  {
    Message[] messages = Messages.ToArray();
    CombinedFragment[] fragments = new CombinedFragment[Fragments.Count];
    for (int index = 0; index < Fragments.Count; index++)
    {
      FragmentDraft fragmentDraft = Fragments[index];
      InteractionOperand[] operands = new InteractionOperand[fragmentDraft.Operands.Count];
      for (int operandIndex = 0; operandIndex < fragmentDraft.Operands.Count; operandIndex++)
      {
        OperandDraft operandDraft = OperandDrafts[fragmentDraft.Operands[operandIndex]];
        operands[operandIndex] = new InteractionOperand(operandDraft.Name, operandDraft.Guard, operandDraft.Messages.ToArray());
      }

      fragments[index] = new CombinedFragment
      (
        fragmentDraft.Name,
        fragmentDraft.InteractionOperator,
        operands,
        fragmentDraft.Minimum,
        fragmentDraft.Maximum,
        fragmentDraft.Order,
        fragmentDraft.EnclosingOperand
      );
    }

    return new InteractionDefinition
    (
      Name,
      ClassModelDefinition,
      Lifelines.ToArray(),
      messages,
      OccurrencesOf(messages),
      ExecutionsOf(messages),
      fragments,
      Uses.ToArray(),
      Invariants.ToArray(),
      Gates.ToArray(),
      collaborators.ToArray(),
      diagnostics.ToArray()
    );
  }

  private static MessageOccurrence[] OccurrencesOf(IReadOnlyList<Message> messages)
  {
    List<MessageOccurrence> occurrences = [];
    int order = 0;
    foreach (Message message in messages)
    {
      if (message.Sender is not null)
      {
        occurrences.Add(new MessageOccurrence(message.Name, message.Sender, OccurrenceKind.Send, order++));
      }

      if (message.Receiver is not null)
      {
        occurrences.Add(new MessageOccurrence(message.Name, message.Receiver, OccurrenceKind.Receive, order++));
      }
    }

    return occurrences.ToArray();
  }

  private static ExecutionSpecification[] ExecutionsOf(IReadOnlyList<Message> messages)
  {
    List<ExecutionSpecification> executions = [];
    foreach (Message replyMessage in messages)
    {
      if (replyMessage.MessageSort != MessageSort.Reply || replyMessage.ReplyTo is null || replyMessage.Sender is null)
      {
        continue;
      }

      Message? callMessage = null;
      foreach (Message candidateMessage in messages)
      {
        if (candidateMessage.Name == replyMessage.ReplyTo)
        {
          callMessage = candidateMessage;
          break;
        }
      }

      if (callMessage is null || callMessage.MessageSort != MessageSort.SynchronousCall || callMessage.Receiver is null)
      {
        continue;
      }

      executions.Add(new ExecutionSpecification(callMessage.Name + "/" + replyMessage.Name, callMessage.Receiver, callMessage.Name, replyMessage.Name));
    }

    return executions.ToArray();
  }

  private static ConformanceDiagnostic? FirstError(IReadOnlyList<ConformanceDiagnostic> diagnostics)
  {
    foreach (ConformanceDiagnostic conformanceDiagnostic in diagnostics)
    {
      if (conformanceDiagnostic.ConformanceSeverity == ConformanceSeverity.Error)
      {
        return conformanceDiagnostic;
      }
    }

    return null;
  }

  private void RequireOpen()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Interaction '{Name}' is already complete.");
    }
  }

  private static bool IsIdentifier(string name)
  {
    if (name.Length == 0 || (!char.IsAsciiLetter(name[0]) && name[0] != '_'))
    {
      return false;
    }

    for (int index = 1; index < name.Length; index++)
    {
      char character = name[index];
      if (!char.IsAsciiLetterOrDigit(character) && character != '_')
      {
        return false;
      }
    }

    return true;
  }
}
