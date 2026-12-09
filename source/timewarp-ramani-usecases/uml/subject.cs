#region Purpose
// The system boundary that owns use cases.
#endregion
#region Design
// UML makes the subject a classifier. Classifier names that class or component, such as a class
// in a class model. It is optional and is only a name: this package does not bind a class model.
// DefinitionValidator uses it for UC005, where an actor cannot be the subject of its own use case.
// Membership lives on UseCase.Subjects, the UML UseCase.subject end, so a use case that names two
// subjects can still be built and refused by UC004.
//
// Name:
// Gets the subject name, unique among the elements of the model.
//
// Label:
// Gets the display text. It is the name unless a label was given.
//
// Classifier:
// Gets the class or component that is the subject, or null when it is not named.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

public sealed class Subject
{
  internal Subject(string name, string label, string? classifier)
  {
    Name = name;
    Label = label;
    Classifier = classifier;
  }

  public string Name { get; }

  public string Label { get; }

  public string? Classifier { get; }
}
