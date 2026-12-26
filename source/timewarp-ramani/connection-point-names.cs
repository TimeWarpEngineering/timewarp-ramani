#region Purpose
// The builder and the source reader use the same spelling rules for generated connection point members.
#endregion

namespace TimeWarp.Ramani;

internal static class ConnectionPointNames
{
  internal static bool IsConnectionPointName(string name)
  {
    if (name.Length == 0 || !char.IsLetter(name[0]))
    {
      return false;
    }

    foreach (char c in name)
    {
      if (!char.IsLetterOrDigit(c) && c != '_')
      {
        return false;
      }
    }

    return true;
  }
}
