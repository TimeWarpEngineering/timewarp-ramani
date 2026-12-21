#region Purpose
// Nested builder for one use case: its subjects and extension points, then Done returns to the model.
#endregion
#region Design
// Same shape as ClassBuilder in TimeWarp.Ramani.Classes. A use case that never reaches Done is not
// in the model, but its name stays claimed. In and ExtensionPoint throw once the use case is
// complete, so a later call cannot change the use case that was handed to the model.
// In does not resolve the subject. DefinitionValidator reports an unknown subject (UC001) and a
// second subject (UC004).
//
// In:
// Places this use case in a subject.
//
// ExtensionPoint:
// Declares an extension point an extend may name.
//
// Done:
// Completes this use case and returns to the model builder.
#endregion

namespace TimeWarp.Ramani.UseCases;

public sealed class UseCaseBuilder
{
  private readonly UseCaseModelBuilder ParentUseCaseModelBuilder;
  private readonly string Name;
  private readonly string Label;
  private readonly List<string> Subjects = [];
  private readonly List<ExtensionPoint> ExtensionPoints = [];
  private bool Completed;

  internal UseCaseBuilder(UseCaseModelBuilder parentUseCaseModelBuilder, string name, string label)
  {
    ParentUseCaseModelBuilder = parentUseCaseModelBuilder;
    Name = name;
    Label = label;
  }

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

  public UseCaseBuilder ExtensionPoint(string name, string? label = null)
  {
    UseCaseModelBuilder.RequireIdentifier(name, "extension point");
    RequireOpen();
    if (ExtensionPoints.Exists(extensionPoint => extensionPoint.Name == name))
    {
      throw new InvalidOperationException($"Use case '{Name}' already has extension point '{name}'.");
    }

    ExtensionPoints.Add(new ExtensionPoint(name, label ?? name));
    return this;
  }

  public UseCaseModelBuilder Done()
  {
    RequireOpen();
    Completed = true;
    ParentUseCaseModelBuilder.AddUseCase(new UseCase(Name, Label, Subjects.ToArray(), ExtensionPoints.ToArray()));
    return ParentUseCaseModelBuilder;
  }

  private void RequireOpen()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Use case '{Name}' is already complete.");
    }
  }
}
