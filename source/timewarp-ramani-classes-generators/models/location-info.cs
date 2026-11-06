#region Purpose
// Equatable stand-in for a Roslyn Location, so diagnostics can live in incremental models.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed record LocationInfo(string FilePath, TextSpan Span, LinePositionSpan LineSpan)
{
  public static LocationInfo From(SyntaxNode node) => From(node.GetLocation());

  public static LocationInfo From(Location location)
  {
    FileLinePositionSpan lineSpan = location.GetLineSpan();
    return new LocationInfo(lineSpan.Path ?? string.Empty, location.SourceSpan, lineSpan.Span);
  }

  public Location ToLocation(Compilation compilation)
  {
    foreach (SyntaxTree tree in compilation.SyntaxTrees)
    {
      if (tree.FilePath == FilePath && Span.End <= tree.Length)
      {
        return Location.Create(tree, Span);
      }
    }

    return Location.Create(FilePath, Span, LineSpan);
  }
}
