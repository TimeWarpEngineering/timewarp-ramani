#region Purpose
// Text and font helpers shared by the readers' Pele conversions.
#endregion
#region Design
// Text:
// Text as Pele label text: control characters as spaces, trimmed, and every character Pele reads as markup
// written as a numeric entity, which Pele decodes back. The same escaping as RamaniStateDiagram's statement
// writer, which is internal to TimeWarp.Ramani.Pele, so a machine drawn from source reads like one drawn from
// its run-time definition.
//
// PinFont:
// Render options with FontFamily set to Arial when it is unset, the pin every Ramani Pele adapter applies,
// because Pele's default text measurer describes Arial. RenderOptions is init-only, so the copy names every
// property.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal static class PeleText
{
  internal const string FontFamily = "Arial, Liberation Sans, sans-serif";

  public static string Text(string text)
  {
    StringBuilder escapedStringBuilder = new(text.Length);
    foreach (char c in text.Trim())
    {
      escapedStringBuilder.Append
      (
        c switch
        {
          '&' => "&amp;",
          '<' => "&lt;",
          '>' => "&gt;",
          '\\' => "&#92;",
          '*' => "&#42;",
          '_' => "&#95;",
          '$' => "&#36;",
          ':' => "&#58;",
          'ﬂ' => "&#64258;",
          _ when char.IsControl(c) => " ",
          _ => c.ToString(),
        }
      );
    }

    return escapedStringBuilder.ToString().Trim();
  }

  public static RenderOptions PinFont(RenderOptions? renderOptions)
  {
    if (renderOptions is null)
    {
      return new RenderOptions { FontFamily = FontFamily };
    }

    if (renderOptions.FontFamily is not null)
    {
      return renderOptions;
    }

    return new RenderOptions
    {
      TextMeasurer = renderOptions.TextMeasurer,
      FontSize = renderOptions.FontSize,
      MaxWidth = renderOptions.MaxWidth,
      AutoDirection = renderOptions.AutoDirection,
      DirectionBreakpoint = renderOptions.DirectionBreakpoint,
      Padding = renderOptions.Padding,
      OutputLimit = renderOptions.OutputLimit,
      IconResolver = renderOptions.IconResolver,
      MathResolver = renderOptions.MathResolver,
      PeleConfig = renderOptions.PeleConfig,
      FontFamily = FontFamily,
      FontFamilyMono = renderOptions.FontFamilyMono,
      Monospace = renderOptions.Monospace,
      IdPrefix = renderOptions.IdPrefix,
      Responsive = renderOptions.Responsive,
      LinkSchemes = renderOptions.LinkSchemes,
      ImageSchemes = renderOptions.ImageSchemes,
      Links = renderOptions.Links,
      Images = renderOptions.Images,
      LinkRel = renderOptions.LinkRel,
    };
  }
}
