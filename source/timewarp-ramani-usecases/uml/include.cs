#region Purpose
// One include: the including use case always runs the addition.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

/// <summary>
/// An include (UML 2.5.1 Include). <see cref="IncludingCase"/> runs <see cref="Addition"/>.
/// </summary>
public sealed class Include
{
  internal Include(string includingCase, string addition)
  {
    IncludingCase = includingCase;
    Addition = addition;
  }

  /// <summary>Gets the use case that includes the addition.</summary>
  public string IncludingCase { get; }

  /// <summary>Gets the included use case.</summary>
  public string Addition { get; }
}
