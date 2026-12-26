#!/usr/bin/env python3
"""Build, install and launch the local Unity export on paired Apple devices."""
import argparse
import json
import os
from pathlib import Path
import plistlib
import re
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[1]
SCHEME = "Unity-iPhone"


def devices(target):
    with tempfile.TemporaryDirectory() as folder:
        report = Path(folder) / "devices.json"
        subprocess.run(["xcrun", "devicectl", "list", "devices", "--quiet", "--timeout", "15",
                        "--json-output", report], check=True)
        known = json.loads(report.read_text())["result"]["devices"]

    selected = []
    for kind in ("iPhone", "iPad"):
        if target not in ("both", kind.lower()):
            continue
        matches = []
        for device in known:
            hardware = device["hardwareProperties"]
            connection = device["connectionProperties"]
            if hardware.get("deviceType") != kind or connection.get("pairingState") != "paired":
                continue
            if connection.get("tunnelState") == "unavailable":
                continue
            matches.append(device)
        if len(matches) != 1:
            raise SystemExit(f"{kind}: found {len(matches)} available. Connect and unlock exactly one paired {kind}.")
        if matches[0]["deviceProperties"].get("developerModeStatus") == "disabled":
            raise SystemExit(f"{kind}: enable Developer Mode on the device.")
        selected.append((kind, matches[0]["hardwareProperties"]["udid"]))
        print(f"{kind}: available", flush=True)
    return selected


def project():
    """Only successful regular exports write an iOS asset receipt under Full."""
    versions = [receipt.parent for receipt in (ROOT / "Builds/Full").glob("v*/iOS-assets.tsv")
                if re.fullmatch(r"v\d+\.\d+\.\d+", receipt.parent.name)]
    if not versions:
        return None
    latest = max(versions, key=lambda path: tuple(map(int, path.name[1:].split("."))))
    return latest / "iOS" / f"{SCHEME}.xcodeproj"


def build_command(path):
    return ["xcodebuild", "-project", path, "-scheme", SCHEME, "-configuration", "ReleaseForRunning",
            "-derivedDataPath", ROOT / "Builds" / "iOSDerivedData"]


def settings(path):
    if path is None:
        raise SystemExit("No completed iOS export. Run with --fresh to export from Unity.")
    if not path.is_dir():
        raise SystemExit(f"No export at {path}. Run with --fresh to export from Unity.")
    output = subprocess.check_output(build_command(path) + ["-destination", "generic/platform=iOS",
                                                          "-showBuildSettings", "-json"])
    return next(row["buildSettings"] for row in json.loads(output) if row["target"] == SCHEME)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("target", type=str.lower, choices=("iphone", "ipad", "both"))
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--check", action="store_true", help="Check devices and export settings without deploying")
    mode.add_argument("--fresh", action="store_true", help="Build Mac and export iOS first, advancing version.txt")
    mode.add_argument("--development", action="store_true", help="Build a separate iOS development player with all Practice levels")
    args = parser.parse_args()
    targets = devices(args.target)
    path = project()
    team = os.getenv("SG_APPLE_TEAM")
    if args.fresh or args.development:
        if (ROOT / "Temp/UnityLockfile").exists():
            raise SystemExit("Close the Unity project before exporting iOS.")
        if not team and path and path.is_dir():
            team = settings(path).get("DEVELOPMENT_TEAM")
        if not team:
            raise SystemExit("Set SG_APPLE_TEAM to your Apple development team ID before exporting.")
        command = [ROOT / "Tools/build-apple.sh"]
        if args.development:
            command.append("--development")
        subprocess.run(command, check=True,
                       env=dict(os.environ, SG_SKIP_XCODE="1", SG_APPLE_TEAM=team))
        path = ROOT / "Builds/Development/iOS" / f"{SCHEME}.xcodeproj" if args.development else project()

    config = settings(path)
    team = team or config.get("DEVELOPMENT_TEAM")
    if not team:
        raise SystemExit("Set SG_APPLE_TEAM to your Apple development team ID.")
    app = Path(config["TARGET_BUILD_DIR"]) / config["FULL_PRODUCT_NAME"]
    print(f"Export: {path.relative_to(ROOT)} ({config['PRODUCT_BUNDLE_IDENTIFIER']})", flush=True)
    if args.check:
        print("Signing team configured. No build, install or launch requested.")
        return

    for kind, udid in targets:
        print(f"Building for {kind}…", flush=True)
        subprocess.run(build_command(path) + ["-destination", f"platform=iOS,id={udid}",
                       "-allowProvisioningUpdates", "-quiet", f"DEVELOPMENT_TEAM={team}", "build"], check=True)
        with (app / "Info.plist").open("rb") as info:
            bundle = plistlib.load(info)["CFBundleIdentifier"]
        device = ["xcrun", "devicectl", "device"]
        subprocess.run(device + ["install", "app", "--device", udid, app], check=True)
        subprocess.run(device + ["process", "launch", "--device", udid, "--terminate-existing", bundle], check=True)


if __name__ == "__main__":
    try:
        main()
    except subprocess.CalledProcessError as error:
        raise SystemExit(f"{error.cmd[0]} failed (exit {error.returncode}). See the output above.") from None
