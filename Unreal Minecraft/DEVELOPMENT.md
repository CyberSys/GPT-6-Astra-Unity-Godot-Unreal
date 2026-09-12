# Astra development

## Environment and bootstrap

Existing project: Unreal_Minecraft.uproject. Existing runtime module: Unreal_Minecraft.
Verified engine: **Unreal Engine 5.8.2**, changelist 56702186, compatible changelist 55116800. The public scripts discover a Launcher/custom installation and accept `UE_ROOT`; no private machine path is embedded.
Windows toolchain: installed Visual Studio MSVC 14.51.36257, Windows SDK 10.0.26100.0. UBT notes this compiler is newer than its preferred 14.50 version; successful builds are the validation criterion.

The full 2,526-line benchmark was read. The prompt remains in the repository as `GPT-6-Astra_Unreal_Minecraft_Prompt.md`. Aggregate timing and usage results are preserved in `ASTRA_FINAL_REPORT.md`; raw private session telemetry is intentionally excluded.

Default map is /Game/AstraMinecraft/Maps/AstraWorld. Native AstraGameMode creates AstraWorld, uses AstraCharacter and AstraHUD, and binds the native player controller. World generation happens during game start; the editor map contains authored lighting and a player start. Press Play; no Blueprint wiring is required.

## Runtime architecture

- AstraRegistry: deterministic generated definitions, item/block flags, tiers, durability, food, interactions, loot keys and recipes. Scripts/astra_catalog.py is the source of truth; generated C++ helpers are split to remain compilable.
- AstraWorld: seeded noise, height/biome caches, 16×16 chunks, hidden-face culling, procedural meshes, mesh collision, local rebuilds, streaming, structures, separate dimensions and simulation.
- AstraCharacter: native first-person controls, block raycast, inventory, survival, mining, held geometry, equipment, gliding and commands.
- AstraHUD: deliberately styled Canvas inventory, search, category tabs, tooltips, carried stacks, recipe/station UI, hotbar, health/food/oxygen/XP and real pause.
- AstraMob/AstraGeometry: 66 registry species, beveled/generated articulated meshes, procedural animation, family-specific behavior, projectiles, loot, bosses and interactions.
- AstraVehicle: modeled boats and minecarts, mounting, buoyancy/rails, collision approximation, 8-vehicle cap.
- AstraValidation: real game-mode integration tests using -AstraTest; rendered scene capture using -AstraCapture=N.

One block is 100 cm. Horizontal chunks are 16×16; vertical range is **Z=-32 through 127**, deliberately reduced from the reference 384-block span. Terrain uses chunk actors, never one actor per block. Generation/mesh submission runs on the game thread with limited per-frame work; physics cooking is asynchronous except the initial safe landing chunks. Default render radius 7 chunks, adjustable 2–10. Caches are bounded. Caps are 72 mobs, 200 dropped items and 512 particles.

Overworld has deterministic hills, coasts, rivers, oceans, caves, ore distribution, vegetation and 17 approximate biome identities. Nether and End use distinct generators and materials. The showcase village, ruined portal, mineshaft, stronghold, fortress/bastion and End arena/city are deterministic generated landmarks.

## Rendering choices for procedural terrain

A real Nether capture exposed Virtual Shadow Map page-pool overflow on the runtime ProceduralMeshComponent terrain. The project therefore uses conventional cascaded shadow maps with `r.Shadow.Virtual.Enable=0`. This is a deliberate compatibility/performance choice for the current generated chunk meshes.

Nether lighting uses stronger warm direct light and ambient skylight, with directional-light shadows disabled in that dimension. The solid cavern ceiling otherwise blocked the directional light and made the playable interior excessively dark. Overworld and End retain directional shadows. The repeated Nether scene is readable without VSM overflow. The final packaged End capture shows a clean black/purple sky, crystals, dragon, boss bar and held tool without the previous material/instancing warning. This does not imply that all cinematic/performance targets have been validated.

## Content pipeline

Built-in plugins: ProceduralMeshComponent, PythonScriptPlugin and EditorScriptingUtilities. Existing ModelingToolsEditorMode is retained.
Scripts/generate_assets.py generates original raster source textures and synthesized WAV audio, imports them, builds material graphs/instances and saves the map. It is idempotent and uses ASTRA_ actor labels to replace generated map actors.

Generated content is under /Game/AstraMinecraft/Generated. Material families have atlas base color, normals and roughness/metallic/emission masks. Water is animated; portal/emissive surfaces pulse. M_Entity and M_EntityGlow support vertex color and Tint; M_Particle reads per-instance RGB. There are no imported Mojang textures, audio, logos or models.

Scripts/GenerateAssets.ps1 runs the full generation commandlet. It requires a built Editor module. Run `Scripts/astra_catalog.py` without arguments to regenerate registry C++ and the asset manifest. Generated runtime geometry is recreated automatically on spawning/chunk rebuild.

## Controls

See START_HERE_RU.md for the complete user guide. Core keys: WASD/mouse, Space jump, Ctrl sprint, Shift sneak, LMB mine/attack, RMB use/place, 1–9 and wheel hotbar, E inventory, Q drop, F offhand, MMB pick, double-Space Creative flight, F3 debug, F4 mode, F5 dimension in Creative, T or / commands, Esc pause.

Switching to Survival intentionally clears Creative inventory and resets health/hunger/XP. Normal reload preserves the saved mode and inventory. Survival has a real finite-resource recipe path.

Supported commands: /gamemode creative|survival; /give <key> [count]; /summon <key>; /time set day|night|noon; /tp <X> <Y> <Z> (block coordinates); /dimension overworld|nether|end; /locate (stronghold); /kill; /save; /clear (mobs); /fly (Creative); /renderdistance 2..10.

Vehicles: RMB with the boat/minecart item to place, RMB on the vehicle to mount, WASD relative to the camera to drive, Left Shift to dismount. Boats use water buoyancy and slower land motion; minecarts follow connected rails, with powered-rail acceleration. Runtime boat mount/dismount assertions pass; driving, rail transitions and obstacle behavior are still less thoroughly tested. Vehicles are not saved between launches.

Elytra: RMB to equip in the chest slot, disable Creative flight, then press Space **while falling** to start gliding. Mouse direction steers; diving gains speed. Press Space again to fold the wings. Select a firework rocket and RMB while gliding to boost. Ground contact or water ends gliding. This is an implemented approximation; a complete automated flight/boost test is not yet recorded.

## Persistence

Editor-run saves: `Saved/SaveGames/AstraWorld.sav`. The actual packaged Development executable in this delivery writes to `Builds/Windows/Unreal_Minecraft/Saved/SaveGames/`; this was verified through the packaged automation save. It does not use LocalAppData in this tested configuration. The normal world slot is `AstraWorld.sav`; automation uses `AstraAutomationWorld.sav`.
Save schema stores version, seed, dimension, location/view, mode/flight, selected slot, inventory/equipment, health/hunger/saturation/oxygen/XP, time, sparse edits, containers/portal eyes/switch markers, per-dimension living entities and dropped items, bed spawn and dragon progression.
Untouched terrain is regenerated from seed. Dimension switching retains inventory and each world's state. Autosave every 30 seconds, explicit Save and pre-pawn-EndPlay save.
Test mode uses separate AstraAutomationWorld save slot and never overwrites AstraWorld. -AstraFresh ignores the existing world for that launch; capture mode suppresses normal saves. Do not use -AstraFresh for an ordinary continuing world.

Vehicle state and in-flight furnace batches are not persisted. Active combat timers are reconstructed. Saves do not migrate item IDs across edits to the catalog ordering; use the shipped registry ordering with existing worlds.

## Reproducible build and validation

Run from PowerShell in the project:

- powershell -ExecutionPolicy Bypass -File Scripts/Build.ps1
- powershell -ExecutionPolicy Bypass -File Scripts/GenerateAssets.ps1
- powershell -ExecutionPolicy Bypass -File Scripts/Validate.ps1
- powershell -ExecutionPolicy Bypass -File Scripts/Validate.ps1 -Packaged
- powershell -ExecutionPolicy Bypass -File Scripts/Capture.ps1 -Packaged -Scene 1
- powershell -ExecutionPolicy Bypass -File Scripts/Package.ps1

On macOS, run `./Launch_Astra.command` for the first build and launch, or `./Scripts/Package_Mac.command` to create a local macOS package. See `RUN_MACOS.md` for Xcode and Gatekeeper setup.

Editor target: Unreal_MinecraftEditor Win64 Development.
Game target: Unreal_Minecraft Win64 Development.
Windows packaging cooks /Game/AstraMinecraft and the engine basic shapes needed by runtime procedural helpers.
Expected packaged executable: `Builds/Windows/Unreal_Minecraft.exe`. `Launch_Astra.bat` first launches this file when present, otherwise it uses the installed `UnrealEditor.exe` with the existing project and AstraWorld map. Both launch paths request `-windowed -ForceRes -ResX=1600 -ResY=900`. The batch file is ASCII and accepts additional command-line arguments.
The final Windows BuildCookRun completed successfully in 93.79 seconds with exit code 0, including Editor and Game targets. The actual packaged Development executable independently passed all 40 integration checks with zero failures. The final packaged End capture is saved at `Docs/Screenshots/End.png`; its log, `Saved/Logs/AstraPackagedCapture4.log`, has no material compile or missing-instancing-usage errors. This does not establish a complete manual Survival walkthrough.
Windows scripts use `Scripts/FindUnrealEngine.ps1`; macOS scripts use `Scripts/FindUnrealEngine.command`. Both validate the installed major/minor version and accept `UE_ROOT` for nonstandard paths. macOS compilation and packaging must run on a Mac with Xcode; they could not be executed in the verified Windows session.

Validation output: Saved/AstraValidation.txt and Saved/Logs/AstraValidation.log.
Editor-runtime validation: 40 checks, 0 failures; measured jump rise 130.63 cm with grounded landing on the 100 cm platform. Packaged-runtime validation independently passed 40 checks, 0 failures; measured jump rise 130.63 cm with grounded landing. Runtime log: `Saved/Logs/AstraPackagedValidation.log`. Preserved reports: `Docs/Validation/Editor.txt` and `Docs/Validation/Packaged.txt`. The final End lighting/sky fix is visually verified in the packaged executable; `Docs/Screenshots/End.png` preserves the frame.
Generated asset manifest: Saved/AstraAssetGeneration.json.
Rendered capture flags: -game -AstraFresh -AstraCapture=1..6 -RenderOffscreen -ForceRes -ResX=1600 -ResY=900.
Scenes: 1 Overworld, 2 Creative inventory, 3 Nether, 4 End, 5 mob gallery, 6 Survival inventory. Captures wait for terrain streaming and save actual rendered PNGs under Saved/Screenshots.

## Practical limitations

This is a broad playable recreation, not complete Java 26.2 parity. Recipes use ingredient matching and a recipe book rather than exact vanilla shaped patterns. AI is voxel steering rather than a complete navigation/search system; many secondary mobs reuse family behavior. Player bow is hitscan with visible feedback. Redstone, fluid flow, structures, enchanting, brewing, farming and progression are simplified.
No multiplayer; no full weather simulation; no complete villager economy; no authentic copper sorting/oxidation; no full sulfur/geyser ecosystem; no full mob variant set; no full vanilla boss phases. Stairs now use a lower half-block plus a raised half-block, chests have a projecting latch and beds have a raised pillow. These are authored geometry approximations; orientation, connected stair corners, upper slabs, animated chest lids and full two-block bed rules remain limited. Their final appearance still needs separate scene verification. Double chests, repeater timing, comparator math and extensive automation are incomplete. Detailed status and tested boundaries are maintained in FEATURE_MATRIX.md.
