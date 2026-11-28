#region Purpose
// Smoke tests for SequenceDiagram: it renders an interaction's SVG as markup, pins the font, and shows Pele's limit error.
#endregion
#region Design
// Rendered with Blazor's HtmlRenderer, the same harness as UseCaseDiagram. The markup is exactly
// RamaniSequenceDiagram.Render's SVG because the drawing happens in C# with the Arial table.
// The component is aliased. TimeWarp.Ramani.Interactions.SequenceDiagram is the Mermaid emitter.
#endregion

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TimeWarp.Ramani.Interactions;
using TimeWarp.Ramani.Interactions.Pele;
using BlazorSequenceDiagram = TimeWarp.Ramani.Blazor.SequenceDiagram;

namespace RamaniPeleTests.Component;

[TestTag("Component")]
public class SequenceDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SequenceDiagram_Given_>();

  public static async Task Definition_Should_RenderTheSvgAsMarkup()
  {
    InteractionDefinition definition = Pair();

    string html = await Render(new Dictionary<string, object?> { [nameof(BlazorSequenceDiagram.Definition)] = definition });

    string svg = RamaniSequenceDiagram.Render(definition).Svg;
    html.ShouldContain(svg);
    html.ShouldStartWith("<div class=\"ramani-sequence-diagram\"");
    html.ShouldContain("style=\"--pele-font: Arial, &#x27;Liberation Sans&#x27;, sans-serif;\"");
    html.ShouldContain("data-interaction=\"pair\"");
    html.ShouldContain(">call<");
    html.ShouldContain("pele-message");
    html.ShouldContain("pele-activation");
  }

  public static async Task Attributes_Should_MergeClassAndStyle()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(BlazorSequenceDiagram.Definition)] = Pair(),
      [nameof(BlazorSequenceDiagram.Options)] = new SequenceDiagramOptions { ShowTitle = false },
      ["class"] = "wide",
      ["style"] = "max-width:40rem",
      ["id"] = "pair",
    });

    html.ShouldContain("class=\"ramani-sequence-diagram wide\"");
    html.ShouldContain("--pele-font: Arial, &#x27;Liberation Sans&#x27;, sans-serif;max-width:40rem");
    html.ShouldContain("id=\"pair\"");
    html.ShouldContain("<svg");
  }

  public static async Task OutputLimit_Should_ShowTheError()
  {
    string html = await Render(new Dictionary<string, object?>
    {
      [nameof(BlazorSequenceDiagram.Definition)] = Pair(),
      [nameof(BlazorSequenceDiagram.RenderOptions)] = new RenderOptions { OutputLimit = 10 },
    });

    html.ShouldNotContain("<svg");
    html.ShouldContain("<p class=\"ramani-sequence-diagram-error\" role=\"alert\">");
    html.ShouldContain("limit of 10 characters");
  }

  private static InteractionDefinition Pair() =>
    Interaction.Named("pair")
      .Lifeline("a")
      .Lifeline("b")
      .Call("call", "a", "b")
      .Reply("reply", "b", "a", "call")
      .Build();

  private static async Task<string> Render(Dictionary<string, object?> parameters)
  {
    ServiceCollection services = new();
    services.AddLogging();
    await using ServiceProvider provider = services.BuildServiceProvider();
    ILoggerFactory loggerFactory = provider.GetRequiredService<ILoggerFactory>();
    await using HtmlRenderer renderer = new(provider, loggerFactory);
    return await renderer.Dispatcher.InvokeAsync(async () =>
    {
      Microsoft.AspNetCore.Components.Web.HtmlRendering.HtmlRootComponent root =
        await renderer.RenderComponentAsync<BlazorSequenceDiagram>(ParameterView.FromDictionary(parameters));
      return root.ToHtmlString();
    });
  }
}
