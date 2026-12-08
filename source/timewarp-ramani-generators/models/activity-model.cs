#region Purpose
// Equatable model of one behavior (UML Activity/Behavior): an entry, exit or effect action.
#endregion
#region Design
// The draft's ActivityModel: "Method symbol (Body), Language is always C#". A behavior is written in
// the chain in one of two forms, and the emitter handles each without reflection:
//   - MethodGroup: a static method, `.Entry(Actions.WriteColumn)`. MethodName is the fully
//     qualified `global::Ns.Type.Method`; the emitter calls it directly.
//   - Lambda: a non-capturing, non-async lambda, `.Entry(ctx => ctx.WriteColumn())`. The emitter
//     copies its parameter names and body text into a private static method of the machine class
//     (Nuru does the same with handler lambda bodies). The author file's using directives are copied
//     into the generated file so names in the body resolve the same way.
// Anything else (a delegate variable, a capturing lambda, an instance method) is SM012: the
// generator cannot turn it into a static call. Only a doActivity may be an async lambda.
// Guards use the same record: a guard is a Boolean behavior with the same two forms
// (SM013 instead of SM012 when it is neither). IsConstantTrue recognizes the one guard the
// generator can prove always holds, an expression lambda whose body is the literal `true`; SM003
// and SM006 treat it as unguarded and exhaustive (on a choice or junction branch, exhaustive only
// when it is the sole non-else branch; beside another it is SM003).
// 060-008: IsAsync marks an `async` lambda, which only a doActivity may be; the emitter keeps the
// `async` modifier on the copied method. Init-only and false by default, so earlier models are equal.
#endregion

namespace TimeWarp.Ramani.Generators;

internal enum ActivityForm
{
  MethodGroup,
  Lambda,
}

internal sealed record ActivityModel
(
  ActivityForm ActivityForm,
  string? MethodName,
  EquatableArray<string> ParameterNamesEquatableArray,
  string? Body,
  bool IsExpressionBody
)
{
  public bool IsAsync { get; init; }

  public bool IsConstantTrue => ActivityForm == ActivityForm.Lambda && IsExpressionBody && Body == "true";

  public string Display => ActivityForm == ActivityForm.MethodGroup ? MethodName! : Body!;
}
