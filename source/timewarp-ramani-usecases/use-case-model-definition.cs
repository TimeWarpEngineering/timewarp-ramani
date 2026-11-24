#region Purpose
// The built use case model: actors, subjects, use cases, relationships, and conformance findings.
#endregion
#region Design
// Ends are names rather than object references so an ill-formed model can still be handed to
// DefinitionValidator. Build copies every list. The definition does not share the builder's storage.
#endregion

namespace TimeWarp.Ramani.UseCases;

/// <summary>
/// A built use case model (UML 2.5.1 chapter 18).
/// </summary>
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

  /// <summary>Gets the model name given to <see cref="UseCaseModel.Named"/>.</summary>
  public string Name { get; }

  /// <summary>Gets the actors, in declaration order.</summary>
  public IReadOnlyList<Actor> Actors { get; }

  /// <summary>Gets the subjects, in declaration order.</summary>
  public IReadOnlyList<Subject> Subjects { get; }

  /// <summary>Gets the use cases, in declaration order.</summary>
  public IReadOnlyList<UseCase> UseCases { get; }

  /// <summary>Gets the actor to use case associations, in declaration order.</summary>
  public IReadOnlyList<Association> Associations { get; }

  /// <summary>Gets the includes, in declaration order.</summary>
  public IReadOnlyList<Include> Includes { get; }

  /// <summary>Gets the extends, in declaration order.</summary>
  public IReadOnlyList<Extend> Extends { get; }

  /// <summary>Gets the generalizations, in declaration order.</summary>
  public IReadOnlyList<Generalization> Generalizations { get; }

  /// <summary>Gets the conformance findings. Errors never appear here: <see cref="UseCaseModelBuilder.Build"/> throws first.</summary>
  public IReadOnlyList<ConformanceDiagnostic> Diagnostics { get; }

  /// <summary>
  /// Finds an actor by name.
  /// </summary>
  /// <param name="name">The actor name.</param>
  /// <returns>The actor, or null when no actor has that name.</returns>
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

  /// <summary>
  /// Finds a subject by name.
  /// </summary>
  /// <param name="name">The subject name.</param>
  /// <returns>The subject, or null when no subject has that name.</returns>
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

  /// <summary>
  /// Finds a use case by name.
  /// </summary>
  /// <param name="name">The use case name.</param>
  /// <returns>The use case, or null when no use case has that name.</returns>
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
