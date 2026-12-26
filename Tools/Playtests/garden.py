"""On-demand Midnight Garden batches for the macOS development player (stdlib only)."""

import argparse
from collections import Counter, defaultdict
from datetime import datetime
import hashlib
from itertools import zip_longest
import json
import math
import os
from pathlib import Path
import statistics
import subprocess
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
BUILD = ROOT / "Builds/GardenPlaytest"
APP = BUILD / "Space Girl.app"
STAGE = "midnight-garden"
HZ = 60
SEEDS = (1971, 1972, 1973, 1974)
STARTER = dict(heroine="GlamRock", hearts=3, power=1, charges=0, kittens=0, score=0)


def save(path, data):
    path.write_text(json.dumps(data, indent=2) + "\n")


def build_id(app):
    config = (app / "Contents/Resources/Data/boot.config").read_text()
    return dict(line.split("=", 1) for line in config.splitlines() if "=" in line)["build-guid"]


def build():
    if (ROOT / "Temp/UnityLockfile").exists():
        raise SystemExit("Close the Space Girl Editor before building.")
    version = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[1]
    unity = f"/Applications/Unity/Hub/Editor/{version}/Unity.app/Contents/MacOS/Unity"
    revision = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip()
    if subprocess.check_output(["git", "status", "--porcelain"], cwd=ROOT):
        revision += "-dirty"
    BUILD.mkdir(parents=True, exist_ok=True)
    subprocess.run([unity, "-batchmode", "-nographics", "-projectPath", ROOT, "-quit",
                    "-executeMethod", "SpaceGirl.Editor.GardenPlaytestBuild.BuildMac",
                    "-logFile", BUILD / "build.log"], cwd=ROOT, check=True,
                   env=dict(os.environ, SPACE_GIRL_BUILD_DIRECTORY=str(BUILD.relative_to(ROOT))))
    save(BUILD / "revision.json", {"build": build_id(APP), "revision": revision})


def journal(path):
    # A watchdog kill may leave an incomplete last write.
    if path.exists():
        with path.open("rb") as stream:
            for line in stream:
                if line.endswith(b"\n"):
                    yield json.loads(line)


def fixture(filename):
    tracks = json.loads((HERE / filename).read_text())["stages"]
    return next(track for track in tracks if track["stageId"] == STAGE)


def jobs(replay):
    if replay:
        data = json.loads(replay.read_text())
        track, = data["stages"]
        if track["stageId"] != STAGE or not track["commands"]:
            raise SystemExit("Expected a saved Midnight Garden replay with recorded inputs.")
        yield "replay", data["seed"], data["input"], track
        return
    for expected, filename in (("clear", "Campaign.json"), ("death", "GardenDeath.json")):
        track = fixture(filename)
        digest = hashlib.sha256(json.dumps(track, sort_keys=True).encode()).hexdigest()[:12]
        for repeat in (1, 2):
            yield f"scripted-{expected}-{repeat}", 1971, f"{filename}@{digest}", track
    for seed in SEEDS:
        yield f"pilot-{seed}", seed, "dodge-v1", None


def launch(player, folder, seed, scripted, timeout):
    args = [player, "-batchmode", "-screen-width", "1280", "-screen-height", "800",
            "-screen-fullscreen", "0", "-logFile", folder / "player.log", "-sg-garden-test", str(seed)]
    if scripted:
        args.extend(["-sg-replay", folder / "replay.json"])
    with (folder / "process.log").open("w") as log:
        try:
            result = subprocess.run(args, env=dict(os.environ, SPACE_GIRL_SAVE_DIRECTORY=str(folder)),
                                    stdout=log, stderr=subprocess.STDOUT, timeout=timeout)
            if result.returncode:
                return "crash", f"player exit {result.returncode}"
        except subprocess.TimeoutExpired:
            return "timeout", f"watchdog after {timeout:g}s"
        except OSError as error:
            return "crash", str(error)
    return None, None


def describe(events, outcome, reason):
    starts, splits, damage, prisms = {}, [], [], []
    last_wave = last_patrol = None
    for event in events:
        kind, tick, source = event["kind"], event["tick"], event.get("source")
        if kind in ("WaveStart", "BossStart", "PatrolStart"):
            if kind == "PatrolStart":
                last_patrol = source
            else:
                last_wave = source
            starts[source] = dict(id=source, kind=kind[:-5], start=tick, end=None, ticks=None)
            splits.append(starts[source])
        elif kind in ("WaveEnd", "BossEnd", "PatrolEnd"):
            split = starts[source]
            split.update(end=tick, ticks=tick - split["start"] + 1)
        elif kind == "Hurt":
            damage.append(dict(tick=tick, source=source, wave=last_wave, hearts=event.get("hearts")))
        elif kind in ("Power", "PrismRelease"):
            prisms.append(event)
    end = events[-1] if events else None
    if not outcome:
        result = end.get("source") if end else None
        if not end or end["kind"] != "Results":
            outcome, reason = "crash", "player exited without Results"
        elif result == "clear":
            outcome, reason = "clear", "Results"
        elif result == "death":
            outcome, reason = "death", damage[-1]["source"] if damage else "unknown"
        else:
            outcome, reason = "crash", f"invalid Results source: {result}"
    ticks = 0
    if end:
        # Admission is recorded during the tick, other cues after it completes.
        ticks = end["tick"] + int(not end["kind"].endswith("Start") and end["kind"] != "Pilot")
    counts = Counter(e["kind"] for e in events)
    return dict(outcome=outcome, reason=reason, activeTicks=ticks, activeSeconds=ticks / HZ,
                lastWave=last_wave, lastPatrol=last_patrol, damage=damage, prisms=prisms,
                deaths=counts["Death"], continues=counts["Continue"], splits=splits,
                shots=counts["Fire"], bombs=counts["Bomb"], lastEvent=end)


def confirmed_death(events):
    """GardenPlaytest emits Death immediately after the fatal Hurt in the final tick."""
    for index in range(1, len(events)):
        death = events[index]
        if death["kind"] == "Death":
            hurt = events[index - 1]
            return (hurt["kind"] == "Hurt" and hurt["tick"] == death["tick"] == events[-1]["tick"]
                    and hurt.get("source") is not None and hurt["source"] == death.get("source")
                    and hurt.get("hearts") == death.get("hearts") == 0)
    return False


def attempt(player, root, job, build_info, timeout):
    name, seed, version, track = job
    folder = root / name
    folder.mkdir()
    inputs = dict(seed=seed, input=version, stages=[track] if track else [])
    if track:
        save(folder / "replay.json", inputs)
    started = time.monotonic()
    outcome, reason = launch(player, folder, seed, track is not None, timeout)
    elapsed = time.monotonic() - started
    if not track:
        commands = list(journal(folder / "commands.jsonl"))
        inputs["stages"] = [dict(stageId=STAGE, commands=commands)]
        save(folder / "replay.json", inputs)
    events = list(journal(folder / "events.jsonl"))
    first = events[0] if events else None
    observed = None
    if first and first["kind"] == "Start":
        observed = {key: first.get("source" if key == "heroine" else key) for key in STARTER}
    run = dict(name=name, stage=STAGE, hz=HZ, seed=seed, input=version, difficulty="Normal", loadout=observed,
               wallSeconds=round(elapsed, 3), **build_info, **describe(events, outcome, reason))
    issues = []
    if run["outcome"] in ("crash", "timeout"):
        issues.append(run["reason"])
    else:
        if observed != STARTER or first["tick"] != 0:
            issues.append("unexpected starting state")
        if not track and not any(e["kind"] == "Pilot" and e["source"] == version for e in events):
            issues.append("pilot version mismatch")
        if name.startswith("scripted-clear"):
            moved = any(e["kind"] == "Move" and e["x"] != first["x"] for e in events)
            if run["outcome"] != "clear" or not moved or not run["shots"] or not run["bombs"]:
                issues.append("expected movement, Fire, Bomb and clear")
        if name.startswith("scripted-death"):
            if run["outcome"] != "death" or run["deaths"] != 1 or not confirmed_death(events):
                issues.append("expected damage and death")
    run["issues"] = issues
    save(folder / "result.json", run)
    return run


def divergence(left, right):
    """Compare observed events in order, excluding the input provider label on pilot playback."""
    def trace(folder):
        for event in journal(folder / "events.jsonl"):
            if event["kind"] != "Pilot":
                yield event
        path = folder / "result.json"
        if path.exists():
            result = json.loads(path.read_text())
            if result["outcome"] in ("crash", "timeout"):
                yield dict(kind=result["outcome"], tick=result["activeTicks"], source=result["reason"])

    completed = False
    for a, b in zip_longest(trace(left), trace(right)):
        if a != b:
            return dict(tick=min(e["tick"] for e in (a, b) if e), expected=a, actual=b)
        completed = a["kind"] == "Results"
    return None if completed else {"incomplete": "no successful player exit with Results"}


def aggregate(runs):
    outcomes = Counter(r["outcome"] for r in runs)
    clears = [r["activeTicks"] for r in runs if r["outcome"] == "clear"]
    clusters = Counter(r["lastWave"] or "before first wave" for r in runs if r["outcome"] == "death")
    splits = defaultdict(list)
    for run in runs:
        for split in run["splits"]:
            if split["kind"] != "Patrol":
                splits[f'{split["kind"]} {split["id"]}'].append(split["ticks"])
    medians = {}
    for key, values in splits.items():
        complete = [v for v in values if v is not None]
        medians[key] = dict(reached=len(values), completed=len(complete),
                            medianTicks=statistics.median(complete) if complete else None)
    return dict(outcomes={key: outcomes[key] for key in ("clear", "death", "crash", "timeout")},
                clearRate=len(clears) / len(runs), clearTicks=clears,
                medianClearSeconds=statistics.median(clears) / HZ if clears else None,
                deathClusters=clusters, splits=medians)


def metrics(label, group):
    counts = " ".join(f"{name}={n}" for name, n in group["outcomes"].items())
    seconds = group["medianClearSeconds"]
    median = "—" if seconds is None else f"{seconds:.3f}s"
    deaths = ", ".join(f"{k} ×{v}" for k, v in group["deathClusters"].items()) or "—"
    return (f'{label}  {counts}  clear rate {group["clearRate"]:.1%}  '
            f'median active clear {median}  deaths by wave {deaths}')


def split_cell(split):
    if not split:
        return "—"
    ticks = split["medianTicks"]
    duration = "—" if ticks is None else f"{ticks:g}"
    return f'{duration} ({split["completed"]}/{split["reached"]})'


def summary(report, baseline):
    lines = [f'Midnight Garden  {report["build"]}  {report["revision"]}  Normal  {HZ} Hz']
    lines.append("Inputs  " + ", ".join(dict.fromkeys(r["input"] for r in report["runs"])))
    if baseline:
        lines.append(f'Baseline         {baseline["build"]}  {baseline["revision"]}')
    for r in report["runs"]:
        hits = ", ".join(f'{h["tick"]}/{h["source"]}' for h in r["damage"]) or "—"
        lines.append(f'{r["name"]:18} seed {r["seed"]}  {r["outcome"]:7} {r["activeTicks"]:5} ticks  '
                     f'{r["activeSeconds"]:7.3f}s  last {r["lastWave"] or "—"}  end {r["reason"]}  hits {hits}')
        lines.extend("  ERROR " + issue for issue in r["issues"])
    for label, diff in report["comparisons"].items():
        status = "exact event match"
        if diff:
            status = diff.get("incomplete") or f'first divergence at tick {diff["tick"]}  {json.dumps(diff)}'
        lines.append(f"{label}  {status}")
    for label, group in report["groups"].items():
        old = baseline["groups"].get(label) if baseline else None
        lines.extend(["", metrics(label, group)])
        if old:
            lines.append(metrics("baseline", old))
        lines.append("Median active ticks (completed/reached)     current" + ("       baseline" if old else ""))
        previous = old["splits"] if old else {}
        for key in dict.fromkeys([*group["splits"], *previous]):
            line = f'{key:40} {split_cell(group["splits"].get(key)):14}'
            lines.append((line + (split_cell(previous.get(key)) if old else "")).rstrip())
    return "\n".join(lines) + "\n"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    target = parser.add_mutually_exclusive_group()
    target.add_argument("--build", action="store_true", help="build the local dev player before running")
    target.add_argument("--player", type=Path, default=APP, help="existing development .app")
    parser.add_argument("--out", type=Path, default=BUILD / datetime.now().strftime("%Y%m%d-%H%M%S-%f"))
    parser.add_argument("--replay", type=Path, help="saved attempt's replay.json")
    parser.add_argument("--baseline", type=Path, help="previous report.json")
    parser.add_argument("--timeout", type=float, default=60, help="wall seconds per process")
    args = parser.parse_args()
    if not math.isfinite(args.timeout) or args.timeout <= 0:
        parser.error("timeout must be positive")
    if args.build:
        build()
    app = args.player.resolve()
    player = app / "Contents/MacOS/space-girl"
    if not player.is_file():
        parser.error("missing Space Girl player, run with --build or pass --player PATH.app")
    guid = build_id(app)
    stamp = app.parent / "revision.json"
    info = json.loads(stamp.read_text()) if stamp.exists() else {}
    if info.get("build") != guid:
        info = dict(build=guid, revision=guid)
    baseline = json.loads(args.baseline.read_text()) if args.baseline else None
    root = args.out.resolve()
    if root.exists():
        parser.error(f"refusing to replace existing output {root}")
    root.mkdir(parents=True)
    runs, groups, checks = [], defaultdict(list), {}
    for job in jobs(args.replay):
        run = attempt(player, root, job, info, args.timeout)
        runs.append(run)
        groups[run["name"].rsplit("-", 1)[0]].append(run)
    if args.replay:
        if (args.replay.parent / "events.jsonl").is_file():
            checks["saved replay"] = divergence(args.replay.parent, root / "replay")
    else:
        for route in ("scripted-clear", "scripted-death"):
            checks[route] = divergence(root / (route + "-1"), root / (route + "-2"))
    report = dict(stage=STAGE, hz=HZ, runs=runs, comparisons=checks,
                  groups={label: aggregate(items) for label, items in groups.items()}, **info)
    save(root / "report.json", report)
    text = summary(report, baseline)
    (root / "summary.txt").write_text(text)
    print(text, root)
    return int(any(checks.values()) or any(r["issues"] for r in runs))


if __name__ == "__main__":
    raise SystemExit(main())
