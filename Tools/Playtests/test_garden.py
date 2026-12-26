"""Report regressions that do not need a Unity player."""

import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch

import garden


class GardenReportTests(unittest.TestCase):
    def attempt(self, events, exit_status=(None, None)):
        with TemporaryDirectory() as temp, patch.object(garden, "launch", return_value=exit_status), \
                patch.object(garden, "journal", return_value=events):
            job = ("scripted-death-1", 1971, "fixture", {"commands": [{"tick": 0}]})
            return garden.attempt(None, Path(temp), job, {}, 60)

    def test_scripted_death_requires_matching_fatal_damage(self):
        start = dict(kind="Start", source="GlamRock", tick=0, hearts=3, power=1, charges=0, kittens=0, score=0)
        hurt = dict(kind="Hurt", source="thorn", tick=59, hearts=0)
        death = dict(hurt, kind="Death")
        clock = dict(kind="Clock", tick=59, source="")
        end = dict(kind="Results", tick=59, source="death")
        self.assertEqual(self.attempt([start, hurt, death, clock, end])["issues"], [])
        for hits in ([death], [hurt], [hurt, death, death], [dict(hurt, hearts=1), death],
                     [hurt, dict(death, tick=58)], [hurt, dict(death, source="other")],
                     [hurt, dict(kind="Death", tick=59, source="thorn")]):
            with self.subTest(hits=hits):
                self.assertIn("expected damage and death", self.attempt([start, *hits, end])["issues"])
        invalid = self.attempt([start, hurt, death, dict(end, source="other")])
        self.assertEqual(invalid["outcome"], "crash")
        self.assertIn("invalid Results source: other", invalid["issues"])

    def test_interrupted_loadout_comes_only_from_start(self):
        self.assertIsNone(self.attempt([], ("timeout", "watchdog"))["loadout"])
        start = dict(kind="Start", source="GlamRock", tick=0, hearts=2, power=1, charges=0, kittens=0, score=0)
        self.assertEqual(self.attempt([start], ("crash", "exit 1"))["loadout"], dict(garden.STARTER, hearts=2))

    def test_one_tick_drift_precedes_changed_result(self):
        with TemporaryDirectory() as temp:
            left, right = Path(temp) / "a", Path(temp) / "b"
            for folder, tick, result in ((left, 371, "death"), (right, 372, "clear")):
                folder.mkdir()
                events = [dict(kind="WaveStart", source="first-bloom", tick=30),
                          dict(kind="Hurt", source="first-bloom", tick=tick),
                          dict(kind="Results", source=result, tick=900)]
                (folder / "events.jsonl").write_text("".join(json.dumps(e) + "\n" for e in events))
            diff = garden.divergence(left, right)
            self.assertEqual(diff["tick"], 371)
            self.assertEqual(diff["actual"]["tick"], 372)

    def test_partial_journal_retains_last_wave_without_claiming_a_clear(self):
        with TemporaryDirectory() as temp:
            path = Path(temp) / "events.jsonl"
            start = dict(kind="BossStart", source="solar-bloom", tick=13800)
            path.write_bytes(json.dumps(start).encode() + b'\n{"tick":13801,"source":"\xe2')
            events = list(garden.journal(path))
            self.assertEqual(garden.describe(events, None, None)["outcome"], "crash")
            result = garden.describe(events, "timeout", "watchdog")
            self.assertEqual(result["lastWave"], "solar-bloom")
            self.assertIsNone(result["splits"][0]["end"])
            self.assertIn("incomplete", garden.divergence(path.parent, path.parent))

    def test_only_clears_contribute_to_clear_times(self):
        runs = [dict(outcome=outcome, activeTicks=ticks, splits=[], lastWave="upper-seeds")
                for outcome, ticks in (("death", 833), ("crash", 20), ("timeout", 1000), ("clear", 15590), ("clear", 15610))]
        group = garden.aggregate(runs)
        self.assertEqual(group["clearTicks"], [15590, 15610])
        self.assertEqual(group["medianClearSeconds"], 260)
        self.assertEqual(group["clearRate"], 0.4)
        self.assertEqual(group["deathClusters"], {"upper-seeds": 1})
        self.assertIsNone(garden.aggregate(runs[:-2])["medianClearSeconds"])


if __name__ == "__main__":
    unittest.main()
