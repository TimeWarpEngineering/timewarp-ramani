#region Purpose
// The definition hash of a machine: SHA-256 over a canonical JSON form of the generator's model.
#endregion
#region Design
// 060-005, modelled on Taratibu's RoutineIrContentHash (canonical UTF-8 JSON, SHA-256, lowercase
// hex). The generator emits the result as the machine's DefinitionHash constant; Restore refuses a
// snapshot whose hash differs, and the journal adapter stores it on every step row.
//
// Canonical JSON: compact, UTF-8, object keys in ordinal order, arrays in declaration order. A
// "scheme" member names this layout, so a later change to the layout changes every hash on
// purpose instead of colliding with an old one.
//
// Covered: machine name, state and context type names, initial state, every state (name, final,
// entry, exit), every transition (source, target, target kind, internal, signal type, guard, else,
// effect), every choice and junction (name, kind, branches with guard, else, target).
// 060-006 hierarchy: a state's parent, initial substate and history (kind, default), a transition's
// local kind, and the history target kind. Each is written only when present (a nested state, a
// composite, a local transition), so a flat machine's canonical JSON, and its hash, are unchanged.
// 060-007: a state's deferred signal types and its invariants (name and condition), and a
// transition's completion flag, each written only when present, so earlier hashes are unchanged.
// A violation transition needs no flag: its signal is TimeWarp.Ramani.InvariantViolated.
// 060-008: a state's doActivity ("do": activity, async, result behavior and result type) and a fault
// transition's exception type ("fault"), each written only when present, so earlier hashes are unchanged.
// 060-009: the machine's entry and exit points ("connectionPoints"), a submachine state's machine
// ("submachine": type, its definition hash, entry references with their guards), a transition to an
// exit point (target kind "exitPoint") and a `.ViaExit` binding ("viaExit"), each written only when
// present. The submachine's hash makes the containing machine's hash change with its submachine, so a
// snapshot that holds a submachine configuration is refused once either definition changes.
// 060-010: a state's named regions ("regions": name and initial, declaration order) and the region index
// of a state in a region after the first ("region"), each written only when present, so a machine without
// named regions hashes as before.
// Task 008: a state's explicit refusals ("refusals": reason and signal type, declaration order) and its
// RefuseOthers reason factory ("refuseOthers"), each written only when present, so a machine without
// refusals hashes as before. Task 034: a dynamic `.Refuse<T>` writes "reasonFactory" instead of "reason",
// only on that row, so a constant refusal hashes as before. `.Exhaustive()` and `.Signals<...>()` are compile-time checks that change
// no dispatch, so they are not covered.
// Task 012: the machine-wide RefuseOthers reason factory ("refuseOthers" on the machine object), written
// only when present, so a machine without it hashes as before.
// Not covered: where the chain lives (namespace, containing types, using directives), source
// locations, and enum numeric values (configurations are stored by state name).
//
// Behaviors: a method group hashes its fully qualified name. A lambda hashes its parameter names
// and its body as the sequence of syntax tokens joined by one space, so whitespace, line breaks and
// comments do not change the hash, while any token change (including inside a string literal)
// does. This differs from example.md, which assumed lambda bodies are invisible to the hash (as
// delegates are to RoutineIrContentHash) and proposed named guards. The generator has the body text
// (it copies it into the emitted method), so a changed guard body is a changed definition without
// asking authors to version guard names. A method-group behavior is hashed by name only: its body is
// in another method the generator does not read, so changing it does not change the hash. That is
// the author's responsibility, and it is noted in 060-005's Results.
//
// Declaration order is part of the definition: reordering states or rows changes the hash
// (conservative; a reorder refuses a restore instead of silently accepting a changed table).
// Rejected: sorting rows, which would need a semantic order for guarded groups that UML does not
// give (14.2.3.9.4 leaves it unspecified).
//
// Json:
// Minimal canonical JSON writer: the caller writes members in ordinal key order.
#endregion

using System.Security.Cryptography;

namespace TimeWarp.Ramani.Generators;

internal static class MachineDefinitionHash
{
  private const string Scheme = "ramani-definition/1";

  public static string Compute(MachineModel model)
  {
    byte[] utf8 = Encoding.UTF8.GetBytes(CanonicalJson(model));
    using SHA256 sha = SHA256.Create();
    byte[] hash = sha.ComputeHash(utf8);
    StringBuilder hex = new(hash.Length * 2);
    foreach (byte b in hash)
    {
      hex.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
    }

    return hex.ToString();
  }

  public static string CanonicalJson(MachineModel model)
  {
    TriggerModel[] triggers = model.Triggers.ToArray();
    Json json = new();
    json.Open();
    if (model.ConnectionPoints.Length > 0)
    {
      json.Member("connectionPoints").OpenArray();
      foreach (ConnectionPointModel point in model.ConnectionPoints)
      {
        json.Open();
        json.Member("kind").String(point.IsEntry ? "entryPoint" : "exitPoint");
        json.Member("name").String(point.Name);
        json.Member("target").StringOrNull(point.Target);
        json.Close();
      }

      json.CloseArray();
    }

    json.Member("contextType").String(model.ContextTypeName);
    json.Member("initial").StringOrNull(model.InitialState);
    json.Member("name").String(model.MachineName);
    json.Member("pseudostates").OpenArray();
    foreach (PseudostateModel pseudostate in model.Pseudostates)
    {
      json.Open();
      json.Member("branches").OpenArray();
      foreach (BranchModel branch in pseudostate.Branches)
      {
        json.Open();
        json.Member("else").Bool(branch.IsElse);
        json.Member("guard");
        Behavior(json, branch.Guard);
        json.Member("target").String(branch.Target);
        json.Close();
      }

      json.CloseArray();
      json.Member("kind").String(pseudostate.IsChoice ? "choice" : "junction");
      json.Member("name").String(pseudostate.Name);
      json.Close();
    }

    json.CloseArray();
    if (model.MachineRefuseOthers is ActivityModel machineRefuseOthers)
    {
      json.Member("refuseOthers");
      Behavior(json, machineRefuseOthers);
    }

    json.Member("scheme").String(Scheme);
    json.Member("stateType").String(model.StateTypeName);
    json.Member("states").OpenArray();
    foreach (StateModel state in model.States)
    {
      json.Open();
      if (state.Deferred.Length > 0)
      {
        json.Member("deferred").OpenArray();
        foreach (string deferred in state.Deferred)
        {
          json.String(deferred);
        }

        json.CloseArray();
      }

      if (state.DoActivity is DoActivityModel doActivity)
      {
        json.Member("do").Open();
        json.Member("activity");
        Behavior(json, doActivity.Activity);
        json.Member("async").Bool(doActivity.Activity.IsAsync);
        json.Member("result");
        Behavior(json, doActivity.Result);
        json.Member("resultType").StringOrNull(doActivity.ResultTypeName);
        json.Close();
      }

      json.Member("entry");
      Behavior(json, state.Entry);
      json.Member("exit");
      Behavior(json, state.Exit);
      json.Member("final").Bool(state.IsFinal);
      if (state.History is HistoryModel history)
      {
        json.Member("history").Open();
        json.Member("default").StringOrNull(history.Default);
        json.Member("kind").String(history.IsDeep ? "deep" : "shallow");
        json.Close();
      }

      if (state.InitialSubstate is string initialSubstate)
      {
        json.Member("initial").String(initialSubstate);
      }

      if (state.Invariants.Length > 0)
      {
        json.Member("invariants").OpenArray();
        foreach (InvariantModel invariant in state.Invariants)
        {
          json.Open();
          json.Member("condition");
          Behavior(json, invariant.Condition);
          json.Member("name").String(invariant.Name);
          json.Close();
        }

        json.CloseArray();
      }

      json.Member("name").String(state.Name);
      if (state.Parent is string parent)
      {
        json.Member("parent").String(parent);
      }

      if (state.Refusals.Length > 0)
      {
        json.Member("refusals").OpenArray();
        foreach (RefusalModel refusal in state.Refusals)
        {
          json.Open();
          if (refusal.ReasonFactory is ActivityModel reasonFactory)
          {
            json.Member("reasonFactory");
            Behavior(json, reasonFactory);
          }
          else
          {
            json.Member("reason").String(refusal.Reason!);
          }

          json.Member("signal").String(refusal.SignalTypeName);
          json.Close();
        }

        json.CloseArray();
      }

      if (state.RefuseOthers is ActivityModel refuseOthers)
      {
        json.Member("refuseOthers");
        Behavior(json, refuseOthers);
      }

      if (state.Parent is not null && state.RegionIndex > 0)
      {
        json.Member("region").Number(state.RegionIndex);
      }

      if (state.Regions.Length > 0)
      {
        json.Member("regions").OpenArray();
        foreach (RegionModel region in state.Regions)
        {
          json.Open();
          json.Member("initial").StringOrNull(region.Initial);
          json.Member("name").String(region.Name);
          json.Close();
        }

        json.CloseArray();
      }

      if (state.Submachine is SubmachineModel submachine)
      {
        json.Member("submachine").Open();
        json.Member("definitionHash").StringOrNull(submachine.DefinitionHash);
        json.Member("entries").OpenArray();
        foreach (EntryReferenceModel reference in submachine.Entries)
        {
          json.Open();
          json.Member("guard");
          Behavior(json, reference.Guard);
          json.Member("name").String(reference.Name);
          json.Close();
        }

        json.CloseArray();
        json.Member("type").String(submachine.TypeName);
        json.Close();
      }

      json.Close();
    }

    json.CloseArray();
    json.Member("transitions").OpenArray();
    foreach (TransitionModel transition in model.Transitions)
    {
      json.Open();
      if (transition.IsCompletion)
      {
        json.Member("completion").Bool(true);
      }

      json.Member("effect");
      Behavior(json, transition.Effect);
      json.Member("else").Bool(transition.IsElse);
      if (transition.FaultType is string faultType)
      {
        json.Member("fault").String(faultType);
      }

      json.Member("guard");
      Behavior(json, transition.Guard);
      json.Member("internal").Bool(transition.IsInternal);
      if (transition.IsLocal)
      {
        json.Member("local").Bool(true);
      }

      json.Member("signal").String(transition.TriggerId >= 0 && transition.TriggerId < triggers.Length ? triggers[transition.TriggerId].SignalTypeName : string.Empty);
      json.Member("source").String(transition.Source);
      json.Member("target").String(transition.Target);
      json.Member("targetKind").String(transition.TargetKind switch
      {
        TransitionTargetKind.Choice => "choice",
        TransitionTargetKind.Junction => "junction",
        TransitionTargetKind.History => "history",
        TransitionTargetKind.ExitPoint => "exitPoint",
        _ => "state",
      });
      if (transition.ViaExitPoint is string viaExit)
      {
        json.Member("viaExit").String(viaExit);
      }

      json.Close();
    }

    json.CloseArray();
    json.Close();
    return json.ToString();
  }

  private static void Behavior(Json json, ActivityModel? activity)
  {
    if (activity is null)
    {
      json.Null();
      return;
    }

    json.Open();
    if (activity.Form == ActivityForm.MethodGroup)
    {
      json.Member("form").String("method");
      json.Member("method").String(activity.MethodName ?? string.Empty);
    }
    else
    {
      json.Member("body").String(NormalizedBody(activity));
      json.Member("expression").Bool(activity.IsExpressionBody);
      json.Member("form").String("lambda");
      json.Member("parameters").OpenArray();
      foreach (string parameter in activity.ParameterNames)
      {
        json.String(parameter);
      }

      json.CloseArray();
    }

    json.Close();
  }

  private static string NormalizedBody(ActivityModel activity)
  {
    string body = activity.Body ?? string.Empty;
    SyntaxNode node = activity.IsExpressionBody ? SyntaxFactory.ParseExpression(body) : SyntaxFactory.ParseStatement(body);
    return string.Join(" ", node.DescendantTokens().Select(static token => token.Text));
  }

  private sealed class Json
  {
    private readonly StringBuilder Text = new();
    private bool NeedsComma;

    public Json Member(string name)
    {
      Comma();
      Quoted(name);
      Text.Append(':');
      NeedsComma = false;
      return this;
    }

    public void Open()
    {
      Comma();
      Text.Append('{');
      NeedsComma = false;
    }

    public void Close()
    {
      Text.Append('}');
      NeedsComma = true;
    }

    public void OpenArray()
    {
      Comma();
      Text.Append('[');
      NeedsComma = false;
    }

    public void CloseArray()
    {
      Text.Append(']');
      NeedsComma = true;
    }

    public void String(string value)
    {
      Comma();
      Quoted(value);
      NeedsComma = true;
    }

    public void StringOrNull(string? value)
    {
      if (value is null)
      {
        Null();
      }
      else
      {
        String(value);
      }
    }

    public void Bool(bool value)
    {
      Comma();
      Text.Append(value ? "true" : "false");
      NeedsComma = true;
    }

    public void Number(int value)
    {
      Comma();
      Text.Append(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
      NeedsComma = true;
    }

    public void Null()
    {
      Comma();
      Text.Append("null");
      NeedsComma = true;
    }

    public override string ToString() => Text.ToString();

    private void Comma()
    {
      if (NeedsComma)
      {
        Text.Append(',');
      }
    }

    private void Quoted(string value)
    {
      Text.Append('"');
      foreach (char c in value)
      {
        switch (c)
        {
          case '"':
            Text.Append("\\\"");
            break;
          case '\\':
            Text.Append("\\\\");
            break;
          default:
            if (c < ' ')
            {
              Text.Append("\\u").Append(((int)c).ToString("x4", System.Globalization.CultureInfo.InvariantCulture));
            }
            else
            {
              Text.Append(c);
            }

            break;
        }
      }

      Text.Append('"');
    }
  }
}
