#region Purpose
// Equatable model of one State or FinalState, with its place in the state hierarchy.
#endregion
#region Design
// Name is the enum member name (every state id is an enum member, parent draft rule). Value is the
// member's constant value as text, so two members with the same value (enum aliases) are caught as a
// duplicate state instead of emitting duplicate case labels. A FinalState never has Entry or Exit
// (14.5.2.5 no_entry_behavior, no_exit_behavior; the builder surface cannot declare them).
//
// Hierarchy, init-only so a flat machine's model reads as before:
//   Parent           the composite state whose region owns this state; null in the top region.
//   IsComposite      the state's region has at least one substate (14.2.3.4.1).
//   InitialSubstate  the target of that region's initial pseudostate; null when the region has none
//                    (SM004) or the state is simple.
//   History          the region's history pseudostate (`.History(kind, @default)`), or null.
// 060-009: Submachine is the `.Submachine<T>(...)` reference (null for any other state), and
// IsSubmachineState is derived from it.
// 060-010, init-only so earlier models read as before:
//   Regions      the state's named regions (`.Region(name, r => ...)`), in declaration order; empty for
//                a simple state and for a composite that uses its implicit region. A state with one
//                named region also sets InitialSubstate to that region's initial, so the 060-006 code
//                paths treat it as an ordinary composite.
//   RegionIndex  the index of the parent's region that owns this state (0 for the implicit region and
//                for the top region).
//   IsOrthogonal two or more regions (14.2.3.4.1).
// 060-007, init-only and empty by default so earlier models read as before:
//   Deferred    the fully qualified signal types of `.Defer<T>()`, in declaration order.
//   Invariants  the `.Invariant(condition, name)` constraints, in declaration order.
// 060-008, init-only and null by default:
//   DoActivity  the `.Do(...)` doActivity (14.2.3.4.3), or null.
// Task 008, init-only and empty or null by default so earlier models read as before:
//   Refusals      the `.Refuse<T>(reason)` rows, constant or context factory, in declaration order.
//   RefuseOthers  the `.RefuseOthers(reason)` reason factory, or null.
//
// RegionInitials:
// The initial target of each region, in region order: the named regions' initials, or the implicit
// region's InitialSubstate.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record StateModel
(
  string Name,
  string Value,
  bool IsFinal,
  ActivityModel? EntryActivityModel,
  ActivityModel? ExitActivityModel,
  LocationInfo LocationInfo
)
{
  public string? Parent { get; init; }

  public bool IsComposite { get; init; }

  public string? InitialSubstate { get; init; }

  public HistoryModel? HistoryModel { get; init; }

  public EquatableArray<string> DeferredEquatableArray { get; init; }

  public EquatableArray<InvariantModel> InvariantsEquatableArray { get; init; }

  public EquatableArray<RefusalModel> RefusalsEquatableArray { get; init; }

  public ActivityModel? RefuseOthersActivityModel { get; init; }

  public bool HasRefusals => RefusalsEquatableArray.Length > 0 || RefuseOthersActivityModel is not null;

  public DoActivityModel? DoActivityModel { get; init; }

  public SubmachineModel? SubmachineModel { get; init; }

  public bool IsSubmachineState => SubmachineModel is not null;

  public EquatableArray<RegionModel> RegionsEquatableArray { get; init; }

  public int RegionIndex { get; init; }

  public bool IsOrthogonal => RegionsEquatableArray.Length > 1;

  public string?[] RegionInitials() =>
    RegionsEquatableArray.Length > 0 ? RegionsEquatableArray.Select(static regionModel => regionModel.Initial).ToArray() : IsComposite ? [InitialSubstate] : [];

  public int RegionCount => RegionsEquatableArray.Length > 0 ? RegionsEquatableArray.Length : IsComposite ? 1 : 0;

  public string RegionName(int index) => RegionsEquatableArray.Length > 0 ? RegionsEquatableArray[index].Name : Name;
}
