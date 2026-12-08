#region Purpose
// One binary association between an actor and a use case.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

public sealed class Association
{
  internal Association(string actor, string useCase)
  {
    Actor = actor;
    UseCase = useCase;
  }

  public string Actor { get; }

  public string UseCase { get; }
}
