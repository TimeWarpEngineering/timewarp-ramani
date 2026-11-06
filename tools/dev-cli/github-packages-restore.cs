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
#endregion

namespace DevCli;

/// <summary>Exports the GitHub Packages NuGet credential from the gh login.</summary>
internal static class GitHubPackagesRestore
{
  /// <summary>NuGet environment variable for the github-timewarp source in nuget.config.</summary>
  internal const string CredentialsVariable = "NuGetPackageSourceCredentials_github-timewarp";

  /// <summary>Sets <see cref="CredentialsVariable"/> from <c>gh auth token</c> when it is unset.</summary>
  internal static async Task PrepareAsync()
  {
    if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(CredentialsVariable)))
      return;

    try
    {
      CommandOutput token = await Shell.Builder("gh")
        .WithArguments("auth", "token")
        .WithNoValidation()
        .CaptureAsync()
        .ConfigureAwait(false);
      string value = FirstLine(token.Stdout);
      if (token.Success && value.Length > 0)
        Environment.SetEnvironmentVariable(CredentialsVariable, "Username=gh;Password=" + value);
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
      // gh is missing or failed. Restore reports a 401 if the package is not cached.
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
