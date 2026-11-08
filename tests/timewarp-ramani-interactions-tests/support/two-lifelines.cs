#region Purpose
// A two-lifeline interaction the conformance fixtures start from.
#endregion

using TimeWarp.Ramani.Interactions;

namespace TimeWarp.Ramani.Interactions.Tests;

internal static class TwoLifelines
{
  internal static InteractionBuilder Start(string name = "sample") =>
    Interaction.Named(name).Lifeline("a").Lifeline("b");
}
