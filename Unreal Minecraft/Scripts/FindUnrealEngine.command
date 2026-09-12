#!/bin/bash
set -euo pipefail

is_unreal_58() {
  local candidate="$1"
  local version_file="$candidate/Engine/Build/Build.version"
  [[ -f "$version_file" ]] || return 1
  grep -Eq '"MajorVersion"[[:space:]]*:[[:space:]]*5' "$version_file" && \
    grep -Eq '"MinorVersion"[[:space:]]*:[[:space:]]*8' "$version_file"
}

candidates=()
[[ -n "${UE_ROOT:-}" ]] && candidates+=("$UE_ROOT")
candidates+=(
  "/Users/Shared/Epic Games/UE_5.8"
  "/Applications/Epic Games/UE_5.8"
  "/Applications/Unreal Engine/UE_5.8"
)

for candidate in "${candidates[@]}"; do
  if is_unreal_58 "$candidate"; then
    printf '%s\n' "$candidate"
    exit 0
  fi
done

echo "Unreal Engine 5.8 was not found. Install it or set UE_ROOT to the engine folder." >&2
exit 1
