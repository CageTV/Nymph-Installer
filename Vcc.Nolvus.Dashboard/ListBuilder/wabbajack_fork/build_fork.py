"""
Build the Nymph Wabbajack fork from the official source.

Wabbajack is GPL-3.0. This script clones the pinned Wabbajack tag, applies
wabbajack-allowlist.patch (adds Nymph download hosts to the allow-list and lets
NEXUS_API_KEY override an unusable stored Wabbajack login), and publishes the
desktop app and the CLI.

Usage:
  python build_fork.py --output <folder> [--source <folder>]
      [--tag 4.3.2.2] [--skip-build]

Writes to --output:
  Wabbajack.exe, Extractors/, Tools/      (desktop app, patched)
  cli/wabbajack-cli.exe                   (command line, patched)
  allowed-sources.txt, cli/allowed-sources.txt

Needs git and the .NET 10 SDK (dotnet on PATH).
"""

import argparse
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
PATCH = HERE / "wabbajack-allowlist.patch"
ALLOWED = HERE / "allowed-sources.txt"
REPO_URL = "https://github.com/wabbajack-tools/wabbajack.git"


def run(cmd, cwd=None):
    print("> " + " ".join(str(c) for c in cmd), flush=True)
    subprocess.run([str(c) for c in cmd], cwd=str(cwd) if cwd else None, check=True)


def main(argv=None):
    parser = argparse.ArgumentParser(description="Build the patched Nymph Wabbajack app and CLI.")
    parser.add_argument("--output", required=True, help="Folder for the patched Wabbajack files")
    parser.add_argument("--source", default="", help="Wabbajack source folder (default: temp folder)")
    parser.add_argument("--tag", default="4.3.2.2", help="Wabbajack release tag to build")
    parser.add_argument("--skip-build", action="store_true", help="Only write allowed-sources.txt")
    args = parser.parse_args(argv)

    out = Path(args.output).resolve()
    out.mkdir(parents=True, exist_ok=True)
    app_out = out
    cli_out = out / "cli"

    if not args.skip_build:
        src = Path(args.source).resolve() if args.source else Path(tempfile.gettempdir()) / "nymph-wabbajack-src"
        if not (src / ".git").exists():
            if src.exists() and any(src.iterdir()):
                raise SystemExit("ERROR: %s exists and is not a Wabbajack git clone." % src)
            run(["git", "clone", "--depth", "1", "--branch", args.tag, "--recurse-submodules",
                 "--shallow-submodules", REPO_URL, src])
        else:
            current = subprocess.check_output(["git", "describe", "--tags", "--always"], cwd=str(src), text=True).strip()
            if current != args.tag:
                raise SystemExit("ERROR: %s is at %s, expected tag %s. Give a clean --source folder." % (src, current, args.tag))
            if not any((src / "external" / "texgen-sharp").iterdir()):
                run(["git", "submodule", "update", "--init", "--depth", "1"], cwd=src)

        if not (src / "Wabbajack.Networking.WabbajackClientApi" / "NymphAllowList.cs").exists():
            run(["git", "apply", "--whitespace=nowarn", PATCH], cwd=src)
        else:
            print("Patch is already applied in %s" % src)

        version = args.tag
        common = [
            "--runtime", "win-x64", "--configuration", "Release",
            "/p:IncludeNativeLibrariesForSelfExtract=true", "--self-contained",
            "/p:DebugType=embedded", "/p:VERSION=" + version,
        ]
        print("Publishing the Wabbajack desktop app...", flush=True)
        run(["dotnet", "publish", src / "Wabbajack.App.Avalonia" / "Wabbajack.App.Avalonia.csproj",
             "--framework", "net10.0"] + common + ["-o", app_out])
        print("Publishing the Wabbajack CLI...", flush=True)
        run(["dotnet", "publish", src / "Wabbajack.CLI" / "Wabbajack.CLI.csproj",
             "--framework", "net10.0-windows"] + common + ["-o", cli_out])

    cli_out.mkdir(parents=True, exist_ok=True)
    # Drop debug symbols and per-run files that dotnet publish leaves behind.
    for junk in (app_out / "libSkiaSharp.pdb", cli_out / "libSkiaSharp.pdb"):
        junk.unlink(missing_ok=True)
    for junk_dir in (cli_out / "logs", cli_out / "temp"):
        if junk_dir.is_dir():
            shutil.rmtree(junk_dir)
    shutil.copy2(ALLOWED, app_out / "allowed-sources.txt")
    shutil.copy2(ALLOWED, cli_out / "allowed-sources.txt")

    missing = [p for p in (app_out / "Wabbajack.exe", cli_out / "wabbajack-cli.exe") if not p.is_file()]
    if missing:
        raise SystemExit("ERROR: build output is missing: %s" % ", ".join(str(p) for p in missing))
    print("Nymph Wabbajack fork is ready in %s" % out)
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except subprocess.CalledProcessError as ex:
        print("ERROR: command failed with exit code %d" % ex.returncode)
        sys.exit(1)
