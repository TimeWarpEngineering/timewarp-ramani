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
