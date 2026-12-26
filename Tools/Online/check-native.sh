#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
out=Builds/Validation/Online
mkdir -p "$out"
android="/Applications/Unity/Hub/Editor/$(awk '/^m_EditorVersion:/ { print $2 }' ProjectSettings/ProjectVersion.txt)/PlaybackEngines/AndroidPlayer"
xcrun --sdk iphoneos clang++ -fobjc-arc -std=c++17 -target arm64-apple-ios16.0 -isysroot "$(xcrun --sdk iphoneos --show-sdk-path)" -fmodules-cache-path="$PWD/$out/Modules" -c Tools/Online/UCGameCenter.mm -o "$out/GameCenter.o"
for version in games-v2/"$(cat Tools/Online/games-v2.version)" base/18.5.0 basement/18.9.0 tasks/18.2.0; do
    artifact=play-services-${version%/*}
    curl -fsSL "https://dl.google.com/dl/android/maven2/com/google/android/gms/play-services-$version/$artifact-${version#*/}.aar" -o "$out/$artifact.aar"
    unzip -p "$out/$artifact.aar" classes.jar > "$out/$artifact.jar"
done
"$android/OpenJDK/bin/javac" --release 11 -cp "$out/*:$android/SDK/platforms/android-36/android.jar" -d "$out" Tools/Online/PlayRecords.java
