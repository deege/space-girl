"""Report regressions that do not need a Unity player."""

import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

import garden


class GardenReportTests(unittest.TestCase):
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
                for outcome, ticks in (("death", 833), ("crash", 20), ("timeout", 1000), ("clear", 15590))]
        group = garden.aggregate(runs)
        self.assertEqual(group["clearTicks"], [15590])
        self.assertEqual(group["clearRate"], 0.25)
        self.assertEqual(group["deathClusters"], {"upper-seeds": 1})
        self.assertIsNone(garden.aggregate(runs[:-1])["medianClearSeconds"])


if __name__ == "__main__":
    unittest.main()
