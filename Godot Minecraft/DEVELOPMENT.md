# Astra Blockworld — development guide

This is a playable single-player block sandbox built directly in the supplied Godot project. It is an original implementation and original procedural art, not Mojang source/assets and not a complete implementation of Java Edition 26.2.

## Run

Open `project.godot` in Godot and press **F5**. The main scene is already configured as `game/main.tscn`; no Inspector setup, dependencies or add-ons are needed. Default first launch creates a Creative world. In-game F6 opens world controls.

Alternatively, right-click `tools/Run.ps1` and run with PowerShell, or use:

```powershell
powershell -ExecutionPolicy Bypass -File tools/Run.ps1
powershell -ExecutionPolicy Bypass -File tools/Run.ps1 -Editor
powershell -ExecutionPolicy Bypass -File tools/Validate.ps1
powershell -ExecutionPolicy Bypass -File tools/GenerateAssets.ps1
```

The developer launchers discover Godot from `GODOT_EXE`, `PATH`, a running editor, then common local locations; `-Godot <path>` overrides discovery. The project was validated with **Godot 4.7.2.stable.official.ed1daf0bf**, using **Forward+ / D3D12** on Windows. There are no third-party packages. For a beginner-friendly setup, use `PLAY_WINDOWS.bat` or `PLAY_MAC.command`; these download and verify the pinned official runtime in the user's cache.

Windows export preset is configured. Export templates were not installed, so no standalone Windows executable was produced. Running from the editor or Run.ps1 is fully supported.

## Controls

| Input | Action |
|---|---|
| Mouse / WASD | Look / move |
| Space | Jump; swim/climb upward |
| Double Space | Toggle Creative flight |
| Space / Shift while flying | Ascend / descend |
| Ctrl | Sprint; faster Creative flight |
| Shift | Sneak at edges; bypass block interaction while placing |
| Left mouse | Mine / attack |
| Right mouse | Place / interact / use / eat / fire ranged weapon |
| 1–9 / wheel | Select hotbar slot |
| Middle mouse | Pick target block in Creative |
| E | Inventory; close inventory |
| Q | Drop one item with its durability/enchantments |
| F | Swap selected slot and offhand |
| Esc | Pause/back; releases mouse safely |
| F3 | FPS, seed, XYZ, chunk and biome overlay |
| F4 (also while holding F3) | Immediate Creative/Survival switch |
| F6 | Dimension, structure, time and boss controls |
| / | Command console |
| Right click inventory slot | Split stack / place one |
| Shift click inventory slot | Move to backpack/hotbar or container |
| Right click mount | Mount horse/boat/minecart/Happy Ghast |
| Shift on mount | Dismount |
| Space / Ctrl on Happy Ghast | Ascend / descend |

Creative starts with building blocks, a tool, pig egg, TNT and flint and steel. E exposes all item entries; tabs and search include all implemented spawn eggs and both bosses. Click a catalog entry to assign a stack to the selected hotbar slot, then E to close. Creative and Survival use separate backpacks so switching to fresh Survival gives an empty inventory. Admin commands are deliberately available for benchmark testing in both modes.

## A practical Survival route

Punch logs. Use E's 2×2 grid or recipe book for planks/sticks/table. Place and right-click the crafting table for 3×3 recipes; progress through wood/stone/copper/iron/diamond tools. Stone and ores require suitable pickaxes for drops. Mine coal and raw ores, place a furnace, insert input and fuel and close its screen to resume simulation. Furnace processing takes eight seconds per item.

Make an iron bucket, gather water/lava, and create/mine obsidian with a diamond pickaxe. Build a 4×5 obsidian frame with a 2×3 opening; ignite the interior using flint and steel. Stand in the portal for a short dwell. Nether travel uses 8:1 horizontal scaling for new links and remembers return points. The Nether has a fortress, blazes, piglins, a bastion and ancient debris.

Blaze rods yield powder. Endermen drop pearls; eyes of ender are craftable and right-clicking one provides stronghold direction coordinates. `/locate stronghold` is an optional testing shortcut that teleports into the actual room. Insert twelve eyes into frames, enter the resulting 3×3 portal. End crystals heal the dragon; break them and defeat it. The exit fountain and outer-island gateway activate. The End ship chest contains Elytra and fireworks; equip Elytra in the chest slot, jump again while airborne, right-click a firework for boost.

Build the Wither with a T of soul sand/soil and three placeable Wither skulls. The boss drops a Nether Star. A beacon grants a simple temporary speed/regeneration buff. Beds set Overworld spawn and skip to morning; beds explode outside it. A charged respawn anchor can set Nether spawn.

## Architecture and assets

- `game/main.gd`: bootstraps all nodes, input actions, lighting, commands, interaction, mode/dimension flow and saves.
- `game/data/registry.gd`: 527 block IDs including air/internal states, 780 item entries, 474 generated recipes, 66 mob definitions, biome/dimension/loot/effect/enchantment data.
- `game/world/world.gd`: packed 16×16 columns, 144-block vertical range (Y −32..111), deterministic noise/structure/vegetation generation, DDA targeting, hidden-face culling, transparent surfaces, collision, two WorkerThreadPool jobs, localized dirty rebuilds and streaming.
- `game/player/player.gd`: CharacterBody3D, movement/flight/swimming/ladder/gliding, survival state and actual 3D held equipment.
- `game/entities/`: articulated textured rigs, AI, combat/projectiles, bosses/crystals, drops, mounts and entity persistence.
- `game/systems/`: transactional inventory, containers/smelting/crops/portals/circuits and synthesized audio/weather.
- `game/ui/interface.gd`: original themed Control UI, searchable Creative catalog, physical shaped crafting grid, recipe book, containers, settings and HUD.
- `game/tools/generate_assets.gd`: deterministic original 16px atlas, icon sheet, material/shader resources and representative held meshes. Runtime generation is also automatic; assets require no manual reconnection.

There are no terrain nodes per block. Mesh/collision lives per chunk; geometry supports slabs, stairs, fences, doors and selected functional shapes. Voxel meshes use the atlas and original animated water/lava/portal shader. Mob models are cuboid rigs with pixel materials and procedural animation. Tools are extruded voxel geometry rather than flat sprites. No copied game textures, sounds, fonts, logos or models are included.

## Saves

Actual game data is outside the source project: `%APPDATA%\Godot\app_userdata\AstraBlockworld\worlds\`. The initial slot is `benchmark.json`. New worlds create additional timestamped slots; Esc → Saved worlds switches between them. `active_world.txt` remembers the active slot. Save writes use a temporary JSON file and retain a `.bak` backup.

Data includes seed, per-dimension block edits, player position/health/hunger/XP/effects/spawn, mode, both inventories, equipment/offhand, containers/furnaces, tracked crop/redstone state, dimension entities/drops, boss flag and settings. Untouched terrain is regenerated. Autosave occurs every 60 simulated seconds and on transition/quit. Menus pause simulation, including furnace progress. Inventory-held cursor/crafting stacks return before window-close saving. Tests use separate test saves and never overwrite a real world.

## Validation and limits

`tools/Validate.ps1` performs editor import, asset regeneration, registry/shaped-recipe tests, real physics/streaming/world tests, entity behavior tests, whole-game integration, progression and startup smoke tests. Main scene supports `-- --self-test`, `-- --progression-test`, `-- --smoke-test` and graphical `-- --visual-test`. Visual captures/logs are under ignored `.astra-run/`; the generation pipeline and tests are committed.

The game is deliberately approximate: smaller vertical range, coarse lighting, bounded fluids without full retraction, fixed-facing stairs/doors/pistons, simplified biome/structure distribution, simplified AI, combat/economy/brewing/enchantments and no full redstone tick equivalence. Many secondary interactive-looking blocks are explicitly decorative catalog entries. Rails do not provide full junction/path guidance. Some modern mobs and advanced mechanics remain absent. See `FEATURE_MATRIX.md` and `game/entities/FEATURE_ENTITIES.md` for exact status. This is a substantial working recreation, not full Minecraft parity.
