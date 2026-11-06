#region Purpose
// Entry point of the object-model DSL: `ObjectModel.Of(classModel)`.
#endregion
#region Design
// An object model is a set of instance specifications that conforms to one class model (UML 2.5.1
// clause 9.8, drawn as an object diagram). In Ramani the traces are the tests of a machine; for a
// class model the instances are the tests. They double as documentation and as fixtures, and
// Materialize turns them into the generated records.
// Unlike ClassModel, no generator reads this chain. Instance<T> names a generated record, so the chain
// is ordinary C# that compiles after the records exist.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Starts a fluent UML object model (instance specifications) bound to a class model.
/// </summary>
public static class ObjectModel
{
  /// <summary>
  /// Starts an object model whose instances must conform to <paramref name="classModel"/>.
  /// </summary>
  /// <param name="classModel">The built class model.</param>
  /// <returns>The top-level builder.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="classModel"/> is null.</exception>
  public static ObjectModelBuilder Of(ClassModelDefinition classModel)
  {
    ArgumentNullException.ThrowIfNull(classModel);
    return new ObjectModelBuilder(classModel);
  }

  /// <summary>
  /// A slot value that refers to another instance by name (UML InstanceValue).
  /// </summary>
  /// <param name="instanceName">The referenced instance.</param>
  /// <returns>The reference.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="instanceName"/> is null or empty.</exception>
  public static InstanceValue Ref(string instanceName)
  {
    ArgumentException.ThrowIfNullOrEmpty(instanceName);
    return new InstanceValue(instanceName);
  }
}
