#region Purpose
// Hosts the Ramani diagram demo as a standalone Blazor WebAssembly app.
#endregion
#region Design
// StateMachineDiagram and ClassDiagram draw the SVG in C# during render, so the demo has no circuit
// and no render mode. WebAssemblyHostBuilder mounts App at #app and HeadOutlet so PageTitle reaches
// index.html. `dotnet run` serves wwwroot through Microsoft.AspNetCore.Components.Gateway and prints
// the listening URL. The launch profile binds HTTPS on 0.0.0.0:5297 and HTTP on 0.0.0.0:5296 with the
// ASP.NET development certificate. A browser on another machine opens the HTTPS URL. HTTP on a
// non-loopback address is not a secure context, so the WebAssembly runtime does not start there.
// Release publish compresses the framework files. RunAOTCompilation stays off: the first diagram
// waits on the runtime download, and ahead-of-time compilation makes that download larger.
// TaskPhaseModel emits a record named Task in this namespace, so Main names the BCL task type in full.
#endregion

namespace RamaniBlazorDemo;

public static class Program
{
  public static async System.Threading.Tasks.Task Main(string[] args)
  {
    WebAssemblyHostBuilder webAssemblyHostBuilder = WebAssemblyHostBuilder.CreateDefault(args);
    webAssemblyHostBuilder.RootComponents.Add<Components.App>("#app");
    webAssemblyHostBuilder.RootComponents.Add<HeadOutlet>("head::after");
    await webAssemblyHostBuilder.Build().RunAsync();
  }
}
