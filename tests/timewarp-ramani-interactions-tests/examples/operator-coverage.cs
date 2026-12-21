#region Purpose
// One interaction that names every sequence operator the diagram page has to draw.
#endregion
#region Design
// The mermaid fixture and the Pele snapshot both call Definition, so the page cannot drift from
// either check. The body is the operator example that used to live inline in the mermaid test.
//
// Definition:
// The coverage interaction: create, callbacks, combined fragments, ends, a gate, delete, and a
// ref.
#endregion

using TimeWarp.Ramani.Interactions;
using TimeWarp.Ramani.Interactions.Uml;

namespace TimeWarp.Ramani.Interactions.Examples;

public static class OperatorCoverage
{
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
      .Opt("extra", "needsWork", static extraOperandBuilder => extraOperandBuilder.Signal("go", "service", "child"))
      .Loop("retry", 0, 2, "failed", static retryOperandBuilder => retryOperandBuilder.Call("again", "user", "service"))
      .Par("sides", static sidesFragmentBuilder => sidesFragmentBuilder
        .Operand("left", "one", static leftOperandBuilder => leftOperandBuilder.Signal("left", "service", "user"))
        .Operand("right", "two", static rightOperandBuilder => rightOperandBuilder.Signal("right", "service", "child")))
      .Alt("route", static routeFragmentBuilder => routeFragmentBuilder
        .Operand("yes", "ok", static yesOperandBuilder => yesOperandBuilder.Signal("goYes", "user", "service"))
        .Else("other", static otherOperandBuilder => otherOperandBuilder.Signal("goNo", "user", "child")))
      .Break("stop", "halted", static stopOperandBuilder => stopOperandBuilder.Signal("halt", "service", "user"))
      .Critical("region", static regionFragmentBuilder => regionFragmentBuilder
        .Operand("hold", "locked", static holdOperandBuilder => holdOperandBuilder.Call("update", "service", "child"))
        .Operand("timeout", "expired", static timeoutOperandBuilder => timeoutOperandBuilder.Signal("giveUp", "service", "user")))
      .Fragment(InteractionOperator.Neg, "forbidden", static forbiddenFragmentBuilder => forbiddenFragmentBuilder
        .Operand("no", "never", static noOperandBuilder => noOperandBuilder
          .Signal("bad", "user", "service")
          .Signal("worse", "service", "child")))
      .Lost("vanish", "user")
      .Found("appear", "service")
      .Gate("outside", "vanish")
      .Delete("drop", "service", "child")
      .Use("step", "Check", "child", "user", "service")
      .Also("Check", static checkInteractionBuilder => checkInteractionBuilder.Lifeline("user").Lifeline("service").Signal("ping", "user", "service"))
      .Build();
}
