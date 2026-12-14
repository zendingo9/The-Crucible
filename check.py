"""Offline integrity checks for this path. Run with Python 3.11 or newer."""
import argparse
import csv
import hashlib
from pathlib import Path
from xml.etree import ElementTree as ET

root = Path(__file__).resolve().parent
mod = root / "Mod"


def require(ok, message):
    if not ok:
        raise SystemExit(message)


def inventory(folder, suffix):
    return {p.relative_to(folder).as_posix() for p in folder.rglob("*" + suffix)}


def match(actual, expected, label):
    require(actual == expected, f"{label} missing {sorted(expected - actual)}, unexpected {sorted(actual - expected)}")


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def check():
    meta = ET.parse(mod / "About/About.xml")
    require(meta.findtext("packageId") == "PsycastStudioII.Crucible", "Unexpected package ID")
    defs = [d for path in (mod / "Defs").glob("*.xml") for d in ET.parse(path).getroot()]
    levels = {}
    parents = {}
    for node in defs:
        if node.tag != "VEF.Abilities.AbilityDef":
            continue
        name = node.findtext("defName")
        ext = node.find("modExtensions/li[@Class='VanillaPsycastsExpanded.AbilityExtension_Psycast']")
        require(ext is not None and ext.findtext("path") == "PSII_Crucible", name)
        require(name not in levels, f"Duplicate ability {name}")
        levels[name] = int(ext.findtext("level"))
        parents[name] = {x.text for x in ext.findall("prerequisites/li")}
    require(len(levels) == 10 and set(levels.values()) == set(range(1, 8)), "Check ability count or tiers")
    for name, tier in levels.items():
        require(bool(parents[name]) == (tier != 1), f"Check prerequisites for {name}")
        for parent in parents[name]:
            require(levels.get(parent) == tier - 1, f"Check {parent} -> {name}")
    match(parents["PSII_Blackglass"], {"PSII_Anneal", "PSII_CrimsonLance"}, "Blackglass inputs")

    def refs(*tags):
        return {el.text.strip() for node in defs for el in node.iter() if el.tag in tags}

    textures = refs("texPath", "iconPath", "uiIconPath", "background", "altBackground")
    # Material inputs and dynamic buttons have no XML texture reference.
    textures.update({"Caldera/Mantle", "Caldera/Scoria", "Crimson/Flow", "Hearth/Dismiss"})
    textures.update("OC/" + key for key in "Guard Hold Attack Reforge Stoke End Dismiss".split())
    match(inventory(mod / "Textures", ".png"), {t + ".png" for t in textures}, "Texture files")
    shaders = refs("vertexShaderFileName", "fragmentShaderFileName")
    match(inventory(mod / "Shaders", ".glsl"), shaders, "Shader files")
    with (root / "Audio/Inventory.csv").open(encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    sounds = refs("clipPath")
    match({r["sound"] for r in rows}, sounds, "Sound inventory")
    require(len(rows) == len(sounds), "Duplicate inventory entry")
    for folder, key in [(mod / "Sounds", "game_sha256"), (root / "Audio/Masters", "master_sha256")]:
        match(inventory(folder, ".wav"), {s + ".wav" for s in sounds}, folder.name)
        for row in rows:
            file = folder / (row["sound"] + ".wav")
            require(digest(file) == row[key], f"Hash mismatch for {file.relative_to(root)}")
    print(f"{len(levels)} abilities, {len(textures)} textures, {len(shaders)} shader files, "
          f"{len(sounds)} clip and master pairs verified.")


def renders():
    for source, output in [("Audio/Dry", "Dry"), ("Audio/Masters", "Masters"), ("Mod/Sounds", "Mod/Sounds")]:
        files = inventory(root / source, ".wav")
        match(inventory(root / "Build" / output, ".wav"), files, output)
        for name in files:
            require(digest(root / source / name) == digest(root / "Build" / output / name),
                    f"Render differs in {output}/{name}")
        print(f"{len(files)} byte-identical renders in Build/{output}")


def textures():
    # The tree and ten path icons are supplied PNGs. The seven bake steps
    # generate only the other files. PNG encoder differences affect hashes.
    expected = {p for p in inventory(mod / "Textures", ".png") if not p.startswith("Crucible/")}
    folder = root / "Build/Mod/Textures"
    actual = {p for p in inventory(folder, ".png") if not p.startswith("Crucible/")}
    match(actual, expected, "Procedural textures")
    for name in expected:
        require(digest(folder / name) == digest(mod / "Textures" / name), f"Bake differs for {name}")
    print(f"{len(expected)} byte-identical procedural textures")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--renders", action="store_true", help="also compare complete audio re-renders")
    parser.add_argument("--textures", action="store_true", help="also compare procedural texture bakes")
    args = parser.parse_args()
    check()
    if args.renders:
        renders()
    if args.textures:
        textures()
