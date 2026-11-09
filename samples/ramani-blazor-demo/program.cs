#region Purpose
// Hosts the Ramani diagram demo as a Blazor Server app.
#endregion
#region Design
// Interactive Server is enough: StateMachineDiagram and ClassDiagram draw the SVG in C# during
// render, so prerender and the circuit produce the same markup. The launch profile binds HTTP only,
// so `dev run` needs no development certificate.
#endregion

namespace RamaniBlazorDemo;

public static class Program
{
  public static void Main(string[] args)
  {
    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
    builder.Services
      .AddRazorComponents()
      .AddInteractiveServerComponents();

    WebApplication app = builder.Build();
    app.UseAntiforgery();
    app.MapStaticAssets();
    app.MapRazorComponents<Components.App>()
      .AddInteractiveServerRenderMode();
    app.Run();
  }
}
