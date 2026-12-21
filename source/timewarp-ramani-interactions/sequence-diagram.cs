#region Purpose
// Emits Mermaid sequenceDiagram text for one InteractionDefinition.
#endregion
#region Design
// The text is built from the definition only, so a second copy of the model cannot drift from it.
// Arrows: call and create are ->>, a reply is -->>, a signal is -), and delete or lost is -x.
// A found or lost end with no gate is the participant [found] or [lost]. Those ids are not
// identifiers, so a lifeline named Found or Lost stays a different participant.
// Bars count per lifeline, so a callback stacks a second bar, and one message opens or closes a
// lifeline once, so alternative replies to one call do not stack at that call.
// Mermaid plays every operand on one timeline. Alt, opt, break, and critical are alternatives,
// so each later operand restores the counts from the fragment entry. Seq, strict, and par do
// not: seq and strict run in order, and par is concatenated as the trace player concatenates it.
// A note or a ref names the first and last covered lifeline in declaration order. An else
// keyword whose guard is else omits that guard.
//
// SequenceDiagram:
// Writes an InteractionDefinition as a Mermaid sequence diagram.
//
// Bars:
// Per-lifeline activation counts. Open always adds one. Close writes deactivate only while the
// count is above zero.
#endregion

namespace TimeWarp.Ramani.Interactions;

public static class SequenceDiagram
{
  private const string FoundParticipant = "[found]";
  private const string LostParticipant = "[lost]";

  private enum PieceKind
  {
    Message,
    Fragment,
    Use,
    Note,
  }

  private readonly record struct Piece(int Order, PieceKind PieceKind, int Index);

  private sealed class Bars
  {
    private readonly List<string> Active = [];

    internal void Close(StringBuilder stringBuilder, int depth, string lifeline)
    {
      if (!Active.Remove(lifeline))
      {
        return;
      }

      Line(stringBuilder, depth, "deactivate " + lifeline);
    }

    internal void Open(StringBuilder stringBuilder, int depth, string lifeline)
    {
      Active.Add(lifeline);
      Line(stringBuilder, depth, "activate " + lifeline);
    }

    internal List<string> Snapshot() => new(Active);

    internal void Restore(StringBuilder stringBuilder, int depth, List<string> entry)
    {
      Dictionary<string, int> want = new(StringComparer.Ordinal);
      foreach (string name in entry)
      {
        want.TryGetValue(name, out int count);
        want[name] = count + 1;
      }

      List<string> surplus = [];
      for (int index = Active.Count - 1; index >= 0; index--)
      {
        string name = Active[index];
        if (want.TryGetValue(name, out int left) && left > 0)
        {
          want[name] = left - 1;
        }
        else
        {
          surplus.Add(name);
        }
      }

      foreach (string name in surplus)
      {
        Close(stringBuilder, depth, name);
      }

      foreach (string name in entry)
      {
        if (!want.TryGetValue(name, out int left) || left == 0)
        {
          continue;
        }

        want[name] = left - 1;
        Open(stringBuilder, depth, name);
      }
    }
  }

  public static string Emit(InteractionDefinition interactionDefinition)
  {
    ArgumentNullException.ThrowIfNull(interactionDefinition);
    StringBuilder stringBuilder = new();
    stringBuilder.Append("sequenceDiagram\n");
    Line(stringBuilder, 1, "%% " + Escape(interactionDefinition.Name));
    WriteParticipants(stringBuilder, interactionDefinition);
    WriteScope(stringBuilder, interactionDefinition, enclosing: null, depth: 1, new Bars());
    return stringBuilder.ToString();
  }

  private static void WriteParticipants(StringBuilder stringBuilder, InteractionDefinition interactionDefinition)
  {
    HashSet<string> declared = new(StringComparer.Ordinal);
    foreach (Lifeline lifeline in interactionDefinition.Lifelines)
    {
      declared.Add(lifeline.Name);
      string keyword = lifeline.IsActor ? "actor" : "participant";
      if (lifeline.ClassName is null || lifeline.ClassName == lifeline.Name)
      {
        Line(stringBuilder, 1, keyword + " " + lifeline.Name);
      }
      else
      {
        Line(stringBuilder, 1, keyword + " " + lifeline.Name + " as " + Escape(lifeline.ClassName));
      }
    }

    foreach (Message message in interactionDefinition.Messages)
    {
      DeclareEnd(stringBuilder, declared, message.Sender is null ? EndName(interactionDefinition, message, found: true) : null);
      DeclareEnd(stringBuilder, declared, message.Receiver is null ? EndName(interactionDefinition, message, found: false) : null);
    }
  }

  private static void DeclareEnd(StringBuilder stringBuilder, HashSet<string> declared, string? name)
  {
    if (name is null || !declared.Add(name))
    {
      return;
    }

    string alias = name == FoundParticipant ? " as found" : name == LostParticipant ? " as lost" : string.Empty;
    Line(stringBuilder, 1, "participant " + name + alias);
  }

  private static void WriteScope(StringBuilder stringBuilder, InteractionDefinition interactionDefinition, string? enclosing, int depth, Bars bars)
  {
    List<Piece> pieces = [];
    for (int index = 0; index < interactionDefinition.Messages.Count; index++)
    {
      Message message = interactionDefinition.Messages[index];
      if (message.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(message.Order, PieceKind.Message, index));
      }
    }

    for (int index = 0; index < interactionDefinition.Fragments.Count; index++)
    {
      CombinedFragment combinedFragment = interactionDefinition.Fragments[index];
      if (combinedFragment.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(combinedFragment.Order, PieceKind.Fragment, index));
      }
    }

    for (int index = 0; index < interactionDefinition.Uses.Count; index++)
    {
      InteractionUse interactionUse = interactionDefinition.Uses[index];
      if (interactionUse.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(interactionUse.Order, PieceKind.Use, index));
      }
    }

    for (int index = 0; index < interactionDefinition.Invariants.Count; index++)
    {
      StateInvariant stateInvariant = interactionDefinition.Invariants[index];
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
          WriteMessage(stringBuilder, interactionDefinition, interactionDefinition.Messages[piece.Index], depth, bars);
          break;
        case PieceKind.Fragment:
          WriteFragment(stringBuilder, interactionDefinition, interactionDefinition.Fragments[piece.Index], depth, bars);
          break;
        case PieceKind.Use:
          WriteUse(stringBuilder, interactionDefinition, interactionDefinition.Uses[piece.Index], depth);
          break;
        case PieceKind.Note:
          StateInvariant noteStateInvariant = interactionDefinition.Invariants[piece.Index];
          Line(stringBuilder, depth, "Note over " + noteStateInvariant.LifelineName + ": " + Escape(noteStateInvariant.Constraint));
          break;
      }
    }
  }

  private static void WriteMessage(StringBuilder stringBuilder, InteractionDefinition interactionDefinition, Message message, int depth, Bars bars)
  {
    string source = message.Sender ?? EndName(interactionDefinition, message, found: true);
    string target = message.Receiver ?? EndName(interactionDefinition, message, found: false);
    string arrow = message.MessageKind == MessageKind.Lost || message.MessageSort == MessageSort.Delete
      ? "-x"
      : Arrow(message.MessageSort);
    Line(stringBuilder, depth, source + arrow + target + ": " + Escape(message.Name));
    WriteBars(stringBuilder, interactionDefinition, message, depth, bars);
  }

  private static string EndName(InteractionDefinition interactionDefinition, Message message, bool found)
  {
    foreach (Gate gate in interactionDefinition.Gates)
    {
      if (gate.MessageName == message.Name)
      {
        return gate.Name;
      }
    }

    return found ? FoundParticipant : LostParticipant;
  }

  private static string Arrow(MessageSort messageSort) => messageSort switch
  {
    MessageSort.Reply => "-->>",
    MessageSort.AsynchronousSignal => "-)",
    MessageSort.Delete => "-x",
    _ => "->>",
  };

  private static void WriteBars(StringBuilder stringBuilder, InteractionDefinition interactionDefinition, Message message, int depth, Bars bars)
  {
    HashSet<string> closed = new(StringComparer.Ordinal);
    HashSet<string> opened = new(StringComparer.Ordinal);
    foreach (ExecutionSpecification executionSpecification in interactionDefinition.Executions)
    {
      if (executionSpecification.FinishMessage == message.Name && closed.Add(executionSpecification.LifelineName))
      {
        bars.Close(stringBuilder, depth, executionSpecification.LifelineName);
      }
    }

    foreach (ExecutionSpecification executionSpecification in interactionDefinition.Executions)
    {
      if (executionSpecification.StartMessage == message.Name && opened.Add(executionSpecification.LifelineName))
      {
        bars.Open(stringBuilder, depth, executionSpecification.LifelineName);
      }
    }
  }

  private static void WriteFragment
  (
    StringBuilder stringBuilder,
    InteractionDefinition interactionDefinition,
    CombinedFragment combinedFragment,
    int depth,
    Bars bars
  )
  {
    switch (combinedFragment.InteractionOperator)
    {
      case InteractionOperator.Alt:
        WriteGuarded(stringBuilder, interactionDefinition, combinedFragment, depth, "alt", "else", bars, restore: true);
        break;
      case InteractionOperator.Opt:
        WriteGuarded(stringBuilder, interactionDefinition, combinedFragment, depth, "opt", "else", bars, restore: true);
        break;
      case InteractionOperator.Break:
        WriteGuarded(stringBuilder, interactionDefinition, combinedFragment, depth, "break", "else", bars, restore: true);
        break;
      case InteractionOperator.Par:
        WriteGuarded(stringBuilder, interactionDefinition, combinedFragment, depth, "par", "and", bars, restore: false);
        break;
      case InteractionOperator.Critical:
        WriteGuarded(stringBuilder, interactionDefinition, combinedFragment, depth, "critical", "option", bars, restore: true);
        break;
      case InteractionOperator.Loop:
        Line(stringBuilder, depth, "loop " + LoopLabel(combinedFragment));
        WriteBodies(stringBuilder, interactionDefinition, combinedFragment, depth + 1, bars);
        Line(stringBuilder, depth, "end");
        break;
      default:
        Line(stringBuilder, depth, "rect " + Rect(combinedFragment.InteractionOperator));
        Line(stringBuilder, depth + 1, "Note over " + NoteTargets(interactionDefinition, combinedFragment) + ": " + combinedFragment.InteractionOperator.ToString().ToLowerInvariant() + " " + Escape(combinedFragment.Name));
        WriteBodies(stringBuilder, interactionDefinition, combinedFragment, depth + 1, bars);
        Line(stringBuilder, depth, "end");
        break;
    }
  }

  private static void WriteGuarded
  (
    StringBuilder stringBuilder,
    InteractionDefinition interactionDefinition,
    CombinedFragment combinedFragment,
    int depth,
    string first,
    string next,
    Bars bars,
    bool restore
  )
  {
    List<string> entry = restore ? bars.Snapshot() : [];
    for (int index = 0; index < combinedFragment.Operands.Count; index++)
    {
      InteractionOperand interactionOperand = combinedFragment.Operands[index];
      string keyword = index == 0 ? first : next;
      string guard = interactionOperand.Guard ?? string.Empty;
      if (string.Equals(keyword, "else", StringComparison.Ordinal) && string.Equals(guard, "else", StringComparison.Ordinal))
      {
        guard = string.Empty;
      }

      string suffix = string.IsNullOrEmpty(guard) ? string.Empty : " " + Escape(guard);
      Line(stringBuilder, depth, keyword + suffix);
      if (restore && index > 0)
      {
        bars.Restore(stringBuilder, depth + 1, entry);
      }

      WriteScope(stringBuilder, interactionDefinition, interactionOperand.Name, depth + 1, bars);
    }

    Line(stringBuilder, depth, "end");
  }

  private static void WriteBodies
  (
    StringBuilder stringBuilder,
    InteractionDefinition interactionDefinition,
    CombinedFragment combinedFragment,
    int depth,
    Bars bars
  )
  {
    foreach (InteractionOperand interactionOperand in combinedFragment.Operands)
    {
      WriteScope(stringBuilder, interactionDefinition, interactionOperand.Name, depth, bars);
    }
  }

  private static string LoopLabel(CombinedFragment combinedFragment)
  {
    int minimum = combinedFragment.Minimum ?? 0;
    string bounds = combinedFragment.Maximum is null
      ? minimum + "..*"
      : combinedFragment.Maximum == minimum
        ? minimum.ToString()
        : minimum + ".." + combinedFragment.Maximum;
    string? guard = combinedFragment.Operands.Count == 0 ? null : combinedFragment.Operands[0].Guard;
    return string.IsNullOrEmpty(guard) ? bounds : bounds + " " + Escape(guard);
  }

  private static string Rect(InteractionOperator interactionOperator) => interactionOperator switch
  {
    InteractionOperator.Neg => "rgb(255, 236, 236)",
    InteractionOperator.Seq or InteractionOperator.Strict => "rgb(236, 244, 255)",
    _ => "rgb(245, 245, 245)",
  };

  private static string NoteTargets(InteractionDefinition interactionDefinition, CombinedFragment combinedFragment)
  {
    List<string> names = [];
    foreach (InteractionOperand interactionOperand in combinedFragment.Operands)
    {
      foreach (string messageName in interactionOperand.Messages)
      {
        Message? message = null;
        foreach (Message candidateMessage in interactionDefinition.Messages)
        {
          if (candidateMessage.Name == messageName)
          {
            message = candidateMessage;
            break;
          }
        }

        AddName(names, message?.Sender);
        AddName(names, message?.Receiver);
      }
    }

    if (names.Count == 0)
    {
      foreach (Lifeline lifeline in interactionDefinition.Lifelines)
      {
        AddName(names, lifeline.Name);
      }
    }

    return NoteSpan(interactionDefinition, names);
  }

  private static string NoteSpan(InteractionDefinition interactionDefinition, IReadOnlyList<string> covered)
  {
    List<string> ordered = [];
    foreach (Lifeline lifeline in interactionDefinition.Lifelines)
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

    if (ordered.Count == 0)
    {
      return FoundParticipant;
    }

    if (ordered.Count == 1)
    {
      return ordered[0];
    }

    return ordered[0] + "," + ordered[^1];
  }

  private static void AddName(List<string> names, string? name)
  {
    if (name is not null && !names.Contains(name))
    {
      names.Add(name);
    }
  }

  private static void WriteUse(StringBuilder stringBuilder, InteractionDefinition interactionDefinition, InteractionUse interactionUse, int depth)
  {
    string targets = interactionUse.Lifelines.Count > 0 ? NoteSpan(interactionDefinition, interactionUse.Lifelines) : NoteTargets(interactionDefinition, Empty(interactionDefinition));
    Line(stringBuilder, depth, "rect rgb(245, 245, 245)");
    Line(stringBuilder, depth + 1, "Note over " + targets + ": ref " + Escape(interactionUse.RefersTo));
    Line(stringBuilder, depth, "end");
  }

  private static CombinedFragment Empty(InteractionDefinition interactionDefinition) =>
    new("ref", InteractionOperator.Ref, [], null, null, 0, null);

  private static void Line(StringBuilder stringBuilder, int depth, string line)
  {
    stringBuilder.Append(' ', depth * 4);
    stringBuilder.Append(line);
    stringBuilder.Append('\n');
  }

  private static string Escape(string value)
  {
    StringBuilder escapedStringBuilder = new(value.Length);
    foreach (char character in value)
    {
      escapedStringBuilder.Append
      (
        character switch
        {
          '#' => "#35;",
          ':' => "#58;",
          ';' => "#59;",
          '{' => "#123;",
          '}' => "#125;",
          '<' => "#lt;",
          '>' => "#gt;",
          '&' => "#amp;",
          '%' => "#37;",
          '`' => "#96;",
          '\\' => "#92;",
          _ when char.IsControl(character) => " ",
          _ => character.ToString(),
        }
      );
    }

    return escapedStringBuilder.ToString().Trim();
  }
}
