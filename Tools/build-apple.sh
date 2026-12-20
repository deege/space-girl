#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(awk '/^m_EditorVersion:/ {print $2}' ProjectSettings/ProjectVersion.txt)
unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
mkdir -p Builds/Full

build() {
    echo "Building $1 (see Builds/Full/$1.log)"
    "$unity" -batchmode -quit -nographics -projectPath "$PWD" -buildTarget "$1" \
        -executeMethod "SpaceGirl.Editor.DistributionBuild.$2" -logFile "$PWD/Builds/Full/$1.log"
}

if [[ "${1:-}" == "--development" ]]; then
    build iOS ExportDevelopmentIOS
    exit 0
fi

build StandaloneOSX BuildMac
SG_APPLE_BUILD=$(tr -d '[:space:]' < version.txt)
export SG_APPLE_BUILD
build iOS ExportIOS
if [[ "${SG_SKIP_XCODE:-0}" != 1 ]]; then
    open -a Xcode "Builds/Full/v1.0.$SG_APPLE_BUILD/iOS/Unity-iPhone.xcodeproj"
fi
