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
//
// Of:
// Starts an object model whose instances must conform to classModel.
//
// Ref:
// A slot value that refers to another instance by name (UML InstanceValue).
#endregion

namespace TimeWarp.Ramani.Classes;

public static class ObjectModel
{
  public static ObjectModelBuilder Of(ClassModelDefinition classModelDefinition)
  {
    ArgumentNullException.ThrowIfNull(classModelDefinition);
    return new ObjectModelBuilder(classModelDefinition);
  }

  public static InstanceValue Ref(string instanceName)
  {
    ArgumentException.ThrowIfNullOrEmpty(instanceName);
    return new InstanceValue(instanceName);
  }
}
