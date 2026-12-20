"""
Nymph List Builder - Wabbajack distribution builder.

Builds a Wabbajack modlist file (.wabbajack) from the same MO2 instance and
profile as the Nymph package. It writes a Wabbajack .compiler_settings file and
runs the official Wabbajack CLI (wabbajack-cli compile), which does the hash
matching and archive checks itself.

Usage:
  python build_wabbajack.py --instance <MO2 folder> [--profile <name>]
      --output <folder> [--version <x.y.z>] [--name <modlist name>]
      [--author <name>] [--website <url>] [--readme <url>] [--description <text>]
      [--image <file>] [--community <url>] [--machine-url <url>]
      [--additional-profiles <p1;p2>] [--downloads <folder>]
      [--nsfw] [--texture-recompression] [--auto-report]
      [--domain <nexus game domain>] [--wabbajack-cli <path to wabbajack-cli.exe>]
      [--no-download]
      [--mod-overrides <file with include|<mod> and skip|<mod> lines>]
      [--tree-overrides <file with ignore|<path>, nomatchinclude|<path>,
          include|<path>, none|<path> lines, relative to the MO2 root>]

Writes to --output:
  <Name>.wabbajack, <Name>.compiler_settings, wabbajack_report.json

Notes:
  - The Wabbajack CLI is taken from --wabbajack-cli, from the bundled Nymph
    build at <app>\\Tools\\Wabbajack\\cli\\wabbajack-cli.exe, from PATH, or it
    is downloaded once from the official GitHub release (pinned + SHA-256).
    The bundled Nymph build is a patched Wabbajack (see wabbajack_fork/): it
    also allows https://nymphnerds.com/ direct URLs in its allow-list.
  - Only mods whose archive has a usable download source are kept: Nexus
    modID + fileID, or a direct URL on Wabbajack's public server whitelist
    (plus the Nymph hosts when the bundled patched CLI is used).
    Other enabled mods are added to the compiler settings "Ignore" list so the
    compile does not fail.
  - Leftover files of kept mods that do not match their archive are inlined
    into the .wabbajack (compiler settings "NoMatchInclude") unless
    --no-include-unmatched is passed.
  - --mod-overrides adds per-mod choices on top of those defaults: include|<mod>
    puts the mod in the compiler settings "Include" list (its files are inlined
    even when it has no download source); skip|<mod> puts it in "Ignore".
  - MO2 runtime entries at the instance root (ModOrganizer.exe, dlls, tools,
    plugins, Stock Game, ...) go to "NoMatchInclude" by default, so the built
    list installs a complete Mod Organizer 2 setup. Temporary folders
    (__temp__, logs, crashDumps, overwrite, webcache) are left out.
  - --tree-overrides sets a mode for a path relative to the MO2 root (like the
    Wabbajack list tree): ignore|<path>, nomatchinclude|<path>, include|<path>.
    none|<path> drops the default root NoMatchInclude for that path.
  - Before the CLI runs, the script stops when the MO2 logs are locked
    (Mod Organizer 2 is open) or when the MO2 Tools folder holds archives.
  - On failure the last lines say "STOPPER: <reason>" in plain words.
  - Nexus archive checks need a Nexus key. The script uses NEXUS_API_KEY if it
    is set; otherwise it reads the Nexus key saved by the Nymph Installer sign-in
    (NymphInstaller.ini beside the app). The key is never stored in settings or
    printed.
"""

import argparse
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import traceback
import urllib.request
import zipfile
from datetime import datetime
from pathlib import Path

HERE = Path(__file__).resolve().parent
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))

from nymph_vault import download_meta, meta_ini  # noqa: E402
from nymph_vault.mo2_instance import InvalidInstanceError, open_instance, resolve_profile  # noqa: E402
from nymph_vault.modlist_txt import read_modlist  # noqa: E402

WJ_TAG = "4.3.2.2"
WJ_ZIP_URL = "https://github.com/wabbajack-tools/wabbajack/releases/download/%s/%s.zip" % (WJ_TAG, WJ_TAG)
WJ_ZIP_SHA256 = "ed0b2400fdcc3d075cb3d012a818b88a499dd536e8195680586b28bb493436d1"
ALLOWLIST_URL = "https://raw.githubusercontent.com/wabbajack-tools/opt-out-lists/master/ServerWhitelist.yml"
NYMPH_ALLOWED_PREFIXES = ["https://nymphnerds.com/", "https://www.nymphnerds.com/"]
ALLOWED_SOURCES_FILE = "allowed-sources.txt"

MO2_GAME_TO_WJ = {
    "skyrimse": "SkyrimSpecialEdition",
    "skyrimspecialedition": "SkyrimSpecialEdition",
    "skyrim": "Skyrim",
    "skyrimvr": "SkyrimVR",
    "fallout4": "Fallout4",
    "fallout4vr": "Fallout4VR",
    "falloutnv": "FalloutNewVegas",
    "falloutnewvegas": "FalloutNewVegas",
    "fallout3": "Fallout3",
    "oblivion": "Oblivion",
    "oblivionremastered": "OblivionRemastered",
    "morrowind": "Morrowind",
    "starfield": "Starfield",
    "enderalse": "EnderalSpecialEdition",
    "enderalspecialedition": "EnderalSpecialEdition",
    "enderal": "Enderal",
    "stardewvalley": "StardewValley",
    "cyberpunk2077": "Cyberpunk2077",
    "baldursgate3": "BaldursGate3",
    "valheim": "Valheim",
    "fallout4london": "Fallout4London",
}

WJ_GAME_ENUMS = {
    "morrowind", "oblivion", "fallout3", "falloutnewvegas", "skyrim", "enderal",
    "skyrimspecialedition", "fallout4", "skyrimvr", "fallout4vr", "darkestdungeon",
    "dishonored", "witcher", "witcher3", "stardewvalley", "kingdomcomedeliverance",
    "mechwarrior5mercenaries", "nomanssky", "dragonageorigins", "dragonage2",
    "dragonageinquisition", "kasp", "enderalspecialedition", "terraria",
    "cyberpunk2077", "sims4", "dragonsdogma", "karrynsprison",
    "mountandblade2bannerlord", "valheim", "moddingtools", "finalfantasy7remake",
    "baldursgate3", "starfield", "stalker2", "sevendaystodie", "oblivionremastered",
    "fallout76", "fallout4london", "warhammer40kdarktide", "kotor2", "vtmb", "vtmb2",
    "kingdomcomedeliverance2", "dragonsdogma2", "nieraautomata",
    "americanmcgeesalice", "alicemadnessreturns", "duneawakening",
}
WJ_GAME_ENUMS.discard("kasp")


def emit(line=""):
    print(line, flush=True)


def _fetch_text(url, timeout=30):
    req = urllib.request.Request(url, headers={"User-Agent": "Nymph-List-Builder"})
    with urllib.request.urlopen(req, timeout=timeout) as response:
        return response.read().decode("utf-8", errors="replace")


def load_allow_prefixes():
    """Allowed download URL prefixes from Wabbajack's public server whitelist.
    Returns None when the list cannot be read (the check is then skipped)."""
    try:
        text = _fetch_text(ALLOWLIST_URL)
    except Exception as ex:
        emit("  note: could not read the Wabbajack server whitelist (%s); direct URLs are not pre-checked" % ex)
        return None
    prefixes = []
    in_section = False
    for raw in text.splitlines():
        line = raw.rstrip()
        stripped = line.strip()
        if stripped == "AllowedPrefixes:":
            in_section = True
            continue
        if in_section:
            if line and not line[0].isspace() and not stripped.startswith("#"):
                break
            if not stripped.startswith("- "):
                continue
            value = stripped[2:].strip()
            if " #" in value:
                value = value.split(" #", 1)[0].strip()
            if value:
                prefixes.append(value)
    if not prefixes:
        emit("  note: Wabbajack server whitelist had no prefixes; direct URLs are not pre-checked")
        return None
    return prefixes


def cli_allows_extra_prefixes(cli_path):
    """True when the CLI is the Nymph Wabbajack build (it reads allowed-sources.txt beside it)."""
    if cli_path is None:
        return False
    return (Path(cli_path).parent / ALLOWED_SOURCES_FILE).is_file()


def load_extra_allow_prefixes(cli_path):
    """Extra URL prefixes allowed by the Nymph Wabbajack CLI (same rules as NymphAllowList.cs)."""
    prefixes = []
    for prefix in NYMPH_ALLOWED_PREFIXES:
        if prefix not in prefixes:
            prefixes.append(prefix)
    for raw in os.environ.get("WABBAJACK_EXTRA_ALLOWED_PREFIXES", "").split(";"):
        value = raw.strip()
        if value.startswith(("http://", "https://")) and value not in prefixes:
            prefixes.append(value)
    try:
        side_file = Path(cli_path).parent / ALLOWED_SOURCES_FILE
        lines = side_file.read_text(encoding="utf-8", errors="replace").splitlines()
    except OSError:
        lines = []
    for raw in lines:
        value = raw.strip()
        if not value or value.startswith("#"):
            continue
        if value.startswith(("http://", "https://")) and value not in prefixes:
            prefixes.append(value)
    return prefixes


def read_mo2_game_name(instance_root):
    ini_path = Path(instance_root) / "ModOrganizer.ini"
    if not ini_path.is_file():
        return None
    try:
        import configparser
        parser = configparser.ConfigParser(strict=False, interpolation=None)
        parser.read(ini_path, encoding="utf-8-sig")
        if "General" in parser:
            return (parser["General"].get("gamename") or "").strip() or None
    except Exception:
        pass
    return None


def resolve_game(args, instance):
    if args.game:
        for key, value in MO2_GAME_TO_WJ.items():
            if key == args.game.strip().lower():
                return value
        if args.game.strip().lower() in WJ_GAME_ENUMS:
            return args.game.strip()
        raise InvalidInstanceError("Unknown Wabbajack game '%s'" % args.game)

    mo2_game = read_mo2_game_name(instance.root)
    if mo2_game:
        mapped = MO2_GAME_TO_WJ.get(mo2_game.strip().lower())
        if mapped:
            return mapped

    domain = (args.domain or "").strip().lower()
    if domain in MO2_GAME_TO_WJ:
        return MO2_GAME_TO_WJ[domain]
    if domain in WJ_GAME_ENUMS:
        return domain

    emit("  note: game not found in ModOrganizer.ini or --domain; using SkyrimSpecialEdition")
    return "SkyrimSpecialEdition"


def read_mod_overrides(path):
    """Reads 'include|Mod Name' and 'skip|Mod Name' lines from a text file."""
    include = []
    skip = []
    if not path:
        return include, skip
    file_path = Path(path)
    if not file_path.is_file():
        raise RuntimeError("Mod override file not found: %s" % file_path)
    for raw in file_path.read_text(encoding="utf-8-sig").splitlines():
        line = raw.strip()
        if not line or line.startswith("#") or "|" not in line:
            continue
        kind, name = line.split("|", 1)
        kind = kind.strip().lower()
        name = name.strip()
        if not name:
            continue
        if kind == "include":
            include.append(name)
        elif kind == "skip":
            skip.append(name)
    return include, skip


TREE_MODES = {"ignore": "ignore", "nomatchinclude": "nomatchinclude", "include": "include", "none": "none"}


def read_tree_overrides(path):
    """Reads 'ignore|path', 'nomatchinclude|path', 'include|path' and 'none|path' lines."""
    result = []
    if not path:
        return result
    file_path = Path(path)
    if not file_path.is_file():
        raise RuntimeError("Tree override file not found: %s" % file_path)
    for raw in file_path.read_text(encoding="utf-8-sig").splitlines():
        line = raw.strip()
        if not line or line.startswith("#") or "|" not in line:
            continue
        kind, rel = line.split("|", 1)
        kind = kind.strip().lower()
        rel = rel.strip().replace("/", "\\").strip("\\")
        if not rel:
            continue
        mode = TREE_MODES.get(kind)
        if mode is None:
            continue
        result.append((mode, rel))
    return result


SKIP_REASON = "skipped in List Builder"


def classify_mods(instance, profile, allow_prefixes, force_include=(), force_skip=(), downloads_dir=None):
    """Splits the enabled mods into kept (with source) and ignored (with reason).
    force_include mods are always inlined; force_skip mods are always left out."""
    entries = read_modlist(instance.profile_dir(profile))
    enabled = {e.name.lower(): e.name for e in entries if not e.is_separator and e.enabled}
    include_set = set()
    skip_set = set()
    unknown_include = []
    unknown_skip = []
    for raw_name in force_include:
        actual = enabled.get((raw_name or "").strip().lower())
        if actual is None:
            unknown_include.append(raw_name)
        else:
            include_set.add(actual)
    for raw_name in force_skip:
        actual = enabled.get((raw_name or "").strip().lower())
        if actual is None:
            unknown_skip.append(raw_name)
        else:
            skip_set.add(actual)
    include_set -= skip_set

    kept = []
    ignored = {}
    sources = {}

    for entry in entries:
        if entry.is_separator or not entry.enabled:
            continue
        name = entry.name
        mod_dir = instance.mod_dir(name)
        if name in skip_set:
            ignored[name] = SKIP_REASON
            continue
        if name in include_set:
            if not mod_dir.is_dir():
                ignored[name] = "mod folder missing in mods/ (cannot include)"
                continue
            kept.append(name)
            sources[name] = "include"
            continue
        if not mod_dir.is_dir():
            ignored[name] = "mod folder missing in mods/"
            continue

        mod_meta = meta_ini.read_mod_meta(mod_dir)
        if not mod_meta or not mod_meta.installation_file:
            ignored[name] = "no source archive in meta.ini"
            continue

        download_root = Path(downloads_dir) if downloads_dir else instance.downloads_dir
        archive = download_root / mod_meta.installation_file
        if not archive.is_file():
            ignored[name] = "archive missing from downloads"
            continue

        archive_meta = download_meta.read_meta(archive)
        if archive_meta is None:
            ignored[name] = "archive has no .meta file"
            continue

        nex_id = archive_meta.nexus_mod_id
        nex_file = archive_meta.nexus_file_id
        url = (archive_meta.url or "").strip()

        if nex_id and nex_file:
            game_name = (archive_meta.game_name or "").strip().lower()
            if game_name and game_name not in MO2_GAME_TO_WJ and game_name not in WJ_GAME_ENUMS:
                ignored[name] = "Nexus .meta has an unknown gameName (%s)" % archive_meta.game_name
                continue
            kept.append(name)
            sources[name] = "nexus"
        elif url:
            if "nexusmods.com" in url.lower():
                ignored[name] = "Nexus .meta has no file id (cannot use as direct URL)"
                continue
            if allow_prefixes is not None and not any(url.startswith(p) for p in allow_prefixes):
                ignored[name] = "direct URL is not on the Wabbajack server whitelist (the Nymph Wabbajack CLI allows nymphnerds.com)"
                continue
            kept.append(name)
            sources[name] = "direct"
        else:
            ignored[name] = "no download source in .meta (no Nexus id or direct URL)"

    return kept, ignored, sources, unknown_include, unknown_skip


def read_cli_log(cli_path, max_lines=3000):
    """Last lines of the Wabbajack CLI log file, if it exists."""
    try:
        logs_dir = Path(cli_path).parent / "logs"
        if not logs_dir.is_dir():
            return ""
        candidates = sorted(logs_dir.glob("*.log"), key=lambda p: p.stat().st_mtime, reverse=True)
        if not candidates:
            return ""
        lines = candidates[0].read_text(encoding="utf-8", errors="replace").splitlines()
        return "\n".join(lines[-max_lines:])
    except OSError:
        return ""


_LOG_PREFIX_RE = re.compile(r"^\d{2}:\d{2}:\d{2}\.\d+\s+\[(\w+)\]\s+(?:\(([^)]+)\)\s+)?(.*)$")


def _strip_log_prefix(line):
    m = _LOG_PREFIX_RE.match(line)
    if m:
        return m.group(1).upper(), m.group(2) or "", m.group(3).strip()
    return "", "", line.strip()


def _one_line(text, limit=320):
    value = " ".join((text or "").split())
    if len(value) > limit:
        value = value[:limit - 3] + "..."
    return value


def _archive_source_path(text, archive_name):
    """Full path of the source archive from the 'Extracting <path>' log lines."""
    pattern = re.compile(r"Extracting\s+(.+?)\s*$")
    found = ""
    lower_name = (archive_name or "").lower()
    for raw in text.splitlines():
        m = pattern.search(raw)
        if not m:
            continue
        path = m.group(1).strip()
        if ("\\" in path or "/" in path) and path.lower().endswith(lower_name):
            found = path
    return found


def write_report(out_dir, report):
    """Writes wabbajack_report.json next to the output files."""
    (Path(out_dir) / "wabbajack_report.json").write_text(json.dumps(report, indent=1), encoding="utf-8")


def describe_failure(stdout_text, cli_log_text=""):
    """Turns Wabbajack output into one plain stopper line and short detail lines."""
    both = (stdout_text or "") + "\n" + (cli_log_text or "")
    lines = [l.rstrip("\r") for l in both.splitlines()]
    details = []

    def add_detail(line, limit=300):
        value = _one_line(line, limit)
        if value and value not in details:
            details.append(value)

    # 1. Wabbajack could not examine an archive while indexing files.
    for raw in reversed(lines):
        if "Error while examining the contents of" not in raw:
            continue
        _, _, msg = _strip_log_prefix(raw)
        marker = "Error while examining the contents of "
        if marker in msg:
            msg = msg.split(marker, 1)[1]
        archive_name, _, exception_text = msg.partition("|")
        archive_name = archive_name.strip()
        source_path = _archive_source_path(both, archive_name)
        label = source_path or archive_name
        exception_text = exception_text.strip()
        exception_type = ""
        exception_msg = exception_text
        if ":" in exception_text:
            head, tail = exception_text.split(":", 1)
            if "Exception" in head:
                exception_type = head.strip()
                exception_msg = tail.strip()
        missing = re.search(r"Could not find file '([^']+)'", exception_msg)
        if missing:
            missing_name = Path(missing.group(1)).name
            stopper = ("Wabbajack stopped while reading archive %s: the unpacked file '%s' was missing (%s). "
                       "Move or rename that archive, or move it out of the MO2 folder, then build again." % (
                           label, missing_name, exception_type or "file not found"))
            add_detail("Missing unpacked file: " + missing_name)
        else:
            stopper = ("Wabbajack stopped while reading archive %s: %s. "
                       "Move or rename that archive, or move it out of the MO2 folder, then build again." % (
                           label, _one_line(exception_msg, 200) or exception_type or "unknown error"))
        if exception_type:
            add_detail("Error type: " + exception_type)
        return stopper, details

    # 2. Wabbajack refused an archive download (allow list).
    for raw in reversed(lines):
        if "is not allowed" not in raw:
            continue
        _, _, msg = _strip_log_prefix(raw)
        stopper = "Wabbajack refused an archive download: " + _one_line(msg, 220)
        add_detail("Use the bundled Nymph Wabbajack CLI (Tools\\Wabbajack\\cli\\wabbajack-cli.exe) so nymphnerds.com URLs work.")
        add_detail("For another host, add its URL prefix to allowed-sources.txt beside wabbajack-cli.exe, or mark the mod Skip.")
        return stopper, details

    # 3. Files that matched no archive and were not inlined.
    no_match_files = []
    for raw in lines:
        if " - No Match in Stack" in raw:
            _, _, msg = _strip_log_prefix(raw)
            file_part = msg.split(" - No Match in Stack", 1)[0].strip()
            if file_part and file_part not in no_match_files:
                no_match_files.append(file_part)
    if no_match_files or "Exiting due to no way to compile these files" in both:
        count = len(no_match_files)
        if count:
            stopper = "%d file(s) under the MO2 folder matched no archive and were not ignored." % count
            for item in no_match_files[:8]:
                add_detail(item)
            if count > 8:
                add_detail("... and %d more" % (count - 8))
        else:
            stopper = "Some mod files matched no archive and were not inlined."
        add_detail("Run build_wabbajack.py again so the MO2 runtime folders are ignored, mark the mod Include in List Builder, or fix the archive .meta file.")
        return stopper, details

    # 4. Nexus login / download link resolution.
    unable = []
    for raw in lines:
        if "Unable to resolve link for" in raw:
            _, _, msg = _strip_log_prefix(raw)
            item = msg.split("Unable to resolve link for", 1)[1].strip().split(".", 1)[0]
            if item and item not in unable:
                unable.append(item)
    has_no_nexus_login = "No API Key or OAuth Token found" in both
    if has_no_nexus_login or unable:
        if has_no_nexus_login:
            stopper = "Wabbajack has no Nexus login (no API key or OAuth token)."
        else:
            stopper = "Wabbajack could not resolve the download link for %d archive(s)." % len(unable)
        for item in unable[:5]:
            add_detail("No link for: " + item)
        add_detail("Sign in with Nexus in Nymph Installer Settings (gear icon), or set the NEXUS_API_KEY environment variable, then build again.")
        add_detail("If the archive is not on the Nexus, fix its .meta file or mark the mod Skip.")
        return stopper, details

    # 5. Generic fallbacks: FATAL line, unhandled exception, last ERROR line.
    for raw in reversed(lines):
        level, _, msg = _strip_log_prefix(raw)
        if level == "FATAL":
            return "Wabbajack stopped: " + _one_line(msg or raw, 300), details
        if msg.startswith("[FATAL]"):
            text = msg[len("[FATAL]"):].strip() or msg
            return "Wabbajack stopped: " + _one_line(text, 300), details
    for index, raw in enumerate(lines):
        _, _, body = _strip_log_prefix(raw)
        match = re.match(r"^Unhandled exception[:.]?\s*(.*)$", body)
        if not match:
            continue
        text = match.group(1).strip()
        if not text:
            for nxt in lines[index + 1:]:
                s = nxt.strip()
                if s and not s.startswith("at ") and not s.startswith("---"):
                    text = s
                    break
        if not text:
            continue
        ex_type, _, ex_msg = text.partition(":")
        ex_type = ex_type.strip()
        ex_msg = ex_msg.strip()
        quoted = re.search(r"'([^']+)'", ex_msg)
        file_path = quoted.group(1) if quoted else ""
        if ex_type:
            add_detail("Error type: " + ex_type)
        if "being used by another process" in ex_msg:
            if file_path:
                add_detail("Locked file: " + file_path)
            stopper = ("Wabbajack could not read %s because another program has it open. "
                       "Close Mod Organizer 2 and the game, then build again." % (file_path or "a file in the MO2 folder"))
            return stopper, details
        if "Could not find file" in ex_msg or "Could not find a part of the path" in ex_msg:
            if file_path:
                add_detail("Missing path: " + file_path)
            stopper = ("Wabbajack could not find %s while scanning the MO2 folder. "
                       "Move or rename it, then build again." % (file_path or "a file"))
            return stopper, details
        if "denied" in ex_msg.lower():
            if file_path:
                add_detail("Blocked file: " + file_path)
            stopper = ("Wabbajack cannot read %s: access denied. "
                       "Close programs that use it or fix its permissions, then build again." % (file_path or "a file"))
            return stopper, details
        stopper = "Wabbajack crashed: " + (ex_type or "unknown error")
        if ex_msg:
            stopper += ": " + _one_line(ex_msg, 220)
        return stopper, details
    last_error = ""
    for raw in lines:
        level, _, msg = _strip_log_prefix(raw)
        if level in ("ERROR", "FATAL") and msg:
            last_error = msg
    if last_error:
        return "Wabbajack error: " + _one_line(last_error, 300), details
    tail = ""
    for raw in reversed(lines):
        stripped = raw.strip()
        if not stripped or stripped.startswith("at ") or stripped.startswith("---"):
            continue
        tail = stripped
        break
    if tail:
        return "Wabbajack exited with an error. Last log line: " + _one_line(tail, 260), details
    return "Wabbajack exited with an error. See the log for details.", details


def locked_instance_logs(root):
    """Log files in <root>/logs that Wabbajack cannot open with read-only sharing (usually held by MO2)."""
    logs_dir = Path(root) / "logs"
    if not logs_dir.is_dir():
        return []
    locked = []
    if os.name != "nt":
        for path in sorted(logs_dir.glob("*.log")):
            try:
                with open(path, "rb") as fh:
                    fh.read(1)
            except OSError:
                locked.append(path)
        return locked

    import ctypes
    from ctypes import wintypes
    k32 = ctypes.WinDLL("kernel32", use_last_error=True)
    k32.CreateFileW.argtypes = [wintypes.LPCWSTR, wintypes.DWORD, wintypes.DWORD, ctypes.c_void_p,
                                wintypes.DWORD, wintypes.DWORD, wintypes.HANDLE]
    k32.CreateFileW.restype = wintypes.HANDLE
    k32.CloseHandle.argtypes = [wintypes.HANDLE]
    invalid = ctypes.c_void_p(-1).value
    for path in sorted(logs_dir.glob("*.log")):
        handle = k32.CreateFileW(str(path), 0x80000000, 1, None, 3, 0, None)
        if handle is None or handle == invalid:
            locked.append(path)
        else:
            k32.CloseHandle(handle)
    return locked


def tool_archives(root):
    """Zip/7z/rar files under <root>/Tools; Wabbajack scans them and can crash on tool archives."""
    tools_dir = Path(root) / "Tools"
    if not tools_dir.is_dir():
        return []
    found = []
    for path in tools_dir.rglob("*"):
        try:
            if path.is_file() and path.suffix.lower() in (".zip", ".7z", ".rar"):
                found.append(path)
        except OSError:
            continue
    return sorted(found)


def _sha256(path):
    digest = hashlib.sha256()
    with open(path, "rb") as fh:
        for block in iter(lambda: fh.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


ROOT_KEEP = {"mods", "profiles", "downloads", "categories.dat", "nexuscatmap.dat", "modorganizer.ini"}
ROOT_TEMP = {"__temp__", "logs", "crashdumps", "overwrite", "webcache"}


def is_backup_folder(name):
    """Top-level backup folders (for example _Stock Game 1.6.1170 backup)."""
    low = (name or "").strip().lower()
    return low.endswith("backup") or (low.startswith("_") and "backup" in low)


def default_root_backups(root):
    """Top-level backup folders that must stay out of the list."""
    result = []
    root = Path(root)
    if not root.is_dir():
        return result
    try:
        entries = sorted(root.iterdir(), key=lambda p: p.name.lower())
    except OSError:
        return result
    for entry in entries:
        if entry.is_dir() and is_backup_folder(entry.name):
            result.append(entry.name)
    return result


def default_root_no_match(root, already_ignored=()):
    """Top-level MO2 runtime files/folders that must be inlined in the list.

    A Wabbajack install only has Mod Organizer 2 and a working folder
    structure when the list carries them. NoMatchInclude inlines every file
    that no archive matches (ModOrganizer.exe, dlls, tools, plugins,
    Stock Game, ...), so the install is a complete MO2 setup."""
    skip_suffixes = (".bat", ".png", ".txt")
    already = {name.lower() for name in already_ignored}
    result = []
    root = Path(root)
    if not root.is_dir():
        return result
    try:
        entries = sorted(root.iterdir(), key=lambda p: p.name.lower())
    except OSError:
        return result
    for entry in entries:
        name = entry.name
        low = name.lower()
        if low in ROOT_KEEP or low in ROOT_TEMP or low in already:
            continue
        if entry.is_dir() and is_backup_folder(name):
            continue
        if entry.is_file() and entry.suffix.lower() in skip_suffixes:
            continue
        result.append(name)
    return result


def _tree_rel_parts(rel):
    return [part for part in rel.replace("/", "\\").split("\\") if part]


def narrow_ignore_paths(root, ignore_paths, keep_paths):
    """Replace an Ignore that contains an Include / NoMatchInclude path.

    Wabbajack applies Ignore before Include and NoMatchInclude, and Ignore
    matches the whole folder. When an Ignore path (for example tools) holds a
    path with another mode (for example tools\\sub set to Include), replace
    the Ignore with Ignores for the other entries in that folder, so the
    child mode is not shadowed."""
    keeps = [_tree_rel_parts(rel) for rel in keep_paths]
    keeps = [parts for parts in keeps if parts]
    root_path = Path(root)
    result = []
    seen = set()

    def add(rel):
        low = rel.lower()
        if low not in seen:
            seen.add(low)
            result.append(rel)

    for rel in ignore_paths:
        parts = _tree_rel_parts(rel)
        if not parts:
            continue
        prefix = [part.lower() for part in parts]
        under = [k for k in keeps if len(k) > len(prefix) and [p.lower() for p in k[:len(prefix)]] == prefix]
        if not under:
            add("\\".join(parts))
            continue

        terminals = set()
        ancestors = set()
        for k in under:
            terminals.add("\\".join(k).lower())
            for i in range(len(prefix), len(k)):
                ancestors.add("\\".join(k[:i]).lower())

        def walk(base_parts):
            try:
                entries = sorted(root_path.joinpath(*base_parts).iterdir(), key=lambda p: p.name.lower())
            except OSError:
                return
            for entry in entries:
                child = base_parts + [entry.name]
                crel = "\\".join(child)
                low = crel.lower()
                if low in terminals:
                    # The override covers this path and all paths below it.
                    continue
                if low in ancestors and entry.is_dir():
                    walk(child)
                    continue
                add(crel)

        walk(parts)
    return result


def nexus_api_key_from_ini():
    """Nexus API key saved by the Nymph Installer sign-in (NymphInstaller.ini beside the app)."""
    candidates = [HERE.parent / "NymphInstaller.ini"]
    local = os.environ.get("LOCALAPPDATA")
    if local:
        candidates.append(Path(local) / "NymphInstaller" / "NymphInstaller.ini")
    for ini in candidates:
        if not ini.is_file():
            continue
        section = ""
        try:
            with open(ini, "r", encoding="utf-8-sig", errors="replace") as fh:
                for raw in fh:
                    line = raw.strip()
                    if not line or line.startswith((";", "#")):
                        continue
                    if line.startswith("[") and line.endswith("]"):
                        section = line[1:-1].strip().lower()
                        continue
                    if section == "nexus" and "=" in line:
                        key, value = line.split("=", 1)
                        if key.strip().lower() == "apikey" and value.strip():
                            return value.strip()
        except OSError:
            continue
    return ""


def find_cli(explicit):
    candidates = []
    if explicit:
        candidates.append(Path(explicit))
    app_dir = HERE.parent
    candidates.append(app_dir / "Tools" / "Wabbajack" / "cli" / "wabbajack-cli.exe")
    candidates.append(app_dir / "Wabbajack" / "cli" / "wabbajack-cli.exe")
    for candidate in candidates:
        if candidate.is_file():
            return candidate
    from_path = shutil.which("wabbajack-cli")
    if from_path:
        return Path(from_path)
    return None


def download_cli(install_root):
    cli_dir = install_root / "cli"
    exe = cli_dir / "wabbajack-cli.exe"
    if exe.is_file():
        return exe

    install_root.mkdir(parents=True, exist_ok=True)
    zip_path = install_root / ("wabbajack-%s.zip" % WJ_TAG)
    if not zip_path.is_file() or _sha256(zip_path) != WJ_ZIP_SHA256:
        emit("Downloading the Wabbajack CLI %s (about 164 MB) from GitHub..." % WJ_TAG)
        req = urllib.request.Request(WJ_ZIP_URL, headers={"User-Agent": "Nymph-List-Builder"})
        with urllib.request.urlopen(req, timeout=120) as response, open(zip_path, "wb") as out:
            total = int(response.headers.get("Content-Length") or 0)
            done = 0
            mark = 0
            while True:
                chunk = response.read(1024 * 1024)
                if not chunk:
                    break
                out.write(chunk)
                done += len(chunk)
                if total and done >= mark:
                    emit("  %d%% (%d / %d MB)" % (done * 100 // total, done // 1048576, total // 1048576))
                    mark = done + max(total // 10, 1)
        actual = _sha256(zip_path)
        if actual != WJ_ZIP_SHA256:
            zip_path.unlink(missing_ok=True)
            raise RuntimeError("Wabbajack download checksum mismatch (got %s)" % actual)

    emit("Extracting the Wabbajack CLI...")
    with zipfile.ZipFile(zip_path) as zf:
        for info in zf.infolist():
            if not info.filename.startswith("cli/") or info.is_dir():
                continue
            if "/logs/" in info.filename or "/temp/" in info.filename:
                continue
            target = install_root / Path(info.filename)
            target.parent.mkdir(parents=True, exist_ok=True)
            with zf.open(info) as src, open(target, "wb") as dst:
                shutil.copyfileobj(src, dst)

    if not exe.is_file():
        raise RuntimeError("wabbajack-cli.exe was not found after extracting the Wabbajack zip")
    return exe


def safe_name(name):
    cleaned = re.sub(r"[^A-Za-z0-9._ -]+", "", name or "").strip(" .")
    return cleaned or "ModList"


def main(argv=None):
    try:
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    except Exception:
        pass

    parser = argparse.ArgumentParser(description="Build a Wabbajack modlist (.wabbajack) from an MO2 instance.")
    parser.add_argument("--instance", required=True, help="MO2 instance folder (contains mods/, profiles/, downloads/)")
    parser.add_argument("--profile", help="Profile name (default: auto-detect if only one exists)")
    parser.add_argument("--output", required=True, help="Folder for <Name>.wabbajack and reports")
    parser.add_argument("--version", default="1.0.0", help="Modlist version, numbers only (for example 1.0.0)")
    parser.add_argument("--name", default="", help="Modlist name (default: profile name)")
    parser.add_argument("--author", default="Nymph Nerds", help="Modlist author")
    parser.add_argument("--website", default="https://nymphnerds.com", help="Modlist website URL")
    parser.add_argument("--readme", default="", help="Readme URL (default: same as website)")
    parser.add_argument("--description", default="", help="Short modlist description")
    parser.add_argument("--image", default="", help="Optional 16:9 cover image path")
    parser.add_argument("--domain", default="skyrimspecialedition", help="Nexus game domain fallback")
    parser.add_argument("--game", default="", help="Wabbajack game name (default: read from the instance)")
    parser.add_argument("--wabbajack-cli", default="", help="Path to wabbajack-cli.exe")
    parser.add_argument("--no-download", action="store_true", help="Do not download the Wabbajack CLI if it is missing")
    parser.add_argument("--include-unmatched", dest="include_unmatched", action="store_true", default=True,
                        help="Inline leftover files of kept mods that do not match an archive (default)")
    parser.add_argument("--no-include-unmatched", dest="include_unmatched", action="store_false",
                        help="Let Wabbajack fail when a mod file matches no archive")
    parser.add_argument("--no-whitelist", action="store_true", help="Skip the direct URL whitelist pre-check")
    parser.add_argument("--mod-overrides", default="",
                        help="Text file with 'include|<mod name>' and 'skip|<mod name>' lines (one per line)")
    parser.add_argument("--tree-overrides", default="",
                        help="Text file with 'ignore|<path>', 'nomatchinclude|<path>', 'include|<path>' lines (relative to the MO2 root)")
    parser.add_argument("--community", default="", help="Community URL (Discord and so on)")
    parser.add_argument("--machine-url", default="", help="Wabbajack machine URL (optional)")
    parser.add_argument("--nsfw", action="store_true", help="Mark the modlist as Not Safe For Work")
    parser.add_argument("--texture-recompression", action="store_true", help="Enable Wabbajack texture recompression")
    parser.add_argument("--auto-report", action="store_true", help="Auto-generate the modlist HTML report")
    parser.add_argument("--additional-profiles", default="", help="Extra profiles to include, separated by ;")
    parser.add_argument("--downloads", default="", help="Downloads folder (default: the MO2 setting)")
    parser.add_argument("--debug", action="store_true")
    args = parser.parse_args(argv)

    emit("Nymph List Builder - Wabbajack distribution")
    emit("Instance: %s" % args.instance)

    instance = open_instance(Path(args.instance))
    profile = resolve_profile(instance, args.profile)
    downloads_dir = instance.downloads_dir
    if (args.downloads or "").strip():
        candidate = Path(args.downloads.strip())
        if candidate.is_dir():
            downloads_dir = candidate.resolve()
        else:
            emit("  note: downloads folder not found (%s); using the MO2 setting" % candidate)
    additional_profiles = [p.strip() for p in re.split(r"[;|]", args.additional_profiles or "") if p.strip()]
    for extra_profile in additional_profiles:
        if not (Path(instance.root) / "profiles" / extra_profile).is_dir():
            emit("  WARNING: additional profile not found: %s" % extra_profile)
    emit("Profile: %s" % profile)
    emit("Downloads: %s" % downloads_dir)
    if additional_profiles:
        emit("Additional profiles: %s" % ", ".join(additional_profiles))

    version = (args.version or "").strip()
    if not re.match(r"^\d+(\.\d+){1,3}$", version):
        emit("ERROR: Wabbajack needs a number version with 2 to 4 parts, for example 1.0.0 (got '%s')." % version)
        return 2

    name = (args.name or "").strip() or profile
    file_stem = safe_name(name)
    game = resolve_game(args, instance)

    cli = find_cli(args.wabbajack_cli)
    cli_patched = cli_allows_extra_prefixes(cli)
    extra_prefixes = load_extra_allow_prefixes(cli) if cli_patched else []

    allow_prefixes = None if args.no_whitelist else load_allow_prefixes()
    if allow_prefixes is not None and extra_prefixes:
        allow_prefixes = list(allow_prefixes) + extra_prefixes

    overrides_include, overrides_skip = read_mod_overrides(args.mod_overrides)
    tree_overrides = read_tree_overrides(args.tree_overrides)
    tree_overridden = [{"path": rel, "mode": mode} for mode, rel in tree_overrides]
    for mode, rel in tree_overrides:
        emit("  tree override: %s %s" % (mode, rel))

    emit("")
    emit("Checking mod download sources...")
    kept, ignored, sources, unknown_include, unknown_skip = classify_mods(
        instance, profile, allow_prefixes, overrides_include, overrides_skip, downloads_dir=downloads_dir)
    included_mods = [name for name in kept if sources.get(name) == "include"]
    skipped_mods = [name for name, reason in ignored.items() if reason == SKIP_REASON]
    for mod_name, reason in ignored.items():
        emit("  ignored: %s (%s)" % (mod_name, reason))
    for mod_name in included_mods:
        emit("  forced include: %s" % mod_name)
    for mod_name in unknown_include:
        emit("  WARNING: include name is not an enabled mod: %s" % mod_name)
    for mod_name in unknown_skip:
        emit("  WARNING: skip name is not an enabled mod: %s" % mod_name)

    emit("")
    emit("Mods: %d kept (%d forced include), %d ignored (%d skipped)" % (
        len(kept), len(included_mods), len(ignored), len(skipped_mods)))

    out_dir = Path(args.output).resolve()
    out_dir.mkdir(parents=True, exist_ok=True)
    wj_path = out_dir / (file_stem + ".wabbajack")
    settings_path = out_dir / (file_stem + ".compiler_settings")

    def stop_build(stopper, details=()):
        emit("")
        emit("STOPPER: " + stopper)
        for detail in details:
            emit("  " + detail)
        emit("")
        emit("WABBAJACK BUILD FAILED.")
        write_report(out_dir, {
            "generatedAt": datetime.now().isoformat(timespec="seconds"),
            "instance": str(instance.root),
            "profile": profile,
            "name": name,
            "version": version,
            "game": game,
            "ok": False,
            "exitCode": 2,
            "keptMods": len(kept),
            "ignoredMods": ignored,
            "includedMods": included_mods,
            "skippedMods": skipped_mods,
            "unknownIncludeMods": unknown_include,
            "unknownSkipMods": unknown_skip,
            "treeOverrides": tree_overridden,
            "stopper": stopper,
            "stopperDetails": list(details),
            "wabbajack": str(wj_path),
            "wabbajackBytes": 0,
        })
        return 2

    if not kept:
        return stop_build("No enabled mod has a usable download source for Wabbajack, and no mod is marked Include.")

    locked_logs = locked_instance_logs(instance.root)
    if locked_logs:
        details = ["Locked file: %s" % path for path in locked_logs[:5]]
        details.append("Close Mod Organizer 2, then build again.")
        return stop_build(
            "Close Mod Organizer 2 before building. Mod Organizer has %s open, and Wabbajack cannot read it while Mod Organizer runs."
            % locked_logs[0].name, details)

    archives_in_tools = tool_archives(instance.root)
    if archives_in_tools:
        details = ["Archive: %s" % path for path in archives_in_tools[:5]]
        if len(archives_in_tools) > 5:
            details.append("... and %d more" % (len(archives_in_tools) - 5))
        details.append("Move them to a folder outside %s, then build again." % instance.root)
        return stop_build(
            "Move the archive %s out of the Mod Organizer Tools folder before building. "
            "Wabbajack scans every file in the MO2 folder and can crash on tool archives."
            % archives_in_tools[0], details)

    downloaded_cli = False
    if cli is None:
        if args.no_download:
            emit("ERROR: wabbajack-cli.exe was not found. Pass --wabbajack-cli or remove --no-download.")
            return 2
        install_root = Path(os.environ.get("LOCALAPPDATA") or str(Path.home())) / "NymphInstaller" / "Wabbajack"
        cli = download_cli(install_root)
        downloaded_cli = True
    if cli_patched:
        emit("Wabbajack CLI: %s (Nymph build; extra allowed hosts: %s)" % (cli, ", ".join(extra_prefixes)))
    else:
        emit("Wabbajack CLI: %s (official build)" % cli)

    mod_prefix = "mods\\" if os.name == "nt" else "mods/"
    no_match = [mod_prefix + mod_name for mod_name in kept
                if mod_name not in included_mods] if args.include_unmatched else []
    include_paths = [mod_prefix + mod_name for mod_name in included_mods]
    ignore_paths = [mod_prefix + mod_name for mod_name in ignored.keys()]
    # MO2 runtime entries (ModOrganizer.exe, dlls, tools, plugins, Stock Game, ...)
    # are inlined by default so a Wabbajack install is a complete MO2 setup.
    root_no_match = default_root_no_match(instance.root, ignored.keys())
    root_backups = default_root_backups(instance.root)
    ignore_paths.extend(root_backups)
    no_match.extend(root_no_match)
    for mode, rel in tree_overrides:
        key = rel.lower()
        no_match[:] = [p for p in no_match if p.lower() != key]
        include_paths[:] = [p for p in include_paths if p.lower() != key]
        ignore_paths[:] = [p for p in ignore_paths if p.lower() != key]
        if mode == "ignore":
            ignore_paths.append(rel)
        elif mode == "nomatchinclude":
            no_match.append(rel)
        elif mode == "include":
            include_paths.append(rel)
    # Ignore beats Include / NoMatchInclude in Wabbajack. Narrow an Ignore path
    # that holds a path with another mode, so the child mode is not shadowed.
    ignore_paths = narrow_ignore_paths(instance.root, ignore_paths, include_paths + no_match)

    if args.image and not Path(args.image).is_file():
        emit("  WARNING: image file not found: %s" % args.image)

    settings = {
        "ModlistIsNSFW": bool(args.nsfw),
        "Source": str(instance.root),
        "Downloads": str(downloads_dir),
        "Game": game,
        "OutputFile": str(wj_path),
        "UseGamePaths": True,
        "UseTextureRecompression": bool(args.texture_recompression),
        "OtherGames": [],
        "ModListName": name,
        "ModListAuthor": args.author,
        "ModListDescription": args.description,
        "ModListReadme": args.readme or args.website,
        "ModListWebsite": args.website,
        "ModListCommunity": args.community,
        "ModlistVersion": version,
        "Version": version,
        "PublishUpdate": False,
        "MachineUrl": args.machine_url,
        "Profile": profile,
        "AdditionalProfiles": additional_profiles,
        "NoMatchInclude": no_match,
        "Include": include_paths,
        "Ignore": ignore_paths,
        "AlwaysEnabled": [],
        "AutoGenerateReport": bool(args.auto_report),
    }
    if args.image and Path(args.image).is_file():
        settings["ModListImage"] = str(Path(args.image).resolve())

    settings_path.write_text(json.dumps(settings, indent=2), encoding="utf-8")
    emit("Settings: %s" % settings_path)
    emit("")
    emit("Running Wabbajack compile. Wabbajack hashes every file and checks every archive.")
    emit("This can take a long time on big lists.")
    emit("")

    cmd = [str(cli), "compile", "-i", str(settings_path), "-o", str(out_dir)]
    env = os.environ.copy()
    env["DOTNET_CLI_TELEMETRY_OPTOUT"] = env.get("DOTNET_CLI_TELEMETRY_OPTOUT", "1")
    nexus_key_source = ""
    nexus_key = (env.get("NEXUS_API_KEY") or "").strip()
    if nexus_key:
        nexus_key_source = "environment"
    else:
        nexus_key = nexus_api_key_from_ini()
        if nexus_key:
            nexus_key_source = "NymphInstaller.ini"
    if nexus_key:
        env["NEXUS_API_KEY"] = nexus_key
        emit("Nexus login: using the Nexus key from the Nymph Installer settings.")
    else:
        emit("Nexus login: no Nexus key found. Sign in with Nexus in Nymph Installer, then build again.")
    log_tail = []
    saw_no_nexus_login = False
    saw_unable_resolve = False
    process = subprocess.Popen(
        cmd,
        cwd=str(cli.parent),
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
        text=True,
        encoding="utf-8",
        errors="replace",
        bufsize=1,
        env=env,
    )
    try:
        for line in process.stdout:
            line = line.rstrip("\r\n")
            emit(line)
            log_tail.append(line)
            if len(log_tail) > 400:
                log_tail.pop(0)
            if "No API Key or OAuth Token found" in line:
                saw_no_nexus_login = True
            if "Unable to resolve link for" in line:
                saw_unable_resolve = True
        return_code = process.wait()
    except KeyboardInterrupt:
        process.kill()
        emit("Stopped.")
        return 130

    emit("")
    if return_code != 0:
        cli_log_text = read_cli_log(cli)
        stopper, details = describe_failure("\n".join(log_tail), cli_log_text)
        emit("STOPPER: " + stopper)
        for detail in details:
            emit("  " + detail)
        emit("")
        emit("WABBAJACK BUILD FAILED (exit code %d)." % return_code)
        report = {
            "generatedAt": datetime.now().isoformat(timespec="seconds"),
            "instance": str(instance.root),
            "profile": profile,
            "name": name,
            "version": version,
            "game": game,
            "ok": False,
            "exitCode": return_code,
            "keptMods": len(kept),
            "ignoredMods": ignored,
            "includedMods": included_mods,
            "skippedMods": skipped_mods,
            "unknownIncludeMods": unknown_include,
            "unknownSkipMods": unknown_skip,
            "rootNoMatchInclude": root_no_match,
            "rootIgnoredBackups": root_backups,
            "stopper": stopper,
            "stopperDetails": details,
            "cli": str(cli),
            "cliDownloaded": downloaded_cli,
            "cliPatched": cli_patched,
            "extraAllowedPrefixes": extra_prefixes,
            "settings": str(settings_path),
            "wabbajack": str(wj_path),
            "wabbajackBytes": 0,
            "logTail": log_tail[-30:],
        }
        write_report(out_dir, report)
        return 1

    if not wj_path.is_file():
        emit("ERROR: Wabbajack ended without an error but did not write %s" % wj_path)
        return 1

    size = wj_path.stat().st_size
    report = {
        "generatedAt": datetime.now().isoformat(timespec="seconds"),
        "instance": str(instance.root),
        "profile": profile,
        "name": name,
        "version": version,
        "game": game,
        "ok": True,
        "exitCode": 0,
        "keptMods": len(kept),
        "keptNexus": sum(1 for n in kept if sources.get(n) == "nexus"),
        "keptDirect": sum(1 for n in kept if sources.get(n) == "direct"),
        "ignoredMods": ignored,
        "includedMods": included_mods,
        "skippedMods": skipped_mods,
        "unknownIncludeMods": unknown_include,
        "unknownSkipMods": unknown_skip,
        "rootNoMatchInclude": root_no_match,
        "rootIgnoredBackups": root_backups,
        "treeOverrides": tree_overridden,
        "inlineNoMatchMods": len(no_match),
        "cli": str(cli),
        "cliDownloaded": downloaded_cli,
        "cliPatched": cli_patched,
        "extraAllowedPrefixes": extra_prefixes,
        "settings": str(settings_path),
        "wabbajack": str(wj_path),
        "wabbajackBytes": size,
    }
    write_report(out_dir, report)

    emit("WABBAJACK BUILD COMPLETE")
    emit("  Mods: %d kept (%d Nexus, %d direct URL, %d forced include), %d ignored" % (
        len(kept), report["keptNexus"], report["keptDirect"], len(included_mods), len(ignored)))
    emit("  File: %s (%d bytes)" % (wj_path, size))
    emit("  Settings: %s" % settings_path)
    if ignored:
        emit("  Ignored mods (not in the Wabbajack list): %d (see wabbajack_report.json)" % len(ignored))
    if saw_no_nexus_login:
        emit("  WARNING: no Nexus login was found. Some Nexus archives could not be checked and their")
        emit("  files were inlined into the .wabbajack. Sign in with Nexus in Nymph Installer Settings (gear icon), or set NEXUS_API_KEY,")
        emit("  and build again to get download links instead of inlined files.")
    elif saw_unable_resolve:
        emit("  WARNING: one or more archives could not be verified. Check the Wabbajack log above.")
    report["nexusLoginMissing"] = saw_no_nexus_login
    report["archiveVerifyFailed"] = saw_unable_resolve
    write_report(out_dir, report)
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except InvalidInstanceError as ex:
        emit("ERROR: %s" % ex)
        sys.exit(2)
    except Exception as ex:
        emit("ERROR: %s" % ex)
        if "--debug" in sys.argv:
            emit(traceback.format_exc())
        sys.exit(2)
