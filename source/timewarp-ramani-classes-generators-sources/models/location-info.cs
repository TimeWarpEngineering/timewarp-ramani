#region Purpose
// Equatable stand-in for a Roslyn Location, so diagnostics can live in incremental models.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed record LocationInfo(string FilePath, TextSpan TextSpan, LinePositionSpan LinePositionSpan)
{
  public static LocationInfo From(SyntaxNode syntaxNode)
  {
    if (syntaxNode is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax memberAccessExpressionSyntax })
    {
      TextSpan textSpan = TextSpan.FromBounds(memberAccessExpressionSyntax.Name.SpanStart, syntaxNode.Span.End);
      return From(Location.Create(syntaxNode.SyntaxTree, textSpan));
    }

    return From(syntaxNode.GetLocation());
  }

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
