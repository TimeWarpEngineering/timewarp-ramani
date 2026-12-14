#region Purpose
// Where something sits in source: the file, 1-based line and column range, and the character span.
#endregion
#region Design
// Lines and columns are 1-based, so ToString gives the `file:line` a host shows and an editor opens. Start and
// Length are the 0-based character span in the file, for highlighting a snippet.
//
// From:
// The span of location, or of syntaxNode. A location outside source has an empty path and line 0.
#endregion

namespace TimeWarp.Ramani.Roslyn;

public sealed record RamaniSourceSpan(string FilePath, int StartLine, int StartColumn, int EndLine, int EndColumn, int Start, int Length)
{
  public static RamaniSourceSpan From(Location location)
  {
    ArgumentNullException.ThrowIfNull(location);
    if (!location.IsInSource)
    {
      return new RamaniSourceSpan(string.Empty, 0, 0, 0, 0, 0, 0);
    }

    FileLinePositionSpan fileLinePositionSpan = location.GetLineSpan();
    return new RamaniSourceSpan
    (
      fileLinePositionSpan.Path ?? string.Empty,
      fileLinePositionSpan.StartLinePosition.Line + 1,
      fileLinePositionSpan.StartLinePosition.Character + 1,
      fileLinePositionSpan.EndLinePosition.Line + 1,
      fileLinePositionSpan.EndLinePosition.Character + 1,
      location.SourceSpan.Start,
      location.SourceSpan.Length
    );
  }

  public static RamaniSourceSpan From(SyntaxNode syntaxNode)
  {
    ArgumentNullException.ThrowIfNull(syntaxNode);
    return From(syntaxNode.GetLocation());
  }

  internal static RamaniSourceSpan From(SyntaxTree syntaxTree, TextSpan textSpan) => From(Location.Create(syntaxTree, textSpan));

  public override string ToString() => FilePath + ":" + StartLine.ToString(CultureInfo.InvariantCulture);
}
