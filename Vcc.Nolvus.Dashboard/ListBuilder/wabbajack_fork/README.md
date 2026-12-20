# Nymph Wabbajack fork (download allow-list and Nexus key patch)

Wabbajack only downloads direct-URL files from hosts on its public server
allow-list (`wabbajack-tools/opt-out-lists/ServerWhitelist.yml`). Custom hosts
like `nymphnerds.com` are refused when a list is compiled, and at install time
they go to the manual download queue.

This folder holds a small patch for the official Wabbajack source. It adds the
Nymph hosts to the allow-list used by both the compiler and the installer. The
patched desktop app and CLI are shipped in the Nymph Installer under
`Tools\Wabbajack\`.

- Base: Wabbajack tag `4.3.2.2` (commit `ea2b901`), GPL-3.0.
- Patch: `wabbajack-allowlist.patch`
  - Adds `Wabbajack.Networking.WabbajackClientApi/NymphAllowList.cs`.
  - Changes `Client.LoadDownloadAllowList()` to merge extra prefixes into the
    downloaded allow-list.
  - Changes `NexusApi.GetAuthInfo()` so an unusable stored Wabbajack login does
    not hide `NEXUS_API_KEY`.
  - Changes `NexusDownloader.EnsureLoginStillValid()` so a key-only login
    (no stored Wabbajack login file) validates the key instead of throwing.
- Extra prefixes, in this order:
  1. Built in: `https://nymphnerds.com/`, `https://www.nymphnerds.com/`
  2. `WABBAJACK_EXTRA_ALLOWED_PREFIXES` environment variable, separated by `;`
  3. `allowed-sources.txt` beside the executable (one URL prefix per line)

The `NEXUS_API_KEY` fallback lets the List Builder pass the Nexus key from
Nymph Installer settings to Wabbajack. Wabbajack's ban list, archive checks,
hash checking and the rest of its behaviour stay the same.

## Build

Needs Git and the .NET 10 SDK. Run from this folder:

```
python build_fork.py --output <folder>
```

The script clones the tag, applies the patch, and publishes `Wabbajack.exe`
(with `Extractors\` and `Tools\`) and `cli\wabbajack-cli.exe`.

## License

Wabbajack is licensed under GPL-3.0. The patch and the patched binaries are
distributed under the same license. Source: the tagged Wabbajack repository
plus the patch in this folder.
