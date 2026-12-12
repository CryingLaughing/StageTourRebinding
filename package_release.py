"""Build a Windows/Thunderstore install archive and an editable source archive."""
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
PLUGIN = f"BepInEx/plugins/{NAME}/{NAME}.dll"
METADATA = ("LICENSE", "README.md", "icon.png", "manifest.json")
SOURCES = METADATA + (
    ".gitignore", "BUILD.md", "package_release.py", "Art/draw_pick.py",
    "Runtime/Build.ps1", "Runtime/BindingMenu.cs", "Runtime/CompilerAttributes.cs",
    "Runtime/Engine.cs", "Runtime/Layouts.cs", "Runtime/Listen.cs", "Runtime/Model.cs",
    "Runtime/NativeBindingView.cs", "Runtime/Plugin.cs", "Runtime/SettingsEntry.cs",
    "docs/images/Controls.jpg", "docs/images/Classic.jpg",
)


def inputs(plugin):
    files = {name: (ROOT / name).read_bytes() for name in SOURCES}
    for name, content in files.items():
        if not content:
            raise ValueError(f"Empty file: {name}")
        if not name.endswith((".jpg", ".png")):
            text = content.decode("utf-8-sig")
            if re.search(r"[A-Za-z]:[/\\](?:Users|Games)[/\\]", text, re.IGNORECASE):
                raise ValueError(f"Local machine path in {name}")
    manifest = json.loads(files["manifest.json"])
    version = manifest["version_number"]
    if not re.fullmatch(r"(?:0|[1-9]\d*)(?:\.(?:0|[1-9]\d*)){2}", version, re.ASCII):
        raise ValueError("Expected a three-part numeric version")
    if (manifest["name"] != NAME or manifest["website_url"] != REPOSITORY or
            not re.fullmatch(r"[^\r\n]{1,250}", manifest["description"]) or
            manifest["dependencies"] != []):
        raise ValueError("Unexpected package metadata")
    header = b"\x89PNG\r\n\x1a\n\x00\x00\x00\x0dIHDR" + struct.pack(">II", 256, 256)
    if not files["icon.png"].startswith(header):
        raise ValueError("The package icon must be a 256 x 256 PNG")
    for project in (NAME, "StageTourCustomSongs"):
        notice = f"https://github.com/CryingLaughing/{project}".encode()
        if not any(line.startswith(b"Required Notice:") and notice in line
                   for line in files["LICENSE"].splitlines()):
            raise ValueError(f"Missing attribution for {project}")

    dll = plugin.read_bytes()
    if plugin.name != NAME + ".dll" or not dll.startswith(b"MZ"):
        raise ValueError("Supply the release build of StageTourRebinding.dll")
    # BepInPlugin stores three consecutive short UTF-8 strings in the assembly.
    fields = ("local.stagetour.rebinding", "Stage Tour Rebinding", version)
    attribute = b"".join(bytes([len(v)]) + v.encode("ascii") for v in fields)
    declaration = ('[BepInPlugin("' + '", "'.join(fields) + '")]').encode()
    if attribute not in dll or declaration not in files["Runtime/Plugin.cs"]:
        raise ValueError("Plugin ID, name or version differs from the source or manifest")
    if f"{NAME}-{version}-win-x64.zip".encode() not in files["README.md"]:
        raise ValueError("Update the download filename in README.md")
    install = {name: files[name] for name in METADATA}
    install[PLUGIN] = dll
    return version, install, files


def write_zip(target, files):
    target.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=target.parent) as folder:
        staging = Path(folder) / target.name
        with ZipFile(staging, "w") as archive:
            for name, data in sorted(files.items()):
                entry = ZipInfo(name, date_time=(1980, 1, 1, 0, 0, 0))
                entry.create_system = 3
                entry.external_attr = 0o100644 << 16
                archive.writestr(entry, data, compress_type=ZIP_DEFLATED, compresslevel=9)
        with ZipFile(staging) as archive:
            if archive.namelist() != sorted(files) or any(
                    archive.read(name) != data for name, data in files.items()):
                raise ValueError(f"Could not verify {target.name}")
        staging.replace(target)
    print(hashlib.sha256(target.read_bytes()).hexdigest(), target.name)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--plugin", type=Path, required=True)
    parser.add_argument("--output", type=Path, default=ROOT / "release")
    args = parser.parse_args()
    version, install, sources = inputs(args.plugin)
    for suffix, files in (("win-x64", install), ("source", sources)):
        write_zip(args.output / f"{NAME}-{version}-{suffix}.zip", files)


if __name__ == "__main__":
    main()
