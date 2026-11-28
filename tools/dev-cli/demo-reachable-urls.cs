#region Purpose
// Lists the HTTPS URLs a browser on this host, or on another machine, can open for the demo.
#endregion
#region Design
// The launch profile binds https://0.0.0.0:5297, which is not an address a browser can open.
// dev run prints https://localhost:5297 and one https URL for each non-loopback IPv4 address on an
// interface that is up. The port comes from the demo launch profile, and falls back to 5297 when
// that file does not name an HTTPS endpoint. HTTP stays unbound from this list: a non-loopback HTTP
// origin is not a secure context, so Blazor WebAssembly does not start there.
#endregion

namespace DevCli;

/// <summary>HTTPS URLs for the Ramani Blazor demo.</summary>
internal static class DemoReachableUrls
{
  /// <summary>Port used when the launch profile does not name an HTTPS endpoint.</summary>
  internal const int DefaultHttpsPort = 5297;

  /// <summary>Reads the HTTPS port from the demo launch profile.</summary>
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
      using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
      if (!document.RootElement.TryGetProperty("profiles", out JsonElement profiles))
        return DefaultHttpsPort;

      foreach (JsonProperty profile in profiles.EnumerateObject())
      {
        if (!profile.Value.TryGetProperty("applicationUrl", out JsonElement applicationUrlElement))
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
    catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
    {
      return DefaultHttpsPort;
    }

    return DefaultHttpsPort;
  }

  /// <summary>Builds the reachable HTTPS URLs for the addresses on this host.</summary>
  internal static IReadOnlyList<string> ForHost(int httpsPort)
  {
    return Format(HostIpv4Addresses(), httpsPort);
  }

  /// <summary>
  /// Builds <c>https://address:port</c> for each non-loopback IPv4 address, then localhost.
  /// </summary>
  internal static IReadOnlyList<string> Format(IEnumerable<IPAddress> addresses, int httpsPort)
  {
    ArgumentNullException.ThrowIfNull(addresses);
    if (httpsPort is < 1 or > 65535)
      httpsPort = DefaultHttpsPort;

    List<string> urls = [];
    HashSet<string> seen = new(StringComparer.Ordinal);
    foreach (IPAddress address in addresses)
    {
      if (address.AddressFamily != AddressFamily.InterNetwork)
        continue;
      if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.None))
        continue;

      string text = address.ToString();
      if (!seen.Add(text))
        continue;

      urls.Add(FormattableString.Invariant($"https://{text}:{httpsPort}"));
    }

    urls.Add(FormattableString.Invariant($"https://localhost:{httpsPort}"));
    return urls;
  }

  private static IEnumerable<IPAddress> HostIpv4Addresses()
  {
    foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
    {
      if (nic.OperationalStatus != OperationalStatus.Up)
        continue;

      foreach (UnicastIPAddressInformation unicast in nic.GetIPProperties().UnicastAddresses)
        yield return unicast.Address;
    }
  }
}
