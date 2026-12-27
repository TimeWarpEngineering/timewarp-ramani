#region Purpose
// Fills a Pele SequenceDb from a built interaction, so PeleRenderer.RenderSequence draws it.
#endregion
#region Design
// The definition is mapped onto Pele's model. Mermaid text is not written or parsed.
// - A lifeline is an actor. A class name that differs from the lifeline name is the visible label.
//   An actor lifeline uses Pele's actor figure. Ids are the lifeline names.
// - A call or a create is a solid arrow. A reply is dotted. A signal is an open arrow
//   (SequenceArrow.SolidPoint). SolidOpen draws a line with no head, so it is not the signal arrow.
//   Delete and lost are a cross. A found or lost end with no gate is the participant [found] or [lost],
//   labeled found or lost, so a lifeline named Found or Lost stays distinct. A gate name is that end.
// - Create records CreatedActors at the create message, and delete records DestroyedActors at the
//   delete message, so the head and the destruction cross sit on that arrow.
// - An execution specification opens an activation after its start message and closes one after its
//   finish message. Pele's DrawLine looks ahead from the arrow to the following ActiveStart, so the
//   arrow meets the bar. Alt, opt, break, and critical restore the open bars at each later operand.
//   Seq, strict, par, and loop do not.
// - Alt, opt, loop, par, break, and critical are Pele frames. Neg, seq, strict, ignore, consider,
//   and ref are a tinted rectangle plus a note. An interaction use is the same rectangle with a ref note.
// - A state invariant is a note over its lifeline. Labels are plain text. Pele escapes them for SVG.
#endregion

namespace TimeWarp.Ramani.Interactions.Pele;

internal sealed partial class SequenceDiagramWriter
{
  private const string FoundId = "[found]";
  private const string LostId = "[lost]";
  private const string FoundLabel = "found";
  private const string LostLabel = "lost";

  private readonly InteractionDefinition InteractionDefinition;
  private readonly SequenceDb SequenceDb = new();
  private readonly Bars ActivationBars;

  public SequenceDiagramWriter(InteractionDefinition interactionDefinition)
  {
    InteractionDefinition = interactionDefinition;
    ActivationBars = new Bars(SequenceDb);
  }

  public SequenceDb Write(SequenceDiagramOptions sequenceDiagramOptions)
  {
    if (sequenceDiagramOptions.ShowTitle)
    {
      SequenceDb.SetDiagramTitle(InteractionDefinition.Name);
    }

    foreach (Lifeline lifeline in InteractionDefinition.Lifelines)
    {
      string label = lifeline.ClassName ?? lifeline.Name;
      SequenceParticipant sequenceParticipant = lifeline.IsActor ? SequenceParticipant.Actor : SequenceParticipant.Participant;
      SequenceDb.AddActor(lifeline.Name, lifeline.Name, new SequenceText(label, null), sequenceParticipant);
    }

    AddEnds();
    WriteScope(enclosing: null);
    return SequenceDb;
  }

  private void AddEnds()
  {
    HashSet<string> declared = new(StringComparer.Ordinal);
    foreach (Lifeline lifeline in InteractionDefinition.Lifelines)
    {
      declared.Add(lifeline.Name);
    }

    foreach (Message message in InteractionDefinition.Messages)
    {
      EnsureEnd(declared, message.Sender is null ? EndId(message, found: true) : null);
      EnsureEnd(declared, message.Receiver is null ? EndId(message, found: false) : null);
    }
  }

  private void EnsureEnd(HashSet<string> declared, string? name)
  {
    if (name is null || !declared.Add(name))
    {
      return;
    }

    string label = name == FoundId ? FoundLabel : name == LostId ? LostLabel : name;
    SequenceDb.AddActor(name, name, new SequenceText(label, null), SequenceParticipant.Participant);
  }

  private string EndId(Message message, bool found)
  {
    foreach (Gate gate in InteractionDefinition.Gates)
    {
      if (gate.MessageName == message.Name)
      {
        return gate.Name;
      }
    }

    return found ? FoundId : LostId;
  }

  private void WriteScope(string? enclosing)
  {
    List<Piece> pieces = [];
    for (int index = 0; index < InteractionDefinition.Messages.Count; index++)
    {
      Message message = InteractionDefinition.Messages[index];
      if (message.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(message.Order, PieceKind.Message, index));
      }
    }

    for (int index = 0; index < InteractionDefinition.Fragments.Count; index++)
    {
      CombinedFragment combinedFragment = InteractionDefinition.Fragments[index];
      if (combinedFragment.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(combinedFragment.Order, PieceKind.Fragment, index));
      }
    }

    for (int index = 0; index < InteractionDefinition.Uses.Count; index++)
    {
      InteractionUse interactionUse = InteractionDefinition.Uses[index];
      if (interactionUse.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(interactionUse.Order, PieceKind.Use, index));
      }
    }

    for (int index = 0; index < InteractionDefinition.Invariants.Count; index++)
    {
      StateInvariant stateInvariant = InteractionDefinition.Invariants[index];
      if (stateInvariant.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(stateInvariant.Order, PieceKind.Note, index));
      }
    }

    pieces.Sort(static (leftPiece, rightPiece) => leftPiece.Order.CompareTo(rightPiece.Order));
    foreach (Piece piece in pieces)
    {
      switch (piece.PieceKind)
      {
        case PieceKind.Message:
          WriteMessage(InteractionDefinition.Messages[piece.Index]);
          break;
        case PieceKind.Fragment:
          WriteFragment(InteractionDefinition.Fragments[piece.Index]);
          break;
        case PieceKind.Use:
          WriteUse(InteractionDefinition.Uses[piece.Index]);
          break;
        case PieceKind.Note:
          StateInvariant noteStateInvariant = InteractionDefinition.Invariants[piece.Index];
          NoteOver([noteStateInvariant.LifelineName], noteStateInvariant.Constraint);
          break;
      }
    }
  }

  private void WriteMessage(Message message)
  {
    if (message.MessageSort == MessageSort.Create && message.Receiver is not null)
    {
      SequenceDb.CreatedActorsOrderedDictionary[message.Receiver] = SequenceDb.Messages.Count;
    }

    if (message.MessageSort == MessageSort.Delete && message.Receiver is not null)
    {
      SequenceDb.DestroyedActorsOrderedDictionary[message.Receiver] = SequenceDb.Messages.Count;
    }

    string from = message.Sender ?? EndId(message, found: true);
    string to = message.Receiver ?? EndId(message, found: false);
    SequenceDb.AddSignal(from, to, new SequenceText(message.Name, null), LineType(message));
    WriteBars(message);
  }

  private static SequenceArrow LineType(Message message)
  {
    if (message.MessageKind == MessageKind.Lost || message.MessageSort == MessageSort.Delete)
    {
      return SequenceArrow.SolidCross;
    }

    return message.MessageSort switch
    {
      MessageSort.Reply => SequenceArrow.Dotted,
      MessageSort.AsynchronousSignal => SequenceArrow.SolidPoint,
      _ => SequenceArrow.Solid,
    };
  }

  private void WriteBars(Message message)
  {
    HashSet<string> closed = new(StringComparer.Ordinal);
    HashSet<string> opened = new(StringComparer.Ordinal);
    foreach (ExecutionSpecification executionSpecification in InteractionDefinition.Executions)
    {
      if (executionSpecification.FinishMessage == message.Name && closed.Add(executionSpecification.LifelineName))
      {
        ActivationBars.Close(executionSpecification.LifelineName);
      }
    }

    foreach (ExecutionSpecification executionSpecification in InteractionDefinition.Executions)
    {
      if (executionSpecification.StartMessage == message.Name && opened.Add(executionSpecification.LifelineName))
      {
        ActivationBars.Open(executionSpecification.LifelineName);
      }
    }
  }

  private void WriteFragment(CombinedFragment combinedFragment)
  {
    switch (combinedFragment.InteractionOperator)
    {
      case InteractionOperator.Alt:
        WriteGuarded(combinedFragment, SequenceBlock.AltStart, SequenceBlock.AltElse, SequenceBlock.AltEnd, restore: true);
        break;
      case InteractionOperator.Opt:
        WriteGuarded(combinedFragment, SequenceBlock.OptStart, SequenceBlock.AltElse, SequenceBlock.OptEnd, restore: true);
        break;
      case InteractionOperator.Break:
        WriteGuarded(combinedFragment, SequenceBlock.BreakStart, SequenceBlock.AltElse, SequenceBlock.BreakEnd, restore: true);
        break;
      case InteractionOperator.Par:
        WriteGuarded(combinedFragment, SequenceBlock.ParStart, SequenceBlock.ParAnd, SequenceBlock.ParEnd, restore: false);
        break;
      case InteractionOperator.Critical:
        WriteGuarded(combinedFragment, SequenceBlock.CriticalStart, SequenceBlock.CriticalOption, SequenceBlock.CriticalEnd, restore: true);
        break;
      case InteractionOperator.Loop:
        Mark(SequenceBlock.LoopStart, LoopLabel(combinedFragment));
        foreach (InteractionOperand interactionOperand in combinedFragment.Operands)
        {
          WriteScope(interactionOperand.Name);
        }

        Mark(SequenceBlock.LoopEnd, null);
        break;
      default:
        Mark(SequenceBlock.RectStart, RectColor(combinedFragment.InteractionOperator));
        NoteOver(NoteTargets(combinedFragment), combinedFragment.InteractionOperator.ToString().ToLowerInvariant() + " " + combinedFragment.Name);
        foreach (InteractionOperand interactionOperand in combinedFragment.Operands)
        {
          WriteScope(interactionOperand.Name);
        }

        Mark(SequenceBlock.RectEnd, null);
        break;
    }
  }

  private void WriteGuarded(CombinedFragment combinedFragment, SequenceBlock startSequenceBlock, SequenceBlock dividerSequenceBlock, SequenceBlock endSequenceBlock, bool restore)
  {
    List<string>? entry = restore ? ActivationBars.Snapshot() : null;
    for (int index = 0; index < combinedFragment.Operands.Count; index++)
    {
      InteractionOperand interactionOperand = combinedFragment.Operands[index];
      SequenceBlock sequenceBlock = index == 0 ? startSequenceBlock : dividerSequenceBlock;
      string? guard = interactionOperand.Guard;
      if (index > 0 && dividerSequenceBlock == SequenceBlock.AltElse && string.Equals(guard, "else", StringComparison.Ordinal))
      {
        guard = null;
      }

      Mark(sequenceBlock, string.IsNullOrEmpty(guard) ? null : guard);
      if (entry is not null && index > 0)
      {
        ActivationBars.Restore(entry);
      }

      WriteScope(interactionOperand.Name);
    }

    Mark(endSequenceBlock, null);
  }

  private static string LoopLabel(CombinedFragment combinedFragment)
  {
    int minimum = combinedFragment.Minimum ?? 0;
    string bounds;
    if (combinedFragment.Maximum is null)
    {
      bounds = minimum.ToString(CultureInfo.InvariantCulture) + "..*";
    }
    else if (combinedFragment.Maximum == minimum)
    {
      bounds = minimum.ToString(CultureInfo.InvariantCulture);
    }
    else
    {
      bounds = minimum.ToString(CultureInfo.InvariantCulture)
        + ".."
        + combinedFragment.Maximum.Value.ToString(CultureInfo.InvariantCulture);
    }

    string? guard = combinedFragment.Operands.Count == 0 ? null : combinedFragment.Operands[0].Guard;
    return string.IsNullOrEmpty(guard) ? bounds : bounds + " " + guard;
  }

  private static string RectColor(InteractionOperator interactionOperator) => interactionOperator switch
  {
    InteractionOperator.Neg => "rgb(255, 236, 236)",
    InteractionOperator.Seq or InteractionOperator.Strict => "rgb(236, 244, 255)",
    _ => "rgb(245, 245, 245)",
  };

  private void WriteUse(InteractionUse interactionUse)
  {
    Mark(SequenceBlock.RectStart, "rgb(245, 245, 245)");
    IReadOnlyList<string> covered = interactionUse.Lifelines.Count > 0 ? interactionUse.Lifelines : LifelineNames();
    NoteOver(Order(covered), "ref " + interactionUse.RefersTo);
    Mark(SequenceBlock.RectEnd, null);
  }

  private void NoteOver(IReadOnlyList<string> names, string text)
  {
    if (names.Count == 0)
    {
      return;
    }

    string first = names[0];
    string last = names[^1];
    IReadOnlyList<string> actors = first == last ? [first] : [first, last];
    SequenceDb.AddNote(actors, SequencePlacement.Over, new SequenceText(text, null));
  }

  private List<string> NoteTargets(CombinedFragment combinedFragment)
  {
    List<string> names = [];
    foreach (InteractionOperand interactionOperand in combinedFragment.Operands)
    {
      foreach (string messageName in interactionOperand.Messages)
      {
        Message? message = FindMessage(messageName);
        AddName(names, message?.Sender);
        AddName(names, message?.Receiver);
      }
    }

    if (names.Count == 0)
    {
      foreach (Lifeline lifeline in InteractionDefinition.Lifelines)
      {
        AddName(names, lifeline.Name);
      }
    }

    return Order(names);
  }

  private List<string> Order(IReadOnlyList<string> covered)
  {
    List<string> ordered = [];
    foreach (Lifeline lifeline in InteractionDefinition.Lifelines)
    {
      if (covered.Contains(lifeline.Name))
      {
        ordered.Add(lifeline.Name);
      }
    }

    foreach (string name in covered)
    {
      if (!ordered.Contains(name))
      {
        ordered.Add(name);
      }
    }

    return ordered;
  }

  private List<string> LifelineNames()
  {
    List<string> names = [];
    foreach (Lifeline lifeline in InteractionDefinition.Lifelines)
    {
      names.Add(lifeline.Name);
    }

    return names;
  }

  private Message? FindMessage(string name)
  {
    foreach (Message message in InteractionDefinition.Messages)
    {
      if (message.Name == name)
      {
        return message;
      }
    }

    return null;
  }

  private static void AddName(List<string> names, string? name)
  {
    if (name is not null && !names.Contains(name))
    {
      names.Add(name);
    }
  }

  private void Mark(SequenceBlock sequenceBlock, string? text)
  {
    SequenceText? messageSequenceText = text is null ? null : new SequenceText(text, null);
    SequenceDb.AddBlock(sequenceBlock, messageSequenceText);
  }

  private enum PieceKind
  {
    Message,
    Fragment,
    Use,
    Note,
  }

  private readonly record struct Piece(int Order, PieceKind PieceKind, int Index);
}
