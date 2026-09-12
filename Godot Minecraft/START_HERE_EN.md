# How to run Astra Blockworld

No development experience is required. The launchers use the official Godot 4.7.2 build and verify its SHA-512 checksum before starting it.

## Windows 10/11

1. On GitHub, choose **Code → Download ZIP**.
2. Right-click the downloaded archive, choose **Extract All**, and open the extracted folder.
3. Open `Godot Minecraft`.
4. Double-click `PLAY_WINDOWS.bat`.
5. Wait for Godot to download on the first launch. Later launches reuse the cached copy.

If Windows SmartScreen appears, choose **More info → Run anyway**. The readable launcher source is in `tools/Play-Windows.ps1`; it downloads Godot only from the official GitHub release and checks SHA-512.

Godot is cached in `%LOCALAPPDATA%\AstraBlockworld\Godot-4.7.2`. Your game worlds are stored separately in Godot's normal user-data location.

## macOS

1. On GitHub, choose **Code → Download ZIP**.
2. Extract the archive completely and open `Godot Minecraft`.
3. Double-click `PLAY_MAC.command`.
4. Wait for Godot to download on the first launch.

If macOS blocks the file, Control-click `PLAY_MAC.command`, choose **Open**, then confirm. If it says the file is not executable, open Terminal, type `chmod +x ` including the final space, drag `PLAY_MAC.command` into Terminal, and press Return. Launch it again.

Godot is cached in `~/Library/Caches/AstraBlockworld/Godot-4.7.2`. The launcher downloads the official universal build for Apple Silicon and Intel Macs and verifies SHA-512.

## Controls

| Action | Input |
| --- | --- |
| Move / look | WASD / mouse |
| Jump | Space |
| Creative flight | double-tap Space; Ctrl descends |
| Sprint | Shift |
| Mine / attack | left mouse button |
| Place / use | right mouse button |
| Inventory and search | E |
| Survival / Creative | F4 |
| Dimensions, structures, bosses | F6 |
| Menu, save, settings | Esc |

The first world starts in Creative mode. Use the **Esc** menu to save, select a world, and change settings.

## If Godot is already installed

Open `project.godot` in Godot 4.7.2 and press **F5**. You can skip the automatic launchers.

The first automatic launch needs an internet connection. If it is interrupted, run the launcher again. For a persistent failure, delete the cache folder listed above and retry.
