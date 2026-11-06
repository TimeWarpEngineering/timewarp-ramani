#region Purpose
// Incremental source generator for TimeWarp.Ramani state machines.
#endregion
#region Design
// Pipeline (Nuru's shape: locate, interpret, model, validate, emit):
//   1. Locate `Machine.Named<,>(...)...Build()` chains and check their placement (MachineChainLocator).
//   2. Interpret the chain into an equatable MachineModel (MachineInterpreter), so incremental
//      caching holds; read failures are SM012/SM023.
//   3. Validate the model (MachineValidator: SM001, SM002, SM004, SM010).
//   4. Emit one partial half per machine type (MachineEmitter), only when steps 2-3 found no error,
//      so the author sees the Ramani diagnostic rather than follow-on compiler errors. The emitted half
//      includes the machine's Mermaid stateDiagram-v2 constant (MermaidEmitter, 063-001).
//
// Decision (c), 060-001: Ramani has its own generator and copies Nuru's patterns (syntax-provider
// locator, equatable models, emitter classes, in-process driver tests) rather than sharing a
// package with Nuru. The two DSLs share no model types; the only cheap shared piece in the code is
// EquatableArray, about 40 lines, which does not justify a cross-repo package and its release
// coupling. Revisit if a third TimeWarp generator needs the same interpreter scaffolding.
//
// One chain per type (decision (b)). Chains are ordered by file path and position; the first chain
// in a type generates and every later chain in the same type gets SM022.
//
// Submachines (060-009). A submachine is another chain of the same compilation, found by its type key
// (the class that holds it, fully qualified). Steps 1-3 run per chain; then ResolveSubmachines runs
// over all of them, because the checks and the emitted code of a containing machine depend on its
// submachines: SM017 (unknown entry or exit point, or no chain for the type), SM018 (unbound exit
// point), SM021 (recursion), SM023 (context type differs), SM025 (feature outside 060-009's scope).
// It marks each used machine IsSubmachine (it gets the submachine protocol) and copies into each
// submachine state the submachine's entry and exit points and its definition hash, submachines
// first, so a containing machine's hash changes when its submachine's definition does.
//
// A containing machine is not emitted when one of its submachines (directly or through others) has an
// error: its generated code calls the submachine protocol (EnterVia_, DispatchAsSubmachine, ...), which
// is only generated for an error-free submachine. It gets SM022 naming the failing submachine, so the
// author sees the Ramani diagnostic on the child rather than CS0426/CS1061 in generated code (review
// round 1, M1). A chain whose read failed (no model) counts as a failing submachine, not as SM017's
// "no chain".
//
// Deep history over a submachine state is SM025 (review round 1, M2): the history slot remembers the
// containing machine's leaf only, so restoring it would enter the submachine again instead of restoring
// its configuration (14.2.3.4.5 deep history, 14.2.3.4.7). Shallow history is fine: the remembered
// direct substate gets default entry, which for a submachine state is entering the submachine.
//
// Orthogonal regions (060-010). A machine with an orthogonal state that is used as a submachine is SM026
// here (the validator reports the single-machine SM026 cases): the submachine protocol assumes one active
// leaf per machine.
#endregion

namespace TimeWarp.Ramani.Generators;

/// <summary>
/// Generates the partial machine type for each <c>Machine.Named&lt;TState, TContext&gt;(...)...Build()</c> chain.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class RamaniGenerator : IIncrementalGenerator
{
  /// <summary>
  /// Registers the locate, interpret, validate and emit pipeline.
  /// </summary>
  /// <param name="context">The generator initialization context.</param>
  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValuesProvider<MachineExtraction> machines = context.SyntaxProvider
      .CreateSyntaxProvider
      (
        predicate: static (node, cancellationToken) => MachineChainLocator.IsPotentialMatch(node, cancellationToken),
        transform: static (syntaxContext, cancellationToken) => MachineChainLocator.Extract(syntaxContext, cancellationToken)
      )
      .Where(static extraction => extraction is not null)
      .Select(static (extraction, _) => extraction!);

    IncrementalValueProvider<ImmutableArray<MachineResult>> results = machines.Collect().Select(static (extractions, _) => Resolve(extractions));

    context.RegisterSourceOutput(results, static (productionContext, machineResults) =>
    {
      foreach (MachineResult result in machineResults)
      {
        if (result.Model is MachineModel model)
        {
          productionContext.AddSource(model.HintName, MachineEmitter.Emit(model));
        }
      }
    });

    // Diagnostics are reported against the real syntax trees, so #pragma warning and .editorconfig
    // severity apply to them. Only this output depends on the compilation; the source output above
    // stays cached on the equatable results.
    context.RegisterSourceOutput(results.Combine(context.CompilationProvider), static (productionContext, input) =>
    {
      (ImmutableArray<MachineResult> machineResults, Compilation compilation) = input;
      foreach (MachineResult result in machineResults)
      {
        foreach (DiagnosticInfo diagnostic in result.Diagnostics)
        {
          productionContext.ReportDiagnostic(RamaniDiagnostics.Create(diagnostic, compilation));
        }
      }
    });
  }

  private static ImmutableArray<MachineResult> Resolve(ImmutableArray<MachineExtraction> extractions)
  {
    List<Resolved> resolved = [];
    HashSet<string> machineTypes = new(StringComparer.Ordinal);
    IEnumerable<MachineExtraction> ordered = extractions
      .OrderBy(static extraction => extraction.FilePath, StringComparer.Ordinal)
      .ThenBy(static extraction => extraction.Position);

    foreach (MachineExtraction extraction in ordered)
    {
      List<DiagnosticInfo> diagnostics = [.. extraction.Diagnostics];
      MachineModel? model = extraction.Model;
      if (extraction.TypeKey is string typeKey && model is not null && !machineTypes.Add(typeKey))
      {
        diagnostics.Clear();
        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            RamaniDiagnostics.NotGenerated,
            model.Location,
            $"'{typeKey}' already has a machine chain; put each machine in its own partial class"
          )
        );
        model = null;
      }

      if (model is not null && !HasError(diagnostics))
      {
        diagnostics.AddRange(MachineValidator.Validate(model));
      }

      resolved.Add(new Resolved(extraction.TypeKey, model, diagnostics));
    }

    ResolveSubmachines(resolved);

    ImmutableArray<MachineResult>.Builder results = ImmutableArray.CreateBuilder<MachineResult>();
    foreach (Resolved entry in resolved)
    {
      results.Add(new MachineResult(HasError(entry.Diagnostics) ? null : entry.Model, new EquatableArray<DiagnosticInfo>(entry.Diagnostics.ToImmutableArray())));
    }

    return results.ToImmutable();
  }

  // 060-009: cross-machine checks and the submachine data each containing machine needs.
  private static void ResolveSubmachines(List<Resolved> resolved)
  {
    Dictionary<string, Resolved> byType = new(StringComparer.Ordinal);
    foreach (Resolved entry in resolved)
    {
      if (entry.TypeKey is string typeKey && entry.Model is not null && !byType.ContainsKey(typeKey))
      {
        byType.Add(typeKey, entry);
      }
    }

    // A chain whose read failed has no model; a reference to it is reported by ReportFailedSubmachines.
    HashSet<string> unread = new(resolved.Where(entry => entry.TypeKey is not null && !byType.ContainsKey(entry.TypeKey)).Select(static entry => entry.TypeKey!), StringComparer.Ordinal);

    HashSet<string> used = new(StringComparer.Ordinal);
    foreach (Resolved entry in resolved)
    {
      if (entry.Model is not MachineModel model)
      {
        continue;
      }

      foreach (StateModel state in model.States)
      {
        if (state.Submachine is not SubmachineModel submachine || unread.Contains(submachine.TypeName))
        {
          continue;
        }

        if (!byType.TryGetValue(submachine.TypeName, out Resolved? child) || child.Model is not MachineModel childModel)
        {
          entry.Diagnostics.Add
          (
            DiagnosticInfo.Create
            (
              RamaniDiagnostics.UnknownConnectionPoint,
              submachine.Location,
              model.MachineName,
              $"submachine state '{state.Name}' refers to '{submachine.TypeName}', which has no Ramani machine chain in this compilation, " +
              "so it declares no entry or exit point"
            )
          );
          continue;
        }

        used.Add(submachine.TypeName);
        if (childModel.ContextTypeName != model.ContextTypeName)
        {
          entry.Diagnostics.Add
          (
            DiagnosticInfo.Create
            (
              RamaniDiagnostics.IllFormedMachine,
              submachine.Location,
              model.MachineName,
              $"the submachine '{childModel.MachineName}' of state '{state.Name}' runs over context {childModel.ContextTypeName}, not " +
              $"{model.ContextTypeName}; a submachine shares its containing machine's context object (Build throws)"
            )
          );
        }

        string[] entryPoints = childModel.ConnectionPoints.Where(static point => point.IsEntry).Select(static point => point.Name).ToArray();
        string[] exitPoints = childModel.ConnectionPoints.Where(static point => !point.IsEntry).Select(static point => point.Name).ToArray();
        foreach (EntryReferenceModel reference in submachine.Entries)
        {
          if (!entryPoints.Contains(reference.Name, StringComparer.Ordinal))
          {
            entry.Diagnostics.Add
            (
              DiagnosticInfo.Create
              (
                RamaniDiagnostics.UnknownConnectionPoint,
                reference.Location,
                model.MachineName,
                $"submachine state '{state.Name}' enters through '{reference.Name}', which is not an entry point of '{childModel.MachineName}' " +
                $"(its entry points: {List(entryPoints)})"
              )
            );
          }
        }

        HashSet<string> bound = new(StringComparer.Ordinal);
        foreach (TransitionModel binding in model.Transitions.Where(transition => transition.Source == state.Name && transition.IsViaExit))
        {
          bound.Add(binding.ViaExitPoint!);
          if (!exitPoints.Contains(binding.ViaExitPoint!, StringComparer.Ordinal))
          {
            entry.Diagnostics.Add
            (
              DiagnosticInfo.Create
              (
                RamaniDiagnostics.UnknownConnectionPoint,
                binding.Location,
                model.MachineName,
                $"submachine state '{state.Name}' binds '{binding.ViaExitPoint}', which is not an exit point of '{childModel.MachineName}' " +
                $"(its exit points: {List(exitPoints)})"
              )
            );
          }
        }

        foreach (string exitPoint in exitPoints.Where(point => !bound.Contains(point)))
        {
          entry.Diagnostics.Add
          (
            DiagnosticInfo.Create(RamaniDiagnostics.UnboundExitPoint, state.Location, model.MachineName, state.Name, exitPoint, childModel.MachineName)
          );
        }
      }
    }

    ReportRecursion(resolved, byType);
    foreach (Resolved entry in resolved)
    {
      if (entry.Model is not MachineModel model)
      {
        continue;
      }

      bool isSubmachine = entry.TypeKey is string typeKey && used.Contains(typeKey);
      if (isSubmachine != model.IsSubmachine)
      {
        entry.Model = model = model with { IsSubmachine = isSubmachine };
      }

      if (model.HasSubmachineProtocol)
      {
        string role = model.IsSubmachine ? "is used as a submachine" : "declares entry or exit points";
        ReportScope(entry, model, model.HasDeferrals, $"the machine {role} and defers signals; deferral inside a submachine is not supported yet");
        ReportScope(entry, model, model.HasInvariants, $"the machine {role} and has state invariants; invariants inside a submachine are not supported yet");
        ReportScope(entry, model, model.HasDoActivities, $"the machine {role} and has a doActivity; a doActivity inside a submachine is not supported yet");
      }

      if (model.IsSubmachine && model.HasOrthogonalStates)
      {
        // 060-010: SM026, a machine with orthogonal regions cannot be a submachine yet.
        entry.Diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            RamaniDiagnostics.OrthogonalScope,
            model.Location,
            model.MachineName,
            "the machine is used as a submachine and has an orthogonal state; a machine with orthogonal regions cannot be a submachine yet"
          )
        );
      }

      if (model.HasSubmachineStates)
      {
        ReportScope(entry, model, model.HasDeferrals, "the machine has a submachine state and defers signals; deferral beside a submachine is not supported yet");
        ReportScope(entry, model, model.HasDoActivities, "the machine has a submachine state and a doActivity; a doActivity beside a submachine is not supported yet");
        ReportDeepHistory(entry, model);
      }
    }

    ReportFailedSubmachines(resolved, unread);

    // Submachines first: a containing machine copies its submachine's points and definition hash.
    HashSet<Resolved> done = [];
    foreach (Resolved entry in resolved)
    {
      Complete(entry, byType, done, []);
    }
  }

  private static void ReportScope(Resolved entry, MachineModel model, bool condition, string message)
  {
    if (condition)
    {
      entry.Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.SubmachineScope, model.Location, model.MachineName, message));
    }
  }

  // SM025: deep history of a composite that can remember a submachine state (review round 1, M2).
  private static void ReportDeepHistory(Resolved entry, MachineModel model)
  {
    Dictionary<string, StateModel> byName = new(StringComparer.Ordinal);
    foreach (StateModel state in model.States)
    {
      byName[state.Name] = state;
    }

    foreach (StateModel composite in model.States)
    {
      if (composite.History is not HistoryModel { IsDeep: true } history)
      {
        continue;
      }

      string[] remembered = model.States
        .Where(state => state.Submachine is not null && IsBelow(state, composite.Name, byName))
        .Select(static state => state.Name)
        .ToArray();
      if (remembered.Length == 0)
      {
        continue;
      }

      entry.Diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.SubmachineScope,
          history.Location,
          model.MachineName,
          $"the deep history of '{composite.Name}' can remember the submachine state {string.Join(", ", remembered.Select(static name => $"'{name}'"))}; " +
          "restoring the submachine's configuration from deep history is not supported yet (UML 2.5.1 14.2.3.4.5, 14.2.3.4.7). Use HistoryKind.Shallow, " +
          "which enters the submachine by default entry"
        )
      );
    }
  }

  private static bool IsBelow(StateModel state, string composite, Dictionary<string, StateModel> byName)
  {
    string? parent = state.Parent;
    HashSet<string> seen = new(StringComparer.Ordinal);
    while (parent is not null && seen.Add(parent))
    {
      if (parent == composite)
      {
        return true;
      }

      parent = byName.TryGetValue(parent, out StateModel? next) ? next.Parent : null;
    }

    return false;
  }

  // SM022 on a containing machine whose submachine, directly or through others, has an error or could
  // not be read (review round 1, M1). Its generated code would call submachine members that were not
  // generated, so it is not emitted. Repeated until nothing changes, so the failure climbs every level.
  private static void ReportFailedSubmachines(List<Resolved> resolved, HashSet<string> unread)
  {
    HashSet<string> failed = new(unread, StringComparer.Ordinal);
    foreach (Resolved entry in resolved)
    {
      // A model-less entry is in `unread` only when no other chain generates its type (a second chain
      // of one type, SM022, leaves the first one standing).
      if (entry.TypeKey is string typeKey && entry.Model is not null && HasError(entry.Diagnostics))
      {
        failed.Add(typeKey);
      }
    }

    bool changed = true;
    while (changed)
    {
      changed = false;
      foreach (Resolved entry in resolved)
      {
        if (entry.Model is not MachineModel model || HasError(entry.Diagnostics))
        {
          continue;
        }

        foreach (StateModel state in model.States)
        {
          if (state.Submachine is SubmachineModel submachine && failed.Contains(submachine.TypeName))
          {
            entry.Diagnostics.Add
            (
              DiagnosticInfo.Create
              (
                RamaniDiagnostics.NotGenerated,
                submachine.Location,
                $"the submachine '{submachine.TypeName}' of state '{state.Name}' in machine '{model.MachineName}' has errors and is not generated; " +
                "fix its diagnostics first"
              )
            );
            entry.Model = null;
            if (entry.TypeKey is string typeKey)
            {
              failed.Add(typeKey);
            }

            changed = true;
            break;
          }
        }
      }
    }
  }

  // SM021: a cycle in the "has a submachine state of type" graph. Reported once per submachine state on a cycle.
  private static void ReportRecursion(List<Resolved> resolved, Dictionary<string, Resolved> byType)
  {
    foreach (Resolved entry in resolved)
    {
      if (entry.Model is not MachineModel model || entry.TypeKey is not string start)
      {
        continue;
      }

      foreach (StateModel state in model.States.Where(static state => state.Submachine is not null))
      {
        if (PathBack(state.Submachine!.TypeName, start, byType, [start]) is List<string> path)
        {
          string chain = string.Join(" -> ", path.Select(type => byType.TryGetValue(type, out Resolved? on) ? on.Model!.MachineName : type));
          entry.Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.SubmachineRecursion, state.Submachine.Location, model.MachineName, state.Name, chain));
        }
      }
    }
  }

  // The machine types from `from` back to `start` through submachine states, or null when there is no path.
  private static List<string>? PathBack(string from, string start, Dictionary<string, Resolved> byType, List<string> path)
  {
    if (from == start)
    {
      return [.. path, from];
    }

    if (path.Contains(from, StringComparer.Ordinal) || !byType.TryGetValue(from, out Resolved? next) || next.Model is not MachineModel model)
    {
      return null;
    }

    path.Add(from);
    foreach (StateModel state in model.States.Where(static state => state.Submachine is not null))
    {
      if (PathBack(state.Submachine!.TypeName, start, byType, path) is List<string> found)
      {
        return found;
      }
    }

    path.RemoveAt(path.Count - 1);
    return null;
  }

  private static void Complete(Resolved entry, Dictionary<string, Resolved> byType, HashSet<Resolved> done, HashSet<Resolved> visiting)
  {
    if (entry.Model is not MachineModel model || done.Contains(entry) || !visiting.Add(entry))
    {
      return;
    }

    if (model.HasSubmachineStates)
    {
      ImmutableArray<StateModel>.Builder states = ImmutableArray.CreateBuilder<StateModel>();
      foreach (StateModel state in model.States)
      {
        if (state.Submachine is SubmachineModel submachine && byType.TryGetValue(submachine.TypeName, out Resolved? child) && child.Model is not null)
        {
          Complete(child, byType, done, visiting);
          MachineModel childModel = child.Model!;
          states.Add
          (
            state with
            {
              Submachine = submachine with
              {
                DefinitionHash = visiting.Contains(child) ? null : MachineDefinitionHash.Compute(childModel),
                EntryPoints = new EquatableArray<string>(childModel.ConnectionPoints.Where(static point => point.IsEntry).Select(static point => point.Name).ToImmutableArray()),
                ExitPoints = new EquatableArray<string>(childModel.ConnectionPoints.Where(static point => !point.IsEntry).Select(static point => point.Name).ToImmutableArray()),
              },
            }
          );
        }
        else
        {
          states.Add(state);
        }
      }

      entry.Model = model with { States = new EquatableArray<StateModel>(states.ToImmutable()) };
    }

    visiting.Remove(entry);
    done.Add(entry);
  }

  private static string List(string[] names) => names.Length == 0 ? "none" : string.Join(", ", names);

  private static bool HasError(List<DiagnosticInfo> diagnostics) =>
    diagnostics.Any(static diagnostic => RamaniDiagnostics.SeverityOf(diagnostic) == DiagnosticSeverity.Error);

  private sealed record MachineResult(MachineModel? Model, EquatableArray<DiagnosticInfo> Diagnostics);

  private sealed class Resolved(string? typeKey, MachineModel? model, List<DiagnosticInfo> diagnostics)
  {
    public string? TypeKey { get; } = typeKey;

    public MachineModel? Model { get; set; } = model;

    public List<DiagnosticInfo> Diagnostics { get; } = diagnostics;
  }
}
