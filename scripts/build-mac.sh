#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
out=dist/macOS
app="$out/PoE2HUD.app"
dir="$app/Contents"
mkdir -p "$dir"/{Helpers,MacOS,Resources}
python3 -c 'from pathlib import Path; p=Path("macos/PoE2.py"); compile(p.read_bytes(),str(p),"exec")'
flags=(-arch arm64 -arch x86_64 -fobjc-arc -mmacosx-version-min=14.0)
xcrun clang "${flags[@]}" -framework Cocoa -framework Carbon -framework CoreImage -framework CoreMedia -framework WebKit -framework ScreenCaptureKit macos/Overlay.m -o "$dir/MacOS/PoE2HUD"
xcrun clang "${flags[@]}" -framework Foundation -framework Vision -framework CoreGraphics macos/ReadStacks.m -o "$dir/Helpers/ReadStacks"
cp macos/Names.js windows/names.json macos/Mixed.js windows/mixed.json macos/Tablets.js windows/tablets.json macos/PoE2.py macos/Update.py "$dir/Resources/"
cp macos/Info.plist "$dir/"
for bin in "$dir/MacOS/PoE2HUD" "$dir/Helpers/ReadStacks"; do
 xcrun lipo "$bin" -verify_arch arm64 x86_64
 if [[ "$bin" == *ReadStacks ]]; then codesign --force -s - "$bin"; fi
done
codesign --force -s - "$app"
codesign --verify --deep --strict "$app"
install -m 755 macos/PoE2.command "$out/PoE2.command"
cp macos/*.txt "$out/"
