#region Purpose
// One binary association between an actor and a use case.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

/// <summary>
/// An association between an actor and a use case (UML 2.5.1 Association, clause 18.1.3).
/// </summary>
public sealed class Association
{
  internal Association(string actor, string useCase)
  {
    Actor = actor;
    UseCase = useCase;
  }

  /// <summary>Gets the actor end.</summary>
  public string Actor { get; }

  /// <summary>Gets the use case end.</summary>
  public string UseCase { get; }
}
