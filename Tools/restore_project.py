"""Restore a checked v0.9.2 tree from the local Unity project archive. Offline only."""
import argparse
from contextlib import ExitStack
from hashlib import sha256
from pathlib import Path, PurePosixPath
import sys
from tempfile import TemporaryDirectory
from zipfile import BadZipFile, ZipFile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent


def checksums(filename):
    files = {}
    for row in (HERE / filename).read_text(encoding="utf-8").splitlines():
        digest, name = row.split("  ", 1)
        path = PurePosixPath(name)
        if (not path.parts or path.parts[0] not in ("Assets", "Packages", "ProjectSettings")
                or name != path.as_posix() or ".." in path.parts or "\\" in name
                or ":" in name or name in files):
            raise ValueError("Invalid path in project manifest: " + name)
        if len(digest) != 64 or any(c not in "0123456789abcdef" for c in digest):
            raise ValueError("Invalid digest in " + filename)
        files[name] = digest
    return files


def manifest():
    files = checksums("project-0.9.0.sha256")
    patch = checksums("patch-0.9.1.sha256")
    tracked = set((HERE / "versioned-0.9.0.txt").read_text(encoding="utf-8").splitlines())
    if len(files) != 1905 or len(tracked) != 289 or not tracked.issubset(files):
        raise ValueError("Incomplete v0.9.0 manifest")
    if len(patch) != 12 or not patch.keys() <= tracked:
        raise ValueError("Incomplete or untracked v0.9.1 patch")
    files.update(patch)
    classroom = checksums("patch-0.9.2.sha256")
    extra = classroom.keys() - files.keys()
    if len(classroom) != 30 or len(extra) != 10 or (classroom.keys() - tracked) != extra:
        raise ValueError("Incomplete v0.9.2 patch or conflict with a source asset")
    if any(not path.startswith("Assets/Chapter/") for path in extra):
        raise ValueError("Unknown v0.9.2 resource path")
    files.update(classroom)
    tracked.update(classroom)
    return files, tracked


def checked(name, data, digest):
    if sha256(data).hexdigest() != digest:
        raise ValueError("Checksum mismatch: " + name)
    return data


def restore(source, output, files, tracked):
    if output.exists() or output.is_symlink() or ROOT in output.parents:
        raise ValueError("Choose a new directory outside the checkout.")
    if source.is_dir() and source in output.parents:
        raise ValueError("Choose a directory outside the source project.")
    output.parent.mkdir(parents=True, exist_ok=True)
    with ExitStack() as stack:
        if source.is_dir():
            def read(name):
                return (source / name).read_bytes()
        else:
            archive = stack.enter_context(ZipFile(source))
            read = archive.read
        stage = Path(stack.enter_context(TemporaryDirectory(dir=output.parent)))
        for name, digest in files.items():
            try:
                data = (ROOT / name).read_bytes() if name in tracked else read(name)
            except (KeyError, FileNotFoundError) as missing:
                where = "checkout" if name in tracked else "Unity source package"
                raise ValueError(f"Missing from {where}: {name}") from missing
            checked(name, data, digest)
            target = stage / name
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(data)
        if output.exists() or output.is_symlink():
            raise ValueError("Destination already exists.")
        stage.rename(output)
    print(f"Verified {len(files)} files ({len(tracked)} from Git). Restored v0.9.2 to {output}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="v0.8.0 or v0.9.0 Unity ZIP or extracted directory")
    parser.add_argument("output", nargs="?", type=Path, help="new Unity project directory")
    parser.add_argument("--verify", action="store_true", help="check a restored directory without writing")
    args = parser.parse_args()
    files, tracked = manifest()
    if args.verify:
        if args.output or not args.source.is_dir():
            parser.error("--verify requires a single project directory")
        for name, digest in files.items():
            checked(name, (args.source / name).read_bytes(), digest)
        print(f"Verified {len(files)} files against v0.9.2.")
    else:
        if args.output is None:
            parser.error("missing output directory")
        if args.output.is_symlink():
            parser.error("destination must be a new directory")
        restore(args.source.resolve(), args.output.resolve(), files, tracked)


if __name__ == "__main__":
    try:
        main()
    except (OSError, BadZipFile, KeyError, ValueError) as error:
        sys.exit(f"Restore failed: {error}")
