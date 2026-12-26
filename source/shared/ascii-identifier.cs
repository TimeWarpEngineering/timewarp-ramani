#region Purpose
// UML identifiers allow ASCII letters, digits after the first character, and underscores.
// C# keywords are valid names here.
#endregion

namespace TimeWarp.Ramani;

internal static class AsciiIdentifier
{
  internal static bool IsValid(string name)
  {
    if (name.Length == 0 || (!char.IsAsciiLetter(name[0]) && name[0] != '_'))
    {
      return false;
    }

    for (int index = 1; index < name.Length; index++)
    {
      char character = name[index];
      if (!char.IsAsciiLetterOrDigit(character) && character != '_')
      {
        return false;
      }
    }

    return true;
  }
}
