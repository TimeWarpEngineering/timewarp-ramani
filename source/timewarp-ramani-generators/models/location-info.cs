#region Purpose
// Equatable stand-in for a Roslyn Location, so diagnostics can live in incremental models.
#endregion
#region Design
// Location holds a SyntaxTree reference and does not compare by value, so a model record holding one
// would defeat incremental caching. This record keeps the file path, the text span and the line
// span (all value types or strings). When the diagnostic is reported, ToLocation finds the syntax
// tree with that path in the current compilation and builds a source Location, so #pragma warning
// and .editorconfig severities apply (Roslyn applies neither to an external-file Location). If no
// tree matches, it falls back to an external-file Location built from the stored spans.
#endregion

using Microsoft.CodeAnalysis.Text;

namespace TimeWarp.Ramani.Generators;

internal sealed record LocationInfo(string FilePath, TextSpan TextSpan, LinePositionSpan LinePositionSpan)
{
  public static LocationInfo From(SyntaxNode syntaxNode) => From(syntaxNode.GetLocation());

  public static LocationInfo From(Location location)
  {
    FileLinePositionSpan lineFileLinePositionSpan = location.GetLineSpan();
    return new LocationInfo(lineFileLinePositionSpan.Path ?? string.Empty, location.SourceSpan, lineFileLinePositionSpan.Span);
  }

  public Location ToLocation(Compilation compilation)
  {
    foreach (SyntaxTree syntaxTree in compilation.SyntaxTrees)
    {
      if (syntaxTree.FilePath == FilePath && TextSpan.End <= syntaxTree.Length)
      {
        return Location.Create(syntaxTree, TextSpan);
      }
    }

    return Location.Create(FilePath, TextSpan, LinePositionSpan);
  }
}
