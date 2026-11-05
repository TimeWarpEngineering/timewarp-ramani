#region Purpose
// The phase-0 example: a two-state on/off machine, modelled locally (no ganda reference).
#endregion
#region Design
// Shared by the builder tests (run-time model), the UML conformance tests, and the end-to-end
// generator test (this project loads TimeWarp.Ramani.Generators as an analyzer, so the real
// compiler emits PowerMachine.MachineName from the chain below).
#endregion

namespace RamaniExamples;

public enum Power
{
  Off,
  On,
  Broken,
}

public sealed record Toggle : ISignal;

public sealed record Smash : ISignal;

public sealed class Lamp
{
  public int Entries { get; set; }

  public int Exits { get; set; }
}

public sealed partial class PowerMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<Power, Lamp>("power")
      .Initial(Power.Off)
      .State(Power.Off)
        .On<Toggle>().GoTo(Power.On).Done()
        .Done()
      .State(Power.On)
        .Entry(static lamp => lamp.Entries++)
        .Exit(static lamp => lamp.Exits++)
        .On<Toggle>().GoTo(Power.Off).Done()
        .On<Smash>().GoTo(Power.Broken).Done()
        .Done()
      .Final(Power.Broken)
      .Build();
}
