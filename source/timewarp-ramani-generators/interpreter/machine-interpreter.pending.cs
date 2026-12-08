#region Purpose
// The interpreter's cursors: the pending state, region, pseudostate and transition the chain is
// building.
#endregion

#region Design
// PendingRegion:
// One `.Region(name, r =>...)` while its lambda is read.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
  private sealed class PendingState
  {
    public PendingState(string? name, string? value, LocationInfo location)
    {
      Name = name;
      Value = value;
      Location = location;
    }

    public string? Name { get; }

    public string? Value { get; }

    public LocationInfo Location { get; }

    public bool HasEntry { get; set; }

    public bool HasExit { get; set; }

    public ActivityModel? Entry { get; set; }

    public ActivityModel? Exit { get; set; }

    public List<PendingTransition> Transitions { get; } = [];

    public int Order { get; set; }

    public bool IsConfiguredByLambda { get; set; }

    public string? Parent { get; set; }

    public bool IsUnderUnreadable { get; set; }

    public int SubstateCount { get; set; }

    public string? Initial { get; set; }

    public LocationInfo? InitialLocation { get; set; }

    public HistoryModel? History { get; set; }

    public bool HasUnreadableHistory { get; set; }

    public List<(ITypeSymbol Type, LocationInfo Location)> Deferred { get; } = [];

    public List<InvariantModel> Invariants { get; } = [];

    public List<(ITypeSymbol Type, string? Reason, ActivityModel? ReasonFactory, LocationInfo Location)> Refusals { get; } = [];

    public bool HasRefuseOthers { get; set; }

    public ActivityModel? RefuseOthers { get; set; }

    public LocationInfo? RefuseOthersLocation { get; set; }

    public bool HasDoActivity { get; set; }

    public DoActivityModel? DoActivity { get; set; }

    public string? SubmachineType { get; set; }

    public List<EntryReferenceModel> Entries { get; } = [];

    public List<PendingRegion> Regions { get; } = [];

    public int RegionIndex { get; set; }

    public static PendingState Unreadable(LocationInfo location) => new(null, null, location);
  }

  private sealed class PendingRegion
  {
    public PendingRegion(string? name, int index, LocationInfo location)
    {
      Name = name;
      Index = index;
      Location = location;
    }

    public string? Name { get; }

    public int Index { get; }

    public LocationInfo Location { get; }

    public string? Initial { get; set; }

    public LocationInfo? InitialLocation { get; set; }

    public int SubstateCount { get; set; }
  }

  private sealed class PendingPseudostate
  {
    public PendingPseudostate(string? name, string identifier, bool isChoice, LocationInfo location)
    {
      Name = name;
      Identifier = identifier;
      IsChoice = isChoice;
      Location = location;
    }

    public string? Name { get; }

    public string Identifier { get; }

    public bool IsChoice { get; }

    public string KindName => IsChoice ? "Choice" : "Junction";

    public LocationInfo Location { get; }

    public bool IsReadable { get; set; } = true;

    public List<BranchModel> Branches { get; } = [];
  }

  private sealed class PendingTransition
  {
    public PendingTransition(string source, ITypeSymbol? signalType, int triggerId, LocationInfo location)
    {
      Source = source;
      SignalType = signalType;
      TriggerId = triggerId;
      Location = location;
    }

    public string Source { get; }

    public ITypeSymbol? SignalType { get; }

    public string TriggerName =>
      ViaExitPoint is string exitPoint ? $"exit point '{exitPoint}'"
      : IsCompletion ? "completion"
      : FaultType is ITypeSymbol fault ? $"fault {fault.Name}"
      : SignalType!.Name;

    public string? ViaExitPoint { get; set; }

    public bool IsCompletion { get; set; }

    public ITypeSymbol? FaultType { get; set; }

    public bool IsViolation { get; set; }

    public int TriggerId { get; }

    public LocationInfo Location { get; }

    public bool IsReadable { get; set; } = true;

    public bool HasTarget { get; set; }

    public string? Target { get; set; }

    public TransitionTargetKind TargetKind { get; set; }

    public bool IsInternal { get; set; }

    public bool IsLocal { get; set; }

    public LocationInfo? TargetLocation { get; set; }

    public bool HasGuard { get; set; }

    public ActivityModel? Guard { get; set; }

    public bool IsElse { get; set; }

    public bool HasEffect { get; set; }

    public ActivityModel? Effect { get; set; }
  }
}
