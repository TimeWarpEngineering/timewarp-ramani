#region Purpose
// Equatable model of one outgoing transition of a choice or junction: a guard and a target state.
#endregion
#region Design
// Guard is null exactly when IsElse (the predefined else guard, UML 2.5.1 14.2.3.7). Location is the
// `.When(...)` or `.Else(...)` call on the pseudostate builder.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record BranchModel(ActivityModel? GuardActivityModel, bool IsElse, string Target, LocationInfo LocationInfo);
