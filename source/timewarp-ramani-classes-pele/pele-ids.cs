#region Purpose
// Allocates Pele state ids for instance names in the object diagram.
#endregion
#region Design
// A Pele id that is a keyword, or that ends with _start or _end, is not stored as itself. The fallback
// starts at a _c suffix, so the unsafe name is not the id. A character Pele cannot read in an id (the
// dash in an instance name such as je-1) becomes an underscore in the fallback.
// Moved out of ClassDiagramWriter by task 003. Since task 023 the class diagram uses model names as ClassDb
// ids and only the object diagram allocates ids here.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

internal sealed class PeleIds
{
  private static readonly HashSet<string> Keywords = new(StringComparer.OrdinalIgnoreCase)
  {
    "accDescr", "accTitle", "as", "call", "callback", "choice", "class", "classDef", "click", "concurrent",
    "default", "direction", "end", "fork", "hide", "hide_empty", "href", "join", "left", "link", "note",
    "of", "over", "right", "root", "scale", "state", "style",
  };

  private readonly Dictionary<string, string> Ids = new(StringComparer.Ordinal);
  private readonly HashSet<string> Used = new(StringComparer.Ordinal);

  public string this[string name] => Ids[name];

  public bool Contains(string name) => Ids.ContainsKey(name);

  public string Assign(string name)
  {
    if (IsSafe(name) && Used.Add(name))
    {
      Ids[name] = name;
      return name;
    }

    int suffix = 2;
    string candidate = Suffixed(name, suffix: null);
    while (!IsSafe(candidate) || !Used.Add(candidate))
    {
      candidate = Suffixed(name, suffix);
      suffix++;
    }

    Ids[name] = candidate;
    return candidate;
  }

  private static string Suffixed(string name, int? suffix)
  {
    StringBuilder stemStringBuilder = new();
    foreach (char character in name)
    {
      stemStringBuilder.Append(IsPart(character) ? character : '_');
    }

    if (stemStringBuilder.Length == 0 || !IsStart(stemStringBuilder[0]))
    {
      stemStringBuilder.Insert(0, '_');
    }

    stemStringBuilder.Append("_c");
    if (suffix is int number)
    {
      stemStringBuilder.Append(number.ToString(CultureInfo.InvariantCulture));
    }

    return stemStringBuilder.ToString();
  }

  private static bool IsSafe(string name)
  {
    if (name.Length == 0 || Keywords.Contains(name) || name.EndsWith("_start", StringComparison.Ordinal) || name.EndsWith("_end", StringComparison.Ordinal))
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

  private static bool IsPart(char character) => IsStart(character) || character is >= '0' and <= '9';
}
