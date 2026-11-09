#region Purpose
// Hosts the Ramani diagram demo as a standalone Blazor WebAssembly app.
#endregion
#region Design
// StateMachineDiagram and ClassDiagram draw the SVG in C# during render, so the demo has no server,
// no circuit, and no render mode. WebAssemblyHostBuilder mounts App at #app and HeadOutlet so
// PageTitle reaches index.html. `dotnet run` serves wwwroot through the WebAssembly dev server and
// prints the listening URL. The launch profile binds HTTP only, so `dev run` needs no development
// certificate. Release publish compresses the framework files. RunAOTCompilation stays off: the first
// diagram waits on the runtime download, and ahead-of-time compilation makes that download larger.
// TaskPhaseModel emits a record named Task in this namespace, so Main names the BCL task type in full.
#endregion

namespace RamaniBlazorDemo;

public static class Program
{
  public static async System.Threading.Tasks.Task Main(string[] args)
  {
    WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);
    builder.RootComponents.Add<Components.App>("#app");
    builder.RootComponents.Add<HeadOutlet>("head::after");
    await builder.Build().RunAsync();
  }
}
