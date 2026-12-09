#region Purpose
// Equatable models of 060-009 submachines: a submachine state's reference to its machine, its entry
// references, and a machine's own entry and exit points.
#endregion
#region Design
// UML 2.5.1 14.2.3.4.7 (submachine State), 14.2.3.5 (ConnectionPointReference), 14.2.3.7 (entryPoint,
// exitPoint).
// SubmachineModel is read by the interpreter from `.Submachine<TMachine>(id, ...)`: TypeName is the
// machine class, fully qualified with global:: (the key the generator uses to find that machine's own
// chain, MachineExtraction.TypeKey), and Entries the `.ViaEntry(...)` references in declaration order.
// The rest is filled in by RamaniGenerator.Resolve once every machine of the compilation is known:
// DefinitionHash is the submachine's hash (so the containing machine's hash changes with it),
// ExitPoints and EntryPoints the submachine's declared points, in declaration order, so the emitter can
// name every ExitedVia_ member and route an unbound one.
// ConnectionPointModel is one `.EntryPoint(name, to)` (Target set) or `.ExitPoint(name)` (Target null).
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record SubmachineModel(string TypeName, EquatableArray<EntryReferenceModel> EntriesEquatableArray, LocationInfo LocationInfo)
{
  public string? DefinitionHash { get; init; }

  public EquatableArray<string> EntryPointsEquatableArray { get; init; }

  public EquatableArray<string> ExitPointsEquatableArray { get; init; }
}

internal sealed record EntryReferenceModel(string Name, ActivityModel? GuardActivityModel, LocationInfo LocationInfo);

internal sealed record ConnectionPointModel(string Name, string? Target, LocationInfo LocationInfo)
{
  public bool IsEntry => Target is not null;
}
