"""Check or restore V37 Unity dependencies from a workspace you are licensed to use."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import sys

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


def main():
    sys.stdout.reconfigure(errors="backslashreplace")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, help="Existing authorized repository root with the exact V37 files")
    parser.add_argument("--target", type=Path, default=ROOT)
    args = parser.parse_args()
    target = args.target.resolve()
    source = args.source.resolve() if args.source else None
    if not (target / "HUS_Escape/ProjectSettings/ProjectVersion.txt").is_file():
        parser.error("target must be the HUS Escape repository root")

    missing = []
    problems = []
    for item in json.loads(MANIFEST.read_text(encoding="utf-8")):
        path = item["path"]
        dest = contained(target, path)
        if dest.is_file() and digest(dest) == item["sha256"]:
            continue
        if dest.exists():
            problems.append(f"Different existing file, preserved: {path}")
        elif source:
            donor = contained(source, path)
            if not donor.is_file() or digest(donor) != item["sha256"]:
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
    print(f"V37 dependency hashes match. Restored {len(missing)} files.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
