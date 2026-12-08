#region Purpose
// Equatable model of a composite state's history pseudostate: its kind and default target.
#endregion
#region Design
// UML 2.5.1 14.2.3.7. IsDeep chooses deepHistory over shallowHistory. Default is the target of the
// pseudostate's one outgoing transition (14.5.6.7 history_vertices), taken on the first history
// entry or when the remembered substate is a FinalState (14.2.3.4.5); null when the author gave none
// (SM008), in which case those cases use the region's default entry. Location is the `.History(...)`
// call, where SM007 and SM008 are reported. 060-006.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record HistoryModel(bool IsDeep, string? Default, LocationInfo LocationInfo);
