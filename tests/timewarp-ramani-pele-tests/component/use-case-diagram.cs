#region Purpose
// Smoke tests for UseCaseDiagram: it renders a use case model's SVG as markup, pins the font, and shows Pele's limit error.
#endregion
#region Design
// Rendered with Blazor's HtmlRenderer, the same harness as ClassDiagram. The markup is exactly
// RamaniUseCaseDiagram.Render's SVG because the drawing happens in C# with the Arial table.
#endregion

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TimeWarp.Ramani.Blazor;
using TimeWarp.Ramani.UseCases.Pele;

namespace RamaniPeleTests.Component;

[TestTag("Component")]
public class UseCaseDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UseCaseDiagram_Given_>();

  public static async Task Definition_Should_RenderTheSvgAsMarkup()
  {
    TimeWarp.Ramani.UseCases.UseCaseModelDefinition useCaseModelDefinition = Pair();

    string html = await Render(new Dictionary<string, object?> { [nameof(UseCaseDiagram.Definition)] = useCaseModelDefinition });

    string svg = RamaniUseCaseDiagram.Render(useCaseModelDefinition).Svg;
    html.ShouldContain(svg);
    html.ShouldStartWith("<div class=\"ramani-use-case-diagram\"");
    html.ShouldContain("style=\"--pele-font: Arial, &#x27;Liberation Sans&#x27;, sans-serif;\"");
    html.ShouldContain("data-model=\"pair\"");
    html.ShouldContain(">Reader<");
    html.ShouldContain("pele-node pele-usecase");
    html.ShouldContain(">Read<");
  }

  public static async Task Attributes_Should_MergeClassAndStyle()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(UseCaseDiagram.Definition)] = Pair(),
      [nameof(UseCaseDiagram.Options)] = new UseCaseDiagramOptions { Direction = "TB" },
      ["class"] = "wide",
      ["style"] = "max-width:40rem",
      ["id"] = "pair",
    });

    html.ShouldContain("class=\"ramani-use-case-diagram wide\"");
    html.ShouldContain("--pele-font: Arial, &#x27;Liberation Sans&#x27;, sans-serif;max-width:40rem");
    html.ShouldContain("id=\"pair\"");
    html.ShouldContain("<svg");
  }

  public static async Task OutputLimit_Should_ShowTheError()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(UseCaseDiagram.Definition)] = Pair(),
      [nameof(UseCaseDiagram.RenderOptions)] = new RenderOptions { OutputLimit = 10 },
    });

    html.ShouldNotContain("<svg");
    html.ShouldContain("<p class=\"ramani-use-case-diagram-error\" role=\"alert\">");
    html.ShouldContain("limit of 10 characters");
  }

  private static TimeWarp.Ramani.UseCases.UseCaseModelDefinition Pair() =>
    TimeWarp.Ramani.UseCases.UseCaseModel.Named("pair")
      .Actor("Reader")
      .Subject("Library")
      .UseCase("Read", "Read").In("Library").Done()
      .Associate("Reader", "Read")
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
        await htmlRenderer.RenderComponentAsync<UseCaseDiagram>(ParameterView.FromDictionary(parameters));
      return rootHtmlRootComponent.ToHtmlString();
    });
  }
}
