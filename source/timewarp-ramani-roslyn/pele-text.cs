#region Purpose
// Font helpers shared by the readers' Pele conversions.
#endregion
#region Design
// PinFont:
// Render options with FontFamily set to Arial when it is unset, the pin every Ramani Pele adapter applies,
// because Pele's default text measurer describes Arial.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal static class PeleText
{
  internal const string FontFamily = "Arial, Liberation Sans, sans-serif";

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

    return renderOptions with { FontFamily = FontFamily };
  }
}
