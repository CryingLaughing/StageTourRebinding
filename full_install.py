"""Build or verify the optional first-install ZIP and matching library sources offline."""
import argparse
from hashlib import sha256
from io import BytesIO
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import BadZipFile, ZIP_DEFLATED, ZipFile, ZipInfo

import package_release as release

LOADER_SHA256 = "5b63d7d0e92a2448ccd13b738ff95ff1cc1026c6d718555d4df8e6c824953ac4"
REFERENCE_SHA256 = "ed3f81abdfe5ce0e3d7e992cf5b32d03727b91ba87968876385afb3943493340"
# SHA-256 of sorted "<sha256>  <path>\n" records. The upstream source set
# excludes only the project-specific notice and the generated hash list.
SOURCE_SET_SHA256 = "0e2f00de3373a27c73769c862c52f4f9ce8744cb1be4d5c8f50540329a3f9b66"
NOTICE_SET_SHA256 = "1a4289283f2d7f1b9a8770268e7b577260708f8708ef381a67c8669467118a1d"
LIBRARIES = "BepInEx-6.0.0-be.793-Library-Sources.zip"
IDENTITY = "LGPL-libraries.txt"
BINARIES = "Library-binaries.sha256"
INDEX = "Source-files.sha256"
NOTICES = "BepInEx/Notices/StageTourLoader/"
INSTRUCTIONS = "STAGE-TOUR-REBINDING-FIRST-INSTALL.txt"
MOD = "MOD-ONLY-Update-win-x64"
FULL = "FULL-First-Install-Includes-BepInEx-win-x64"
EXECUTABLES = {
    "BepInEx/build.sh", "Il2CppInterop/build.sh", "UnityDoorstop/build.sh", "UnityDoorstop/assets/nix/run.sh",
}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def checksum(data):
    return sha256(data).hexdigest()


def manifest(files):
    return "".join(f"{checksum(data)}  {name}\n" for name, data in sorted(files.items())).encode()


def read_file(path):
    require(path.is_file() and not path.is_symlink(), f"Expected a regular file: {path.name}")
    return path.read_bytes()


def read_notices():
    root = release.ROOT / "LoaderNotices"
    require(root.resolve() == root, "Linked loader notice folder")
    files = {item.name: read_file(item) for item in root.iterdir()}
    # A Windows checkout may have converted individual notice files to CRLF.
    normalized = {name: data.replace(b"\r\n", b"\n") for name, data in files.items()}
    require(checksum(manifest(normalized)) == NOTICE_SET_SHA256, "Missing or changed loader notices")
    instructions = read_file(release.ROOT / "docs/FirstInstall.txt")
    for word in (release.REPOSITORY + "/releases", release.FOLDER + "LICENSE", NOTICES, LIBRARIES,
                 "Copyright", "Microsoft.DiaSymReader.Native-LICENSE.txt", "dotnet-runtime-Windows-LICENSE-MSFT.txt"):
        require(word.encode() in instructions, f"First-install instructions must reference {word}")
    return files, instructions


def write_entries(stream, files, mode="w", executables=()):
    with ZipFile(stream, mode) as archive:
        for name, data in sorted(files.items()):
            info = ZipInfo(name, (1980, 1, 1, 0, 0, 0))
            info.create_system = 3
            info.external_attr = (0o100755 if name in executables else 0o100644) << 16
            archive.writestr(info, data, compress_type=ZIP_DEFLATED, compresslevel=9)


def library_sources(original, notices):
    # Both the original reference archive and this mod's published companion
    # are valid inputs. Never extract an archive or run its build scripts.
    with ZipFile(BytesIO(original)) as archive:
        names = archive.namelist()
        require(len(names) == len(set(names)) == 492 and INDEX in names and IDENTITY in names,
                "Unexpected library source archive structure")
        require(sum(i.file_size for i in archive.infolist()) < 16 * 1024 * 1024, "Unexpected library source size")
        files = {name: archive.read(name) for name in names if name != INDEX}
        require(manifest(files) == archive.read(INDEX), "Incorrect source archive checksums")
    old = files.pop(IDENTITY)
    require(checksum(manifest(files)) == SOURCE_SET_SHA256, "Unexpected library source files")
    require(checksum(original) == REFERENCE_SHA256 or old.replace(b"\r\n", b"\n") ==
            notices[IDENTITY].replace(b"\r\n", b"\n"), "Unrecognised source archive notice")
    require(files[BINARIES] == notices[BINARIES].replace(b"\r\n", b"\n"), "Wrong binary checksum list")
    files[IDENTITY] = notices[IDENTITY].replace(b"\r\n", b"\n")
    require((release.REPOSITORY + "/releases").encode() in files[IDENTITY], "Missing Rebinding source URL")
    for name, data in files.items():
        require(b"stagetourcustomsongs" not in data.lower() and b"custom songs" not in data.lower(),
                f"Stale project reference in {name}")
    files[INDEX] = manifest(files)
    stream = BytesIO()
    write_entries(stream, files, executables=EXECUTABLES)
    with ZipFile(stream) as check:
        require(check.namelist() == sorted(files) and all(check.read(k) == v for k, v in files.items()),
                "Library source verification failed")
    return stream.getvalue()


def first_install(loader, mod, notices, instructions):
    require(checksum(loader) == LOADER_SHA256, "Expected the official Windows x64 IL2CPP build 793 ZIP")
    extra = {NOTICES + name: data for name, data in notices.items()}
    extra[INSTRUCTIONS] = instructions
    extra.update(mod)
    # Append to an exact copy of the official distribution, retaining empty
    # directories, original compressed entries and the original loader settings.
    stream = BytesIO(loader)
    with ZipFile(stream) as archive:
        base = archive.namelist()
        require(not set(base).intersection(extra), "Mod would overwrite a loader file")
        for record in notices[BINARIES].decode().splitlines():
            digest, name = record.split("  ", 1)
            require(checksum(archive.read(name)) == digest, f"Incorrect library binary: {name}")
    write_entries(stream, extra, mode="a")
    with ZipFile(stream) as check, ZipFile(BytesIO(loader)) as official:
        require(check.namelist() == base + sorted(extra), "Unexpected first-install file list")
        for name in base:
            require(check.read(name) == official.read(name), f"Loader changed: {name}")
        for name, data in extra.items():
            require(check.read(name) == data, f"First-install verification failed: {name}")
    return stream.getvalue()


def build(plugin, loader, sources, output, verify_only=False):
    version, release_files = release.packages(plugin)
    stem = f"{release.NAME}-{version}-"
    mod = release_files[MOD]
    release.verify_zip(output / f"{stem}{MOD}.zip", mod)
    notices, instructions = read_notices()
    files = {
        LIBRARIES: library_sources(read_file(sources), notices),
        f"{stem}{FULL}.zip": first_install(read_file(loader), mod, notices, instructions),
    }
    if not verify_only:
        for name in files:
            target = output / name
            require(not target.is_symlink() and target.resolve() not in {loader.resolve(), sources.resolve()},
                    "Provide a separate output directory to protect the input ZIPs")
        with TemporaryDirectory(dir=output) as temp:
            for name, data in files.items():
                path = Path(temp) / name
                path.write_bytes(data)
                require(read_file(path) == data, f"Write verification failed: {name}")
            # Make the corresponding sources available before the full package.
            for name in files:
                (Path(temp) / name).replace(output / name)
    for name, data in files.items():
        require(read_file(output / name) == data, f"Archive differs from verified inputs: {name}")
        print(checksum(data), name)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--plugin", type=Path, required=True, help="reviewed StageTourRebinding.dll")
    parser.add_argument("--loader", type=Path, required=True, help="original BepInEx 793 IL2CPP win-x64 ZIP")
    parser.add_argument("--library-sources", type=Path, required=True, help=LIBRARIES)
    parser.add_argument("--output", type=Path, default=release.ROOT / "release", help="directory containing MOD-ONLY")
    parser.add_argument("--verify-only", action="store_true", help="check the pair without writing files")
    args = parser.parse_args()
    try:
        build(args.plugin, args.loader, args.library_sources, args.output, args.verify_only)
    except (OSError, ValueError, BadZipFile) as error:
        parser.exit(1, f"First-install packaging failed. {error}\n")


if __name__ == "__main__":
    main()
