"""Check release ZIPs against their source, including the optional first-install pair."""
import json
from pathlib import Path
import tempfile
from zipfile import ZipFile

import package_release as release


def require(condition, message):
    if not condition:
        raise ValueError(message)


def must_reject(check, *args):
    try:
        check(*args)
    except ValueError:
        return
    raise AssertionError(f"{check.__name__} accepted invalid input")


def negative_tests(files, dll, scratch):
    # Alter only in-memory copies and a temporary ZIP.
    manifest = json.loads(files["manifest.json"])
    for dependencies in (None, [], ["BepInEx-BepInExPack-5.4.2100"], [release.THUNDERSTORE_LOADER] * 2):
        invalid_manifest = dict(manifest, dependencies=dependencies)
        if dependencies is None:
            del invalid_manifest["dependencies"]
        must_reject(release.validate, {**files, "manifest.json": json.dumps(invalid_manifest).encode()}, dll)
    current_tag = f"/releases/download/v{manifest['version_number']}/".encode()
    manifest["version_number"] += ".0"
    for name, bad in (
        ("manifest.json", json.dumps(manifest).encode()),
        ("README.md", b"Outdated filename"),
        ("README.md", files["README.md"].replace(current_tag, b"/releases/download/invalid/")),
        ("README.md", files["README.md"].replace(b"read and agree to both Microsoft licences", b"")),
        ("README.md", files["README.md"].replace(b"Microsoft.DiaSymReader.Native-LICENSE.txt", b"removed")),
        ("LICENSE", files["LICENSE"].replace(b"StageTourCustomSongs", b"Missing")),
        ("icon.png", b"invalid"),
        ("Runtime/Plugin.cs", b"Wrong plugin ID"),
        ("BUILD.md", files["BUILD.md"] + b"Z:" + b"/Users/private"),
        ("Runtime/Plugin.cs", files["Runtime/Plugin.cs"] + b"// TOUR_REBIND_TEST"),
    ):
        must_reject(release.validate, {**files, name: bad}, dll)
    must_reject(release.validate, files, dll.replace(b"local.stagetour.rebinding", b"wrong"))
    must_reject(release.validate, files, dll + b"StageTourCustomSongs.Smoke")
    must_reject(release.validate, files, b"MZ")
    invalid = scratch / "invalid.zip"
    with ZipFile(invalid, "w") as archive:
        archive.writestr("LICENSE", b"changed")
    must_reject(release.verify_zip, invalid, {"LICENSE": b"original"})
    with ZipFile(invalid, "a") as archive:
        archive.writestr("../extra", b"unexpected")
    must_reject(release.verify_zip, invalid, {"LICENSE": b"changed"})


def verify(plugin, output):
    version, packages = release.packages(plugin)
    prefix = f"StageTourRebinding-{version}"
    folder = "BepInEx/plugins/StageTourRebinding/"
    plugin_path = folder + "StageTourRebinding.dll"
    metadata = {"manifest.json", "README.md", "icon.png", "LICENSE"}
    sources = metadata | {
        "BUILD.md", ".gitignore", "Art/draw_pick.py", "package_release.py", "verify_packages.py",
        "Runtime/Build.ps1", "docs/images/Bindings.jpg", "docs/images/Controls.jpg", "docs/images/Calibration.jpg", "docs/images/Match.jpg",
        "docs/images/Quickplay.jpg",
        "docs/PlayerGuide.md", "docs/images/DualSense.png", "docs/images/MIDI.png", "docs/images/Two-players.png",
        "docs/images/Download-FULL.png", "docs/images/Download-MOD-ONLY.png", "docs/images/rebinding.png",
        "full_install.py", "docs/FirstInstall.txt",
    } | {f"Runtime/{p.name}" for p in (release.ROOT / "Runtime").glob("*.cs")}
    sources.update(f"LoaderNotices/{p.name}" for p in (release.ROOT / "LoaderNotices").iterdir())
    expected = {
        "MOD-ONLY-Update-win-x64": {folder + name for name in metadata} | {plugin_path},
        "source": sources,
        "thunderstore": metadata | {plugin_path},
    }
    dll = plugin.read_bytes()
    with tempfile.TemporaryDirectory(dir=output) as tmp:
        scratch = Path(tmp)
        for suffix, paths in expected.items():
            path = output / f"{prefix}-{suffix}.zip"
            require(path.is_file() and not path.is_symlink(), f"Expected regular ZIP {path.name}")
            with ZipFile(path) as archive:
                require(archive.namelist() == sorted(paths), f"Unexpected file list in {path.name}")
                for name in paths:
                    if name == plugin_path:
                        wanted = dll
                    elif name == folder + "manifest.json":
                        manual = dict(json.loads(packages["source"]["manifest.json"]), dependencies=[])
                        require(json.loads(archive.read(name)) == manual, "Invalid manual install metadata")
                        wanted = packages[suffix][name]
                    elif suffix == "thunderstore" and name == "README.md":
                        wanted = packages[suffix][name]
                        require(b"BepInExPack IL2CPP" in wanted and b"Start modded" in wanted
                                and b"## Install on Windows" not in wanted, "Invalid mod manager instructions")
                    else:
                        source = name.removeprefix(folder)
                        wanted = (release.ROOT / source).read_bytes()
                    require(archive.read(name) == wanted, f"Byte mismatch in {path.name} for {name}")
            rebuilt = scratch / path.name
            release.write_zip(rebuilt, packages[suffix])
            require(rebuilt.read_bytes() == path.read_bytes(), f"Non-reproducible ZIP {path.name}")
            print(f"Verified {path.name} ({len(paths)} files)")
        negative_tests(packages["source"], dll, scratch)
        print("Passed metadata, attribution, privacy, test-code and archive rejection checks.")


def main():
    args = release.parse_options(__doc__)
    verify(args.plugin, args.output)
    if args.loader:
        import full_install
        full_install.build(args.plugin, args.loader, args.library_sources, args.output, verify_only=True)
        print("Verified the FULL installation and corresponding library sources.")


if __name__ == "__main__":
    main()
