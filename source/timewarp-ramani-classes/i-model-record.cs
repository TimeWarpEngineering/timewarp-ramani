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
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Implemented by the records the class-model generator emits. Hand-written types do not implement it.
/// </summary>
/// <typeparam name="TSelf">The generated record.</typeparam>
public interface IModelRecord<TSelf> where TSelf : class, IModelRecord<TSelf>
{
  /// <summary>Gets the model class the record was generated from.</summary>
  static abstract string ClassName { get; }

  /// <summary>
  /// Builds the record from an instance specification.
  /// </summary>
  /// <param name="reader">Reads the instance's slots and links.</param>
  /// <returns>The record.</returns>
  static abstract TSelf Materialize(InstanceReader reader);

  /// <summary>
  /// Evaluates the class invariants, inherited ones included, against <paramref name="record"/>.
  /// </summary>
  /// <param name="record">The record to check.</param>
  /// <returns>The failed invariants. Empty when the class has none.</returns>
  static abstract IReadOnlyList<InvariantViolation> Violations(TSelf record);
}
