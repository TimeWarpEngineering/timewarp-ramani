#region Purpose
// The public entry point: a built class model in, a Pele drawing out.
#endregion
#region Design
// Fill a Pele ClassDb from the model (see ClassDiagramWriter) and call PeleRenderer.RenderClass, which
// Pele 1.0.0-beta.2 added (task 023; until then the model was drawn as state statements). The font is
// pinned to Arial, the family Pele's measurer describes. RamaniObjectDiagram still draws with RenderState
// and shares PinFont.
//
// FontFamily:
// The font family the diagram is drawn in. The widths match Pele's default text measurer.
//
// ToClassDb:
// Maps definition to a new Pele ClassDb.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

public static class RamaniClassDiagram
{
  public const string FontFamily = "Arial, Liberation Sans, sans-serif";

  public static ClassDb ToClassDb(ClassModelDefinition classModelDefinition, ClassDiagramOptions? classDiagramOptions = null) =>
    ToClassDb(classModelDefinition, classDiagramOptions, null);

  internal static ClassDb ToClassDb(ClassModelDefinition classModelDefinition, ClassDiagramOptions? classDiagramOptions, ClassDiagramFacts? classDiagramFacts)
  {
    ArgumentNullException.ThrowIfNull(classModelDefinition);
    classDiagramOptions ??= new ClassDiagramOptions();
    ClassDb classDb = new ClassDiagramWriter(classModelDefinition, classDiagramFacts).Write(classDiagramOptions);
    if (classDiagramOptions.ShowTitle)
    {
      classDb.Title = PeleStatements.Text(classModelDefinition.Name);
    }

    return classDb;
  }

  public static RenderResult Render
  (
    ClassModelDefinition classModelDefinition,
    ClassDiagramOptions? classDiagramOptions = null,
    RenderOptions? renderOptions = null
  )
  {
    ClassDb classDb = ToClassDb(classModelDefinition, classDiagramOptions);
    return PeleRenderer.RenderClass(classDb, PinFont(renderOptions));
  }

  internal static RenderOptions PinFont(RenderOptions? renderOptions)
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
