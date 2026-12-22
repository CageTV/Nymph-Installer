"""
Nymph List Builder - build a Nymph install package straight from a .wabbajack.

The package installs every enabled mod exactly the way Wabbajack does: each mod
is a "WabbajackMod" whose files are produced from the Wabbajack directives
(files copied from archives, files patched from archive files with the
.wabbajack patches, files stored inside the .wabbajack, and BSAs that
Wabbajack builds). The installer downloads the .wabbajack once and reads the
patches and stored files from it.

Usage:
  python build_from_wabbajack.py --modlist <modlist json or .json.gz | .wabbajack>
      --profile-dir <folder with the profile's modlist.txt and plugins.txt>
      --base <existing InstallPackage zip: settings, softwares, conditions, extras>
      --wabbajack-url <download link of the .wabbajack>
      --wabbajack-size <bytes> --wabbajack-crc <CRC32 hex> [--wabbajack-name Nymphs.wabbajack]
      --output <InstallPackage zip>

Inside the output zip:
  InstallPackage.xml         - the package (Type WabbajackMod for Wabbajack mods)
  WabbajackDirectives.tsv    - one line per file, grouped by mod:
      mod <TAB> kind <TAB> target <TAB> size <TAB> xxhash <TAB> a <TAB> b <TAB> c
      kind F  copy from archive:   a = archive file name or @GAME:<path>, b = inner path chain (| separated)
      kind P  patch archive file:  a, b as F, c = patch id inside the .wabbajack
      kind I  stored file:         a = data id inside the .wabbajack
      kind R  stored file with path placeholders: a = data id
      kind B  build a BSA:         a = staging id, b = archive flags, c = file flags
      A target that starts with "?BSA\\<id>\\" goes to the BSA staging folder <id>.
"""

import argparse
import gzip
import io
import json
import re
import sys
import zipfile
import xml.etree.ElementTree as ET
from collections import OrderedDict, defaultdict

GAME_DOMAINS = {
    "skyrim": "skyrim",
    "skyrimse": "skyrimspecialedition",
    "skyrimspecialedition": "skyrimspecialedition",
    "moddingtools": "site",
    "site": "site",
}

# Hosts the installer cannot download from by itself: archive name -> our copy
SITE_MIRRORS = {
    "xLODGen.132.7z": "https://nymphnerds.com/installer-files/xLODGen.132.7z",
}


def load_modlist(path):
    if path.lower().endswith(".wabbajack"):
        with zipfile.ZipFile(path) as z:
            return json.loads(z.read("modlist"))
    raw = open(path, "rb").read()
    if raw[:2] == b"\x1f\x8b":
        raw = gzip.decompress(raw)
    return json.loads(raw)


def read_profile_mods(profile_dir):
    """modlist.txt (top = highest priority) -> [(category, [mods lowest first])], enabled set."""
    lines = [l.rstrip("\r\n") for l in open(profile_dir + "/modlist.txt", encoding="utf-8-sig")]
    lines = [l for l in lines if l and not l.startswith("#")]
    cats = []
    current = ("Base", [])
    cats.append(current)
    state = {}
    for line in reversed(lines):
        flag, name = line[0], line[1:]
        if name.endswith("_separator"):
            current = (name[: -len("_separator")].strip(), [])
            cats.append(current)
            continue
        state[name] = flag
        current[1].append(name)
    return [c for c in cats if c[1]], state


def read_plugins(profile_dir):
    out = []
    for l in open(profile_dir + "/plugins.txt", encoding="utf-8-sig"):
        l = l.strip()
        if l.startswith("*"):
            out.append(l[1:])
    return out


def clean(s):
    return s.replace("\t", " ").replace("\r", " ").replace("\n", " ")


def text(parent, tag, value=None):
    e = ET.SubElement(parent, tag)
    if value is not None:
        e.text = str(value)
    return e


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--modlist", required=True)
    ap.add_argument("--profile-dir", required=True)
    ap.add_argument("--base", required=True)
    ap.add_argument("--wabbajack-url", required=True)
    ap.add_argument("--wabbajack-size", required=True, type=int)
    ap.add_argument("--wabbajack-crc", required=True)
    ap.add_argument("--wabbajack-hash", default="")
    ap.add_argument("--wabbajack-name", default="Nymphs.wabbajack")
    ap.add_argument("--output", required=True)
    args = ap.parse_args()

    wj = load_modlist(args.modlist)
    archives = {a["Hash"]: a for a in wj["Archives"]}
    categories, profile_state = read_profile_mods(args.profile_dir)
    plugins = read_plugins(args.profile_dir)

    base_zip = zipfile.ZipFile(args.base)
    base = ET.fromstring(base_zip.read("InstallPackage.xml").decode("utf-8-sig"))

    # ---- what the old package knew: conditions, file CRCs, extra mods ----
    old_mods = OrderedDict()
    old_cat_of = {}
    for cat in base.find("Categories"):
        cname = cat.findtext("Name").strip()
        for m in cat.find("Mods"):
            old_mods[m.findtext("Name")] = m
            old_cat_of[m.findtext("Name")] = cname
    old_crc = {}
    for m in old_mods.values():
        for f in m.find("Files"):
            old_crc[(f.findtext("FileName"), f.findtext("Size"))] = f.findtext("CRC32")

    # ---- directives per mod ----
    bsa_owner = {}
    for d in wj["Directives"]:
        if d["$type"] == "CreateBSA":
            to = d["To"].replace("/", "\\")
            bsa_owner[d["TempID"]] = to.split("\\")[1]

    per_mod = defaultdict(list)
    archives_of = defaultdict(OrderedDict)
    skipped = defaultdict(int)

    for d in wj["Directives"]:
        t = d["$type"]
        to = d["To"].replace("/", "\\")
        parts = to.split("\\")
        if parts[0].lower() == "mods" and len(parts) > 2:
            mod, rel = parts[1], "\\".join(parts[2:])
        elif parts[0] == "TEMP_BSA_FILES" and len(parts) > 2 and parts[1] in bsa_owner:
            mod, rel = bsa_owner[parts[1]], "?BSA\\" + "\\".join(parts[1:])
        else:
            skipped[parts[0]] += 1
            continue

        size = d.get("Size", 0)
        xh = d.get("Hash", "")
        if t in ("FromArchive", "PatchedFromArchive"):
            chain = d["ArchiveHashPath"]
            arch = archives[chain[0]]
            st = arch["State"]
            if st["$type"].startswith("GameFileSourceDownloader"):
                src = "@GAME:" + st["GameFile"]
            else:
                src = arch["Name"]
                archives_of[mod][chain[0]] = arch
            inner = "|".join(p.replace("/", "\\") for p in chain[1:])
            if t == "FromArchive":
                per_mod[mod].append(("F", rel, size, xh, src, inner, ""))
            else:
                per_mod[mod].append(("P", rel, size, xh, src, inner, d["PatchID"]))
        elif t == "InlineFile":
            per_mod[mod].append(("I", rel, size, xh, d["SourceDataID"], "", ""))
        elif t == "RemappedInlineFile":
            per_mod[mod].append(("R", rel, size, xh, d["SourceDataID"], "", ""))
        elif t == "CreateBSA":
            s = d["State"]
            per_mod[mod].append(("B", rel, size, xh, d["TempID"], str(s.get("ArchiveFlags", 0)), str(s.get("FileFlags", 0))))
        else:
            skipped[t] += 1

    # archives used by more than one mod are kept after install
    use_count = defaultdict(int)
    for mod, al in archives_of.items():
        for h in al:
            use_count[h] += 1

    # ---- build the package ----
    root = ET.Element("InstallationManifest")
    root.append(base.find("Settings"))
    root.append(base.find("Softwares"))

    wjn = text(root, "Wabbajack")
    text(wjn, "FileName", args.wabbajack_name)
    text(wjn, "Size", args.wabbajack_size)
    text(wjn, "CRC32", args.wabbajack_crc.upper().lstrip("0"))
    text(wjn, "XXHash", args.wabbajack_hash)
    text(wjn, "DownloadLink", args.wabbajack_url)

    cats_el = text(root, "Categories")
    placed = set()
    stats = {"mods": 0, "kept_old": 0, "lines": 0}
    lines = []

    def file_node(files_el, arch):
        st = arch["State"]
        typ = st["$type"].split(",")[0]
        f = ET.SubElement(files_el, "File")
        name = arch["Name"]
        crc = old_crc.get((name, str(arch["Size"])), "")
        if typ == "NexusDownloader":
            text(f, "Type", "NexusModFile")
        else:
            text(f, "Type", "ModFile")
        text(f, "Name", name)
        text(f, "FileName", name)
        text(f, "Size", arch["Size"])
        text(f, "CRC32", crc)
        text(f, "XXHash", arch["Hash"])
        if typ == "NexusDownloader":
            domain = GAME_DOMAINS.get(str(st.get("GameName", "")).lower(), "skyrimspecialedition")
            text(f, "DownloadLink", "https://www.nexusmods.com/%s/mods/%s" % (domain, st["ModID"]))
            text(f, "MirrorDownloadLink")
            text(f, "NexusModId", st["ModID"])
            text(f, "NexusFileId", st["FileID"])
            text(f, "Domain", domain)
        elif name in SITE_MIRRORS:
            text(f, "DownloadLink", SITE_MIRRORS[name])
            text(f, "MirrorDownloadLink")
        elif typ == "GoogleDriveDownloader":
            text(f, "DownloadLink", "https://drive.usercontent.google.com/download?id=%s&export=download&confirm=t" % st["Id"])
            text(f, "MirrorDownloadLink")
        elif typ in ("HttpDownloader", "WabbajackCDNDownloader+State"):
            text(f, "DownloadLink", st["Url"])
            text(f, "MirrorDownloadLink")
        else:
            text(f, "DownloadLink", st.get("Url", ""))
            text(f, "MirrorDownloadLink")
            text(f, "RequireManualDownload", "true")
        if use_count[arch["Hash"]] > 1:
            text(f, "Keep", "true")

    def wj_mod_node(mods_el, name):
        old = old_mods.get(name)
        m = ET.SubElement(mods_el, "Mod")
        text(m, "Type", "WabbajackMod")
        text(m, "Name", name)
        text(m, "Version", (old.findtext("Version") if old is not None else None) or "1.0")
        text(m, "ImagePath")
        text(m, "Author")
        text(m, "Action", "Add")
        text(m, "Display", "true")
        if old is not None:
            for tag in ("Tag", "InstallConditionType", "InstallConditions"):
                e = old.find(tag)
                if e is not None:
                    m.append(e)
        files_el = text(m, "Files")
        for h, arch in archives_of[name].items():
            file_node(files_el, arch)
        for row in per_mod[name]:
            lines.append("\t".join([clean(name)] + [clean(str(x)) for x in row]))
        stats["lines"] += len(per_mod[name])
        stats["mods"] += 1
        placed.add(name)

    for cname, mods in categories:
        cat = ET.SubElement(cats_el, "Category")
        text(cat, "Name", cname)
        mods_el = text(cat, "Mods")
        for name in mods:
            enabled = profile_state.get(name) == "+"
            conditional = name in old_mods and old_mods[name].find("InstallConditions") is not None \
                and len(list(old_mods[name].find("InstallConditions"))) > 0
            if not (enabled or conditional):
                continue
            if name not in per_mod:
                if name in old_mods:
                    mods_el.append(old_mods[name])
                    placed.add(name)
                    stats["kept_old"] += 1
                continue
            wj_mod_node(mods_el, name)

    # extra mods of the old package that Wabbajack does not have (Effects 11 presets...)
    by_cat = {c.findtext("Name"): c for c in cats_el}
    for name, m in old_mods.items():
        if name in placed or name in per_mod or name in profile_state:
            continue
        cname = old_cat_of[name]
        if cname == "Nymph Tools":
            continue
        cat = by_cat.get(cname)
        if cat is None:
            cat = ET.SubElement(cats_el, "Category")
            text(cat, "Name", cname)
            text(cat, "Mods")
            by_cat[cname] = cat
        cat.find("Mods").append(m)
        placed.add(name)
        stats["kept_old"] += 1
        print("extra from old package:", name, "->", cname)

    for cat in list(cats_el):
        if len(list(cat.find("Mods"))) == 0:
            cats_el.remove(cat)

    lo = text(root, "LoadOrder")
    seen = set()
    for p in plugins:
        if p.lower() in seen:
            continue
        seen.add(p.lower())
        text(lo, "Esp", p)
    ET.indent(root, " ")
    xml = ET.tostring(root, encoding="utf-8", xml_declaration=True)

    with zipfile.ZipFile(args.output, "w", zipfile.ZIP_DEFLATED) as out:
        out.writestr("InstallPackage.xml", b"\xef\xbb\xbf" + xml)
        out.writestr("WabbajackDirectives.tsv", ("\n".join(lines) + "\n").encode("utf-8"))
        for info in base_zip.infolist():
            if info.filename not in ("InstallPackage.xml", "WabbajackDirectives.tsv"):
                out.writestr(info, base_zip.read(info.filename))

    print("mods:", stats["mods"], "kept from old package:", stats["kept_old"], "directive lines:", stats["lines"])
    print("not installed by the package (outside mods\\):", dict(skipped))


if __name__ == "__main__":
    main()
