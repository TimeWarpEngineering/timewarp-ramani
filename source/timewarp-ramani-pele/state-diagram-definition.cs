#region Purpose
// Carry the machine name, escaped Pele title and statement factory emitted by the generator.
#endregion

namespace TimeWarp.Ramani.Pele;

public sealed record StateDiagramDefinition(string Name, string Title, Func<StateDb, List<Stmt>> CreateStatements);
