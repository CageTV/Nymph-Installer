# Nymph Installer API contract (for nymphnerds.com)

Installer: `NymphInstaller.exe` v4.0.16 (fork of Nolvus Dashboard).
Base URL: `https://nymphnerds.com/api/v1/installer/`
The fork builds this from `[Nymph] ApiUrl = https://nymphnerds.com/` and `[Nymph] Version = v1`.
All routes are relative to that base URL.

## 1. Authentication (what the fork sends today)

### API calls (`/api/v1/installer/*`)
- Today the fork sends **no auth header and no cookie** on API calls.
  The API client is created with `ApiManager.Init(ApiUrl, ApiVersion)` (no token service).
  Headers sent: `Accept: application/json` only.
- So all `/api/v1/installer/*` GETs must be reachable without login for now, OR
  ask us and we add the site session cookie / `Authorization: Bearer <token>` to API calls.
- The site's normal login (`nnsid` cookie) and `Authorization: Bearer <token>` /
  `X-NN-Token` are already accepted by the site, so making these routes public-read
  or accepting the cookie/Bearer later both work.
- The fork does **not** call `getnolvuslist` or `getnolvusfiles`.
  The list route is `getnolvusversions`. There is no separate "files" route in this fork.

### File downloads (package zip, mod files, stock-game zip)
- All downloads go through `FileDownloader`, not the API client.
- For URLs on the site host (`nymphnerds.com` or `*.nymphnerds.com`) the fork sends:
  - `Authorization: Bearer <token>` when an installer token is set in `NymphInstaller.ini`, and
  - `Cookie: nnsid=...` from the site sign-in (stored encrypted in `NymphInstaller.ini`).
- If neither token nor cookie exists, it stops with "Not signed in to nymphnerds.com...".
- On `401`, `303` to a login page, or an HTML body, it re-signs in once and retries.
- Credentials are **never** sent to GitHub/other hosts.
- `downloads/manifest.json` is fetched with a plain `HttpClient` (User-Agent only, no auth),
  so it must stay public.

### Conventions
- Responses: JSON, UTF-8, `Content-Type: application/json`.
- Property names are case-insensitive (Newtonsoft.Json). Plain JSON objects/arrays are fine;
  `$type` is not required.
- List routes return a JSON array. Return `[]`, not `null`, when empty.
- `DateTime`: ISO 8601, e.g. `"2026-12-16T00:00:00"`.
- Errors: for any non-2xx the installer shows the **raw response body** as the error text.
  Return a short message. Preferred JSON shape:
  `{"ExceptionMessage":"...","ExceptionType":"...","StackTrace":null}` (HTTP 4xx/5xx).
- Query string values are URL-encoded by the installer (e.g. spaces become `%20`).

## 2. Endpoints the fork calls

Method and params are exact (note the spelling of `getnolvusvarianttecrequirement`).
`GuideId` is the `Id` returned by `getnolvusversions`.

| # | Method | Route | Query params | Returns | Used when |
|---|--------|-------|--------------|---------|-----------|
| 1 | GET | `getlatestinstaller` | none | `DashBoardDTO` | Startup update check. Errors are swallowed. Must return `Version` <= `4.0.16` or the updater starts. |
| 2 | GET | `getnolvusversions` | none | `NolvusVersionDTO[]` | List screen ("Add Instance"). **Required.** |
| 3 | GET | `getnolvusvariants` | `GuideId` | `NolvusVariantDTO[]` | Selecting a list; Performance/Variant screens. Error on list select is only logged. |
| 4 | GET | `getvariantoptions` | `Variant`, `NolvusVersionId` | `NolvusOptionDTO[]` | **Required when selecting a list** (unhandled error if it fails). Minimum: `[]`. `NolvusVersionId` = list `Id`. |
| 5 | GET | `optionscount` | `Variant`, `NolvusVersionId` | `int` | Loading a saved instance / options sync. |
| 6 | GET | `getlatestpackage` | `GuideId` | `InstallPackageDTO` | Start install / state check. `InstallLink` = URL of a zip containing `InstallPackage.xml`. |
| 7 | GET | `getpackage` | `GuideId`, `Version` | `InstallPackageDTO` | Resume, report, load order, installed-instance checks. |
| 8 | GET | `getlatestpackages` | `GuideId`, `From` | `InstallPackageDTO[]` | Update check (`From` = installed version). |
| 9 | GET | `latestpackagenewgame` | `GuideId`, `CurrentVersion` | `bool` | Update prompt. |
| 10 | GET | `latestpackagenewinstall` | `GuideId`, `CurrentVersion` | `bool` | Update prompt (reinstall). |
| 11 | GET | `getgamepackage` | `Version` | `GamePackageDTO` | Stock Game step, after package load. `Version` = package `Version`. |
| 12 | GET | `getgpus` | none | `NolvusGPUDTO[]` | v6 GPU screen. |
| 13 | GET | `getnolvusvariantminrequirement` | `VariantId` | `NolvusVariantRequirementDTO[]` | v6 Performance screen (minimum requirement). |
| 14 | GET | `getnolvusvarianttecrequirement` | `VariantId` | `NolvusVariantRequirementDTO[]` | v6 Performance screen (recommended requirement). |
| 15 | GET | `getoptionchoices` | `Option`, `Variant`, `NolvusVersionId` | `NolvusOptionChoiceDTO[]` | v6 option dropdowns. Options asked: `CombatScaling`, `NerfPA`, `CombatAnimation`, `UI`, `LODs`, `Ratio`, `Antialiasing`. |
| 16 | GET | `getoptioncategories` | `Variant`, `NolvusVersionId` | `NolvusOptionCategoryDTO[]` | Options Manager (installed v6 list). |
| 17 | GET | `getoptionsbycategory` | `Variant`, `Category`, `NolvusVersionId` | `NolvusOptionDTO[]` | Options Manager. |
| 18 | GET | `getoptioncheckers` | `Option`, `Value` | `NolvusOptionCheckerDTO[]` | Options Manager validation. |
| 19 | GET | `getlatestinstallerversion` | none | JSON string | Only called by `NymphUpdater.exe` (started only if #1 reports a newer version). |
| 20 | GET | `getlatestinstallerlink` | none | JSON string | Same as #19. |
| 21 | GET | `getlatestgamepackage` | none | `GamePackageDTO` | Only called by the separate downgrader exe. |

Defined in the client but **not called** by this fork: `getdebugnolvusversions`,
`getlatestpackageversion`, `getlatestpackagesto`, `validatelogin`,
`getlatestupdaterversion`, `getlatestupdaterlink`, `getinstalledinstance`,
`getinstalledinstances`, `setinstalledinstance`.

## 3. Bare minimum to get past the dashboard

1. `GET getlatestinstaller` -> return version `4.0.16` (e.g. example below).
   If this 404s startup still continues (error is logged), but returning it is clean.
2. `GET getnolvusversions` -> return the WILD list entry.
3. `GET getvariantoptions?Variant=...&NolvusVersionId=...` -> return `[]` or the real option list.
   Without this, selecting WILD fails.

That gets to the first wizard screen. To actually start the WILD install you also need:
`getnolvusvariants`, `getlatestpackage` (+ a zip with `InstallPackage.xml`),
`getgamepackage`, `getpackage`, and the option routes (`getoptionchoices`, `getgpus`,
`getnolvusvariantminrequirement`, `getnolvusvarianttecrequirement`).
`optionscount`, `getlatestpackages`, `latestpackagenewgame`, `latestpackagenewinstall`,
`getoptioncategories`, `getoptionsbycategory`, `getoptioncheckers` are only used for
installed-instance management / options manager.

### Note on manifest.json
- `downloads/manifest.json` is used to map each **mod file name** to its download URL(s)
  (`url`, optional `urls[]`, `mirror`, `mirrorUrl`; relative URLs resolve against `SiteUrl`).
- It does **not** replace `getlatestpackage`: the installer needs an `InstallLink` zip that
  contains `InstallPackage.xml` (the mod/install list Nolvus package XML format).
  The mod files themselves can all be served from the site and listed in `manifest.json`.
- The current site catalog entry for WILD (`nymphs-savage-world`) has `download: null`,
  `files: 0`; no `InstallPackage.xml` package exists yet.

## 4. DTO examples

### DashBoardDTO - `getlatestinstaller`
```json
{
  "Id": "installer-4.0.16",
  "Version": "4.0.16",
  "DownloadLink": "",
  "UpdaterVersion": "1.0.0",
  "UpdaterLink": "",
  "UpdaterHash": ""
}
```
`Version` must not be newer than `4.0.16`, or the updater runs.

### NolvusVersionDTO[] - `getnolvusversions`
```json
[
  {
    "Id": "nymphs-savage-world",
    "Code": "WILD",
    "Name": "Nymphs Savage World",
    "Description": "Nymphs Savage World modlist",
    "Version": "1.1.5",
    "IsBeta": false,
    "Maintenance": false,
    "MaintenanceReason": "",
    "Image": "https://nymphnerds.com/images/modlists/nymphs-savage-world.jpg",
    "MinCPU": "", "MaxCPU": "",
    "MinGPU": "", "MaxGPU": "",
    "MinRAM": "", "MaxRAM": "",
    "MinVRAM": "", "MaxVRAM": "",
    "ModsStorageSpace": "500 GB",
    "ArchiveStorageSpace": "500 GB"
  }
]
```
- `Id` is used as `GuideId` and `NolvusVersionId` in all later calls. Keep it URL-safe.
- `Name` becomes the instance folder name (`Instances\<Name>`).
- `Image` is a public image URL (optional, may be `""`).

### NolvusVariantDTO[] - `getnolvusvariants`
```json
[
  {
    "Id": "wild-default",
    "Name": "Default",
    "FullName": "WILD - Default",
    "Textures": "",
    "Trees": "",
    "Cities": "",
    "Beta": false,
    "Display": true,
    "Note": ""
  }
]
```
The `Name` of the selected variant is sent as `Variant` in later calls.
If this route fails on list select, the fork keeps its default (`Ultra`) and still calls
`getvariantoptions` with it, so accept that value too or return variant `Ultra`.

### NolvusOptionDTO[] - `getvariantoptions`
```json
[
  {
    "Id": "opt-lods",
    "Name": "LODs",
    "FriendlyName": "LODs",
    "Beta": false,
    "NewGameRequired": false,
    "Category": "Performance",
    "Manageable": true,
    "DefaultValue": "High",
    "DataType": "String"
  }
]
```
Minimum: `[]`. If you send options, the v6 screens ask `getoptionchoices` only for options
that exist (e.g. `LODs`, `Ratio`, `Antialiasing`, `CombatAnimation`, `UI`, `CombatScaling`,
`NerfPA`, plus flags like `SREX`, `Nudity`, `AlternateLeveling`, `Gore`, `Controller`,
`WeaponTrail`, `DownScaling`).

### NolvusOptionChoiceDTO[] - `getoptionchoices`
```json
[
  { "Id": "choice-high", "Beta": false, "Value": "High" }
]
```
`Value` is sent back as `Value` to `getoptioncheckers` and used in option logic.
The dropdowns show `Value`.

### NolvusOptionCategoryDTO[] - `getoptioncategories`
```json
[ { "Id": "cat-performance", "Name": "Performance" } ]
```

### NolvusOptionCheckerDTO[] - `getoptioncheckers`
```json
[
  {
    "Id": "chk-1",
    "OptionName": "LODs",
    "OptionFriendlyName": "LODs",
    "Value": "High",
    "FormattedValue": "High",
    "Accept": true
  }
]
```

### NolvusGPUDTO[] - `getgpus`
```json
[
  { "Id": "gpu-1", "Vendor": "NVIDIA", "Name": "GeForce RTX 4070", "VRAM": 12, "Index": 0 }
]
```
`VRAM` is in GB (int).

### NolvusVariantRequirementDTO[] - `getnolvusvariantminrequirement` / `getnolvusvarianttecrequirement`
```json
[
  {
    "Id": "req-min",
    "CPU": "Intel Core i5",
    "VRAM": 8,
    "InstallationSize": 500,
    "DownloadSize": 250,
    "SREX": false,
    "Width": 1920,
    "Height": 1080,
    "GPUVendor": "NVIDIA",
    "GPUName": "GeForce RTX 3060",
    "GPUVram": 8,
    "GPUIndex": 0,
    "Lods": "High"
  }
]
```
Return at least one row; the Performance screen uses the first/selected variant's Id
from `getnolvusvariants` as `VariantId`.

### InstallPackageDTO - `getlatestpackage` / `getpackage` / `getlatestpackages[]`
```json
{
  "Id": "wild-1.1.5",
  "Name": "Nymphs Savage World",
  "Version": "1.1.5",
  "InstallLink": "https://nymphnerds.com/dl.php?file=wild/InstallPackage-1.1.5.zip",
  "UpdateLink": "",
  "LastUpdate": "2026-12-16T00:00:00",
  "InstallerVersion": "4.0.16",
  "Active": true,
  "IsBeta": false,
  "NewGame": false,
  "DevLink": ""
}
```
- `InstallLink`: URL to a **zip containing `InstallPackage.xml`**. Downloaded with the site
  session cookie/Bearer token. Non-site hosts get no credentials.
- `InstallerVersion`: must be <= `4.0.16`, else the fork shows "Dashboard Version Error".
- `Version`: stored as the installed instance version; passed to `getgamepackage?Version=`.
- `UpdateLink`: only used by the update flow; can be `""`.
- `LastUpdate`: ISO 8601 date. `Id`: package id (optional but include it).
- `Active` / `IsBeta` / `NewGame` / `DevLink`: include with the values above.

### GamePackageDTO - `getgamepackage` / `getlatestgamepackage`
```json
{
  "Id": "stockgame-ae",
  "Name": "StockGameAE",
  "DownloadLink": "https://nymphnerds.com/dl.php?file=game/StockGameAE.zip",
  "Game": "Skyrim"
}
```
`DownloadLink` is downloaded to `<DownloadDir>/<Name>.zip` and processed by the Stock Game
manager. It expects the stock-game package zip with its `GameManifest` data.

### InstalledInstanceDTO (client only, not called today)
```json
{ "Id": "1", "Name": "Nymphs Savage World", "InstallDate": "2026-12-16T00:00:00" }
```
`setinstalledinstance` is `POST` with JSON body `{ "Name": "...", "InstallDate": "...", "UserName": "..." }`.

## 5. Suggested next step
Implement `getlatestinstaller`, `getnolvusversions`, `getnolvusvariants`,
`getvariantoptions` (can return `[]`), and `getlatestpackage` with an `InstallLink` zip
containing `InstallPackage.xml` built from WILD, then run the installer to confirm the flow.
