#!/usr/bin/env bash
set -euo pipefail

# Bundle a self-contained .NET publish directory. Ad hoc signing only.
rid="$1"
case "$rid" in osx-arm64|osx-x64) ;; *) exit 2 ;; esac
app="package/Prompt Optimizer.app"
mkdir -p "$app/Contents/MacOS"
cp -R publish/. "$app/Contents/MacOS/"
cp Portable/Info.plist "$app/Contents/"
codesign --force --deep --sign - --timestamp=none "$app"
codesign --verify --deep --strict --verbose=2 "$app"
hdiutil create -quiet -volname "Prompt Optimizer" -srcfolder package -format UDZO "PromptOptimizer-$rid.dmg"
hdiutil verify "PromptOptimizer-$rid.dmg"
