#region Purpose
// Emits Mermaid sequenceDiagram text for one InteractionDefinition.
#endregion
#region Design
// The text is built from the definition only, the same decision mermaid-emitter.cs records for
// state machines: a diagram that is a second copy of the model cannot drift from it.
// Arrows: synchronous call and create are ->>, a reply is -->>, an asynchronous signal is -),
// and a delete or a lost message is -x. A found message uses the signal arrow from its gate,
// or from the participant Found. activate and deactivate follow the derived execution specifications.
// alt/else, opt, loop, par/and, break, and critical/option are native sequence keywords.
// neg, ref, seq, strict, ignore, and consider, and an InteractionUse, are a rect plus a note.
// A state invariant is a note on its lifeline. Text uses the same entity escapes as mermaid-emitter.cs.
// An InteractionUse is a frame. The trace player expands it; the diagram does not.
#endregion

namespace TimeWarp.Ramani.Interactions;

/// <summary>
/// Writes an <see cref="InteractionDefinition"/> as a Mermaid sequence diagram.
/// </summary>
public static class SequenceDiagram
{
  private enum PieceKind
  {
    Message,
    Fragment,
    Use,
    Note,
  }

  private readonly record struct Piece(int Order, PieceKind Kind, int Index);

  /// <summary>
  /// Writes <paramref name="definition"/> as <c>sequenceDiagram</c> text.
  /// </summary>
  /// <param name="definition">The built interaction.</param>
  /// <returns>The Mermaid text, ending in a newline.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> is null.</exception>
  public static string Emit(InteractionDefinition definition)
  {
    ArgumentNullException.ThrowIfNull(definition);
    StringBuilder text = new();
    text.Append("sequenceDiagram\n");
    Line(text, 1, "%% " + Escape(definition.Name));
    WriteParticipants(text, definition);
    WriteScope(text, definition, enclosing: null, depth: 1);
    return text.ToString();
  }

  private static void WriteParticipants(StringBuilder text, InteractionDefinition definition)
  {
    HashSet<string> declared = new(StringComparer.Ordinal);
    foreach (Lifeline lifeline in definition.Lifelines)
    {
      declared.Add(lifeline.Name);
      string keyword = lifeline.IsActor ? "actor" : "participant";
      if (lifeline.ClassName is null || lifeline.ClassName == lifeline.Name)
      {
        Line(text, 1, keyword + " " + lifeline.Name);
      }
      else
      {
        Line(text, 1, keyword + " " + lifeline.Name + " as " + Escape(lifeline.ClassName));
      }
    }

    foreach (Message message in definition.Messages)
    {
      DeclareEnd(text, declared, message.Sender is null ? EndName(definition, message, found: true) : null);
      DeclareEnd(text, declared, message.Receiver is null ? EndName(definition, message, found: false) : null);
    }
  }

  private static void DeclareEnd(StringBuilder text, HashSet<string> declared, string? name)
  {
    if (name is null || !declared.Add(name))
    {
      return;
    }

    Line(text, 1, "participant " + name);
  }

  private static void WriteScope(StringBuilder text, InteractionDefinition definition, string? enclosing, int depth)
  {
    List<Piece> pieces = [];
    for (int index = 0; index < definition.Messages.Count; index++)
    {
      Message message = definition.Messages[index];
      if (message.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(message.Order, PieceKind.Message, index));
      }
    }

    for (int index = 0; index < definition.Fragments.Count; index++)
    {
      CombinedFragment fragment = definition.Fragments[index];
      if (fragment.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(fragment.Order, PieceKind.Fragment, index));
      }
    }

    for (int index = 0; index < definition.Uses.Count; index++)
    {
      InteractionUse use = definition.Uses[index];
      if (use.EnclosingOperand == enclosing)
      {
        pieces.Add(new Piece(use.Order, PieceKind.Use, index));
      }
    }

    for (int index = 0; index < definition.Invariants.Count; index++)
    {
      StateInvariant invariant = definition.Invariants[index];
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
          WriteMessage(text, definition, definition.Messages[piece.Index], depth);
          break;
        case PieceKind.Fragment:
          WriteFragment(text, definition, definition.Fragments[piece.Index], depth);
          break;
        case PieceKind.Use:
          WriteUse(text, definition, definition.Uses[piece.Index], depth);
          break;
        case PieceKind.Note:
          StateInvariant note = definition.Invariants[piece.Index];
          Line(text, depth, "Note over " + note.LifelineName + ": " + Escape(note.Constraint));
          break;
      }
    }
  }

  private static void WriteMessage(StringBuilder text, InteractionDefinition definition, Message message, int depth)
  {
    string source = message.Sender ?? EndName(definition, message, found: true);
    string target = message.Receiver ?? EndName(definition, message, found: false);
    string arrow = message.Kind == MessageKind.Lost || message.Sort == MessageSort.Delete
      ? "-x"
      : Arrow(message.Sort);
    Line(text, depth, source + arrow + target + ": " + Escape(message.Name));
    WriteBars(text, definition, message, depth);
  }

  private static string EndName(InteractionDefinition definition, Message message, bool found)
  {
    foreach (Gate gate in definition.Gates)
    {
      if (gate.MessageName == message.Name)
      {
        return gate.Name;
      }
    }

    return found ? "Found" : "Lost";
  }

  private static string Arrow(MessageSort sort) => sort switch
  {
    MessageSort.Reply => "-->>",
    MessageSort.AsynchronousSignal => "-)",
    MessageSort.Delete => "-x",
    _ => "->>",
  };

  private static void WriteBars(StringBuilder text, InteractionDefinition definition, Message message, int depth)
  {
    HashSet<string> closed = new(StringComparer.Ordinal);
    HashSet<string> opened = new(StringComparer.Ordinal);
    foreach (ExecutionSpecification execution in definition.Executions)
    {
      if (execution.FinishMessage == message.Name && closed.Add(execution.LifelineName))
      {
        Line(text, depth, "deactivate " + execution.LifelineName);
      }
    }

    foreach (ExecutionSpecification execution in definition.Executions)
    {
      if (execution.StartMessage == message.Name && opened.Add(execution.LifelineName))
      {
        Line(text, depth, "activate " + execution.LifelineName);
      }
    }
  }

  private static void WriteFragment(StringBuilder text, InteractionDefinition definition, CombinedFragment fragment, int depth)
  {
    switch (fragment.Operator)
    {
      case InteractionOperator.Alt:
        WriteGuarded(text, definition, fragment, depth, "alt", "else");
        break;
      case InteractionOperator.Opt:
        WriteGuarded(text, definition, fragment, depth, "opt", "else");
        break;
      case InteractionOperator.Break:
        WriteGuarded(text, definition, fragment, depth, "break", "else");
        break;
      case InteractionOperator.Par:
        WriteGuarded(text, definition, fragment, depth, "par", "and");
        break;
      case InteractionOperator.Critical:
        WriteGuarded(text, definition, fragment, depth, "critical", "option");
        break;
      case InteractionOperator.Loop:
        Line(text, depth, "loop " + LoopLabel(fragment));
        WriteBodies(text, definition, fragment, depth + 1);
        Line(text, depth, "end");
        break;
      default:
        Line(text, depth, "rect " + Rect(fragment.Operator));
        Line(text, depth + 1, "Note over " + NoteTargets(definition, fragment) + ": " + fragment.Operator.ToString().ToLowerInvariant() + " " + Escape(fragment.Name));
        WriteBodies(text, definition, fragment, depth + 1);
        Line(text, depth, "end");
        break;
    }
  }

  private static void WriteGuarded
  (
    StringBuilder text,
    InteractionDefinition definition,
    CombinedFragment fragment,
    int depth,
    string first,
    string next
  )
  {
    for (int index = 0; index < fragment.Operands.Count; index++)
    {
      InteractionOperand operand = fragment.Operands[index];
      string keyword = index == 0 ? first : next;
      string guard = string.IsNullOrEmpty(operand.Guard) ? string.Empty : " " + Escape(operand.Guard);
      Line(text, depth, keyword + guard);
      WriteScope(text, definition, operand.Name, depth + 1);
    }

    Line(text, depth, "end");
  }

  private static void WriteBodies(StringBuilder text, InteractionDefinition definition, CombinedFragment fragment, int depth)
  {
    foreach (InteractionOperand operand in fragment.Operands)
    {
      WriteScope(text, definition, operand.Name, depth);
    }
  }

  private static string LoopLabel(CombinedFragment fragment)
  {
    int minimum = fragment.Minimum ?? 0;
    string bounds = fragment.Maximum is null
      ? minimum + "..*"
      : fragment.Maximum == minimum
        ? minimum.ToString()
        : minimum + ".." + fragment.Maximum;
    string? guard = fragment.Operands.Count == 0 ? null : fragment.Operands[0].Guard;
    return string.IsNullOrEmpty(guard) ? bounds : bounds + " " + Escape(guard);
  }

  private static string Rect(InteractionOperator @operator) => @operator switch
  {
    InteractionOperator.Neg => "rgb(255, 236, 236)",
    InteractionOperator.Seq or InteractionOperator.Strict => "rgb(236, 244, 255)",
    _ => "rgb(245, 245, 245)",
  };

  private static string NoteTargets(InteractionDefinition definition, CombinedFragment fragment)
  {
    List<string> names = [];
    foreach (InteractionOperand operand in fragment.Operands)
    {
      foreach (string messageName in operand.Messages)
      {
        Message? message = null;
        foreach (Message candidate in definition.Messages)
        {
          if (candidate.Name == messageName)
          {
            message = candidate;
            break;
          }
        }

        AddName(names, message?.Sender);
        AddName(names, message?.Receiver);
      }
    }

    if (names.Count == 0)
    {
      foreach (Lifeline lifeline in definition.Lifelines)
      {
        AddName(names, lifeline.Name);
      }
    }

    return names.Count == 0 ? "Found" : string.Join(',', names);
  }

  private static void AddName(List<string> names, string? name)
  {
    if (name is not null && !names.Contains(name))
    {
      names.Add(name);
    }
  }

  private static void WriteUse(StringBuilder text, InteractionDefinition definition, InteractionUse use, int depth)
  {
    string targets = use.Lifelines.Count > 0 ? string.Join(',', use.Lifelines) : NoteTargets(definition, Empty(definition));
    Line(text, depth, "rect rgb(245, 245, 245)");
    Line(text, depth + 1, "Note over " + targets + ": ref " + Escape(use.RefersTo));
    Line(text, depth, "end");
  }

  private static CombinedFragment Empty(InteractionDefinition definition) =>
    new("ref", InteractionOperator.Ref, [], null, null, 0, null);

  private static void Line(StringBuilder text, int depth, string line)
  {
    text.Append(' ', depth * 4);
    text.Append(line);
    text.Append('\n');
  }

  private static string Escape(string value)
  {
    StringBuilder escaped = new(value.Length);
    foreach (char character in value)
    {
      escaped.Append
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

    return escaped.ToString().Trim();
  }
}
