using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Wabbajack.DTOs.Validation;

namespace Wabbajack.Networking.WabbajackClientApi;

/// <summary>
///     Download hosts added by the Nymph Installer build of Wabbajack.
///     Wabbajack's public allow-list lives in wabbajack-tools/opt-out-lists and
///     does not include every file host. This build adds the Nymph hosts, and
///     reads more URL prefixes from the WABBAJACK_EXTRA_ALLOWED_PREFIXES
///     environment variable (separated by ';') and from allowed-sources.txt
///     beside the executable (one URL prefix per line, '#' starts a comment).
/// </summary>
public static class NymphAllowList
{
    private static readonly string[] NymphPrefixes =
    {
        "https://nymphnerds.com/",
        "https://www.nymphnerds.com/"
    };

    public static ServerAllowList Merge(ServerAllowList? allowList)
    {
        allowList ??= new ServerAllowList();
        var prefixes = new List<string>(allowList.AllowedPrefixes ?? Array.Empty<string>());
        foreach (var prefix in ExtraPrefixes())
        {
            if (!prefixes.Contains(prefix, StringComparer.OrdinalIgnoreCase))
                prefixes.Add(prefix);
        }

        allowList.AllowedPrefixes = prefixes.ToArray();
        return allowList;
    }

    private static IEnumerable<string> ExtraPrefixes()
    {
        foreach (var prefix in NymphPrefixes)
            yield return prefix;

        var env = Environment.GetEnvironmentVariable("WABBAJACK_EXTRA_ALLOWED_PREFIXES");
        if (!string.IsNullOrWhiteSpace(env))
        {
            foreach (var raw in env.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var prefix = raw.Trim();
                if (IsHttpPrefix(prefix))
                    yield return prefix;
            }
        }

        string file;
        try
        {
            file = Path.Combine(AppContext.BaseDirectory, "allowed-sources.txt");
        }
        catch (Exception)
        {
            yield break;
        }

        if (!File.Exists(file))
            yield break;

        foreach (var raw in File.ReadLines(file))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                continue;
            if (IsHttpPrefix(line))
                yield return line;
        }
    }

    private static bool IsHttpPrefix(string value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
