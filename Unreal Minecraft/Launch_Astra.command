#!/bin/bash
set -u

PROJECT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT="$PROJECT_DIR/Unreal_Minecraft.uproject"

for app in \
  "$PROJECT_DIR/Builds/macOS/Unreal_Minecraft.app" \
  "$PROJECT_DIR/Builds/macOS/Mac/Unreal_Minecraft.app"; do
  if [[ -d "$app" ]]; then
    open "$app" --args -windowed -ResX=1600 -ResY=900 "$@"
    exit $?
  fi
done

echo "First launch: locating Unreal Engine 5.8 and compiling the game..."
if "$PROJECT_DIR/Scripts/Build_Mac.command"; then
  ENGINE_ROOT="$($PROJECT_DIR/Scripts/FindUnrealEngine.command)"
  EDITOR="$ENGINE_ROOT/Engine/Binaries/Mac/UnrealEditor.app/Contents/MacOS/UnrealEditor"
  if [[ -x "$EDITOR" ]]; then
    "$EDITOR" "$PROJECT" /Game/AstraMinecraft/Maps/AstraWorld \
      -game -windowed -ResX=1600 -ResY=900 "$@" &
    exit 0
  fi
fi

echo "Automatic build did not produce the game application."
echo "Install Unreal Engine 5.8 and Xcode, or set UE_ROOT to the engine folder."
echo "Opening the project through its macOS file association instead..."
open "$PROJECT"
