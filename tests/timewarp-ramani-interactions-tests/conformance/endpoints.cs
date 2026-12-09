#region Purpose
// Failing input for a message end that is not a lifeline of this interaction (IN001).
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Conformance")]
public class Endpoints_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Endpoints_Given_>();

  public static async Task UnknownReceiver_Should_FailIn001()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start().Call("m", "a", "missing").Build()
    );

    invalidOperationException.Message.ShouldContain("IN001");
    invalidOperationException.Message.ShouldContain("missing");
    await Task.CompletedTask;
  }
}
