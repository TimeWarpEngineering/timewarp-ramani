#region Purpose
// Failing input for a message to a lifeline after its destruction (IN003).
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Conformance")]
public class Destruction_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Destruction_Given_>();

  public static async Task MessageAfterDelete_Should_FailIn003()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Delete("drop", "a", "b")
        .Call("late", "a", "b")
        .Build()
    );

    exception.Message.ShouldContain("IN003");
    exception.Message.ShouldContain("b");
    exception.Message.ShouldContain("late");
    await Task.CompletedTask;
  }
}
