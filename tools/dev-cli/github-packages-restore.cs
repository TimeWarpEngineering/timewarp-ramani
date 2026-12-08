#region Purpose
// Fills the GitHub Packages restore credential before any dev command runs.
#endregion
#region Design
// TimeWarp.Pele and TimeWarp.Taratibu are private and restore only from the github-timewarp source in nuget.config.
// NuGet reads NuGetPackageSourceCredentials_github-timewarp for that source.
// PrepareAsync copies `gh auth token` into that variable only when it is unset, so CI's value
// (from GITHUB_TOKEN) wins. Nested dotnet processes inherit it. The token is never printed.
// A missing or failing gh is not an error here: packages already in the NuGet cache restore
// without a credential, and a real 401 shows up in the restore output.
//
// CredentialsVariable:
// NuGet environment variable for the github-timewarp source in nuget.config.
//
// PrepareAsync:
// Sets CredentialsVariable from `gh auth token` when it is unset.
// Gh is missing or failed. Restore reports a 401 if the package is not cached.
#endregion

namespace DevCli;

internal static class GitHubPackagesRestore
{
  internal const string CredentialsVariable = "NuGetPackageSourceCredentials_github-timewarp";

  internal static async Task PrepareAsync()
  {
    if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(CredentialsVariable)))
      return;

    try
    {
      CommandOutput tokenCommandOutput = await Gh.Auth().Token()
        .WithNoValidation()
        .CaptureAsync()
        .ConfigureAwait(false);
      string value = FirstLine(tokenCommandOutput.Stdout);
      if (tokenCommandOutput.Success && value.Length > 0)
        Environment.SetEnvironmentVariable(CredentialsVariable, "Username=gh;Password=" + value);
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
    }
  }

  private static string FirstLine(string? text)
  {
    if (string.IsNullOrWhiteSpace(text))
      return "";

    string trimmed = text.Trim();
    int newline = trimmed.IndexOfAny(['\r', '\n']);
    return newline >= 0 ? trimmed[..newline].Trim() : trimmed;
  }
}
