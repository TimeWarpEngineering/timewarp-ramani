#region Purpose
// One instance in an object model (UML 2.5.1 InstanceSpecification, clause 9.8).
#endregion
#region Design
// ClassName comes from the generated record's IModelRecord.ClassName, so it always names a type the
// generator emitted. The two delegates are captured from that record's static members when the
// instance is declared. They are how the runtime builds and checks a record it cannot name.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// A named instance of a model class with its slots (UML 2.5.1 InstanceSpecification).
/// </summary>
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

  /// <summary>Gets the instance name, unique in the object model.</summary>
  public string Name { get; }

  /// <summary>Gets the model class the instance claims to be (UML classifier).</summary>
  public string ClassName { get; }

  /// <summary>Gets the slots, in the order written.</summary>
  public IReadOnlyList<Slot> Slots { get; }

  internal Func<InstanceReader, object> MaterializeRecord { get; }

  internal Func<object, IReadOnlyList<InvariantViolation>> EvaluateViolations { get; }
}
