#region Purpose
// Smoke tests for ObjectDiagram: it renders an object model's SVG as markup, pins the font, and shows Pele's limit error.
#endregion
#region Design
// Rendered with Blazor's HtmlRenderer, the same harness as StateMachineDiagram. The markup is exactly
// RamaniObjectDiagram.Render's SVG because the drawing happens in C# with the Arial table.
#endregion


namespace RamaniPeleTests.Component;

public static partial class PairObjectsModel
{
  public static ClassModelDefinition Definition() =>
    ClassModel.Named("pair-objects")
      .Class("Ticket", static ticketClassBuilder => ticketClassBuilder.Attribute("Title", "string"))
      .Build();
}

[TestTag("Component")]
public class ObjectDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ObjectDiagram_Given_>();

  public static async Task Definition_Should_RenderTheSvgAsMarkup()
  {
    ObjectModelDefinition objectModelDefinition = Pair();

    string html = await Render(new Dictionary<string, object?> { [nameof(ObjectDiagram.Definition)] = objectModelDefinition });

    string svg = RamaniObjectDiagram.Render(objectModelDefinition).Svg;
    html.ShouldContain(svg);
    html.ShouldStartWith("<div class=\"ramani-object-diagram\"");
    html.ShouldContain("style=\"--pele-font: Arial, &#x27;Liberation Sans&#x27;, sans-serif;\"");
    html.ShouldContain("data-model=\"pair-objects\"");
  }

  public static async Task Attributes_Should_MergeClassAndStyle()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(ObjectDiagram.Definition)] = Pair(),
      [nameof(ObjectDiagram.Options)] = new ObjectDiagramOptions { Direction = "TB" },
      ["class"] = "wide",
      ["style"] = "max-width:40rem",
      ["id"] = "pair",
    });

    html.ShouldContain("class=\"ramani-object-diagram wide\"");
    html.ShouldContain("--pele-font: Arial, &#x27;Liberation Sans&#x27;, sans-serif;max-width:40rem");
    html.ShouldContain("id=\"pair\"");
    html.ShouldContain("<svg");
  }

  public static async Task OutputLimit_Should_ShowTheError()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(ObjectDiagram.Definition)] = Pair(),
      [nameof(ObjectDiagram.RenderOptions)] = new RenderOptions { OutputLimit = 10 },
    });

    html.ShouldNotContain("<svg");
    html.ShouldContain("<p class=\"ramani-object-diagram-error\" role=\"alert\">");
    html.ShouldContain("limit of 10 characters");
  }

  private static ObjectModelDefinition Pair() =>
    ObjectModel.Of(PairObjectsModel.Definition())
      .Instance<Ticket>("t1", static ticketInstanceBuilder => ticketInstanceBuilder.Slot("Title", "write"))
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
        await htmlRenderer.RenderComponentAsync<ObjectDiagram>(ParameterView.FromDictionary(parameters));
      return rootHtmlRootComponent.ToHtmlString();
    });
  }
}
