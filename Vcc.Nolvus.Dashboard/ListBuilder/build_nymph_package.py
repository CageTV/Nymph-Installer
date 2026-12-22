"""
Nymph List Builder.

Builds a Nymph Installer package (InstallPackage.xml + InstallPackage.zip) from an
MO2 instance. The install rules come from the MO2 Vault recipe engine
(nymph_vault/install_recipe.py): every installed mod folder is hash-matched
against its source archive in downloads/, so FOMOD choices and renames are
captured without running any installer.

Usage:
  python build_nymph_package.py --instance <MO2 folder> [--profile <name>]
      --output <folder> [--version <list version>] [--domain <nexus game domain>]
      [--sevenzip <7z.exe path>]

Writes to --output:
  InstallPackage.xml, InstallPackage.zip (contains InstallPackage.xml),
  build_report.json

Only enabled mods with a download source (Nexus mod id + file id, or a URL in the
archive .meta) and a matching archive in downloads/ can be included.
"""

import argparse
import json
import os
import re
import subprocess
import sys
import traceback
import zipfile
import zlib
import xml.etree.ElementTree as ET
from datetime import datetime
from pathlib import Path

HERE = Path(__file__).resolve().parent
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))

from nymph_vault import download_meta, meta_ini, install_recipe  # noqa: E402
from nymph_vault.mo2_instance import InvalidInstanceError, open_instance, resolve_profile  # noqa: E402
from nymph_vault.modlist_txt import read_modlist  # noqa: E402

BASE_MASTERS = {"skyrim.esm", "update.esm", "dawnguard.esm", "hearthfires.esm", "dragonborn.esm"}
GAME_DOMAINS = {
    "skyrim": "skyrim",
    "skyrimse": "skyrimspecialedition",
    "skyrimspecialedition": "skyrimspecialedition",
    "moddingtools": "site",
    "site": "site",
}
NEXUS_DOMAIN_RE = re.compile(r"nexusmods\.com/([a-z0-9]+)/mods", re.IGNORECASE)
MODLIST_SEPARATOR = "_separator"
DEFAULT_DOMAIN = "skyrimspecialedition"

DEFAULT_MO2 = {
    "version": "2.5.2",
    "file": "Mod.Organizer-2.5.2.7z",
    "size": 149660212,
    "crc": "245ABC56",
    "url": "https://github.com/ModOrganizer2/modorganizer/releases/download/v2.5.2/Mod.Organizer-2.5.2.7z",
}



def nolvus_crc(value):
    """CRC32 as the installer writes it: upper-case hex without leading zeros (it compares the text)."""
    v = str(value or "").strip().upper().lstrip("0")
    return v or "0"

def emit(line=""):
    print(line, flush=True)


def is_ascii(text):
    return all(ord(ch) < 128 for ch in (text or ""))


def crc32_hex(path):
    crc = 0
    with open(path, "rb") as fh:
        while True:
            block = fh.read(4 * 1024 * 1024)
            if not block:
                break
            crc = zlib.crc32(block, crc)
    return "%08X" % (crc & 0xFFFFFFFF)


def _seven_zip():
    """Uses install_recipe's resolved 7-Zip (patched from --sevenzip) or auto-detect."""
    return install_recipe._find_seven_zip()


def list_archive_files(archive_path):
    """All file paths inside an archive (forward slashes, relative). None if unreadable."""
    archive_path = Path(archive_path)
    if archive_path.suffix.lower() == ".zip":
        try:
            with zipfile.ZipFile(archive_path) as zf:
                return [i.filename.replace("\\", "/") for i in zf.infolist() if not i.is_dir()]
        except Exception:
            pass

    seven_zip = _seven_zip()
    if seven_zip:
        try:
            proc = subprocess.run([seven_zip, "l", "-slt", str(archive_path)],
                                  capture_output=True, text=True, errors="replace", timeout=600)
            files = []
            started = False
            current = {}
            for line in proc.stdout.splitlines():
                if line.startswith("----------"):
                    started = True
                    continue
                if not started:
                    continue
                if line == "":
                    if current.get("Path") and current.get("Folder") != "+" and "D" not in current.get("Attributes", ""):
                        files.append(current["Path"].replace("\\", "/"))
                    current = {}
                    continue
                if " = " in line:
                    key, value = line.split(" = ", 1)
                    current[key.strip()] = value.strip()
                elif line.endswith(" ="):
                    current[line[:-2].strip()] = ""
            if current.get("Path") and current.get("Folder") != "+" and "D" not in current.get("Attributes", ""):
                files.append(current["Path"].replace("\\", "/"))
            return files
        except Exception:
            pass

    if archive_path.suffix.lower() in (".7z", ".7zip"):
        try:
            import py7zr
            with py7zr.SevenZipFile(archive_path, mode="r") as archive:
                return [n.replace("\\", "/") for n in archive.getnames()
                        if not n.endswith("/") and not n.endswith("\\")]
        except Exception:
            pass
    return None


def _dirs_of(paths):
    dirs = {""}
    for p in paths:
        parts = p.split("/")[:-1]
        for i in range(1, len(parts) + 1):
            dirs.add("/".join(parts[:i]))
    return dirs


def plan_rules(recipe_pairs, archive_files):
    """Turn (archive_path, output_path) pairs into Nymph rules.

    Tries to keep the XML small with DirectoryCopy rules where the whole archive
    directory maps 1:1 (same relative paths) to the mod folder root. Everything
    else becomes one FileCopy per file.
    """
    pairs = []
    seen = set()
    for archive_path, output_path in recipe_pairs:
        a = archive_path.replace("\\", "/").lstrip("/")
        o = output_path.replace("\\", "/").lstrip("/")
        key = (a.lower(), o.lower())
        if key in seen or not a or not o:
            continue
        seen.add(key)
        pairs.append((a, o))

    rules = []
    remaining = list(pairs)

    if archive_files:
        archive_map = {p.replace("\\", "/").lstrip("/").lower(): p.replace("\\", "/").lstrip("/")
                       for p in archive_files}
        entries = {}
        for a, o in pairs:
            entries.setdefault(a.lower(), []).append(o)

        def identity(al, prefix=""):
            # One archive file -> one output file, same relative path (minus prefix).
            outs = entries.get(al)
            if not outs or len(outs) != 1:
                return False
            rel = al[len(prefix):] if prefix else al
            return outs[0].lower() == rel

        # Whole archive == whole mod folder, same paths: the installer default (no rules).
        if archive_map and set(entries) == set(archive_map) and all(identity(al) for al in archive_map):
            return [], {"dircopy": 0, "filecopy": 0, "default": True}

        # DirectoryCopy candidates: archive dir A whose every file maps identity (minus A/) to root.
        candidates = []
        for a_dir in _dirs_of(list(archive_map.values())):
            prefix = (a_dir + "/").lower() if a_dir else ""
            under = [p for p in archive_map if p.startswith(prefix)] if prefix else list(archive_map)
            if not under:
                continue
            if all(identity(al, prefix) for al in under):
                candidates.append((len(under), a_dir, set(under)))

        candidates.sort(key=lambda c: (-c[0], -len(c[1])))
        covered = set()
        for _count, a_dir, under in candidates:
            if under & covered:
                continue
            rules.append({
                "Type": "DirectoryCopy",
                "Source": a_dir.replace("/", "\\") if a_dir else "",
                "Destination": 0,
                "DestinationDirectory": "",
                "IncludeRootDirectory": False,
            })
            covered |= under

        remaining = [(a, o) for a, o in pairs if a.lower() not in covered]

    for a, o in remaining:
        src_name = a.rsplit("/", 1)[-1]
        out_name = o.rsplit("/", 1)[-1]
        dest_dir = o.rsplit("/", 1)[0] if "/" in o else ""
        rules.append({
            "Type": "FileCopy",
            "Source": a,
            "Destination": 0,
            "DestinationDirectory": dest_dir,
            "NewFileName": "" if src_name.lower() == out_name.lower() else out_name,
        })

    counts = {
        "dircopy": sum(1 for r in rules if r["Type"] == "DirectoryCopy"),
        "filecopy": sum(1 for r in rules if r["Type"] == "FileCopy"),
        "default": False,
    }
    return rules, counts


def load_option_map(path):
    """{"Mod name": {"match": "all"|"any", "conditions": [{"option": "UI", "value": "SOULSY", "not": false}]}}.
    A shorthand value of [{"option": .., "value": ..}] or {"option": .., "value": ..} is accepted too."""
    if not path:
        return {}
    raw = json.loads(Path(path).read_text(encoding="utf-8-sig"))
    result = {}
    for name, spec in raw.items():
        if name.startswith("_"):
            continue  # "_about", "_extra" ...
        if isinstance(spec, dict) and "conditions" not in spec:
            spec = {"conditions": [spec]}
        elif isinstance(spec, list):
            spec = {"conditions": spec}
        conds = []
        for c in spec["conditions"]:
            if not c.get("option") or "value" not in c:
                raise ValueError("option map entry for %s needs option and value" % name)
            conds.append({"option": str(c["option"]), "value": str(c["value"]), "not": bool(c.get("not"))})
        result[name] = {"conditions": conds, "match": "any" if spec.get("match") == "any" else "all"}
    return result


def load_extra_mods(path):
    """"_extra": [{"name", "after", "version", "fileName", "size", "crc32", "downloadLink",
    "mirrorLink"?, "rules"? [...], "conditions"? [...], "match"? "all"|"any",
    "nexusModId"?, "nexusFileId"?, "domain"?}]  (with both Nexus ids the mod is a NexusMod)"""
    if not path:
        return []
    raw = json.loads(Path(path).read_text(encoding="utf-8-sig"))
    result = []
    for e in raw.get("_extra", []):
        for key in ("name", "version", "fileName", "size", "crc32", "downloadLink"):
            if key not in e:
                raise ValueError("_extra entry %s needs %s" % (e.get("name", "?"), key))
        rules = e.get("rules", [])
        nexus = bool(e.get("nexusModId") and e.get("nexusFileId"))
        result.append({
            "name": e["name"], "after": e.get("after", ""),
            "type": "NexusMod" if nexus else "Mod", "fileType": "NexusModFile" if nexus else "ModFile",
            "domain": e.get("domain", "skyrimspecialedition") if nexus else None,
            "nexusModId": str(e["nexusModId"]) if nexus else None,
            "nexusFileId": str(e["nexusFileId"]) if nexus else None, "version": str(e["version"]),
            "fileName": e["fileName"], "size": int(e["size"]), "crc32": str(e["crc32"]).upper(),
            "downloadLink": e["downloadLink"], "mirrorLink": e.get("mirrorLink", ""), "rules": rules,
            "counts": {"dircopy": sum(1 for r in rules if r["Type"] == "DirectoryCopy"),
                       "filecopy": sum(1 for r in rules if r["Type"] == "FileCopy"), "default": not rules},
            "matched": 0, "unresolved": [], "source": "direct",
            "conditions": [{"option": str(c["option"]), "value": str(c["value"]), "not": bool(c.get("not"))}
                           for c in e.get("conditions", [])],
            "conditionType": "any" if e.get("match") == "any" else "all",
        })
    return result


def read_load_order(profile_dir):
    path = profile_dir / "loadorder.txt"
    if not path.is_file():
        path = profile_dir / "plugins.txt"
    if not path.is_file():
        return []
    result = []
    for line in path.read_text(encoding="utf-8-sig", errors="replace").splitlines():
        plugin = line.strip()
        if not plugin or plugin.startswith("#"):
            continue
        if plugin.startswith("*"):
            plugin = plugin[1:]
        low = plugin.lower()
        if low in BASE_MASTERS or low.startswith("cc") or plugin.startswith("_"):
            continue
        result.append(plugin)
    return result


def find_mo2_software(downloads_dir):
    info = dict(DEFAULT_MO2)
    try:
        candidates = []
        for f in downloads_dir.iterdir():
            if not f.is_file():
                continue
            m = re.match(r"^Mod\.Organizer-([0-9][0-9A-Za-z.\-]*)\.(7z|7zip|zip)$", f.name, re.IGNORECASE)
            if m:
                candidates.append((m.group(1), f))
        if candidates:
            def vkey(item):
                return [int(x) if x.isdigit() else 0 for x in re.split(r"[.\-]", item[0])]
            candidates.sort(key=vkey)
            version, f = candidates[-1]
            info["version"] = version
            info["file"] = f.name
            info["size"] = f.stat().st_size
            info["crc"] = crc32_hex(f)
            meta = download_meta.read_meta(f)
            if meta and meta.url:
                info["url"] = meta.url
    except Exception:
        pass
    return info


def scan_mod(instance, name, domain_arg, caches):
    mod_dir = instance.mod_dir(name)
    if not mod_dir.is_dir():
        return None, "mod folder missing in mods/"

    mod_meta = meta_ini.read_mod_meta(mod_dir)
    if not mod_meta or not mod_meta.installation_file:
        return None, "meta.ini has no installationFile (no source archive)"

    archive_path = instance.downloads_dir / mod_meta.installation_file
    if not archive_path.is_file():
        return None, "archive missing from downloads: " + mod_meta.installation_file

    archive_meta = download_meta.read_meta(archive_path)
    if archive_meta is None:
        return None, "archive has no .meta file (no Nexus id or URL)"

    nex_id, nex_file = archive_meta.nexus_mod_id, archive_meta.nexus_file_id
    url = (archive_meta.url or "").strip()
    match = NEXUS_DOMAIN_RE.search(url) if url else None
    domain = match.group(1).lower() if match else None
    if domain is None and archive_meta.game_name:
        # MO2 writes the Nexus game of the download ("Skyrim" = LE, "ModdingTools" = site)
        domain = GAME_DOMAINS.get(archive_meta.game_name.strip().lower().replace(" ", ""))
    if domain is None:
        domain = domain_arg

    if nex_id and nex_file:
        source = "nexus"
    elif url:
        if "nexusmods.com" in url.lower():
            return None, "Nexus .meta has no file id (cannot use as direct link)"
        source = "direct"
    else:
        return None, "no download source (.meta has no Nexus id or URL)"

    result = install_recipe.compute_install_recipe(archive_path, mod_dir)
    if not result.supported:
        return None, "archive could not be extracted for hashing (" + archive_path.suffix + ")"
    if not result.matched:
        return None, "no installed files hash-match the archive"

    pairs = [(r.archive_path, r.output_path) for r in result.matched]
    unresolved = list(result.unresolved_output_paths)

    cache_key = str(archive_path)
    if cache_key not in caches["listing"]:
        caches["listing"][cache_key] = list_archive_files(archive_path)
    archive_files = caches["listing"][cache_key]
    if archive_files is None:
        # Without a listing we cannot check DirectoryCopy safely: emit FileCopy only.
        archive_files = []
        caches.setdefault("notes", []).append(
            "%s: archive listing failed (%s), using per-file rules" % (name, archive_path.name))

    rules, counts = plan_rules(pairs, archive_files)

    if any(not is_ascii(rule.get("Source", "")) for rule in rules):
        return None, "rules need non-ASCII Source paths (installer CopyRule bug)"

    if cache_key not in caches["crc"]:
        caches["crc"][cache_key] = crc32_hex(archive_path)
    crc = caches["crc"][cache_key]
    size = archive_path.stat().st_size

    version = (mod_meta.version or archive_meta.version or "1.0.0.0").strip()

    if source == "nexus":
        mod_type = "NexusMod"
        file_type = "NexusModFile"
        download_link = "https://www.nexusmods.com/%s/mods/%s" % (domain, nex_id)
        n_mod = str(nex_id)
        n_file = str(nex_file)
    else:
        mod_type = "Mod"
        file_type = "ModFile"
        download_link = url
        n_mod = None
        n_file = None
        domain = None

    return {
        "name": name,
        "type": mod_type,
        "fileType": file_type,
        "domain": domain,
        "nexusModId": n_mod,
        "nexusFileId": n_file,
        "version": version,
        "fileName": archive_path.name,
        "size": size,
        "crc32": crc,
        "downloadLink": download_link,
        "mirrorLink": "",
        "rules": rules,
        "counts": counts,
        "matched": len(pairs),
        "unresolved": unresolved,
        "source": source,
    }, None


def build_xml(groups, info_by_name, version, domain, mo2, esps):
    root = ET.Element("InstallationManifest")
    settings = ET.SubElement(root, "Settings")
    guide = ET.SubElement(settings, "Guide")
    ET.SubElement(guide, "Version").text = version

    softwares = ET.SubElement(root, "Softwares")
    soft = ET.SubElement(softwares, "Soft")
    ET.SubElement(soft, "Type").text = "ModOrganizer"
    ET.SubElement(soft, "Name").text = "Mod Organizer 2"
    ET.SubElement(soft, "Version").text = mo2["version"]
    ET.SubElement(soft, "ImagePath").text = ""
    ET.SubElement(soft, "Author").text = "Mod Organizer 2"
    ET.SubElement(soft, "Action").text = "Add"
    sfiles = ET.SubElement(soft, "Files")
    sf = ET.SubElement(sfiles, "File")
    ET.SubElement(sf, "Type").text = "ModFile"
    ET.SubElement(sf, "Name").text = mo2["file"]
    ET.SubElement(sf, "FileName").text = mo2["file"]
    ET.SubElement(sf, "Size").text = str(mo2["size"])
    ET.SubElement(sf, "CRC32").text = nolvus_crc(mo2["crc"])
    ET.SubElement(sf, "DownloadLink").text = mo2["url"]
    ET.SubElement(sf, "MirrorDownloadLink").text = ""

    categories = ET.SubElement(root, "Categories")
    mod_count = 0
    rule_count = 0
    # groups are top-to-bottom (lowest priority first) like modlist.txt;
    # the package XML lists highest priority first.
    for cat, names in reversed(groups):
        xml_mods = [info_by_name[n] for n in reversed(names) if n in info_by_name]
        if not xml_mods:
            continue
        cnode = ET.SubElement(categories, "Category")
        ET.SubElement(cnode, "Name").text = cat.strip()
        mnode = ET.SubElement(cnode, "Mods")
        for info in xml_mods:
            mn = ET.SubElement(mnode, "Mod")
            ET.SubElement(mn, "Type").text = info["type"]
            ET.SubElement(mn, "Name").text = info["name"]
            ET.SubElement(mn, "Version").text = info["version"]
            ET.SubElement(mn, "ImagePath").text = ""
            ET.SubElement(mn, "Author").text = ""
            ET.SubElement(mn, "Action").text = "Add"
            ET.SubElement(mn, "Display").text = "true"
            if info.get("conditions"):
                ET.SubElement(mn, "InstallConditionType").text = "1" if info.get("conditionType") == "any" else "0"
                cnode_c = ET.SubElement(mn, "InstallConditions")
                for cond in info["conditions"]:
                    cn = ET.SubElement(cnode_c, "Condition")
                    ET.SubElement(cn, "Type").text = "EnvironmentCondition"
                    ET.SubElement(cn, "Operator").text = "1" if cond.get("not") else "0"
                    ET.SubElement(cn, "DataToCompare").text = cond["option"]
                    ET.SubElement(cn, "ValueToCompare").text = cond["value"]
            if info["type"] == "NexusMod":
                ET.SubElement(mn, "NexusId").text = info["nexusModId"]
                ET.SubElement(mn, "Domain").text = info["domain"]
            fnode = ET.SubElement(mn, "Files")
            fn = ET.SubElement(fnode, "File")
            ET.SubElement(fn, "Type").text = info["fileType"]
            ET.SubElement(fn, "Name").text = info["fileName"]
            ET.SubElement(fn, "FileName").text = info["fileName"]
            ET.SubElement(fn, "Size").text = str(info["size"])
            ET.SubElement(fn, "CRC32").text = nolvus_crc(info["crc32"])
            ET.SubElement(fn, "DownloadLink").text = info["downloadLink"]
            ET.SubElement(fn, "MirrorDownloadLink").text = info["mirrorLink"]
            if info["fileType"] == "NexusModFile":
                ET.SubElement(fn, "NexusModId").text = info["nexusModId"]
                ET.SubElement(fn, "NexusFileId").text = info["nexusFileId"]
            if info["rules"]:
                rnode = ET.SubElement(mn, "Rules")
                for rule in info["rules"]:
                    rn = ET.SubElement(rnode, "Rule")
                    ET.SubElement(rn, "Type").text = rule["Type"]
                    ET.SubElement(rn, "Source").text = rule["Source"].replace("/", "\\")  # Windows paths for the installer
                    ET.SubElement(rn, "Destination").text = str(rule.get("Destination", 0))
                    ET.SubElement(rn, "DestinationDirectory").text = (rule.get("DestinationDirectory", "") or "").replace("/", "\\")
                    if rule["Type"] == "FileCopy":
                        ET.SubElement(rn, "NewFileName").text = rule.get("NewFileName", "")
                    elif rule["Type"] == "DirectoryCopy":
                        ET.SubElement(rn, "IncludeRootDirectory").text = "true" if rule.get("IncludeRootDirectory") else "false"
                    rule_count += 1
            mod_count += 1

    lo = ET.SubElement(root, "LoadOrder")
    for esp in esps:
        ET.SubElement(lo, "Esp").text = esp

    ET.indent(root, space=" ")
    xml_bytes = b'<?xml version="1.0" encoding="utf-8"?>\n' + ET.tostring(root, encoding="utf-8")
    return xml_bytes, mod_count, rule_count


def main(argv=None):
    try:
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    except Exception:
        pass

    parser = argparse.ArgumentParser(description="Build a Nymph Installer package from an MO2 instance.")
    parser.add_argument("--instance", required=True, help="MO2 instance folder (contains mods/, profiles/, downloads/)")
    parser.add_argument("--profile", help="Profile name (default: auto-detect if only one exists)")
    parser.add_argument("--output", required=True, help="Folder for InstallPackage.xml and InstallPackage.zip")
    parser.add_argument("--version", default="1.0.0", help="List version written to Settings/Guide/Version")
    parser.add_argument("--domain", default=DEFAULT_DOMAIN, help="Nexus game domain for mods without one in .meta")
    parser.add_argument("--sevenzip", help="Path to 7z.exe (default: auto-detect)")
    parser.add_argument("--options", help="JSON file mapping mod names to installer option conditions "
                        "(optional mods are packed even when disabled in MO2; see LIST_OPTIONS.md)")
    parser.add_argument("--debug", action="store_true")
    args = parser.parse_args(argv)

    if args.sevenzip and Path(args.sevenzip).is_file():
        install_recipe._seven_zip_path = args.sevenzip
        install_recipe._seven_zip_checked = True

    emit("Nymph List Builder - uses the MO2 Vault recipe engine")
    emit("Instance: %s" % args.instance)

    instance = open_instance(Path(args.instance))
    profile = resolve_profile(instance, args.profile)
    profile_dir = instance.profile_dir(profile)
    emit("Profile: %s" % profile)
    emit("Downloads: %s" % instance.downloads_dir)

    option_map = load_option_map(args.options)
    extra_mods = load_extra_mods(args.options)
    if option_map:
        emit("Options map: %d mods tied to installer options" % len(option_map))
    if extra_mods:
        emit("Extra mods (not in MO2): %d" % len(extra_mods))

    entries = read_modlist(profile_dir)
    # modlist.txt is top-to-bottom = lowest priority first; a separator names the
    # category of the mods listed above it.
    groups = []
    pending = []
    for entry in entries:
        if entry.is_separator:
            groups.append([entry.name[: -len(MODLIST_SEPARATOR)], pending])
            pending = []
        elif entry.enabled or entry.name in option_map:
            pending.append(entry.name)
    if pending:
        groups.append(["Core", pending])

    scan_list = []
    seen_names = set()
    for cat, names in groups:
        for name in names:
            if name not in seen_names:
                seen_names.add(name)
                scan_list.append((name, cat))

    total = len(scan_list)
    emit("Enabled mods in profile: %d" % total)
    if total == 0:
        emit("ERROR: no enabled mods found in this profile.")
        return 2
    emit("")
    emit("Hashing each mod folder against its archive. On big lists this takes a long time.")
    emit("")

    caches = {"crc": {}, "listing": {}, "notes": []}
    info_by_name = {}
    excluded = {}

    for index, (name, _cat) in enumerate(scan_list, 1):
        emit("[%d/%d] %s" % (index, total, name))
        try:
            info, reason = scan_mod(instance, name, args.domain, caches)
        except Exception as ex:
            info, reason = None, "scan error: %s" % ex
            if args.debug:
                emit(traceback.format_exc())
        if reason:
            excluded[name] = reason
            emit("    skipped: %s" % reason)
            continue
        if name in option_map:
            info["conditions"] = option_map[name]["conditions"]
            info["conditionType"] = option_map[name]["match"]
        info_by_name[name] = info
        emit("    ok: %s, %d files matched, %d rules (%d dircopy / %d filecopy)%s" % (
            info["type"], info["matched"], len(info["rules"]),
            info["counts"]["dircopy"], info["counts"]["filecopy"],
            ", %d unresolved" % len(info["unresolved"]) if info["unresolved"] else ""))

    # Mods that are not in the MO2 instance (e.g. an alternative shader plugin from a release),
    # placed right after the named mod and installed from their download link.
    for extra in extra_mods:
        placed = False
        for group in groups:
            if extra["after"] in group[1]:
                group[1].insert(group[1].index(extra["after"]) + 1, extra["name"])
                placed = True
                break
        if not placed:
            groups.append(["Core", [extra["name"]]])
        info_by_name[extra["name"]] = extra
        emit("    extra: %s (%s)" % (extra["name"], extra["fileName"]))

    esps = read_load_order(profile_dir)
    mo2 = find_mo2_software(instance.downloads_dir)

    xml_bytes, mod_count, rule_count = build_xml(
        groups, info_by_name, args.version, args.domain, mo2, esps)

    out_dir = Path(args.output)
    out_dir.mkdir(parents=True, exist_ok=True)
    xml_path = out_dir / "InstallPackage.xml"
    zip_path = out_dir / "InstallPackage.zip"
    xml_path.write_bytes(xml_bytes)
    with zipfile.ZipFile(zip_path, "w", zipfile.ZIP_DEFLATED) as zf:
        zf.write(xml_path, "InstallPackage.xml")

    included_cats = sum(1 for cat, names in groups
                        if any(n in info_by_name for n in names))
    report = {
        "generatedAt": datetime.now().isoformat(timespec="seconds"),
        "instance": str(instance.root),
        "profile": profile,
        "version": args.version,
        "domain": args.domain,
        "included": {
            "mods": mod_count,
            "categories": included_cats,
            "rules": rule_count,
            "esps": len(esps),
            "dircopyRules": sum(v["counts"]["dircopy"] for v in info_by_name.values()),
            "filecopyRules": sum(v["counts"]["filecopy"] for v in info_by_name.values()),
            "defaultMods": sum(1 for v in info_by_name.values() if v["counts"].get("default")),
            "nexusMods": sum(1 for v in info_by_name.values() if v["type"] == "NexusMod"),
            "directMods": sum(1 for v in info_by_name.values() if v["type"] == "Mod"),
        },
        "excluded": excluded,
        "notes": caches["notes"],
        "partialMods": {name: {"unresolved": len(v["unresolved"]),
                               "sample": v["unresolved"][:10]}
                        for name, v in info_by_name.items() if v["unresolved"]},
        "output": {"xml": str(xml_path), "zip": str(zip_path),
                   "xmlBytes": len(xml_bytes), "zipBytes": zip_path.stat().st_size},
    }
    (out_dir / "build_report.json").write_text(json.dumps(report, indent=1), encoding="utf-8")

    emit("")
    emit("BUILD COMPLETE")
    emit("  Included: %d mods in %d categories, %d rules (%d DirectoryCopy / %d FileCopy), %d plugins" % (
        mod_count, included_cats, rule_count,
        report["included"]["dircopyRules"], report["included"]["filecopyRules"], len(esps)))
    emit("  Nexus mods: %d, direct-URL mods: %d" % (
        report["included"]["nexusMods"], report["included"]["directMods"]))
    if excluded:
        emit("  Excluded: %d mods" % len(excluded))
        by_reason = {}
        for name, reason in excluded.items():
            by_reason.setdefault(reason, []).append(name)
        for reason, names in sorted(by_reason.items(), key=lambda kv: -len(kv[1])):
            sample = ", ".join(names[:6]) + (" ..." if len(names) > 6 else "")
            emit("    - %s (%d): %s" % (reason, len(names), sample))
    partial = [n for n, v in info_by_name.items() if v["unresolved"]]
    if partial:
        emit("  Notes: %d mods have installed files that are not in their archive (not installed by the package)" % len(partial))
        for name in partial[:10]:
            emit("    - %s: %d files, e.g. %s" % (
                name, len(info_by_name[name]["unresolved"]),
                ", ".join(info_by_name[name]["unresolved"][:3])))
        if len(partial) > 10:
            emit("    ... and %d more (see build_report.json)" % (len(partial) - 10))
    for note in caches["notes"][:10]:
        emit("  Note: " + note)
    emit("  XML: %s (%d bytes)" % (xml_path, len(xml_bytes)))
    emit("  ZIP: %s (%d bytes)" % (zip_path, zip_path.stat().st_size))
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
