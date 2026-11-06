#region Purpose
// Label text for the Pele drawing: compartment lines, transition labels, behavior descriptions,
// signal and type names, and the escaping that keeps Pele from reading text as markup.
#endregion
#region Design
// Text: Pele lays labels out as markup (inline HTML, `*` and `_` emphasis, `\n` and `<br>` breaks, `$$`
// TeX, `fa:fa-` icons, HTML entities) and AddDescription drops a leading colon. Text writes those
// characters as numeric entities, which Pele decodes back, so a label shows exactly the name or text it
// was given. Control characters become spaces, as in 063-001.
#endregion

using System.Text.RegularExpressions;
using UmlState = TimeWarp.Ramani.Uml.State;

namespace TimeWarp.Ramani.Pele;

internal sealed partial class StatementWriter
{
  /// <summary>
  /// <paramref name="text"/> as Pele label text: control characters as spaces, trimmed, and every character
  /// Pele reads as markup written as a numeric entity, which Pele decodes back.
  /// </summary>
  public static string Text(string text)
  {
    StringBuilder escaped = new(text.Length);
    foreach (char c in text.Trim())
    {
      escaped.Append
      (
        c switch
        {
          '&' => "&amp;",
          '<' => "&lt;",
          '>' => "&gt;",
          '\\' => "&#92;",
          '*' => "&#42;",
          '_' => "&#95;",
          '$' => "&#36;",
          ':' => "&#58;",
          'ﬂ' => "&#64258;",
          _ when char.IsControl(c) => " ",
          _ => c.ToString(),
        }
      );
    }

    return escaped.ToString().Trim();
  }

  // The internal behavior compartment (UML 2.5.1 14.2.4.4), as Pele text.
  private List<string> Compartment(UmlState state)
  {
    List<string> lines = [];
    if (state.Submachine is Type submachine)
    {
      lines.Add(Text($"«submachine» {ShortType(submachine)}"));
    }

    if (state.Entry is Delegate entry)
    {
      lines.Add(Text($"entry / {Describe(entry)}"));
    }

    if (state.DoActivity is Delegate doActivity)
    {
      lines.Add(Text($"do / {Describe(doActivity)}"));
    }

    if (state.Exit is Delegate exit)
    {
      lines.Add(Text($"exit / {Describe(exit)}"));
    }

    foreach (Transition transition in Transitions)
    {
      if (transition.Kind == TransitionKind.Internal && ReferenceEquals(transition.Source, state))
      {
        lines.Add(Text(Label(TriggerText(transition), transition.Guard, transition.Effect)));
      }
    }

    foreach (Trigger deferred in state.DeferrableTriggers)
    {
      lines.Add(Text($"{SignalName(deferred.SignalType)} / defer"));
    }

    // Task 008: refusals as state lines, the generator's Mermaid mapping.
    foreach (StateRefusal refusal in state.Refusals)
    {
      lines.Add(Text($"{SignalName(refusal.Trigger.SignalType)} / refuse"));
    }

    if (state.RefuseOthers is not null)
    {
      lines.Add(Text("others / refuse"));
    }

    foreach (Constraint invariant in state.Invariants)
    {
      lines.Add(Text($"inv {invariant.Name} {{{Describe(invariant.Specification)}}}"));
    }

    foreach (ConnectionPointReference via in state.Connections)
    {
      if (via.Kind == PseudostateKind.EntryPoint)
      {
        lines.Add(Text(via.Guard is Delegate guard ? $"via entry {via.Name} [{Describe(guard)}]" : $"via entry {via.Name}"));
      }
    }

    return lines;
  }

  private string TransitionLabel(Transition transition)
  {
    string trigger = transition.Source is ConnectionPointReference exit ? $"via exit {exit.Name}" : TriggerText(transition);
    string label = Label(trigger, transition.Guard, transition.Effect);
    return Text(transition.Kind == TransitionKind.Local ? ("«local» " + label).TrimEnd() : label);
  }

  private string TriggerText(Transition transition)
  {
    if (transition.Source is ConnectionPointReference)
    {
      return string.Empty;
    }

    List<string> names = [];
    foreach (Trigger trigger in transition.Triggers)
    {
      string name = SignalName(trigger.SignalType);
      names.Add(transition.FaultType is Type fault ? $"{name}({ShortType(fault)})" : name);
    }

    return string.Join(", ", names);
  }

  private string Label(string trigger, Constraint? guard, Delegate? effect)
  {
    List<string> parts = [];
    if (trigger.Length > 0)
    {
      parts.Add(trigger);
    }

    if (guard is { IsElse: true })
    {
      parts.Add("[else]");
    }
    else if (guard is not null)
    {
      parts.Add($"[{Describe(guard.Specification)}]");
    }

    if (effect is not null)
    {
      parts.Add($"/ {Describe(effect)}");
    }

    return string.Join(" ", parts);
  }

  private string Describe(Delegate? behavior)
  {
    string? text = behavior is null ? null : Options.DescribeBehavior?.Invoke(behavior);
    if (string.IsNullOrWhiteSpace(text))
    {
      return Elided;
    }

    text = Whitespace().Replace(text, " ").Trim();
    return text.Length > MaxBehaviorLength ? text[..(MaxBehaviorLength - 1)].TrimEnd() + Elided : text;
  }

  private string SignalName(Type type) => DuplicateSignalNames.Contains(ShortType(type)) ? QualifiedType(type) : ShortType(type);

  // A type name without its namespace, also inside type arguments: List`1[Foo.Bar] -> List<Bar>.
  private static string ShortType(Type type)
  {
    string name = type.Name;
    int tick = name.IndexOf('`', StringComparison.Ordinal);
    if (tick < 0 || !type.IsGenericType)
    {
      return name;
    }

    StringBuilder text = new(name[..tick]);
    text.Append('<');
    Type[] arguments = type.GenericTypeArguments;
    for (int i = 0; i < arguments.Length; i++)
    {
      if (i > 0)
      {
        text.Append(", ");
      }

      text.Append(ShortType(arguments[i]));
    }

    return text.Append('>').ToString();
  }

  private static string QualifiedType(Type type) => type.Namespace is { Length: > 0 } space ? $"{space}.{ShortType(type)}" : ShortType(type);

  [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
  private static partial Regex Whitespace();
}
