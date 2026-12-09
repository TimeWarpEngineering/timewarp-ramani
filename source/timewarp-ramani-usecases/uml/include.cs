#region Purpose
// One include: the including use case always runs the addition.
#endregion

#region Design
// IncludingCase:
// Gets the use case that includes the addition.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

public sealed class Include
{
  internal Include(string includingCase, string addition)
  {
    IncludingCase = includingCase;
    Addition = addition;
  }

  public string IncludingCase { get; }

  public string Addition { get; }
}
