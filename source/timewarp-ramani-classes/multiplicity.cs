#region Purpose
// Parses a UML multiplicity literal into bounds.
#endregion
#region Design
// Accepted forms are `*`, `n`, `n..m` and `n..*`. `*` means 0..*. A single n means n..n.
// Lower is zero or more. Upper is zero or more, or unlimited. Lower is less than or equal to upper
// (UML 2.5.1 7.5.4 MultiplicityElement). Anything else is ill-formed and is CM001.
//
// Upper:
// Gets the upper bound, or null when it is unlimited.
//
// Text:
// Gets the literal the author wrote.
//
// IsCollection:
// Gets whether the multiplicity holds more than one value.
//
// IsOptional:
// Gets whether a single value may be absent.
//
// TryParse:
// Parses text, or returns null when it is not a UML multiplicity.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed class Multiplicity
{
  private Multiplicity(int lower, int? upper, string text)
  {
    Lower = lower;
    Upper = upper;
    Text = text;
  }

  public int Lower { get; }

  public int? Upper { get; }

  public string Text { get; }

  public bool IsCollection => Upper is null || Upper.Value > 1;

  public bool IsOptional => Lower == 0 && Upper == 1;

  public static Multiplicity? TryParse(string? text)
  {
    if (string.IsNullOrWhiteSpace(text))
    {
      return null;
    }

    string trimmed = text.Trim();
    if (trimmed == "*")
    {
      return new Multiplicity(0, null, trimmed);
    }

    int separator = trimmed.IndexOf("..", StringComparison.Ordinal);
    if (separator < 0)
    {
      if (!TryBound(trimmed, out int exact))
      {
        return null;
      }

      return new Multiplicity(exact, exact, trimmed);
    }

    if (trimmed.IndexOf("..", separator + 2, StringComparison.Ordinal) >= 0)
    {
      return null;
    }

    string lowerText = trimmed[..separator];
    string upperText = trimmed[(separator + 2)..];
    if (!TryBound(lowerText, out int lower))
    {
      return null;
    }

    if (upperText == "*")
    {
      return new Multiplicity(lower, null, trimmed);
    }

    if (!TryBound(upperText, out int upper) || lower > upper)
    {
      return null;
    }

    return new Multiplicity(lower, upper, trimmed);
  }

  private static bool TryBound(string text, out int bound)
  {
    bound = 0;
    if (text.Length == 0 || text[0] == '+' || text[0] == '-')
    {
      return false;
    }

    foreach (char character in text)
    {
      if (character is < '0' or > '9')
      {
        return false;
      }
    }

    return int.TryParse(text, out bound);
  }
}
