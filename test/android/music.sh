#!/bin/bash
# Plays, stops and unloads music 300 times (test/android/music) on an emulator or a device, as the releases that
# queues run Android's audio track and threads, which no fake can stand in for.
#
# Usage: test/android/music.sh [Debug|Release]     (Debug by default: a failure in the background ends the game)
#
# It builds the game first. It uses the device adb finds, or ANDROID_SERIAL. Exits nonzero if a round fails or the
# game ends.

cd "$(dirname "$0")/music" || exit 1
CONFIGURATION=${1:-Debug}
PACKAGE=com.dotgame.framework.musictest
ADB=adb

dotnet build -c "$CONFIGURATION" -p:EmbedAssembliesIntoApk=true --nologo -v q || exit 1
$ADB install -r "bin/$CONFIGURATION/net11.0-android/$PACKAGE-Signed.apk" > /dev/null || exit 1

results() { $ADB logcat -d -s MusicTest:I | tr -d '\r' | sed -nE 's/.*MusicTest *: +//p'; }

$ADB logcat -c
$ADB shell am force-stop "$PACKAGE"
activity=$($ADB shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$PACKAGE" | tail -1 | tr -d '\r')
$ADB shell am start -W -n "$activity" > /dev/null

for _ in $(seq 180); do
    results | grep -q "^done" && break
    if [ -z "$($ADB shell pidof "$PACKAGE")" ]; then
        echo "FAIL the game ended"
        break
    fi
    sleep 1
done

results
results | grep -q "^done" || echo "FAIL the rounds didn't finish"
$ADB shell am force-stop "$PACKAGE"
results | grep -q "^done, 0 failed"
