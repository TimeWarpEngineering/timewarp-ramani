#region Purpose
// Parsed bounds for the reader and its consumers. Invalid literals retain their text for CM001.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed record ClassModelMultiplicity(string Text, int Lower, int? Upper)
{
  public static ClassModelMultiplicity OneClassModelMultiplicity { get; } = new("1", 1, 1);

  public bool IsValid => Lower >= 0;

  public bool IsCollection => Upper is null or > 1;

  public bool IsOptional => Lower == 0 && Upper == 1;

  public bool IsSingle => Upper == 1;

  public static ClassModelMultiplicity Parse(string text)
  {
    string trimmed = text.Trim();
    if (trimmed == "*")
    {
      return new(text, 0, null);
    }

    int separator = trimmed.IndexOf("..", StringComparison.Ordinal);
    if (TryBound(separator < 0 ? trimmed : trimmed.Substring(0, separator), out int lower))
    {
      if (separator < 0)
      {
        return new(text, lower, lower);
      }

      string upperText = trimmed.Substring(separator + 2);
      if (upperText == "*")
      {
        return new(text, lower, null);
      }

      if (TryBound(upperText, out int upper) && lower <= upper)
      {
        return new(text, lower, upper);
      }
    }

    return new(text, -1, -1);
  }

  private static bool TryBound(string text, out int bound)
  {
    bound = 0;
    return text.All(static character => character is >= '0' and <= '9')
      && int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out bound);
  }
}
