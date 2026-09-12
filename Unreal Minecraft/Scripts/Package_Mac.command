#!/bin/bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
ENGINE_ROOT="$($SCRIPT_DIR/FindUnrealEngine.command)"

"$ENGINE_ROOT/Engine/Build/BatchFiles/RunUAT.sh" BuildCookRun \
  -project="$PROJECT_DIR/Unreal_Minecraft.uproject" \
  -noP4 -platform=Mac -clientconfig=Development -build -cook \
  -map=/Game/AstraMinecraft/Maps/AstraWorld \
  -stage -pak -archive -archivedirectory="$PROJECT_DIR/Builds/macOS" -utf8output
