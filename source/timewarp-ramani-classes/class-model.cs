#region Purpose
// Entry point of the class-model DSL: `ClassModel.Named(name)`.
#endregion
#region Design
// The fluent chain is the only front end, the same decision the state-machine DSL records on
// Machine: a second interpreter (attributes, or a text file) would have to stay in step with this one.
// The chain runs twice. Build produces a ClassModelDefinition for tests, validation and drawing.
// TimeWarp.Ramani.Classes.Generators reads the same chain and emits the records.
//
// Named:
// Starts a class model with the given name.
#endregion

namespace TimeWarp.Ramani.Classes;

public static class ClassModel
{
  public static ClassModelBuilder Named(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return new ClassModelBuilder(name);
  }
}
