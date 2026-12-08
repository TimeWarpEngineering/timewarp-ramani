#region Purpose
// The indenting line writer the emitter writes generated source through, and the C# string
// literal helper.
#endregion

#region Design
// InLiteral:
// Text to place inside a "..." literal. FormatLiteral with quote: false leaves '"' unescaped, which broke
// the generated code for a machine, region or pseudostate name with a quote in it (found by 063-001).
//
// Block:
// Copies a lambda's block body. Lines after the first are re-indented relative to the closing
// brace, which carries the block's original indentation.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static string InLiteral(string text)
  {
    string quoted = SymbolDisplay.FormatLiteral(text, quote: true);
    return quoted.Substring(1, quoted.Length - 2);
  }

  private sealed class Writer
  {
    private readonly StringBuilder Text = new();
    private int Depth;

    public void Line(string line)
    {
      if (line.Length > 0)
      {
        Text.Append(' ', Depth * 2);
      }

      Text.Append(line).Append('\n');
    }

    public void Blank() => Text.Append('\n');

    public void Open()
    {
      Line("{");
      Depth++;
    }

    public void Close(string suffix = "")
    {
      TrimTrailingBlank();
      Depth--;
      Line("}" + suffix);
    }

    public void Indent() => Depth++;

    public void Outdent() => Depth--;

    public void Block(string block)
    {
      string[] lines = block.Replace("\r\n", "\n").Split('\n');
      string last = lines[lines.Length - 1];
      int baseIndent = last.Length - last.TrimStart().Length;
      Line(lines[0].Trim());
      for (int i = 1; i < lines.Length; i++)
      {
        string line = lines[i];
        int indent = line.Length - line.TrimStart().Length;
        Line(line.Substring(Math.Min(indent, baseIndent)).TrimEnd());
      }
    }

    public void TrimTrailingBlank()
    {
      while (Text.Length >= 2 && Text[Text.Length - 1] == '\n' && Text[Text.Length - 2] == '\n')
      {
        Text.Length--;
      }
    }

    public override string ToString() => Text.ToString();
  }
}
