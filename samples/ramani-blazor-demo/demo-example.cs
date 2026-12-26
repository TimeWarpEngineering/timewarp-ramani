#region Purpose
// Pair a list label with the builder the stage invokes on first selection.
#endregion

namespace RamaniBlazorDemo;

public sealed record DemoExample<TDefinition>(string Name, Func<TDefinition> Build);
