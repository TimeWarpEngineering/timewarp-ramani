#region Purpose
// Entry point of the Ramani fluent DSL: `Machine.Named<TState, TContext>(name)`.
#endregion
#region Design
// Decision (a), 060-001: the fluent chain is the only front end. Attributes on a partial class
// and a text DSL in AdditionalFiles were rejected for now: each is a second interpreter to keep
// in step with the first, and Nuru shows the fluent chain alone covers the authoring need.
// A later child may add one; it records why.
//
// TState must be an enum: every state id is an enum member, never a string (parent draft rule).
// TContext is the type that entry, exit and effect behaviors, and guards, receive. Who owns
// it and where impure facts go is decided in StateMachineBuilder's Design region.
//
// The same chain runs twice, by design. At run time the builders produce a
// StateMachineDefinition (the UML model as objects, for tests, hashing and inspection). At
// compile time TimeWarp.Ramani.Generators reads the chain's syntax and emits dispatch code into
// the partial class that contains it (see the generator's machine-chain-locator.cs).
//
// Named:
// Starts a state machine definition with the given name.
#endregion

namespace TimeWarp.Ramani;

public static class Machine
{
  public static StateMachineBuilder<TState, TContext> Named<TState, TContext>(string name)
    where TState : struct, Enum
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return new StateMachineBuilder<TState, TContext>(name);
  }
}
