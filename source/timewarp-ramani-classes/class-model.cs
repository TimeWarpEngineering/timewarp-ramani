#region Purpose
// Entry point of the class-model DSL: `ClassModel.Named(name)`.
#endregion
#region Design
// The fluent chain is the only front end, the same decision the state-machine DSL records on
// Machine: a second interpreter (attributes, or a text file) would have to stay in step with this one.
// The chain runs twice. Build produces a ClassModelDefinition for tests, validation and drawing.
// TimeWarp.Ramani.Classes.Generators reads the same chain and emits the records.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Starts a fluent UML class model.
/// </summary>
public static class ClassModel
{
  /// <summary>
  /// Starts a class model with the given name.
  /// </summary>
  /// <param name="name">The model name. The generator reads it as a compile-time constant.</param>
  /// <returns>The top-level builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or empty.</exception>
  public static ClassModelBuilder Named(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return new ClassModelBuilder(name);
  }
}
