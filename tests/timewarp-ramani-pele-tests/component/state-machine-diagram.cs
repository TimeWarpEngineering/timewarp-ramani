#region Purpose
// Smoke tests for the Blazor component: it renders a Ramani machine's SVG as markup, pins the font,
// and shows Pele's limit error instead of failing.
#endregion
#region Design
// Rendered with Blazor's own HtmlRenderer (the static server renderer behind prerendering), so no browser and
// no bUnit are needed. The markup the component writes is the markup prerender sends and the WebAssembly or
// Server render produces, because the SVG is drawn in C# with the Arial table on every host; the test checks
// it is exactly RamaniStateDiagram.Render's SVG.
#endregion

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RamaniExamples;
using TimeWarp.Ramani.Blazor;

namespace RamaniPeleTests.Component;

[TestTag("Component")]
public class StateMachineDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<StateMachineDiagram_Given_>();

  public static async Task Definition_Should_RenderTheSvgAsMarkup()
  {
    StateMachineDefinition stateMachineDefinition = ReviewLoopMachine.Definition();

    string html = await Render(new Dictionary<string, object?> { [nameof(StateMachineDiagram.Definition)] = stateMachineDefinition });

    string svg = RamaniStateDiagram.Render(stateMachineDefinition).Svg;
    html.ShouldContain(svg);
    html.ShouldStartWith("<div class=\"ramani-state-diagram\"");
    html.ShouldContain("style=\"--pele-font: Arial, &#x27;Liberation Sans&#x27;, sans-serif;\"");
    html.ShouldContain("data-machine=\"task-work-review\"");
    html.ShouldContain(">Reviewing<");
  }

  public static async Task Attributes_Should_MergeClassAndStyle()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(StateMachineDiagram.Definition)] = TaskPhaseMachine.Definition(),
      [nameof(StateMachineDiagram.Options)] = new RamaniDiagramOptions { Direction = "LR" },
      ["class"] = "wide",
      ["style"] = "max-width:40rem",
      ["id"] = "phase",
    });

    html.ShouldContain("class=\"ramani-state-diagram wide\"");
    html.ShouldContain("--pele-font: Arial, &#x27;Liberation Sans&#x27;, sans-serif;max-width:40rem");
    html.ShouldContain("id=\"phase\"");
    html.ShouldContain("<svg");
  }

  public static async Task OutputLimit_Should_ShowTheError()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(StateMachineDiagram.Definition)] = TaskPhaseMachine.Definition(),
      [nameof(StateMachineDiagram.RenderOptions)] = new RenderOptions { OutputLimit = 10 },
    });

    html.ShouldNotContain("<svg");
    html.ShouldContain("<p class=\"ramani-state-diagram-error\" role=\"alert\">");
    html.ShouldContain("limit of 10 characters");
  }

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
        await htmlRenderer.RenderComponentAsync<StateMachineDiagram>(ParameterView.FromDictionary(parameters));
      return rootHtmlRootComponent.ToHtmlString();
    });
  }
}
