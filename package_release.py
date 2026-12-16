"""Build Rebinding archives and optional FULL installation and loader source ZIPs."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import struct
import tempfile
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

ROOT = Path(__file__).resolve().parent
NAME = "StageTourRebinding"
REPOSITORY = f"https://github.com/CryingLaughing/{NAME}"
THUNDERSTORE_LOADER = "BepInEx-BepInExPack_IL2CPP-6.0.788"
FOLDER = f"BepInEx/plugins/{NAME}/"
PLUGIN = FOLDER + NAME + ".dll"
METADATA = ("LICENSE", "README.md", "icon.png", "manifest.json")
PUBLIC = METADATA + (
    ".gitignore", "BUILD.md", "package_release.py", "verify_packages.py", "Art/draw_pick.py",
    "Runtime/Build.ps1", "docs/images/Controls.jpg", "docs/images/Bindings.jpg", "docs/images/Calibration.jpg", "docs/images/Match.jpg",
    "docs/images/Quickplay.jpg",
    "docs/PlayerGuide.md", "docs/images/DualSense.png", "docs/images/MIDI.png", "docs/images/Two-players.png",
    "docs/images/Download-FULL.png", "docs/images/Download-MOD-ONLY.png", "docs/images/rebinding.png",
    "full_install.py", "docs/FirstInstall.txt",
)


def read_sources():
    from full_install import read_notices

    # Match the compiler's top-level Runtime/*.cs inputs. Never walk the checkout.
    runtime = sorted(p.relative_to(ROOT).as_posix() for p in (ROOT / "Runtime").glob("*.cs"))
    if "Runtime/Plugin.cs" not in runtime:
        raise ValueError("Missing Runtime/Plugin.cs")
    notices, _ = read_notices()
    files = {f"LoaderNotices/{name}": data for name, data in notices.items()}
    for name in PUBLIC + tuple(runtime):
        path = ROOT / name
        if not path.is_file() or path.resolve() != path:
            raise ValueError(f"Missing or linked source file: {name}")
        files[name] = path.read_bytes()
    return files


def validate(files, dll):
    for name, content in files.items():
        if not content:
            raise ValueError(f"Empty file: {name}")
        if name.endswith(".jpg"):
            if not content.startswith(b"\xff\xd8\xff") or not content.endswith(b"\xff\xd9"):
                raise ValueError(f"Invalid JPEG: {name}")
        elif not name.endswith(".png"):
            text = content.decode("utf-8-sig")
            if re.search(r"[A-Za-z]:[/\\]+(?:Users|Games)[/\\]", text, re.IGNORECASE):
                raise ValueError(f"Local machine path in {name}")
            if name.endswith(".cs") and ("TOUR_REBIND_TEST" in text or "StageTourCustomSongs.Smoke" in text):
                raise ValueError(f"Test code in {name}")
    manifest = json.loads(files["manifest.json"])
    version = manifest["version_number"]
    if not re.fullmatch(r"(?:0|[1-9]\d*)(?:\.(?:0|[1-9]\d*)){2}", version, re.ASCII):
        raise ValueError("Expected a three-part numeric version")
    if (manifest["name"] != NAME or manifest["website_url"] != REPOSITORY or
            not re.fullmatch(r"[^\r\n]{1,250}", manifest["description"]) or
            manifest.get("dependencies") != [THUNDERSTORE_LOADER]):
        raise ValueError("Unexpected package metadata")
    header = b"\x89PNG\r\n\x1a\n\x00\x00\x00\x0dIHDR" + struct.pack(">II", 256, 256)
    if not files["icon.png"].startswith(header):
        raise ValueError("The package icon must be a 256 x 256 PNG")
    for project in (NAME, "StageTourCustomSongs"):
        notice = f"https://github.com/CryingLaughing/{project}".encode()
        if not any(line.startswith(b"Required Notice:") and notice in line
                   for line in files["LICENSE"].splitlines()):
            raise ValueError(f"Missing attribution for {project}")
    readme = files["README.md"].decode("utf-8-sig")
    prefix = f"{REPOSITORY}/releases/download/v{version}/{NAME}-{version}-"
    full = prefix + "FULL-First-Install-Includes-BepInEx-win-x64.zip"
    update = prefix + "MOD-ONLY-Update-win-x64.zip"
    for url in (full, update):
        if f"]({url})" not in readme:
            raise ValueError(f"Missing or outdated Windows download in README.md: {url}")
    before_full = readme.split(full, 1)[0]
    for condition in ("read and agree to both Microsoft licences", "docs/FirstInstall.txt",
                      "dotnet-runtime-Windows-LICENSE-MSFT.txt", "Microsoft.DiaSymReader.Native-LICENSE.txt"):
        if condition not in before_full:
            raise ValueError(f"Missing before the FULL download in README.md: {condition}")
    for document in ("README.md", "BUILD.md", "docs/FirstInstall.txt"):
        for notice in ("dotnet-runtime-Windows-LICENSE-MSFT.txt", "Microsoft.DiaSymReader.Native-LICENSE.txt"):
            if f"{REPOSITORY}/blob/main/LoaderNotices/{notice}".encode() not in files[document]:
                raise ValueError(f"Missing Microsoft licence link for {notice} in {document}")

    if (len(dll) < 64 or not dll.startswith(b"MZ") or
            not dll.startswith(b"PE\0\0", struct.unpack_from("<I", dll, 60)[0]) or
            (NAME + ".dll\0").encode() not in dll):
        raise ValueError("Supply the release build of StageTourRebinding.dll")
    if b"StageTourCustomSongs.Smoke" in dll or "TOUR_REBIND_TEST".encode("utf-16le") in dll:
        raise ValueError("Test instrumentation found in the plugin")
    # BepInPlugin stores three consecutive short UTF-8 strings in the assembly.
    fields = ("local.stagetour.rebinding", "Stage Tour Rebinding", version)
    attribute = b"".join(bytes([len(v)]) + v.encode("ascii") for v in fields)
    declaration = r'\[\s*BepInPlugin\s*\(\s*"' + r'"\s*,\s*"'.join(map(re.escape, fields)) + r'"\s*\)\s*\]'
    if attribute not in dll or not re.search(declaration, files["Runtime/Plugin.cs"].decode("utf-8-sig")):
        raise ValueError("Plugin ID, name or version differs from the source or manifest")
    return version


def manager_readme(data):
    """Keep the shared player guide and provide installation steps for mod managers."""
    text = data.decode("utf-8-sig").replace("\r\n", "\n")
    opening, install = text.split("## Install on Windows\n", 1)
    manual, guide = install.split("## Calibrate an instrument\n", 1)
    builds = manual.strip().splitlines()[0].replace("on Steam for Windows x64", "for Windows x64 on Steam")
    steps = f"""## Install with a mod manager

{builds}

1. Close the game. Open r2modman or Thunderstore Mod Manager, select **STAGE TOUR** and choose a profile.
2. Find **{NAME}** in the online catalogue. Download it with its **BepInExPack IL2CPP** dependency.
3. Select **Start modded** in that profile. The first launch can take longer while BepInEx prepares the game.
4. Open **Settings → Controls** in the game.

You can install Custom Songs and Rebinding in the same profile. Each mod also works on its own. Use the manager for updates and removal.

**Already installed manually?** Follow the [GitHub instructions]({REPOSITORY}#install-on-windows) to update your existing installation. Avoid installing a second copy through a manager.

## Calibrate an instrument
"""
    guide = guide.replace("by copying `BepInEx", "by opening your profile folder and copying `BepInEx")
    guide = re.sub(r"^- \*\*Controls missing\?\*\*.*$",
                   "- **Controls missing?** Enable Rebinding and BepInExPack IL2CPP in the same profile and select **Start modded**.",
                   guide, flags=re.MULTILINE)
    guide = re.sub(r"^- \*\*Uninstall\*\*.*$",
                   "- **Uninstall** by switching back to an original scheme, closing the game and removing Rebinding from the profile. Keep BepInEx if other mods need it.",
                   guide, flags=re.MULTILINE)
    return (opening + steps + guide).encode("utf-8")


def packages(plugin):
    if plugin.name != NAME + ".dll" or not plugin.is_file() or plugin.is_symlink():
        raise ValueError("Supply a regular StageTourRebinding.dll")
    files = read_sources()
    dll = plugin.read_bytes()
    version = validate(files, dll)
    windows = {FOLDER + name: files[name] for name in METADATA}
    thunderstore = {name: files[name] for name in METADATA}
    # Manual installs use the separate Windows loader, outside the manager's dependency graph.
    manual = dict(json.loads(files["manifest.json"]), dependencies=[])
    windows[FOLDER + "manifest.json"] = (json.dumps(manual, indent=2, ensure_ascii=False) + "\n").encode()
    thunderstore["README.md"] = manager_readme(files["README.md"])
    windows[PLUGIN] = thunderstore[PLUGIN] = dll
    return version, {"MOD-ONLY-Update-win-x64": windows, "source": files, "thunderstore": thunderstore}


def verify_zip(path, files):
    with ZipFile(path) as archive:
        if archive.namelist() != sorted(files) or any(
                archive.read(name) != data for name, data in files.items()):
            raise ValueError(f"Unexpected entries or bytes in {path.name}")


def write_zip(target, files):
    with ZipFile(target, "w") as archive:
        for name, data in sorted(files.items()):
            entry = ZipInfo(name, date_time=(1980, 1, 1, 0, 0, 0))
            entry.create_system = 3
            entry.external_attr = 0o100644 << 16
            archive.writestr(entry, data, compress_type=ZIP_DEFLATED, compresslevel=9)
    verify_zip(target, files)


def build(plugin, output):
    version, release = packages(plugin)
    output.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=output) as folder:
        paths = []
        for suffix, files in release.items():
            path = Path(folder) / f"{NAME}-{version}-{suffix}.zip"
            write_zip(path, files)
            paths.append(path)
        for path in paths:
            target = output / path.name
            path.replace(target)
            print(hashlib.sha256(target.read_bytes()).hexdigest(), target.name)


def parse_options(description):
    parser = argparse.ArgumentParser(description=description)
    parser.add_argument("--plugin", type=Path, required=True)
    parser.add_argument("--output", type=Path, default=ROOT / "release")
    parser.add_argument("--loader", type=Path, help="optional official BepInEx 793 Unity IL2CPP win-x64 ZIP")
    parser.add_argument("--library-sources", type=Path, help="BepInEx-6.0.0-be.793-Library-Sources.zip")
    args = parser.parse_args()
    if bool(args.loader) != bool(args.library_sources):
        parser.error("Supply --loader and --library-sources together for the FULL package.")
    return args


def main():
    args = parse_options(__doc__)
    build(args.plugin, args.output)
    if args.loader:
        import full_install
        full_install.build(args.plugin, args.loader, args.library_sources, args.output)


if __name__ == "__main__":
    main()
