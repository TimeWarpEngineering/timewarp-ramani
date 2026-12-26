#region Purpose
// Smoke tests for ClassDiagram: it renders a class model's SVG as markup, pins the font, and shows Pele's limit error.
#endregion
#region Design
// Rendered with Blazor's HtmlRenderer, the same harness as StateMachineDiagram. The markup is exactly
// RamaniClassDiagram.Render's SVG because the drawing happens in C# with the Arial table.
#endregion


namespace RamaniPeleTests.Component;

[TestTag("Component")]
public class ClassDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassDiagram_Given_>();

  public static async Task Definition_Should_RenderTheSvgAsMarkup()
  {
    ClassModelDefinition classModelDefinition = Pair();

    string html = await Render(new Dictionary<string, object?> { [nameof(ClassDiagram.Definition)] = classModelDefinition });

    string svg = RamaniClassDiagram.Render(classModelDefinition).Svg;
    html.ShouldContain(svg);
    html.ShouldStartWith("<div class=\"ramani-class-diagram\"");
    html.ShouldContain("style=\"--pele-font: Arial, &#x27;Liberation Sans&#x27;, sans-serif;\"");
    html.ShouldContain("data-model=\"pair\"");
    html.ShouldContain(">Task<");
    html.ShouldContain("pele-node pele-class");
    html.ShouldContain(">Claim 0..1</text>");
  }

  public static async Task Attributes_Should_MergeClassAndStyle()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(ClassDiagram.Definition)] = Pair(),
      [nameof(ClassDiagram.Options)] = new ClassDiagramOptions { Direction = "TB" },
      ["class"] = "wide",
      ["style"] = "max-width:40rem",
      ["id"] = "pair",
    });

    html.ShouldContain("class=\"ramani-class-diagram wide\"");
    html.ShouldContain("--pele-font: Arial, &#x27;Liberation Sans&#x27;, sans-serif;max-width:40rem");
    html.ShouldContain("id=\"pair\"");
    html.ShouldContain("<svg");
  }

  public static async Task FontFamily_Should_SetTheWrapperFontBeforeCallerStyles()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(ClassDiagram.Definition)] = Pair(),
      [nameof(ClassDiagram.RenderOptions)] = new RenderOptions { FontFamily = "Georgia, serif" },
      ["style"] = "max-width:40rem",
    });

    html.ShouldContain("style=\"--pele-font: Georgia, serif;max-width:40rem\"");
    html.ShouldContain("<svg");
  }

  public static async Task OutputLimit_Should_ShowTheError()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(ClassDiagram.Definition)] = Pair(),
      [nameof(ClassDiagram.RenderOptions)] = new RenderOptions { OutputLimit = 10 },
    });

    html.ShouldNotContain("<svg");
    html.ShouldContain("<p class=\"ramani-class-diagram-error\" role=\"alert\">");
    html.ShouldContain("limit of 10 characters");
  }

  private static ClassModelDefinition Pair() =>
    ClassModel.Named("pair")
      .Records(RecordEmission.Off)
      .Class("Task", static taskClassBuilder => taskClassBuilder.Attribute("Title", "string"))
      .Class("Claim", static claimClassBuilder => claimClassBuilder.Attribute("Holder", "string"))
      .Association("Task", "Claim", "0..1", "Claim", "Task", "1")
      .Build();

  private static async Task<string> Render(Dictionary<string, object?> parameters)
  {
    ServiceCollection servicesServiceCollection = new();
    servicesServiceCollection.AddLogging();
    await using ServiceProvider serviceProvider = servicesServiceCollection.BuildServiceProvider();
    ILoggerFactory loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, loggerFactory);
    return await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      Microsoft.AspNetCore.Components.Web.HtmlRendering.HtmlRootComponent rootHtmlRootComponent =
        await htmlRenderer.RenderComponentAsync<ClassDiagram>(ParameterView.FromDictionary(parameters));
      return rootHtmlRootComponent.ToHtmlString();
    });
  }
}
