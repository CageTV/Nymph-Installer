# Nymph Installer

Nymph Installer is a Windows desktop app for mod lists from [Nymph Nerds](https://nymphnerds.com/). It is built on a fork of Nolvus Dashboard, the Nolvus installer (v4.0.5).

Nymph Installer uses your nymphnerds.com account, the site mod files, and the same install flow.

**Current version: 4.0.16**

[Download Nymph Installer 4.0.16](https://github.com/CageTV/Nymph-Installer/releases/download/v4.0.16/NymphInstaller-4.0.16.zip) ([release page](https://github.com/CageTV/Nymph-Installer/releases/tag/v4.0.16))

## Fork changes

- 4.0.16: orange Nymph theme, WebP cover preview, Import Wabbajack settings in the List Builder, Wabbajack folder defaults, and Nexus account sign-in in Global Settings.
- New name and look: Nymph Installer, with a new icon, splash screen, and background art. Links point to nymphnerds.com.
- New program names: `NymphInstaller.exe`, `NymphUpdater.exe`, and `NymphLauncher.exe`.
- Nymph Nerds account sign-in on the Settings page.
- Site downloads that send your session cookie or token only to nymphnerds.com and its subdomains.
- `SiteUrl`, `ApiUrl`, and `Version` in `NymphInstaller.ini`, plus `downloads/manifest.json` support for mod file links.
- Safer wizard screens, saved option values, and URL-encoded query values.
- Site API contract in [INSTALLER_API_FOR_SITE.md](INSTALLER_API_FOR_SITE.md).

## GitHub page

The page is in `docs/` and is published at https://cagetv.github.io/Nymph-Installer/.

## License

GNU General Public License v3. See [LICENSE](LICENSE). Nymph Installer is built on a fork of Nolvus Dashboard.
