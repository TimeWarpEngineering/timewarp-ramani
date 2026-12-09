#region Purpose
// Lists the HTTPS URLs a browser on this host, or on another machine, can open for the demo.
#endregion
#region Design
// The launch profile binds https://0.0.0.0:5297, which is not an address a browser can open.
// dev run prints https://localhost:5297 and one https URL for each non-loopback IPv4 address on an
// interface that is up. The port comes from the demo launch profile, and falls back to 5297 when
// that file does not name an HTTPS endpoint. HTTP stays unbound from this list: a non-loopback HTTP
// origin is not a secure context, so Blazor WebAssembly does not start there.
//
// DefaultHttpsPort:
// Port used when the launch profile does not name an HTTPS endpoint.
//
// ReadHttpsPort:
// Reads the HTTPS port from the demo launch profile.
//
// ForHost:
// Builds the reachable HTTPS URLs for the addresses on this host.
//
// Format:
// Builds `https://address:port` for each non-loopback IPv4 address, then localhost.
#endregion

namespace DevCli;

internal static class DemoReachableUrls
{
  internal const int DefaultHttpsPort = 5297;

  internal static int ReadHttpsPort(string repositoryRoot)
  {
    ArgumentNullException.ThrowIfNull(repositoryRoot);

    string path = Path.Combine(
      repositoryRoot,
      "samples",
      "ramani-blazor-demo",
      "Properties",
      "launchSettings.json");
    if (!File.Exists(path))
      return DefaultHttpsPort;

    try
    {
      using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(path));
      if (!jsonDocument.RootElement.TryGetProperty("profiles", out JsonElement profiles))
        return DefaultHttpsPort;

      foreach (JsonProperty profileJsonProperty in profiles.EnumerateObject())
      {
        if (!profileJsonProperty.Value.TryGetProperty("applicationUrl", out JsonElement applicationUrlElement))
          continue;

        string? applicationUrl = applicationUrlElement.GetString();
        if (applicationUrl is null)
          continue;

        foreach (string endpoint in applicationUrl.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
          if (!endpoint.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            continue;
          if (!Uri.TryCreate(endpoint, UriKind.Absolute, out Uri? uri) || uri.IsDefaultPort)
            continue;

          return uri.Port;
        }
      }
    }
    catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
    {
      return DefaultHttpsPort;
    }

    return DefaultHttpsPort;
  }

  internal static IReadOnlyList<string> ForHost(int httpsPort)
  {
    return Format(HostIpv4Addresses(), httpsPort);
  }

  internal static IReadOnlyList<string> Format(IEnumerable<IPAddress> addresses, int httpsPort)
  {
    ArgumentNullException.ThrowIfNull(addresses);
    if (httpsPort is < 1 or > 65535)
      httpsPort = DefaultHttpsPort;

    List<string> urls = [];
    HashSet<string> seen = new(StringComparer.Ordinal);
    foreach (IPAddress ipAddress in addresses)
    {
      if (ipAddress.AddressFamily != AddressFamily.InterNetwork)
        continue;
      if (IPAddress.IsLoopback(ipAddress) || ipAddress.Equals(IPAddress.Any) || ipAddress.Equals(IPAddress.None))
        continue;

      string text = ipAddress.ToString();
      if (!seen.Add(text))
        continue;

      urls.Add(FormattableString.Invariant($"https://{text}:{httpsPort}"));
    }

    urls.Add(FormattableString.Invariant($"https://localhost:{httpsPort}"));
    return urls;
  }

  private static IEnumerable<IPAddress> HostIpv4Addresses()
  {
    foreach (NetworkInterface nicNetworkInterface in NetworkInterface.GetAllNetworkInterfaces())
    {
      if (nicNetworkInterface.OperationalStatus != OperationalStatus.Up)
        continue;

      foreach (UnicastIPAddressInformation unicastIPAddressInformation in nicNetworkInterface.GetIPProperties().UnicastAddresses)
        yield return unicastIPAddressInformation.Address;
    }
  }
}
