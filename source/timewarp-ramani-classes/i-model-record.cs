#region Purpose
// The contract every generated record implements, so an object model can build it and check it.
#endregion
#region Design
// The members are static abstract, so ObjectModelBuilder.Instance<T> captures them as delegates and
// the runtime never reflects over a generated type. That keeps materialization AOT and trim safe.
// The generator implements each member explicitly. A derived record implements IModelRecord of itself
// beside the one it inherits, and explicit implementations keep the two from clashing.
// Materialize on an abstract record throws. ObjectModelValidator rejects an abstract instance (OM002)
// before anything is materialized.
//
// ClassName:
// Gets the model class the record was generated from.
//
// Materialize:
// Builds the record from an instance specification.
//
// Violations:
// Evaluates the class invariants, inherited ones included, against record.
#endregion

namespace TimeWarp.Ramani.Classes;

public interface IModelRecord<TSelf> where TSelf : class, IModelRecord<TSelf>
{
  static abstract string ClassName { get; }

  static abstract TSelf Materialize(InstanceReader instanceReader);

  static abstract IReadOnlyList<InvariantViolation> Violations(TSelf record);
}
