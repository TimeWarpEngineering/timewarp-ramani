#region Purpose
// What a machine needs to resume: the definition it ran under and its active configuration.
#endregion
#region Design
// A snapshot pairs the configuration with the definition hash it was taken under, so Restore can
// refuse a configuration from another definition (060-005). The context object is not part of it:
// the host rebuilds the context from its own stores (ganda re-reads board, claim ref and GitHub on
// every call), and binds it on Restore as it does on Start. A machine whose context cannot be
// rebuilt needs a context snapshot here; no machine needs one yet.
// 060-007: Deferred is the deferred queue, oldest first. A machine that defers nothing refuses a
// snapshot with any deferred signal; one that does refuses a signal no state can defer, or more than
// MachineLimits.DeferredQueueCapacity. Restore holds them deferred and releases them to the front of
// the pool at the next Send, because the step that stored them may have changed the configuration
// after the row was written (the release follows the report).
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// A stored machine state: the definition hash and the active configuration taken under it.
/// </summary>
/// <param name="DefinitionHash">The lowercase hex SHA-256 of the machine definition the configuration was taken under.</param>
/// <param name="Configuration">The active state configuration.</param>
public sealed record MachineSnapshot(string DefinitionHash, MachineConfiguration Configuration)
{
  /// <summary>
  /// Gets the deferred queue, oldest first (060-007). Empty by default.
  /// </summary>
  public IReadOnlyList<ISignal> Deferred { get; init; } = Array.Empty<ISignal>();
}
