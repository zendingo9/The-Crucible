"""Synthetic Waylith cases. Run from the checkout with python -B -m unittest discover -s Tests."""
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import trial


BEFORE = """=== Waylith log ===
Started:   2026-12-14 10:00:00.000 -05:00
Version:   1.7.5028.893
2026-12-14 10:00:01.000  INFO [Verse] Initializing new game with mods:
  - Ludeon.RimWorld
  - Ludeon.RimWorld.Royalty
2026-12-14 10:00:02.000  WARN [Vulkan] example
2026-12-14 10:00:03.000  INFO Log closed.
"""
AFTER = (BEFORE.replace("10:", "11:")
         .replace("Initializing new game", "Loading game from file snapshot")
         .replace("Royalty", "Royalty\n  - Example.Mod"))


class TrialTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.before = self.write("a", BEFORE)

    def write(self, name, text):
        path = self.root / name
        path.write_text(text, encoding="utf-8-sig")
        return path

    def test_build_inputs(self):
        game, workshop = self.root / "game", self.root / "mods"
        game.mkdir()
        (game / "Version.txt").write_text("1.7.5028 rev893", encoding="utf-8-sig")
        for name in ("Assembly-CSharp", "UnityStubs", "Waylith", "Waylith.UnityCompat"):
            (game / f"{name}.dll").write_bytes(b"")
        for folder, name in [("2009463077", "0Harmony"), ("2023507013", "VEF"),
                             ("2842502659", "VanillaPsycastsExpanded")]:
            path = workshop / folder / "1.7/Assemblies"
            path.mkdir(parents=True)
            (path / f"{name}.dll").write_bytes(b"")
        with patch.dict("os.environ", GamePath=str(game), WorkshopPath=str(workshop)):
            before = trial.inputs()
            self.assertEqual(before["build"], "1.7.5028 rev893")
            self.assertEqual(len(before["sha256"]), 7)
            (game / "Waylith.dll").write_bytes(b"changed")
            self.assertNotEqual(before["sha256"]["Waylith.dll"], trial.inputs()["sha256"]["Waylith.dll"])
        with patch.dict("os.environ", GamePath=""):
            with self.assertRaises(ValueError):
                trial.inputs()

    def test_warning_and_error_lines(self):
        pair = trial.compare(self.before, self.write("b", AFTER.replace("WARN", "ERROR")), "example.mod")
        self.assertEqual(pair["control"]["warnings"]["Vulkan"], {"first": 7, "count": 1})
        self.assertEqual(pair["candidate"]["error_lines"], [8])

    def test_added_package_can_appear_anywhere(self):
        lines = AFTER.splitlines()
        lines.remove("  - Example.Mod")
        first = lines.index("  - Ludeon.RimWorld")
        for position in range(3):
            with self.subTest(position=position):
                candidate = lines.copy()
                candidate.insert(first + position, "  - Example.Mod")
                pair = trial.compare(self.before, self.write("b", "\n".join(candidate)), "example.mod")
                self.assertEqual(pair["candidate"]["packages"].index("example.mod"), position)

    def test_unusable_pairs(self):
        for candidate in [BEFORE, AFTER.replace("11:", "10:"), AFTER.replace(".893", ".894"),
                          AFTER.replace("  - Example.Mod\n", ""),
                          AFTER.replace("INFO Log closed.", ""), AFTER + AFTER,
                          AFTER.replace("example", "Reached max messages limit"),
                          AFTER.replace("  - Ludeon.RimWorld\n  - Ludeon.RimWorld.Royalty",
                                        "  - Ludeon.RimWorld.Royalty\n  - Ludeon.RimWorld"),
                          AFTER.replace("Royalty", "Royalty\n  - Ludeon.RimWorld.Biotech"),
                          AFTER.replace("Example.Mod", "Example.Mod\n  - example.mod"),
                          AFTER.replace("with mods:", "without list:")]:
            with self.subTest(candidate=candidate), self.assertRaises(ValueError):
                trial.compare(self.before, self.write("b", candidate), "example.mod")

    def test_warmups_excluded_only_from_medians(self):
        table = "seed,old_ms,new_ms,old_B,new_B,identical\n" + "".join(
            f"{i},1,2,3,{i},True\n" for i in range(36))
        self.assertEqual(trial.mesh(self.write("pairs", table))["medians"]["new_B"], 19.5)
        for invalid in [table.replace("True", "False", 1), table.replace("\n1,", "\n0,", 1),
                        table.replace(",1,2,", ",nan,2,", 1)]:
            with self.assertRaises(ValueError):
                trial.mesh(self.write("pairs", invalid))
