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
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Interactions;

/// <summary>
/// Builds an <see cref="InteractionDefinition"/> from a fluent chain.
/// </summary>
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
  private ClassModelDefinition? ClassModel;
  private int NextOrder;
  private bool Completed;

  internal InteractionBuilder(string name, bool collaborator)
  {
    Name = name;
    Collaborator = collaborator;
  }

  /// <summary>
  /// Binds a class model. A typed lifeline must name a class in this model.
  /// </summary>
  /// <param name="classModel">The class model.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="classModel"/> is null.</exception>
  /// <exception cref="InvalidOperationException">Thrown when this builder is already complete.</exception>
  public InteractionBuilder BoundTo(ClassModelDefinition classModel)
  {
    ArgumentNullException.ThrowIfNull(classModel);
    RequireOpen();
    ClassModel = classModel;
    return this;
  }

  /// <summary>
  /// Declares an untyped lifeline drawn as a participant.
  /// </summary>
  /// <param name="name">The lifeline name.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Lifeline(string name) => Lifeline(name, className: null, actor: false);

  /// <summary>
  /// Declares a lifeline.
  /// </summary>
  /// <param name="name">The lifeline name, unique in this interaction.</param>
  /// <param name="className">The class that types the lifeline, or null when it is untyped.</param>
  /// <param name="actor">Whether Mermaid draws an actor.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is empty or not an identifier.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the lifeline is already declared, or this builder is complete.</exception>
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

  /// <summary>
  /// Declares a lifeline drawn as an actor.
  /// </summary>
  /// <param name="name">The lifeline name.</param>
  /// <param name="className">The class that types the lifeline, or null.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Actor(string name, string? className = null) => Lifeline(name, className, actor: true);

  /// <summary>
  /// Declares a lifeline drawn as a participant.
  /// </summary>
  /// <param name="name">The lifeline name.</param>
  /// <param name="className">The class that types the lifeline, or null.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Participant(string name, string? className = null) => Lifeline(name, className, actor: false);

  /// <summary>
  /// Declares a state invariant. Mermaid draws it as a note on the lifeline.
  /// </summary>
  /// <param name="name">The invariant name.</param>
  /// <param name="lifeline">The lifeline the note sits on.</param>
  /// <param name="constraint">The note text.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Note(string name, string lifeline, string constraint) =>
    AddNote(name, lifeline, constraint, enclosingOperand: null);

  /// <summary>
  /// Declares a gate. A lost or found message with this message name uses the gate as its missing end.
  /// </summary>
  /// <param name="name">The gate name.</param>
  /// <param name="messageName">The message that passes the gate, or null.</param>
  /// <returns>This builder.</returns>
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

  /// <summary>
  /// Refers to another interaction. The target is this interaction or one declared with <see cref="Also"/>.
  /// </summary>
  /// <param name="name">The use name.</param>
  /// <param name="refersTo">The interaction name.</param>
  /// <param name="lifelines">The lifelines the use covers.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Use(string name, string refersTo, params string[] lifelines) =>
    AddUse(name, refersTo, lifelines, enclosingOperand: null);

  /// <summary>
  /// Declares a collaborator interaction that an <see cref="Use"/> may name.
  /// </summary>
  /// <param name="name">The collaborator name, unique among this model.</param>
  /// <param name="configure">Builds the collaborator. Do not call <see cref="Build"/> inside it.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a collaborator calls Also, or the name is already used.</exception>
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

    InteractionBuilder collaborator = new(name, collaborator: true);
    configure(collaborator);
    collaborator.Completed = true;
    Collaborators.Add(collaborator);
    return this;
  }

  /// <summary>
  /// Builds the interaction. Throws when <see cref="DefinitionValidator"/> reports an error.
  /// </summary>
  /// <returns>The immutable definition.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the interaction breaks a conformance rule.</exception>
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

    InteractionDefinition bareSelf = Materialize([], []);
    catalog.Add(bareSelf.Name, bareSelf);

    IReadOnlyList<ConformanceDiagnostic> selfDiagnostics = DefinitionValidator.Validate(bareSelf, catalog);
    ConformanceDiagnostic? error = FirstError(selfDiagnostics);
    InteractionDefinition[] collaborators = new InteractionDefinition[Collaborators.Count];
    for (int index = 0; index < Collaborators.Count; index++)
    {
      IReadOnlyList<ConformanceDiagnostic> diagnostics = DefinitionValidator.Validate(bareCollaborators[index], catalog);
      error ??= FirstError(diagnostics);
      collaborators[index] = Collaborators[index].Materialize([], diagnostics);
    }

    if (error is not null)
    {
      throw new InvalidOperationException(error.Message);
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
      if (!OperandDrafts.TryGetValue(current, out OperandDraft? operand))
      {
        throw new InvalidOperationException($"Operand '{current}' is not declared.");
      }

      if (!operand.Messages.Contains(messageName))
      {
        operand.Messages.Add(messageName);
      }

      current = operand.ParentOperand;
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
      FragmentDraft draft = Fragments[index];
      InteractionOperand[] operands = new InteractionOperand[draft.Operands.Count];
      for (int operandIndex = 0; operandIndex < draft.Operands.Count; operandIndex++)
      {
        OperandDraft operand = OperandDrafts[draft.Operands[operandIndex]];
        operands[operandIndex] = new InteractionOperand(operand.Name, operand.Guard, operand.Messages.ToArray());
      }

      fragments[index] = new CombinedFragment
      (
        draft.Name,
        draft.Operator,
        operands,
        draft.Minimum,
        draft.Maximum,
        draft.Order,
        draft.EnclosingOperand
      );
    }

    return new InteractionDefinition
    (
      Name,
      ClassModel,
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
    foreach (Message reply in messages)
    {
      if (reply.Sort != MessageSort.Reply || reply.ReplyTo is null || reply.Sender is null)
      {
        continue;
      }

      Message? call = null;
      foreach (Message candidate in messages)
      {
        if (candidate.Name == reply.ReplyTo)
        {
          call = candidate;
          break;
        }
      }

      if (call is null || call.Sort != MessageSort.SynchronousCall || call.Receiver is null)
      {
        continue;
      }

      executions.Add(new ExecutionSpecification(call.Name + "/" + reply.Name, call.Receiver, call.Name, reply.Name));
    }

    return executions.ToArray();
  }

  private static ConformanceDiagnostic? FirstError(IReadOnlyList<ConformanceDiagnostic> diagnostics)
  {
    foreach (ConformanceDiagnostic diagnostic in diagnostics)
    {
      if (diagnostic.Severity == ConformanceSeverity.Error)
      {
        return diagnostic;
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
