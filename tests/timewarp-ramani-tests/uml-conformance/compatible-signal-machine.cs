#region Purpose
// A flat machine whose triggers are two unrelated signal interfaces, for the UML 2.5.1 14.2.3.9.2
// compatible-type conformance test (uml-conformance/event-processing.cs).
#endregion
#region Design
// BothSignals implements IFirstSignal and ISecondSignal. IFirstSignal is listed first (state A),
// ISecondSignal second (state B), and B is initial. The signal must fire B's ISecondSignal
// transition even though its first matching listed type, IFirstSignal, has no row in B: dispatch
// tries every listed type the signal matches (review 060-002 M1). Each interface is handled in a
// different state, so there is no SM003 conflict.
#endregion

namespace RamaniExamples;

public enum Pairing
{
  A,
  B,
  End,
}

public interface IFirstSignal : ISignal
{
}

public interface ISecondSignal : ISignal
{
}

public sealed record BothSignals : IFirstSignal, ISecondSignal;

public sealed class PairingLog
{
  public List<string> Entries { get; } = [];
}

public sealed partial class CompatibleSignalMachine
{
  public List<string> Unhandled { get; } = [];

  public static StateMachineDefinition Definition() =>
    Machine.Named<Pairing, PairingLog>("compatible-signal")
      .Initial(Pairing.B)
      .State(Pairing.A)
        .Entry(static pairingLog => pairingLog.Entries.Add("enter A"))
        .On<IFirstSignal>().GoTo(Pairing.End).Done()
        .Done()
      .State(Pairing.B)
        .Entry(static pairingLog => pairingLog.Entries.Add("enter B"))
        .On<ISecondSignal>().GoTo(Pairing.A).Done()
        .Done()
      .Final(Pairing.End)
      .Build();

  partial void OnUnhandled(ISignal signal, Pairing pairing) => Unhandled.Add($"{signal.GetType().Name} in {pairing}");
}
