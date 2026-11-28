#region Purpose
// One interaction that names every sequence operator the diagram page has to draw.
#endregion
#region Design
// The mermaid fixture and the Pele snapshot both call Definition, so the page cannot drift from
// either check. The body is the operator example that used to live inline in the mermaid test.
#endregion

using TimeWarp.Ramani.Interactions;
using TimeWarp.Ramani.Interactions.Uml;

namespace TimeWarp.Ramani.Interactions.Examples;

/// <summary>
/// The operator-coverage interaction used to prove sequence drawing.
/// </summary>
public static class OperatorCoverage
{
  /// <summary>
  /// The coverage interaction: create, callbacks, combined fragments, ends, a gate, delete, and a ref.
  /// </summary>
  /// <returns>The built definition.</returns>
  public static InteractionDefinition Definition() =>
    Interaction.Named("Coverage")
      .Actor("user")
      .Participant("service")
      .Participant("child")
      .Create("birth", "service", "child")
      .Call("start", "user", "service")
      .Reply("started", "service", "user", "start")
      .Call("c1", "user", "service")
      .Call("c2", "service", "child")
      .Call("c3", "child", "service")
      .Reply("r3", "service", "child", "c3")
      .Reply("r2", "child", "service", "c2")
      .Reply("r1", "service", "user", "c1")
      .Opt("extra", "needsWork", static extra => extra.Signal("go", "service", "child"))
      .Loop("retry", 0, 2, "failed", static retry => retry.Call("again", "user", "service"))
      .Par("sides", static sides => sides
        .Operand("left", "one", static left => left.Signal("left", "service", "user"))
        .Operand("right", "two", static right => right.Signal("right", "service", "child")))
      .Alt("route", static route => route
        .Operand("yes", "ok", static yes => yes.Signal("goYes", "user", "service"))
        .Else("other", static other => other.Signal("goNo", "user", "child")))
      .Break("stop", "halted", static stop => stop.Signal("halt", "service", "user"))
      .Critical("region", static region => region
        .Operand("hold", "locked", static hold => hold.Call("update", "service", "child"))
        .Operand("timeout", "expired", static timeout => timeout.Signal("giveUp", "service", "user")))
      .Fragment(InteractionOperator.Neg, "forbidden", static forbidden => forbidden
        .Operand("no", "never", static no => no
          .Signal("bad", "user", "service")
          .Signal("worse", "service", "child")))
      .Lost("vanish", "user")
      .Found("appear", "service")
      .Gate("outside", "vanish")
      .Delete("drop", "service", "child")
      .Use("step", "Check", "child", "user", "service")
      .Also("Check", static check => check.Lifeline("user").Lifeline("service").Signal("ping", "user", "service"))
      .Build();
}
