#!/bin/bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
ENGINE_ROOT="$($SCRIPT_DIR/FindUnrealEngine.command)"

"$ENGINE_ROOT/Engine/Build/BatchFiles/Mac/Build.sh" \
  Unreal_MinecraftEditor Mac Development \
  -Project="$PROJECT_DIR/Unreal_Minecraft.uproject" \
  -WaitMutex -NoHotReloadFromIDE
