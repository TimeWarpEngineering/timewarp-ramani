#region Purpose
// Smoke tests for PackageDiagram: it renders a package model's SVG as markup, pins the font, and shows Pele's limit error.
#endregion
#region Design
// Rendered with Blazor's HtmlRenderer, the same harness as StateMachineDiagram. The markup is exactly
// RamaniPackageDiagram.Render's SVG because the drawing happens in C# with the Arial table.
#endregion


namespace RamaniPeleTests.Component;

[TestTag("Component")]
public class PackageDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PackageDiagram_Given_>();

  public static async Task Definition_Should_RenderTheSvgAsMarkup()
  {
    PackageModelDefinition packageModelDefinition = Pair();

    string html = await Render(new Dictionary<string, object?> { [nameof(PackageDiagram.Definition)] = packageModelDefinition });

    string svg = RamaniPackageDiagram.Render(packageModelDefinition).Svg;
    html.ShouldContain(svg);
    html.ShouldStartWith("<div class=\"ramani-package-diagram\"");
    html.ShouldContain("style=\"--pele-font: Arial, &#x27;Liberation Sans&#x27;, sans-serif;\"");
    html.ShouldContain("data-model=\"layers\"");
    html.ShouldContain(">Domain<");
  }

  public static async Task Attributes_Should_MergeClassAndStyle()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(PackageDiagram.Definition)] = Pair(),
      [nameof(PackageDiagram.Options)] = new PackageDiagramOptions { Direction = "TB" },
      ["class"] = "wide",
      ["style"] = "max-width:40rem",
      ["id"] = "pair",
    });

    html.ShouldContain("class=\"ramani-package-diagram wide\"");
    html.ShouldContain("--pele-font: Arial, &#x27;Liberation Sans&#x27;, sans-serif;max-width:40rem");
    html.ShouldContain("id=\"pair\"");
    html.ShouldContain("<svg");
  }

  public static async Task OutputLimit_Should_ShowTheError()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(PackageDiagram.Definition)] = Pair(),
      [nameof(PackageDiagram.RenderOptions)] = new RenderOptions { OutputLimit = 10 },
    });

    html.ShouldNotContain("<svg");
    html.ShouldContain("<p class=\"ramani-package-diagram-error\" role=\"alert\">");
    html.ShouldContain("limit of 10 characters");
  }

  private static PackageModelDefinition Pair() =>
    PackageModel.Named("layers")
      .Package("Domain").BoundTo("App.Domain").Done()
      .Package("Application").BoundTo("App.Application").Done()
      .Depends("Application", "Domain")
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
        await htmlRenderer.RenderComponentAsync<PackageDiagram>(ParameterView.FromDictionary(parameters));
      return rootHtmlRootComponent.ToHtmlString();
    });
  }
}
