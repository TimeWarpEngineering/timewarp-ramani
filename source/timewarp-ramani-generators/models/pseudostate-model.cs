#region Purpose
// Equatable model of a choice or junction pseudostate and its outgoing branches.
#endregion
#region Design
// Name is the author's `.Choice(name)` / `.Junction(name)` string. Identifier is the name turned
// into a C# identifier (letters and digits, separators dropped, next letter upper-cased:
// "pr-state" -> "PrState") for the emitted Select/guard method names. Two names with the same
// identifier, or a name with none, are SM012 (the interpreter checks).
// Branches keep declaration order; Guard is null exactly when IsElse.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record PseudostateModel
(
  string Name,
  string Identifier,
  bool IsChoice,
  EquatableArray<BranchModel> BranchesEquatableArray,
  LocationInfo LocationInfo
)
{
  public string KindName => IsChoice ? "Choice" : "Junction";
}
