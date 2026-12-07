#!/bin/bash
# Copyright (c) 2026 Tryll. All Rights Reserved.
# SPDX-License-Identifier: LicenseRef-Tryll
#
# Re-sign the Tryll server inside a built macOS game, then the game itself.
#
#   bash sign-tryll-server.sh <Game.app> "<identity>" [entitlements.plist]
#
# identity: "Developer ID Application: Name (TEAMID)" for distribution, or "-" (ad hoc).
# entitlements.plist: optional, for the .app only; without it the current ones are kept.
#
# Run it LAST, after any other signing of the .app (Unity's documented --deep
# command does not reach Contents/Resources, where the server lives). It signs
# every Mach-O under Contents/Resources/Tryll/Server on its own, libraries first,
# then executables with the hardened runtime, then the .app. Never --deep.
# Then notarize the .app as usual (xcrun notarytool submit ... --wait; xcrun stapler staple).

set -euo pipefail

if [[ $# -lt 2 || $# -gt 3 ]]; then
	echo "usage: $0 <Game.app> <identity> [entitlements.plist]" >&2
	exit 2
fi

app="${1%/}"
identity="$2"
entitlements="${3:-}"
server="$app/Contents/Resources/Tryll/Server"

if [[ ! -d "$app/Contents" ]]; then
	echo "error: '$app' is not an .app bundle" >&2
	exit 1
fi
if [[ ! -d "$server" ]]; then
	echo "error: no Tryll server at '$server'" >&2
	exit 1
fi
if [[ -n "$entitlements" && ! -f "$entitlements" ]]; then
	echo "error: entitlements file '$entitlements' not found" >&2
	exit 1
fi

stamp=()
runtime=()
if [[ "$identity" != "-" ]]; then
	stamp=(--timestamp)
	runtime=(--options runtime)
fi

is_macho() {
	# Mach-O 64/32 (either byte order) or universal binary.
	local magic
	magic="$(xxd -p -l 4 "$1" 2>/dev/null || true)"
	case "$magic" in
		cffaedfe|cefaedfe|feedfacf|feedface|cafebabe|cafebabf) return 0 ;;
		*) return 1 ;;
	esac
}

xattr -dr com.apple.quarantine "$app" 2>/dev/null || true

libs=()
exes=()
while IFS= read -r -d '' f; do
	is_macho "$f" || continue
	case "$f" in
		*.dylib|*.so) libs+=("$f") ;;
		*) exes+=("$f") ;;
	esac
done < <(find "$server" -type f -print0)

for f in ${libs[@]+"${libs[@]}"}; do
	echo "sign library   ${f#"$app/"}"
	codesign --force --sign "$identity" ${stamp[@]+"${stamp[@]}"} "$f"
done
for f in ${exes[@]+"${exes[@]}"}; do
	chmod 0755 "$f"
	echo "sign executable ${f#"$app/"}"
	codesign --force --sign "$identity" ${runtime[@]+"${runtime[@]}"} ${stamp[@]+"${stamp[@]}"} "$f"
done

echo "sign app       $(basename "$app")"
if [[ -n "$entitlements" ]]; then
	codesign --force --sign "$identity" ${runtime[@]+"${runtime[@]}"} ${stamp[@]+"${stamp[@]}"} \
		--entitlements "$entitlements" "$app"
else
	codesign --force --sign "$identity" ${stamp[@]+"${stamp[@]}"} \
		--preserve-metadata=entitlements,flags "$app"
fi

codesign --verify --strict --verbose=2 "$app"
echo "done: $app"
