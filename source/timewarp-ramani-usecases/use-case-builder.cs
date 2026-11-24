#region Purpose
// Nested builder for one use case: its subjects and extension points, then Done returns to the model.
#endregion
#region Design
// Same shape as ClassBuilder in TimeWarp.Ramani.Classes. A use case that never reaches Done is not
// in the model, but its name stays claimed. In and ExtensionPoint throw once the use case is
// complete, so a later call cannot change the use case that was handed to the model.
// In does not resolve the subject. DefinitionValidator reports an unknown subject (UC001) and a
// second subject (UC004).
#endregion

namespace TimeWarp.Ramani.UseCases;

/// <summary>
/// Builds one use case inside a <see cref="UseCaseModelBuilder"/>.
/// </summary>
public sealed class UseCaseBuilder
{
  private readonly UseCaseModelBuilder Parent;
  private readonly string Name;
  private readonly string Label;
  private readonly List<string> Subjects = [];
  private readonly List<ExtensionPoint> ExtensionPoints = [];
  private bool Completed;

  internal UseCaseBuilder(UseCaseModelBuilder parent, string name, string label)
  {
    Parent = parent;
    Name = name;
    Label = label;
  }

  /// <summary>
  /// Places this use case in a subject.
  /// </summary>
  /// <param name="subject">The subject name.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="subject"/> is null or empty.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the use case is already complete, or already names that subject.</exception>
  public UseCaseBuilder In(string subject)
  {
    ArgumentException.ThrowIfNullOrEmpty(subject);
    RequireOpen();
    if (Subjects.Contains(subject))
    {
      throw new InvalidOperationException($"Use case '{Name}' is already in subject '{subject}'.");
    }

    Subjects.Add(subject);
    return this;
  }

  /// <summary>
  /// Declares an extension point an extend may name.
  /// </summary>
  /// <param name="name">The extension point name, an identifier unique within this use case.</param>
  /// <param name="label">The display text, or null to show the name.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is empty or not an identifier.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the use case is already complete, or already has that extension point.</exception>
  public UseCaseBuilder ExtensionPoint(string name, string? label = null)
  {
    UseCaseModelBuilder.RequireIdentifier(name, "extension point");
    RequireOpen();
    if (ExtensionPoints.Exists(point => point.Name == name))
    {
      throw new InvalidOperationException($"Use case '{Name}' already has extension point '{name}'.");
    }

    ExtensionPoints.Add(new ExtensionPoint(name, label ?? name));
    return this;
  }

  /// <summary>
  /// Completes this use case and returns to the model builder.
  /// </summary>
  /// <returns>The model builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the use case is already complete.</exception>
  public UseCaseModelBuilder Done()
  {
    RequireOpen();
    Completed = true;
    Parent.AddUseCase(new UseCase(Name, Label, Subjects.ToArray(), ExtensionPoints.ToArray()));
    return Parent;
  }

  private void RequireOpen()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Use case '{Name}' is already complete.");
    }
  }
}
