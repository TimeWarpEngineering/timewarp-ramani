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

  public static string Compute(MachineModel machineModel)
  {
    byte[] utf8 = Encoding.UTF8.GetBytes(CanonicalJson(machineModel));
    using SHA256 sha256 = SHA256.Create();
    byte[] hash = sha256.ComputeHash(utf8);
    StringBuilder hexStringBuilder = new(hash.Length * 2);
    foreach (byte b in hash)
    {
      hexStringBuilder.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
    }

    return hexStringBuilder.ToString();
  }

  public static string CanonicalJson(MachineModel machineModel)
  {
    TriggerModel[] triggers = machineModel.TriggersEquatableArray.ToArray();
    Json json = new();
    json.Open();
    if (machineModel.ConnectionPointsEquatableArray.Length > 0)
    {
      json.Member("connectionPoints").OpenArray();
      foreach (ConnectionPointModel pointConnectionPointModel in machineModel.ConnectionPointsEquatableArray)
      {
        json.Open();
        json.Member("kind").String(pointConnectionPointModel.IsEntry ? "entryPoint" : "exitPoint");
        json.Member("name").String(pointConnectionPointModel.Name);
        json.Member("target").StringOrNull(pointConnectionPointModel.Target);
        json.Close();
      }

      json.CloseArray();
    }

    json.Member("contextType").String(machineModel.ContextTypeName);
    json.Member("initial").StringOrNull(machineModel.InitialState);
    json.Member("name").String(machineModel.MachineName);
    json.Member("pseudostates").OpenArray();
    foreach (PseudostateModel pseudostateModel in machineModel.PseudostatesEquatableArray)
    {
      json.Open();
      json.Member("branches").OpenArray();
      foreach (BranchModel branchModel in pseudostateModel.BranchesEquatableArray)
      {
        json.Open();
        json.Member("else").Bool(branchModel.IsElse);
        json.Member("guard");
        Behavior(json, branchModel.GuardActivityModel);
        json.Member("target").String(branchModel.Target);
        json.Close();
      }

      json.CloseArray();
      json.Member("kind").String(pseudostateModel.IsChoice ? "choice" : "junction");
      json.Member("name").String(pseudostateModel.Name);
      json.Close();
    }

    json.CloseArray();
    if (machineModel.MachineRefuseOthersActivityModel is ActivityModel machineRefuseOthersActivityModel)
    {
      json.Member("refuseOthers");
      Behavior(json, machineRefuseOthersActivityModel);
    }

    json.Member("scheme").String(Scheme);
    json.Member("stateType").String(machineModel.StateTypeName);
    json.Member("states").OpenArray();
    foreach (StateModel stateModel in machineModel.StatesEquatableArray)
    {
      json.Open();
      if (stateModel.DeferredEquatableArray.Length > 0)
      {
        json.Member("deferred").OpenArray();
        foreach (string deferred in stateModel.DeferredEquatableArray)
        {
          json.String(deferred);
        }

        json.CloseArray();
      }

      if (stateModel.DoActivityModel is DoActivityModel doActivityModel)
      {
        json.Member("do").Open();
        json.Member("activity");
        Behavior(json, doActivityModel.ActivityModel);
        json.Member("async").Bool(doActivityModel.ActivityModel.IsAsync);
        json.Member("result");
        Behavior(json, doActivityModel.ResultActivityModel);
        json.Member("resultType").StringOrNull(doActivityModel.ResultTypeName);
        json.Close();
      }

      json.Member("entry");
      Behavior(json, stateModel.EntryActivityModel);
      json.Member("exit");
      Behavior(json, stateModel.ExitActivityModel);
      json.Member("final").Bool(stateModel.IsFinal);
      if (stateModel.HistoryModel is HistoryModel historyModel)
      {
        json.Member("history").Open();
        json.Member("default").StringOrNull(historyModel.Default);
        json.Member("kind").String(historyModel.IsDeep ? "deep" : "shallow");
        json.Close();
      }

      if (stateModel.InitialSubstate is string initialSubstate)
      {
        json.Member("initial").String(initialSubstate);
      }

      if (stateModel.InvariantsEquatableArray.Length > 0)
      {
        json.Member("invariants").OpenArray();
        foreach (InvariantModel invariantModel in stateModel.InvariantsEquatableArray)
        {
          json.Open();
          json.Member("condition");
          Behavior(json, invariantModel.ConditionActivityModel);
          json.Member("name").String(invariantModel.Name);
          json.Close();
        }

        json.CloseArray();
      }

      json.Member("name").String(stateModel.Name);
      if (stateModel.Parent is string parent)
      {
        json.Member("parent").String(parent);
      }

      if (stateModel.RefusalsEquatableArray.Length > 0)
      {
        json.Member("refusals").OpenArray();
        foreach (RefusalModel refusalModel in stateModel.RefusalsEquatableArray)
        {
          json.Open();
          if (refusalModel.ReasonFactoryActivityModel is ActivityModel reasonFactoryActivityModel)
          {
            json.Member("reasonFactory");
            Behavior(json, reasonFactoryActivityModel);
          }
          else
          {
            json.Member("reason").String(refusalModel.Reason!);
          }

          json.Member("signal").String(refusalModel.SignalTypeName);
          json.Close();
        }

        json.CloseArray();
      }

      if (stateModel.RefuseOthersActivityModel is ActivityModel refuseOthersActivityModel)
      {
        json.Member("refuseOthers");
        Behavior(json, refuseOthersActivityModel);
      }

      if (stateModel.Parent is not null && stateModel.RegionIndex > 0)
      {
        json.Member("region").Number(stateModel.RegionIndex);
      }

      if (stateModel.RegionsEquatableArray.Length > 0)
      {
        json.Member("regions").OpenArray();
        foreach (RegionModel regionModel in stateModel.RegionsEquatableArray)
        {
          json.Open();
          json.Member("initial").StringOrNull(regionModel.Initial);
          json.Member("name").String(regionModel.Name);
          json.Close();
        }

        json.CloseArray();
      }

      if (stateModel.SubmachineModel is SubmachineModel submachineModel)
      {
        json.Member("submachine").Open();
        json.Member("definitionHash").StringOrNull(submachineModel.DefinitionHash);
        json.Member("entries").OpenArray();
        foreach (EntryReferenceModel referenceEntryReferenceModel in submachineModel.EntriesEquatableArray)
        {
          json.Open();
          json.Member("guard");
          Behavior(json, referenceEntryReferenceModel.GuardActivityModel);
          json.Member("name").String(referenceEntryReferenceModel.Name);
          json.Close();
        }

        json.CloseArray();
        json.Member("type").String(submachineModel.TypeName);
        json.Close();
      }

      json.Close();
    }

    json.CloseArray();
    json.Member("transitions").OpenArray();
    foreach (TransitionModel transitionModel in machineModel.TransitionsEquatableArray)
    {
      json.Open();
      if (transitionModel.IsCompletion)
      {
        json.Member("completion").Bool(true);
      }

      json.Member("effect");
      Behavior(json, transitionModel.EffectActivityModel);
      json.Member("else").Bool(transitionModel.IsElse);
      if (transitionModel.FaultType is string faultType)
      {
        json.Member("fault").String(faultType);
      }

      json.Member("guard");
      Behavior(json, transitionModel.GuardActivityModel);
      json.Member("internal").Bool(transitionModel.IsInternal);
      if (transitionModel.IsLocal)
      {
        json.Member("local").Bool(true);
      }

      json.Member("signal").String(transitionModel.TriggerId >= 0 && transitionModel.TriggerId < triggers.Length ? triggers[transitionModel.TriggerId].SignalTypeName : string.Empty);
      json.Member("source").String(transitionModel.Source);
      json.Member("target").String(transitionModel.Target);
      json.Member("targetKind").String(transitionModel.TransitionTargetKind switch
      {
        TransitionTargetKind.Choice => "choice",
        TransitionTargetKind.Junction => "junction",
        TransitionTargetKind.History => "history",
        TransitionTargetKind.ExitPoint => "exitPoint",
        _ => "state",
      });
      if (transitionModel.ViaExitPoint is string viaExit)
      {
        json.Member("viaExit").String(viaExit);
      }

      json.Close();
    }

    json.CloseArray();
    json.Close();
    return json.ToString();
  }

  private static void Behavior(Json json, ActivityModel? activityModel)
  {
    if (activityModel is null)
    {
      json.Null();
      return;
    }

    json.Open();
    if (activityModel.ActivityForm == ActivityForm.MethodGroup)
    {
      json.Member("form").String("method");
      json.Member("method").String(activityModel.MethodName ?? string.Empty);
    }
    else
    {
      json.Member("body").String(NormalizedBody(activityModel));
      json.Member("expression").Bool(activityModel.IsExpressionBody);
      json.Member("form").String("lambda");
      json.Member("parameters").OpenArray();
      foreach (string parameter in activityModel.ParameterNamesEquatableArray)
      {
        json.String(parameter);
      }

      json.CloseArray();
    }

    json.Close();
  }

  private static string NormalizedBody(ActivityModel activityModel)
  {
    string body = activityModel.Body ?? string.Empty;
    SyntaxNode syntaxNode = activityModel.IsExpressionBody ? SyntaxFactory.ParseExpression(body) : SyntaxFactory.ParseStatement(body);
    return string.Join(" ", syntaxNode.DescendantTokens().Select(static syntaxToken => syntaxToken.Text));
  }

  private sealed class Json
  {
    private readonly StringBuilder TextStringBuilder = new();
    private bool NeedsComma;

    public Json Member(string name)
    {
      Comma();
      Quoted(name);
      TextStringBuilder.Append(':');
      NeedsComma = false;
      return this;
    }

    public void Open()
    {
      Comma();
      TextStringBuilder.Append('{');
      NeedsComma = false;
    }

    public void Close()
    {
      TextStringBuilder.Append('}');
      NeedsComma = true;
    }

    public void OpenArray()
    {
      Comma();
      TextStringBuilder.Append('[');
      NeedsComma = false;
    }

    public void CloseArray()
    {
      TextStringBuilder.Append(']');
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
      TextStringBuilder.Append(value ? "true" : "false");
      NeedsComma = true;
    }

    public void Number(int value)
    {
      Comma();
      TextStringBuilder.Append(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
      NeedsComma = true;
    }

    public void Null()
    {
      Comma();
      TextStringBuilder.Append("null");
      NeedsComma = true;
    }

    public override string ToString() => TextStringBuilder.ToString();

    private void Comma()
    {
      if (NeedsComma)
      {
        TextStringBuilder.Append(',');
      }
    }

    private void Quoted(string value)
    {
      TextStringBuilder.Append('"');
      foreach (char c in value)
      {
        switch (c)
        {
          case '"':
            TextStringBuilder.Append("\\\"");
            break;
          case '\\':
            TextStringBuilder.Append("\\\\");
            break;
          default:
            if (c < ' ')
            {
              TextStringBuilder.Append("\\u").Append(((int)c).ToString("x4", System.Globalization.CultureInfo.InvariantCulture));
            }
            else
            {
              TextStringBuilder.Append(c);
            }

            break;
        }
      }

      TextStringBuilder.Append('"');
    }
  }
}
