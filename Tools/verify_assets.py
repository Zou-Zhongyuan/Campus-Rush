"""Check the game data published with a clean checkout. Run from any directory."""

import csv
import hashlib
import json
from pathlib import Path
import re
import unittest

if __package__:
    from .audit_visual_assets import audit_repository
else:
    from audit_visual_assets import audit_repository

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / "Assets/Data"
RES = ROOT / "Assets/Resources"


class GameDataTests(unittest.TestCase):
    def test_visual_assets_and_campus_placement(self):
        errors = audit_repository(ROOT)["errors"]
        self.assertFalse(errors, "\n".join(errors))

    def test_build_scenes_and_guids(self):
        config = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text()
        scenes = re.findall(r"enabled: 1\s+path: (.+)\s+guid: ([a-f0-9]{32})", config)
        self.assertEqual(len(scenes), 5)
        self.assertEqual(scenes[0][0], "Assets/Scenes/MainMenu.unity")
        self.assertEqual(len({guid for _, guid in scenes}), len(scenes))
        for path, guid in scenes:
            with self.subTest(path=path):
                self.assertIn(f"guid: {guid}", (ROOT / (path + ".meta")).read_text().splitlines())
                with (ROOT / path).open("rb") as scene:
                    self.assertTrue(scene.readline().startswith(b"%YAML"))

    def test_localization_keys_and_runtime_copy(self):
        filename = "Localization_EN_ZH.json"
        source = (DATA / filename).read_bytes()
        self.assertEqual(source, (RES / filename).read_bytes())
        catalog = json.loads(source)
        for lang in ("en", "zh"):
            values = catalog[lang]
            self.assertTrue(values)
            self.assertTrue(all(item["key"].strip() and item["value"].strip() for item in values))
            self.assertEqual(len({item["key"] for item in values}), len(values))
        self.assertEqual({i["key"] for i in catalog["en"]}, {i["key"] for i in catalog["zh"]})

    def test_audio_manifest(self):
        rows = (ROOT / "Tools/shift_audio.sha256").read_text().splitlines()
        self.assertEqual(len(rows), 24)
        names = set()
        for line in rows:
            digest, filename = line.split(maxsplit=1)
            names.add(filename)
            with self.subTest(clip=filename):
                self.assertEqual(hashlib.sha256((RES / "Audio" / filename).read_bytes()).hexdigest(), digest)
        self.assertEqual(len(names), len(rows))

    def test_shift_contracts(self):
        shifts = json.loads((DATA / "ShiftsConfig.json").read_text())["shifts"]
        with (DATA / "OrderSchedule.csv").open(newline="") as f:
            orders = list(csv.DictReader(f))
        totals = {"1": 50, "2": 76, "3": 80, "S1": 44, "S2": 44}
        self.assertCountEqual([s["id"] for s in shifts], list(totals))
        self.assertEqual({o["Level"] for o in orders}, set(totals))
        for shift in shifts:
            with self.subTest(shift=shift["name"]):
                rows = [o for o in orders if o["Level"] == shift["id"]]
                self.assertEqual([int(o["Order"]) for o in rows], list(range(1, shift["count"] + 1)))
                fees = sum(int(o["Fee (RM)"]) for o in rows)
                self.assertEqual(fees, totals[shift["id"]])
                low, mid, high = shift["stars"]
                self.assertTrue(0 < low < mid < high <= fees)
                for row in rows:
                    self.assertTrue(0 <= int(row["Release (s)"]) < int(row["Deadline (s)"]) <= shift["limit"])
                    self.assertNotEqual(row["Pickup"], row["Drop-off"])


if __name__ == "__main__":
    unittest.main()
