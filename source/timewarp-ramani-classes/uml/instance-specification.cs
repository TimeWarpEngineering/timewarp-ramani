#region Purpose
// One instance in an object model (UML 2.5.1 InstanceSpecification, clause 9.8).
#endregion
#region Design
// ClassName comes from the generated record's IModelRecord.ClassName, so it always names a type the
// generator emitted. The two delegates are captured from that record's static members when the
// instance is declared. They are how the runtime builds and checks a record it cannot name.
//
// Name:
// Gets the instance name, unique in the object model.
//
// ClassName:
// Gets the model class the instance claims to be (UML classifier).
//
// Slots:
// Gets the slots, in the order written.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class InstanceSpecification
{
  internal InstanceSpecification
  (
    string name,
    string className,
    IReadOnlyList<Slot> slots,
    Func<InstanceReader, object> materialize,
    Func<object, IReadOnlyList<InvariantViolation>> violations
  )
  {
    Name = name;
    ClassName = className;
    Slots = slots;
    MaterializeRecord = materialize;
    EvaluateViolations = violations;
  }

  public string Name { get; }

  public string ClassName { get; }

  public IReadOnlyList<Slot> Slots { get; }

  internal Func<InstanceReader, object> MaterializeRecord { get; }

  internal Func<object, IReadOnlyList<InvariantViolation>> EvaluateViolations { get; }
}
