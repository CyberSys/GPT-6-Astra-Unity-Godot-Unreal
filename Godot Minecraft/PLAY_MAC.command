#!/bin/bash
set -euo pipefail

GODOT_VERSION="4.7.2"
ARCHIVE_NAME="Godot_v${GODOT_VERSION}-stable_macos.universal.zip"
DOWNLOAD_URL="https://github.com/godotengine/godot/releases/download/${GODOT_VERSION}-stable/${ARCHIVE_NAME}"
EXPECTED_SHA512="38aa16e5bba2083941fc5b3e54be0089bd4cc35e32415f5b9fd9a8a6a7b9818255d44532ea8ef94b5aef56c4b407c2d634fa4f657e4ebe681ebbf59b7bac69ca"
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_ROOT="$SCRIPT_DIR"
CACHE_BASE="${XDG_CACHE_HOME:-$HOME/Library/Caches}"
RUNTIME_ROOT="$CACHE_BASE/AstraBlockworld/Godot-${GODOT_VERSION}"
ARCHIVE_PATH="$RUNTIME_ROOT/$ARCHIVE_NAME"
GODOT_APP="$RUNTIME_ROOT/Godot.app"

fail() {
  printf '\nLaunch failed: %s\n' "$1" >&2
  printf 'Read START_HERE_RU.md or START_HERE_EN.md for help.\n' >&2
  read -r -p 'Press Enter to close...' _
  exit 1
}

trap 'fail "Unexpected error on line $LINENO."' ERR

if [[ ! -x "$GODOT_APP/Contents/MacOS/Godot" ]]; then
  mkdir -p "$RUNTIME_ROOT"
  printf 'Downloading official Godot %s...\n' "$GODOT_VERSION"
  curl --fail --location --progress-bar "$DOWNLOAD_URL" --output "$ARCHIVE_PATH"

  ACTUAL_SHA512="$(shasum -a 512 "$ARCHIVE_PATH" | awk '{print $1}')"
  if [[ "$ACTUAL_SHA512" != "$EXPECTED_SHA512" ]]; then
    rm -f "$ARCHIVE_PATH"
    fail 'The downloaded Godot archive failed its SHA-512 integrity check.'
  fi

  printf 'Extracting Godot...\n'
  ditto -x -k "$ARCHIVE_PATH" "$RUNTIME_ROOT"
  rm -f "$ARCHIVE_PATH"
  xattr -dr com.apple.quarantine "$GODOT_APP" 2>/dev/null || true
fi

[[ -x "$GODOT_APP/Contents/MacOS/Godot" ]] || fail "Godot was not found at $GODOT_APP"

printf 'Starting Astra Blockworld...\n'
open -n "$GODOT_APP" --args --path "$PROJECT_ROOT"
