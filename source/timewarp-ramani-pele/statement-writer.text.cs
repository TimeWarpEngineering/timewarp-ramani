#region Purpose
// Label text for the Pele drawing: compartment lines, transition labels, behavior descriptions,
// signal and type names, and the escaping that keeps Pele from reading text as markup.
#endregion
#region Design
// Text: Pele lays labels out as markup (inline HTML, `*` and `_` emphasis, `\n` and `<br>` breaks, `$$`
// TeX, `fa:fa-` icons, HTML entities) and AddDescription drops a leading colon. Text writes those
// characters as numeric entities, which Pele decodes back, so a label shows exactly the name or text it
// was given. Control characters become spaces, as in 063-001.
//
// Text:
// Text as Pele label text: control characters as spaces, trimmed, and every character Pele reads
// as markup written as a numeric entity, which Pele decodes back.
//
// Compartment:
// The internal behavior compartment (UML 2.5.1 14.2.4.4), as Pele text.
// Refusals as state lines, the generator's Mermaid mapping.
//
// ShortType:
// A type name without its namespace, also inside type arguments: List`1[Foo.Bar] -> List<Bar>.
#endregion

using System.Text.RegularExpressions;
using UmlState = TimeWarp.Ramani.Uml.State;

namespace TimeWarp.Ramani.Pele;

internal sealed partial class StatementWriter
{
  public static string Text(string text)
  {
    StringBuilder escapedStringBuilder = new(text.Length);
    foreach (char c in text.Trim())
    {
      escapedStringBuilder.Append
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

    return escapedStringBuilder.ToString().Trim();
  }

  private List<string> Compartment(UmlState state)
  {
    List<string> lines = [];
    if (state.SubmachineType is Type submachineType)
    {
      lines.Add(Text($"«submachine» {ShortType(submachineType)}"));
    }

    if (state.EntryDelegate is Delegate @delegate)
    {
      lines.Add(Text($"entry / {Describe(@delegate)}"));
    }

    if (state.DoActivityDelegate is Delegate doActivityDelegate)
    {
      lines.Add(Text($"do / {Describe(doActivityDelegate)}"));
    }

    if (state.ExitDelegate is Delegate exitDelegate)
    {
      lines.Add(Text($"exit / {Describe(exitDelegate)}"));
    }

    foreach (Transition transition in Transitions)
    {
      if (transition.TransitionKind == TransitionKind.Internal && ReferenceEquals(transition.SourceVertex, state))
      {
        lines.Add(Text(Label(TriggerText(transition), transition.GuardConstraint, transition.EffectDelegate)));
      }
    }

    foreach (Trigger deferredTrigger in state.DeferrableTriggers)
    {
      lines.Add(Text($"{SignalName(deferredTrigger.SignalType)} / defer"));
    }

    foreach (StateRefusal stateRefusal in state.Refusals)
    {
      lines.Add(Text($"{SignalName(stateRefusal.Trigger.SignalType)} / refuse"));
    }

    if (state.RefuseOthersDelegate is not null)
    {
      lines.Add(Text("others / refuse"));
    }

    foreach (Constraint invariantConstraint in state.Invariants)
    {
      lines.Add(Text($"inv {invariantConstraint.Name} {{{Describe(invariantConstraint.SpecificationDelegate)}}}"));
    }

    foreach (ConnectionPointReference viaConnectionPointReference in state.Connections)
    {
      if (viaConnectionPointReference.PseudostateKind == PseudostateKind.EntryPoint)
      {
        lines.Add(Text(viaConnectionPointReference.GuardDelegate is Delegate guardDelegate ? $"via entry {viaConnectionPointReference.Name} [{Describe(guardDelegate)}]" : $"via entry {viaConnectionPointReference.Name}"));
      }
    }

    return lines;
  }

  private string TransitionLabel(Transition transition)
  {
    string trigger = transition.SourceVertex is ConnectionPointReference exitConnectionPointReference ? $"via exit {exitConnectionPointReference.Name}" : TriggerText(transition);
    string label = Label(trigger, transition.GuardConstraint, transition.EffectDelegate);
    return Text(transition.TransitionKind == TransitionKind.Local ? ("«local» " + label).TrimEnd() : label);
  }

  private string TriggerText(Transition transition)
  {
    if (transition.SourceVertex is ConnectionPointReference)
    {
      return string.Empty;
    }

    List<string> names = [];
    foreach (Trigger trigger in transition.Triggers)
    {
      string name = SignalName(trigger.SignalType);
      names.Add(transition.FaultType is Type faultType ? $"{name}({ShortType(faultType)})" : name);
    }

    return string.Join(", ", names);
  }

  private string Label(string trigger, Constraint? guardConstraint, Delegate? effectDelegate)
  {
    List<string> parts = [];
    if (trigger.Length > 0)
    {
      parts.Add(trigger);
    }

    if (guardConstraint is { IsElse: true })
    {
      parts.Add("[else]");
    }
    else if (guardConstraint is not null)
    {
      parts.Add($"[{Describe(guardConstraint.SpecificationDelegate)}]");
    }

    if (effectDelegate is not null)
    {
      parts.Add($"/ {Describe(effectDelegate)}");
    }

    return string.Join(" ", parts);
  }

  private string Describe(Delegate? behaviorDelegate)
  {
    string? text = behaviorDelegate is null ? null : RamaniDiagramOptions.DescribeBehavior?.Invoke(behaviorDelegate);
    if (string.IsNullOrWhiteSpace(text))
    {
      return Elided;
    }

    text = Whitespace().Replace(text, " ").Trim();
    return text.Length > MaxBehaviorLength ? text[..(MaxBehaviorLength - 1)].TrimEnd() + Elided : text;
  }

  private string SignalName(Type type) => DuplicateSignalNames.Contains(ShortType(type)) ? QualifiedType(type) : ShortType(type);

  private static string ShortType(Type type)
  {
    string name = type.Name;
    int tick = name.IndexOf('`', StringComparison.Ordinal);
    if (tick < 0 || !type.IsGenericType)
    {
      return name;
    }

    StringBuilder stringBuilder = new(name[..tick]);
    stringBuilder.Append('<');
    Type[] arguments = type.GenericTypeArguments;
    for (int i = 0; i < arguments.Length; i++)
    {
      if (i > 0)
      {
        stringBuilder.Append(", ");
      }

      stringBuilder.Append(ShortType(arguments[i]));
    }

    return stringBuilder.Append('>').ToString();
  }

  private static string QualifiedType(Type type) => type.Namespace is { Length: > 0 } space ? $"{space}.{ShortType(type)}" : ShortType(type);

  [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
  private static partial Regex Whitespace();
}
