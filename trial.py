"""Read-only evidence from explicit RimWorld 1.7 inputs. Python 3.11+, no game launch."""
import argparse
import csv
import hashlib
import json
import math
import os
from pathlib import Path
import re
from statistics import median


def inputs():
    for key in ("GamePath", "WorkshopPath"):
        if not os.environ.get(key, "").strip():
            raise ValueError(f"set {key} to the local build root")
    game, workshop = (Path(os.environ[key]) for key in ("GamePath", "WorkshopPath"))
    files = [game / (name + ".dll") for name in
             ("Assembly-CSharp", "UnityStubs", "Waylith", "Waylith.UnityCompat")]
    for item, name in [("2009463077", "0Harmony"), ("2023507013", "VEF"),
                       ("2842502659", "VanillaPsycastsExpanded")]:
        files.append(workshop / item / "1.7/Assemblies" / (name + ".dll"))
    hashes = {}
    for path in files:
        with path.open("rb") as stream:
            hashes[path.name] = hashlib.file_digest(stream, "sha256").hexdigest()
    build = (game / "Version.txt").read_text(encoding="utf-8-sig").strip()
    if not build.startswith("1.7."):
        raise ValueError("expected RimWorld 1.7 in Version.txt")
    return {"build": build, "sha256": hashes}


# A Waylith menu log alone lacks the active package list emitted at map load.
ENTRY = re.compile(r"^\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d+ +([A-Z]+) (.*)$")
LOAD = re.compile(r"\[Verse\] (?:Initializing new game|Loading game from file .+) with mods:")


def session(path):
    lines = path.read_text(encoding="utf-8-sig").splitlines()
    if not lines or lines[0] != "=== Waylith log ===":
        raise ValueError("expected a Waylith log")
    rows = [(i, *m.groups()) for i, line in enumerate(lines, 1) if (m := ENTRY.match(line))]
    if not rows or rows[-1] != (len(lines), "INFO", "Log closed."):
        raise ValueError("missing final log closure")
    # Require one process and one map load per file. Ambiguous runs cannot be paired.
    def single(values, label):
        if len(values) != 1:
            raise ValueError(f"expected one {label} per file, found {len(values)}")
        return values[0]

    start = single([s[8:].strip() for s in lines if s.startswith("Started:")], "start time")
    version = single([s[8:].strip() for s in lines if s.startswith("Version:")], "version")
    load = single([i for i, level, msg in rows if level == "INFO" and LOAD.fullmatch(msg)], "map load")
    packages = []
    for line in lines[load:]:
        if not line.startswith("  - "):
            break
        packages.append(line[4:].strip().casefold())
    if not start or not version.startswith("1.7.") or "ludeon.rimworld" not in packages:
        raise ValueError("missing start, 1.7 build or active Core")
    if not all(packages) or len(set(packages)) != len(packages):
        raise ValueError("empty or duplicate package ID")
    warnings, errors = {}, []
    for i, level, msg in rows:
        if "Reached max messages limit" in msg:
            raise ValueError("log message limit reached")
        if level in ("WARN", "WARNING"):
            # Group noisy allocator warnings by category. Retain the first line for inspection.
            category = msg.split("]", 1)[0][1:] if msg.startswith("[") else "other"
            group = warnings.setdefault(category, {"first": i, "count": 0})
            group["count"] += 1
        elif level not in ("INFO", "DEBUG", "TRACE"):
            errors.append(i)
    return dict(start=start, build=version, packages=packages, warnings=warnings, error_lines=errors)


def compare(control, candidate, added):
    a, b = session(control), session(candidate)
    if a["start"] == b["start"] or a["build"] != b["build"]:
        raise ValueError("need distinct sessions on the same build")
    expected = b["packages"].copy()
    if added is not None:
        if added.casefold() in a["packages"] or added.casefold() not in expected:
            raise ValueError("expected package must occur only in candidate")
        expected.remove(added.casefold())
    if expected != a["packages"]:
        raise ValueError("unexpected active package or order difference")
    return {"control": a, "candidate": b}


def mesh(path):
    with path.open(newline="", encoding="utf-8-sig") as stream:
        pairs = list(csv.DictReader(stream))
    if len(pairs) != 36 or len({int(r["seed"]) for r in pairs}) != 36:
        raise ValueError("expected 36 distinct seeds")
    if any(r["identical"] != "True" for r in pairs):
        raise ValueError("geometry mismatch (including warmups)")
    result = {}
    for key in ("old_B", "new_B", "old_ms", "new_ms"):
        values = [float(row[key]) for row in pairs]
        if not all(math.isfinite(v) and v >= 0 for v in values):
            raise ValueError(f"invalid {key}")
        result[key] = median(values[4:])
    return {"matching_pairs": len(pairs), "warmups": 4, "medians": result}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("inputs", help="hash build references under GamePath and WorkshopPath")
    logs = sub.add_parser("logs", help="check two closed single-map Waylith logs")
    logs.add_argument("control", type=Path)
    logs.add_argument("candidate", type=Path)
    logs.add_argument("--added", metavar="PACKAGE",
                      help="Require only PACKAGE to be added and existing packages to stay in order. "
                           "Any insertion position passes. Check candidate.packages separately.")
    pairs = sub.add_parser("mesh", help="verify Caldera's paired construction table")
    pairs.add_argument("csv", nargs="?", type=Path,
                       default=Path(__file__).parent / "Docs/Data/Paired-mesh.csv")
    args = parser.parse_args()
    try:
        if args.command == "logs":
            report = compare(args.control, args.candidate, args.added)
        else:
            report = inputs() if args.command == "inputs" else mesh(args.csv)
    except (OSError, ValueError, KeyError, TypeError, csv.Error) as exc:
        parser.error(str(exc))
    print(json.dumps(report, indent=2))
    if args.command == "logs" and any(run["error_lines"] for run in report.values()):
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
