#region Purpose
// Fills a Pele SequenceDb from a built interaction, so PeleRenderer.RenderSequence draws it.
#endregion
#region Design
// The definition is mapped onto Pele's model. Mermaid text is not written or parsed.
// - A lifeline is an actor. A class name that differs from the lifeline name is the visible label.
//   An actor lifeline uses Pele's actor figure. Ids are the lifeline names.
// - A call or a create is a solid arrow. A reply is dotted. A signal is an open arrow
//   (SequenceLineType.SolidPoint). SolidOpen draws a line with no head, so it is not the signal arrow.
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

  private readonly InteractionDefinition Definition;
  private readonly SequenceDb Db = new();
  private readonly Bars Activation;

  public SequenceDiagramWriter(InteractionDefinition definition)
  {
    Definition = definition;
    Activation = new Bars(Db);
  }

  public SequenceDb Write(SequenceDiagramOptions options)
  {
    if (options.ShowTitle)
    {
      Db.SetDiagramTitle(Definition.Name);
    }

    foreach (Lifeline lifeline in Definition.Lifelines)
    {
      string label = lifeline.ClassName ?? lifeline.Name;
      string type = lifeline.IsActor ? "actor" : "participant";
      Db.AddActor(lifeline.Name, lifeline.Name, new SequenceText(label, null), type);
    }

    AddEnds();
    WriteScope(enclosing: null);
    return Db;
  }

  private void AddEnds()
  {
    HashSet<string> declared = new(StringComparer.Ordinal);
    foreach (Lifeline lifeline in Definition.Lifelines)
    {
      declared.Add(lifeline.Name);
    }

    foreach (Message message in Definition.Messages)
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
    Db.AddActor(name, name, new SequenceText(label, null), "participant");
  }

  private string EndId(Message message, bool found)
  {
    foreach (Gate gate in Definition.Gates)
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
    for (int index = 0; index < Definition.Messages.Count; index++)
    {
      Message message = Definition.Messages[index];
      if (message.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(message.Order, PieceKind.Message, index));
      }
    }

    for (int index = 0; index < Definition.Fragments.Count; index++)
    {
      CombinedFragment fragment = Definition.Fragments[index];
      if (fragment.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(fragment.Order, PieceKind.Fragment, index));
      }
    }

    for (int index = 0; index < Definition.Uses.Count; index++)
    {
      InteractionUse use = Definition.Uses[index];
      if (use.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(use.Order, PieceKind.Use, index));
      }
    }

    for (int index = 0; index < Definition.Invariants.Count; index++)
    {
      StateInvariant invariant = Definition.Invariants[index];
      if (invariant.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(invariant.Order, PieceKind.Note, index));
      }
    }

    pieces.Sort(static (left, right) => left.Order.CompareTo(right.Order));
    foreach (Piece piece in pieces)
    {
      switch (piece.Kind)
      {
        case PieceKind.Message:
          WriteMessage(Definition.Messages[piece.Index]);
          break;
        case PieceKind.Fragment:
          WriteFragment(Definition.Fragments[piece.Index]);
          break;
        case PieceKind.Use:
          WriteUse(Definition.Uses[piece.Index]);
          break;
        case PieceKind.Note:
          StateInvariant note = Definition.Invariants[piece.Index];
          NoteOver([note.LifelineName], note.Constraint);
          break;
      }
    }
  }

  private void WriteMessage(Message message)
  {
    if (message.Sort == MessageSort.Create && message.Receiver is not null)
    {
      Db.CreatedActors[message.Receiver] = Db.Messages.Count;
    }

    if (message.Sort == MessageSort.Delete && message.Receiver is not null)
    {
      Db.DestroyedActors[message.Receiver] = Db.Messages.Count;
    }

    string from = message.Sender ?? EndId(message, found: true);
    string to = message.Receiver ?? EndId(message, found: false);
    Db.AddSignal(from, to, new SequenceText(message.Name, null), LineType(message));
    WriteBars(message);
  }

  private static int LineType(Message message)
  {
    if (message.Kind == MessageKind.Lost || message.Sort == MessageSort.Delete)
    {
      return SequenceLineType.SolidCross;
    }

    return message.Sort switch
    {
      MessageSort.Reply => SequenceLineType.Dotted,
      MessageSort.AsynchronousSignal => SequenceLineType.SolidPoint,
      _ => SequenceLineType.Solid,
    };
  }

  private void WriteBars(Message message)
  {
    HashSet<string> closed = new(StringComparer.Ordinal);
    HashSet<string> opened = new(StringComparer.Ordinal);
    foreach (ExecutionSpecification execution in Definition.Executions)
    {
      if (execution.FinishMessage == message.Name && closed.Add(execution.LifelineName))
      {
        Activation.Close(execution.LifelineName);
      }
    }

    foreach (ExecutionSpecification execution in Definition.Executions)
    {
      if (execution.StartMessage == message.Name && opened.Add(execution.LifelineName))
      {
        Activation.Open(execution.LifelineName);
      }
    }
  }

  private void WriteFragment(CombinedFragment fragment)
  {
    switch (fragment.Operator)
    {
      case InteractionOperator.Alt:
        WriteGuarded(fragment, SequenceLineType.AltStart, SequenceLineType.AltElse, SequenceLineType.AltEnd, restore: true);
        break;
      case InteractionOperator.Opt:
        WriteGuarded(fragment, SequenceLineType.OptStart, SequenceLineType.AltElse, SequenceLineType.OptEnd, restore: true);
        break;
      case InteractionOperator.Break:
        WriteGuarded(fragment, SequenceLineType.BreakStart, SequenceLineType.AltElse, SequenceLineType.BreakEnd, restore: true);
        break;
      case InteractionOperator.Par:
        WriteGuarded(fragment, SequenceLineType.ParStart, SequenceLineType.ParAnd, SequenceLineType.ParEnd, restore: false);
        break;
      case InteractionOperator.Critical:
        WriteGuarded(fragment, SequenceLineType.CriticalStart, SequenceLineType.CriticalOption, SequenceLineType.CriticalEnd, restore: true);
        break;
      case InteractionOperator.Loop:
        Mark(SequenceLineType.LoopStart, LoopLabel(fragment));
        foreach (InteractionOperand operand in fragment.Operands)
        {
          WriteScope(operand.Name);
        }

        Mark(SequenceLineType.LoopEnd, null);
        break;
      default:
        Mark(SequenceLineType.RectStart, RectColor(fragment.Operator));
        NoteOver(NoteTargets(fragment), fragment.Operator.ToString().ToLowerInvariant() + " " + fragment.Name);
        foreach (InteractionOperand operand in fragment.Operands)
        {
          WriteScope(operand.Name);
        }

        Mark(SequenceLineType.RectEnd, null);
        break;
    }
  }

  private void WriteGuarded(CombinedFragment fragment, int start, int divider, int end, bool restore)
  {
    List<string>? entry = restore ? Activation.Snapshot() : null;
    for (int index = 0; index < fragment.Operands.Count; index++)
    {
      InteractionOperand operand = fragment.Operands[index];
      int type = index == 0 ? start : divider;
      string? guard = operand.Guard;
      if (index > 0 && divider == SequenceLineType.AltElse && string.Equals(guard, "else", StringComparison.Ordinal))
      {
        guard = null;
      }

      Mark(type, string.IsNullOrEmpty(guard) ? null : guard);
      if (entry is not null && index > 0)
      {
        Activation.Restore(entry);
      }

      WriteScope(operand.Name);
    }

    Mark(end, null);
  }

  private static string LoopLabel(CombinedFragment fragment)
  {
    int minimum = fragment.Minimum ?? 0;
    string bounds;
    if (fragment.Maximum is null)
    {
      bounds = minimum.ToString(CultureInfo.InvariantCulture) + "..*";
    }
    else if (fragment.Maximum == minimum)
    {
      bounds = minimum.ToString(CultureInfo.InvariantCulture);
    }
    else
    {
      bounds = minimum.ToString(CultureInfo.InvariantCulture)
        + ".."
        + fragment.Maximum.Value.ToString(CultureInfo.InvariantCulture);
    }

    string? guard = fragment.Operands.Count == 0 ? null : fragment.Operands[0].Guard;
    return string.IsNullOrEmpty(guard) ? bounds : bounds + " " + guard;
  }

  private static string RectColor(InteractionOperator @operator) => @operator switch
  {
    InteractionOperator.Neg => "rgb(255, 236, 236)",
    InteractionOperator.Seq or InteractionOperator.Strict => "rgb(236, 244, 255)",
    _ => "rgb(245, 245, 245)",
  };

  private void WriteUse(InteractionUse use)
  {
    Mark(SequenceLineType.RectStart, "rgb(245, 245, 245)");
    IReadOnlyList<string> covered = use.Lifelines.Count > 0 ? use.Lifelines : LifelineNames();
    NoteOver(Order(covered), "ref " + use.RefersTo);
    Mark(SequenceLineType.RectEnd, null);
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
    Db.AddNote(actors, SequencePlacement.Over, new SequenceText(text, null));
  }

  private List<string> NoteTargets(CombinedFragment fragment)
  {
    List<string> names = [];
    foreach (InteractionOperand operand in fragment.Operands)
    {
      foreach (string messageName in operand.Messages)
      {
        Message? message = FindMessage(messageName);
        AddName(names, message?.Sender);
        AddName(names, message?.Receiver);
      }
    }

    if (names.Count == 0)
    {
      foreach (Lifeline lifeline in Definition.Lifelines)
      {
        AddName(names, lifeline.Name);
      }
    }

    return Order(names);
  }

  private List<string> Order(IReadOnlyList<string> covered)
  {
    List<string> ordered = [];
    foreach (Lifeline lifeline in Definition.Lifelines)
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
    foreach (Lifeline lifeline in Definition.Lifelines)
    {
      names.Add(lifeline.Name);
    }

    return names;
  }

  private Message? FindMessage(string name)
  {
    foreach (Message message in Definition.Messages)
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

  private void Mark(int type, string? text)
  {
    SequenceText? message = text is null ? null : new SequenceText(text, null);
    Db.AddSignal(null, null, message, type);
  }

  private enum PieceKind
  {
    Message,
    Fragment,
    Use,
    Note,
  }

  private readonly record struct Piece(int Order, PieceKind Kind, int Index);
}
