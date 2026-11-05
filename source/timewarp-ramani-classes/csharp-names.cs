#region Purpose
// Checks that a model name can be a C# identifier in the generated records.
#endregion

namespace TimeWarp.Ramani.Classes;

internal static class CSharpNames
{
  private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
  {
    "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const",
    "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern",
    "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface",
    "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out", "override",
    "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
    "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof",
    "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
  };

  public static bool IsIdentifier(string name)
  {
    if (string.IsNullOrEmpty(name) || Keywords.Contains(name))
    {
      return false;
    }

    if (!IsStart(name[0]))
    {
      return false;
    }

    for (int index = 1; index < name.Length; index++)
    {
      if (!IsPart(name[index]))
      {
        return false;
      }
    }

    return true;
  }

  private static bool IsStart(char character) =>
    character is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or '_';

  private static bool IsPart(char character) =>
    IsStart(character) || character is >= '0' and <= '9';
}
