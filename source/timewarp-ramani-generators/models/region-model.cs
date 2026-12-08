#region Purpose
// Equatable model of one named region of a state (`.Region(name, r =>...)`).
#endregion
#region Design
// UML 2.5.1 14.2.3.2: a Region owns its vertices and has its own initial pseudostate. Name is the
// region's name as written; Initial is the target of its initial pseudostate, null when the region has
// none (SM004); Location is the `.Region(...)` call, where region diagnostics are reported. The states
// of a region are not listed here: each StateModel names its Parent and its RegionIndex, the position
// of this region in the parent's Regions, so the hierarchy stays a parent table.
// A state that uses its implicit region has no RegionModel: its InitialSubstate is that
// region's initial, so a machine without named regions reads, emits and hashes as before.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record RegionModel(string Name, string? Initial, LocationInfo LocationInfo);
