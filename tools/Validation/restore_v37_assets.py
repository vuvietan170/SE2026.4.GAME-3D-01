"""Check or restore V37 Unity dependencies from a workspace you are licensed to use."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import sys
import tarfile

ROOT = Path(__file__).resolve().parents[2]
MANIFEST = Path(__file__).with_name("v37-local-assets.json")


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def contained(root, path):
    candidate = (root / path).resolve()
    if not candidate.is_relative_to(root):
        raise ValueError(f"Path leaves workspace: {path}")
    return candidate


def inspect_package(package, expected):
    """Compare Unity package entries without importing or extracting them."""
    records = {}
    with tarfile.open(package, mode="r|*") as archive:
        for member in archive:
            if not member.isfile():
                continue
            key, _, field = member.name.removeprefix("./").rpartition("/")
            if not key or field not in {"asset", "asset.meta", "pathname"}:
                continue
            with archive.extractfile(member) as stream:
                record = records.setdefault(key, {})
                if field == "pathname":
                    record[field] = stream.read(4096).decode("utf-8-sig").strip()
                else:
                    record[field] = hashlib.file_digest(stream, "sha256").hexdigest()

    seen = set()
    matches = 0
    differences = []
    for record in records.values():
        name = record.get("pathname", "")
        if not name.startswith("Assets/"):
            continue
        for field, suffix in (("asset", ""), ("asset.meta", ".meta")):
            path = "HUS_Escape/" + name + suffix
            if field not in record or path not in expected:
                continue
            if path in seen:
                raise ValueError(f"Duplicate package path: {path}")
            seen.add(path)
            if record[field] == expected[path]:
                matches += 1
            else:
                differences.append(path)

    for path in sorted(differences):
        print(f"Different from V37: {path}")
    print(f"Package coverage: {matches} exact, {len(differences)} different, "
          f"{len(expected) - len(seen)} manifest entries absent.")
    return 1 if differences or not seen else 0


def main():
    sys.stdout.reconfigure(errors="backslashreplace")
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--source", type=Path, help="Existing authorized repository root with the exact V37 files")
    mode.add_argument("--inspect-package", type=Path, metavar="UNITYPACKAGE",
                      help="Compare original package bytes and import metadata without unpacking")
    parser.add_argument("--manifest", type=Path, default=MANIFEST,
                        help="Asset manifest to check; defaults to the V37 manifest")
    parser.add_argument("--target", type=Path, default=ROOT)
    args = parser.parse_args()
    manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
    expected = {item["path"]: item["sha256"] for item in manifest}
    if args.inspect_package:
        return inspect_package(args.inspect_package, expected)

    target = args.target.resolve()
    source = args.source.resolve() if args.source else None
    if not (target / "HUS_Escape/ProjectSettings/ProjectVersion.txt").is_file():
        parser.error("target must be the HUS Escape repository root")

    missing = []
    problems = []
    for path, sha256 in expected.items():
        dest = contained(target, path)
        if dest.is_file() and digest(dest) == sha256:
            continue
        if dest.exists():
            problems.append(f"Different existing file, preserved: {path}")
        elif source:
            donor = contained(source, path)
            if not donor.is_file() or digest(donor) != sha256:
                problems.append(f"Source missing or differs: {path}")
            else:
                missing.append((donor, dest))
        else:
            problems.append(f"Missing: {path}")
    if problems:
        print("\n".join(problems))
        print(f"{len(problems)} dependency issue(s).")
        return 1

    for donor, dest in missing:
        dest.parent.mkdir(parents=True, exist_ok=True)
        with dest.open("xb") as stream, donor.open("rb") as original:
            shutil.copyfileobj(original, stream)
        if digest(dest) != digest(donor):
            raise OSError(f"Copy verification failed: {dest}")
    print(f"Dependency hashes match. Restored {len(missing)} files.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
