#!/bin/bash
# Runs the TextInput checks (test/android/text-input, a game that makes text fields as a game does) on an emulator
# or a device, and types into the last. Android's own field is what's being tested, so no fake can stand in for it.
#
# Usage: test/android/text-input.sh
#
# It builds the game first. It uses the device adb finds, or ANDROID_SERIAL. Exits nonzero if a check fails.

cd "$(dirname "$0")/text-input" || exit 1
PACKAGE=com.dotgame.framework.textinputtest
ADB=adb

dotnet build -c Release --nologo -v q || exit 1
$ADB install -r "bin/Release/net11.0-android/$PACKAGE-Signed.apk" > /dev/null || exit 1

results() { $ADB logcat -d -s TextInputTest:I | tr -d '\r' | sed -nE 's/.*TextInputTest: +//p'; }

wait_for() {
    for _ in $(seq 60); do
        results | grep -q "^$1" && return 0
        sleep 0.5
    done
    return 1
}

$ADB logcat -c
$ADB shell am force-stop "$PACKAGE"
activity=$($ADB shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$PACKAGE" | tail -1 | tr -d '\r')
$ADB shell am start -n "$activity" > /dev/null

if wait_for "type"; then
    sleep 2     # (the keyboard coming up)
    $ADB shell input text Zed
fi
wait_for "done" || echo "FAIL the checks didn't finish"

results | grep -v "^type"
$ADB shell am force-stop "$PACKAGE"
results | grep -q "^done, 0 failed"
