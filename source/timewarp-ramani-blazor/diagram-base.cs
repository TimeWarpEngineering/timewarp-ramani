#region Purpose
// Share the wrapper, redraw policy and Pele error handling across diagram components.
#endregion
#region Design
// TimeWarp.Ramani.Blazor is for Blazor authors embedding diagrams of their own compiled
// Ramani models, as in ramani-blazor-demo. DevTools reads source through Ramani.Roslyn.
// Definitions and options are immutable inputs. Attribute changes update the wrapper without
// redrawing the SVG.
// AddMarkupContent emits the SVG unencoded because Pele escapes all text and drops unsafe links.
// RenderOptions.FontFamily replaces the Arial default when supplied.
// Pin the font inline so a page font cannot change measured label widths even without scoped CSS,
// then append the caller's style last to allow an intentional override.
// A JS interop measurer would make prerendered markup differ from hydrated markup, so the
// default measurer runs in C#.
#endregion

namespace TimeWarp.Ramani.Blazor;

public abstract class DiagramBase<TDefinition, TOptions> : ComponentBase
  where TDefinition : class
  where TOptions : class
{
  public const string FontStyle = "--pele-font: Arial, 'Liberation Sans', sans-serif;";

  private TDefinition? DrawnDefinition;
  private TOptions? DrawnOptions;
  private RenderOptions? DrawnRenderOptions;
  private string? Error;

  [Parameter, EditorRequired]
  public TDefinition Definition { get; set; } = default!;

  [Parameter]
  public TOptions? Options { get; set; }

  [Parameter]
  public RenderOptions? RenderOptions { get; set; }

  [Parameter(CaptureUnmatchedValues = true)]
  public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

  public RenderResult? Drawing { get; private set; }

  protected override void OnParametersSet()
  {
    base.OnParametersSet();
    ArgumentNullException.ThrowIfNull(Definition);
    if (ReferenceEquals(Definition, DrawnDefinition) && ReferenceEquals(Options, DrawnOptions) && ReferenceEquals(RenderOptions, DrawnRenderOptions))
    {
      return;
    }

    DrawnDefinition = Definition;
    DrawnOptions = Options;
    DrawnRenderOptions = RenderOptions;
    try
    {
      Drawing = RenderDiagram();
      Error = null;
    }
    catch (PeleException peleException)
    {
      Drawing = null;
      Error = peleException.Message;
    }
  }

  protected abstract string DiagramClass { get; }
  protected virtual string NameAttribute => "data-model";
  protected abstract string DiagramName { get; }
  protected abstract RenderResult RenderDiagram();

  protected override void BuildRenderTree(RenderTreeBuilder builder)
  {
    base.BuildRenderTree(builder);
    string font = RenderOptions?.FontFamily is string family ? $"--pele-font: {family};" : FontStyle;
    string css = DiagramClass;
    if (AdditionalAttributes is not null)
    {
      if (AdditionalAttributes.TryGetValue("class", out object? extraClass) && extraClass is not null)
      {
        css += " " + extraClass;
      }

      if (AdditionalAttributes.TryGetValue("style", out object? style))
      {
        font += style;
      }
    }

    builder.OpenElement(0, "div");
    builder.AddMultipleAttributes(1, AdditionalAttributes);
    builder.AddAttribute(2, "class", css);
    builder.AddAttribute(3, "style", font);
    builder.AddAttribute(4, NameAttribute, DiagramName);
    if (Drawing is not null)
    {
      builder.AddMarkupContent(5, Drawing.Svg);
    }
    else if (Error is not null)
    {
      builder.OpenElement(6, "p");
      builder.AddAttribute(7, "class", DiagramClass + "-error");
      builder.AddAttribute(8, "role", "alert");
      builder.AddContent(9, Error);
      builder.CloseElement();
    }

    builder.CloseElement();
  }
}
