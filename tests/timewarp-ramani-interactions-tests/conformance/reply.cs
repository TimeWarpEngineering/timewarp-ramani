#region Purpose
// Failing input for a reply that does not pair with an earlier synchronous call (IN002).
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Conformance")]
public class Reply_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Reply_Given_>();

  public static async Task ReplyToASignal_Should_FailIn002()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Signal("ping", "a", "b")
        .Reply("pong", "b", "a", "ping")
        .Build()
    );

    invalidOperationException.Message.ShouldContain("IN002");
    invalidOperationException.Message.ShouldContain("pong");
    await Task.CompletedTask;
  }

  public static async Task ReplyOnDifferentLifelines_Should_FailIn002()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => Interaction.Named("sample")
        .Lifeline("a")
        .Lifeline("b")
        .Lifeline("c")
        .Call("ask", "a", "b")
        .Reply("pong", "c", "a", "ask")
        .Build()
    );

    invalidOperationException.Message.ShouldContain("IN002");
    invalidOperationException.Message.ShouldContain("ask");
    await Task.CompletedTask;
  }
}
