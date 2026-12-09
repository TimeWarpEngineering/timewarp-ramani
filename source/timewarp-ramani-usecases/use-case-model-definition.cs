#region Purpose
// The built use case model: actors, subjects, use cases, relationships, and conformance findings.
#endregion
#region Design
// Ends are names rather than object references so an ill-formed model can still be handed to
// DefinitionValidator. Build copies every list. The definition does not share the builder's storage.
//
// Name:
// Gets the model name given to UseCaseModel.Named.
//
// Actors:
// Gets the actors, in declaration order.
//
// Subjects:
// Gets the subjects, in declaration order.
//
// UseCases:
// Gets the use cases, in declaration order.
//
// Associations:
// Gets the actor to use case associations, in declaration order.
//
// Includes:
// Gets the includes, in declaration order.
//
// Extends:
// Gets the extends, in declaration order.
//
// Generalizations:
// Gets the generalizations, in declaration order.
//
// Diagnostics:
// Gets the conformance findings. Errors never appear here: UseCaseModelBuilder.Build throws first.
//
// FindUseCase:
// Finds a use case by name.
#endregion

namespace TimeWarp.Ramani.UseCases;

public sealed class UseCaseModelDefinition
{
  internal UseCaseModelDefinition
  (
    string name,
    IReadOnlyList<Actor> actors,
    IReadOnlyList<Subject> subjects,
    IReadOnlyList<UseCase> useCases,
    IReadOnlyList<Association> associations,
    IReadOnlyList<Include> includes,
    IReadOnlyList<Extend> extends,
    IReadOnlyList<Generalization> generalizations,
    IReadOnlyList<ConformanceDiagnostic> diagnostics
  )
  {
    Name = name;
    Actors = actors;
    Subjects = subjects;
    UseCases = useCases;
    Associations = associations;
    Includes = includes;
    Extends = extends;
    Generalizations = generalizations;
    Diagnostics = diagnostics;
  }

  public string Name { get; }

  public IReadOnlyList<Actor> Actors { get; }

  public IReadOnlyList<Subject> Subjects { get; }

  public IReadOnlyList<UseCase> UseCases { get; }

  public IReadOnlyList<Association> Associations { get; }

  public IReadOnlyList<Include> Includes { get; }

  public IReadOnlyList<Extend> Extends { get; }

  public IReadOnlyList<Generalization> Generalizations { get; }

  public IReadOnlyList<ConformanceDiagnostic> Diagnostics { get; }

  public Actor? FindActor(string name)
  {
    foreach (Actor actor in Actors)
    {
      if (actor.Name == name)
      {
        return actor;
      }
    }

    return null;
  }

  public Subject? FindSubject(string name)
  {
    foreach (Subject subject in Subjects)
    {
      if (subject.Name == name)
      {
        return subject;
      }
    }

    return null;
  }

  public UseCase? FindUseCase(string name)
  {
    foreach (UseCase useCase in UseCases)
    {
      if (useCase.Name == name)
      {
        return useCase;
      }
    }

    return null;
  }
}
