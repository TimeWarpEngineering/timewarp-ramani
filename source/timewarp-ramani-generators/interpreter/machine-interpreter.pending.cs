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
    public PendingState(string? name, string? value, LocationInfo locationInfo)
    {
      Name = name;
      Value = value;
      LocationInfo = locationInfo;
    }

    public string? Name { get; }

    public string? Value { get; }

    public LocationInfo LocationInfo { get; }

    public bool HasEntry { get; set; }

    public bool HasExit { get; set; }

    public ActivityModel? EntryActivityModel { get; set; }

    public ActivityModel? ExitActivityModel { get; set; }

    public List<PendingTransition> Transitions { get; } = [];

    public int Order { get; set; }

    public bool IsConfiguredByLambda { get; set; }

    public string? Parent { get; set; }

    public bool IsUnderUnreadable { get; set; }

    public int SubstateCount { get; set; }

    public string? Initial { get; set; }

    public LocationInfo? InitialLocationInfo { get; set; }

    public HistoryModel? HistoryModel { get; set; }

    public bool HasUnreadableHistory { get; set; }

    public List<(ITypeSymbol Type, LocationInfo Location)> Deferred { get; } = [];

    public List<InvariantModel> Invariants { get; } = [];

    public List<(ITypeSymbol Type, string? Reason, ActivityModel? ReasonFactory, LocationInfo Location)> Refusals { get; } = [];

    public bool HasRefuseOthers { get; set; }

    public ActivityModel? RefuseOthersActivityModel { get; set; }

    public LocationInfo? RefuseOthersLocationInfo { get; set; }

    public bool HasDoActivity { get; set; }

    public DoActivityModel? DoActivityModel { get; set; }

    public string? SubmachineType { get; set; }

    public List<EntryReferenceModel> Entries { get; } = [];

    public List<PendingRegion> Regions { get; } = [];

    public int RegionIndex { get; set; }

    public static PendingState Unreadable(LocationInfo locationInfo) => new(null, null, locationInfo);
  }

  private sealed class PendingRegion
  {
    public PendingRegion(string? name, int index, LocationInfo locationInfo)
    {
      Name = name;
      Index = index;
      LocationInfo = locationInfo;
    }

    public string? Name { get; }

    public int Index { get; }

    public LocationInfo LocationInfo { get; }

    public string? Initial { get; set; }

    public LocationInfo? InitialLocationInfo { get; set; }

    public int SubstateCount { get; set; }
  }

  private sealed class PendingPseudostate
  {
    public PendingPseudostate(string? name, string identifier, bool isChoice, LocationInfo locationInfo)
    {
      Name = name;
      Identifier = identifier;
      IsChoice = isChoice;
      LocationInfo = locationInfo;
    }

    public string? Name { get; }

    public string Identifier { get; }

    public bool IsChoice { get; }

    public string KindName => IsChoice ? "Choice" : "Junction";

    public LocationInfo LocationInfo { get; }

    public bool IsReadable { get; set; } = true;

    public List<BranchModel> Branches { get; } = [];
  }

  private sealed class PendingTransition
  {
    public PendingTransition(string source, ITypeSymbol? signalTypeSymbol, int triggerId, LocationInfo locationInfo)
    {
      Source = source;
      SignalTypeSymbol = signalTypeSymbol;
      TriggerId = triggerId;
      LocationInfo = locationInfo;
    }

    public string Source { get; }

    public ITypeSymbol? SignalTypeSymbol { get; }

    public string TriggerName =>
      ViaExitPoint is string exitPoint ? $"exit point '{exitPoint}'"
      : IsCompletion ? "completion"
      : FaultTypeSymbol is ITypeSymbol faultTypeSymbol ? $"fault {faultTypeSymbol.Name}"
      : SignalTypeSymbol!.Name;

    public string? ViaExitPoint { get; set; }

    public bool IsCompletion { get; set; }

    public ITypeSymbol? FaultTypeSymbol { get; set; }

    public bool IsViolation { get; set; }

    public int TriggerId { get; }

    public LocationInfo LocationInfo { get; }

    public bool IsReadable { get; set; } = true;

    public bool HasTarget { get; set; }

    public string? Target { get; set; }

    public TransitionTargetKind TransitionTargetKind { get; set; }

    public bool IsInternal { get; set; }

    public bool IsLocal { get; set; }

    public LocationInfo? TargetLocationInfo { get; set; }

    public bool HasGuard { get; set; }

    public ActivityModel? GuardActivityModel { get; set; }

    public bool IsElse { get; set; }

    public bool HasEffect { get; set; }

    public ActivityModel? EffectActivityModel { get; set; }
  }
}
