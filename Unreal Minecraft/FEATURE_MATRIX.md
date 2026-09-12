# Astra Minecraft UE — Feature Matrix

Target: the supplied Minecraft Java 26.2 benchmark, implemented from original code and generated assets in the existing Unreal project. This matrix distinguishes source implementation from observed execution. `PARTIAL` means an approximation, incomplete breadth, or code/assets awaiting runtime confirmation. No feature is promoted to `WORKING` solely because a class or asset exists.

The generator currently validates **758 registry entries (502 placeable block entries), 445 quantity-based recipes, 66 spawn eggs, 786 atlas tiles and 27 original sound effects**. Decorative catalog variants do not imply every vanilla block-state rule exists.

## Observed validation evidence

- `Saved/AstraValidation.txt`: **40 runtime checks, 0 failures**. The corrected physical jump test clears and lands on a 100 cm platform; `Saved/Logs/AstraValidation.log` records `ASTRA_JUMP rise=130.63` and `grounded=1`. Other passing checks include real dimension travel, frame construction/activation, quantity-based Survival crafting, TNT terrain destruction, redstone on/off, water spread, all 66 mob instantiations, Wither assembly, boat mount/dismount and an actual SaveGame write/reload.
- `Saved/Screenshots/Astra_Capture1.png`: actual Overworld terrain/held-tool view inspected. The first frame revealed excess lighting contrast and a glass shader error, which were corrected.
- `Saved/Screenshots/Astra_Capture2.png`: actual **1600×900** Creative inventory view inspected. Styled category navigation, catalog grid, scroll track, controls and hotbar render cleanly. The catalog reports 757 obtainable entries because the 758th registry record is air.
- `Saved/Logs/AstraCapture2.log`: fresh SM6 runtime has no material compile errors after the glass correction.
- `Saved/Screenshots/Astra_Capture3.png`: repeated Nether capture visually verifies readable fortress geometry, emissive lava, crimson forest and held pickaxe after the lighting/shadow revision. The repeated capture has no VSM overflow warning.
- `Saved/Screenshots/Astra_Capture4.png`: End arena, pillars, glowing crystals, recognizable dragon wings/tail and the boss bar are visually inspected. The dragon remains stylized; this does not establish the benchmark's cinematic hero-model target.
- `Saved/Logs/AstraParticleFix.log`: `M_Particle` was saved with `used_with_instanced_static_meshes=True`; commandlet finished with 0 errors/0 warnings. The generator preserves that usage flag. Final packaged capture log has no material compile or missing-instancing-usage errors; effect breadth remains a separate partial requirement.
- `Saved/Screenshots/Astra_Capture6.png`: actual **1600×900** Survival inventory view is visually inspected without clipping. It shows the inventory, 2×2 slot layout, recipe book with ingredient counts, green craftable oak-planks entry, armor/offhand slots and finite hotbar. This confirms UI visibility, not a complete crafting/armor/stack-transfer interaction test.
- Final Windows BuildCookRun completed successfully in **93.79 seconds**, **exit 0**, including Editor and Game targets. The actual `Builds/Windows/Unreal_Minecraft.exe` independently passed **40 packaged-runtime checks, 0 failures**, including a measured physical jump and grounded landing on a 100 cm platform. The latest packaged repeat also passed 40/40.
- `Docs/Screenshots/End.png`: final packaged End frame visually verifies a clean black/purple sky, crystals, dragon, boss bar and held tool. `Saved/Logs/AstraPackagedCapture4.log` has no material compile or missing-instancing-usage errors; the previous End realtime-skylight warning is resolved.
- `Docs/Screenshots/Overworld.png`: final terrain, houses, portal and volumetric held pickaxe are visually inspected. `Docs/Screenshots/Mobs.png`: selected livestock, iron-golem and villager silhouettes are inspected as stylized family models. Some livestock silhouettes remain simplified; these frames do not establish visual fidelity for all 66 registered mobs.
- Preserved evidence: `Docs/Validation/Editor.txt` and `Docs/Validation/Packaged.txt` are byte-for-byte copies of the actual completed Editor and final packaged report files, both 40 checks/0 failures. The tested Development package writes saves under `Builds/Windows/Unreal_Minecraft/Saved/SaveGames/`; its automation save file was verified there.
- A passed lower-level check does not imply a full manual Survival walkthrough, complete per-species AI fidelity or inspection of every dimension/material/interaction.

## Project, automation and validation

| Feature | Status | Test notes |
|---|---|---|
| Existing project preserved; no nested replacement project | WORKING | Existing `.uproject` was built and launched directly; generated gameplay and map are under the original project. No nested project was created. |
| Unreal Engine 5.8.2 Windows C++ target | WORKING | Installed UE 5.8.2 Editor target builds and actual Windows runtime launches. Public scripts discover the engine without embedding a private machine path. |
| Default map and GameMode bootstrap | WORKING | Actual fresh runtime loaded `/Game/AstraMinecraft/Maps/AstraWorld`, spawned world/player/HUD and passed the Creative-default assertion. |
| Reproducible original asset generation | WORKING | `UnrealEditor-Cmd -run=pythonscript` executed generator successfully; 7 materials, 7 material instances, 6 textures, 27 sounds and AstraWorld map saved. Log: `Saved/Logs/AstraAssetsFix.log`, exit 0, 0 errors/0 warnings. |
| Registry/recipe data consistency | WORKING | Python generator asserts unique keys, valid output/ingredient references, positive ingredient quantities and a maximum of 1024 atlas tiles; assertions passed. |
| Development Editor C++ compilation | WORKING | The final successful BuildCookRun included Editor and Game targets. Editor and packaged Development runtimes each passed all 40 integration checks; the latest End warning correction is included in the verified package. |
| Editor commandlet startup and asset validation | WORKING | Actual UE 5.8.2 commandlet succeeded with exit 0 and 0 errors/0 warnings, including map/class/material/texture/audio creation and persistence. |
| Pause and cursor return | WORKING | Actual runtime pause freezes simulation; Escape closes the interface, unpauses the world and restores the gameplay input state. |
| Runtime startup and terrain collision | WORKING | Actual startup/chunk checks pass. The physical Survival test rises 130.63 cm, clears a 100 cm platform and lands grounded on it; rendered terrain is continuous. This verifies the tested landing scenario, not every collision edge case. |
| Windows development package | WORKING | Final BuildCookRun completed in 93.79 seconds with exit 0, including Editor and Game targets. Builds/Windows/Unreal_Minecraft.exe exists, passes all 40 runtime checks and produced the final inspected End capture. |
| Packaged Windows runtime | WORKING | Actual Windows Development EXE independently passed all 40 integration checks, including terrain/material loading, jump/landing, dimensions, bosses, TNT and SaveGame round trip. The final packaged End capture is visually verified without the previous material/instancing or End-skylight warnings. |
| Session timing/token/cost report | WORKING | ASTRA_FINAL_REPORT.md records OS timestamps and real per-session Codex usage, with cache/reasoning subsets, request thresholds and separate automatic-review overhead. |

## World engine and generation

| Feature | Status | Test notes |
|---|---|---|
| 100 cm blocks and 16×16 chunk footprint | WORKING | Actual boundary edits at X=15,16,−17 and raycast/adjacent-face assertions passed using the 100 cm grid; source and runtime agree. |
| Chunk meshes, hidden-face culling and atlas UVs | WORKING | Actual gameplay screenshots show continuous textured chunk terrain, correct grass top/side faces and no broad winding/atlas mapping defect. Terrain is chunk meshes, not per-block actors. |
| Neighbor-aware localized block updates | WORKING | Runtime writes/reads on positive and negative chunk boundaries and correct raycast target/adjacent cell passed. Neighbor chunks are dirtied in implementation. |
| Collision and configurable chunk streaming | PARTIAL | Actual initial terrain collision and one-block jump/landing pass; range remains configurable and multiple scenes stream. Sustained traversal, long-run recording performance and every chunk-boundary physics scenario remain less extensively tested. |
| Vertical world range | PARTIAL | Reduced range −32 through 127 is implemented, versus the benchmark's preferred −64 through 320. |
| Seed-based deterministic terrain | PARTIAL | Multi-frequency noise, resource distribution and structure placement use world seed. Runtime repeatability check pending. |
| Plains, forests, birch, taiga, desert, savanna, jungle, cherry and mountain identities | PARTIAL | Noise-selected biome families alter surface and trees; fidelity and transition variety are simplified. |
| Rivers, shorelines, oceans and snowy terrain | PARTIAL | Sea level, river cutoffs, beaches and high/cold snow surfaces are implemented; not a full erosion or climate simulation. |
| Caves, lava and underground ores | PARTIAL | 3D noise caves and depth-dependent ores/lava implemented; ore veins and complete modern ore distribution approximated. |
| Badlands, swamp and mangrove/pale wood catalog | PARTIAL | Some biome identities and broad material families exist; every listed biome does not have bespoke terrain/vegetation. |
| Lush, dripstone, Deep Dark and Sulfur Caves | PARTIAL | Relevant materials/content and sulfur/cinnabar bands exist; full biome generation, geysers and sculk ecology are not implemented. |
| Mushroom Fields, warm-ocean reefs and all modern biome variants | NOT IMPLEMENTED | Catalog materials alone are not biome implementations. |
| Overworld village | PARTIAL | Final Overworld frame visibly verifies terrain, houses, paths, foliage and portal. Settlement breadth, NPC routines and every generated building layout remain simplified. |
| Stronghold and End portal room | PARTIAL | Generated stronghold frame ring activates after all twelve frame-use calls and supports End travel. Complete Survival resource-gathering/stronghold traversal has not been manually played through. |
| Mineshaft, ruined portal and additional showcase landmarks | PARTIAL | Simplified procedural structures; broad vanilla structure fidelity and loot coverage remain incomplete. |
| Full structure catalog (monuments, ancient cities, trial chambers, mansion, shipwrecks, etc.) | NOT IMPLEMENTED | Not claimed from decorative items or landmark labels. |

## Blocks, items and inventory

| Feature | Status | Test notes |
|---|---|---|
| Broad block/item catalog | WORKING | 758 registry records include air; the Creative UI visibly reports 757 obtainable entries. Runtime uniqueness/reference assertions and catalog open/search-input tests pass. |
| Terrain, ores, resource blocks and Nether/End material families | PARTIAL | Original atlas/PBR materials render in actual Overworld, Nether and End captures. Fortress/lava/crimson vegetation and End stone/pillars/crystals are distinct and readable. Every biome, resource variant and material has not been individually inspected. |
| Twelve wood families | PARTIAL | Logs, stripped logs, planks, leaves, saplings and generated building variants included. Full placement orientation and block-state geometry are simplified. |
| Colored wool, concrete, terracotta and glass | PARTIAL | Sixteen colors across four families are generated and accessible. Glass shader alpha wiring was corrected; fresh runtime has no material compile failures. Every tint/transparency scene is not visually checked. |
| Slabs, doors, fences and other non-cube shapes | PARTIAL | Stairs now have a lower half-block and raised half-block, while slabs, thin doors and fence approximations exist. Stair orientation/corner joining, upper slabs and fence connections remain simplified; added stair geometry awaits final visual inspection. |
| Modern copper blocks and equipment | PARTIAL | Copper equipment, chest, decorative oxidation colors and copper golem are represented; oxidation/waxing simulation incomplete. |
| 9-slot hotbar, main inventory, armor and offhand | PARTIAL | Hotbar, Creative catalog and Survival inventory are visibly verified. Capture 6 shows armor/offhand slots and finite hotbar; runtime Survival transition clears Creative inventory. Actual equipment/stack-transfer behavior remains less extensively tested. |
| Creative inventory opening and keyboard search input | WORKING | Actual HUD opens and accepts the typed string diamond. Screenshot 2 separately verifies visible category/catalog layout. |
| Creative search, categories and tooltips | PARTIAL | Actual test opens inventory and enters diamond via keyboard; capture 2 verifies clean category layout, scroll track, catalog grid and hotbar. Every result filter/category/tooltip interaction has not been exercised. |
| All implemented mob spawn eggs, including bosses | PARTIAL | All 66 egg definitions map to the 66 actual registered mobs, and all 66 mob classes instantiate with positive health in the runtime test. Every egg right-click path has not been tested separately. |
| Stacks, splitting, drag/drop and shift transfers | PARTIAL | Inventory interactions are implemented to a practical subset; exhaustive UI manipulation tests pending. |
| Containers and stored inventory | PARTIAL | Container map is serialized and chest-style interaction exists. Actual SaveGame write/load passes for core world data; exhaustive container transfer/content restoration has not been separately asserted. |
| Double chest merging and specialized hopper/container behavior | NOT IMPLEMENTED | Generic storage does not imply full vanilla container rules. |

## Player, Creative and Survival

| Feature | Status | Test notes |
|---|---|---|
| Default Creative mode | WORKING | Fresh-launch runtime assertion passes; Creative state is visible in actual gameplay and Creative collection capture. |
| Creative damage immunity | WORKING | Applying damage leaves Creative player health unchanged in the actual runtime test. |
| Creative flight, invulnerability and unlimited items | PARTIAL | Creative damage immunity passes; flying state is visible in capture 1. Double-space toggling and unlimited item-use loops remain outside the automated assertions. |
| Survival restrictions and fresh inventory | WORKING | Runtime mode switch disables Creative and flight and removes the Creative inventory contents. Survival damage and finite crafting assertions also pass. |
| Survival jump and one-block landing | WORKING | Actual Editor physics test rises 130.63 cm; the packaged EXE independently rises 130.63 cm. Both clear a 100 cm platform and finish grounded on top. These are measured character movements, not positional teleports. |
| WASD/mouse, jump, sprint, sneak and hotbar controls | PARTIAL | Keyboard interface/pause paths and actual Survival movement/jump onto a 100 cm platform pass. Full manual mouse/sprint/sneak/hotbar-control sweep is not claimed. |
| Raycast targeting, outline, mining and adjacent placement | PARTIAL | Runtime raycast returns the exact expected block and adjacent placement cell; boundary edits pass. Complete held-mouse mining/placement animation and overlap scenarios remain partially tested. |
| Timed mining, tool preference, tiers and durability | PARTIAL | Block hardness, pickaxe harvest tiers and shovel/axe speed preferences have real code; timing and drop behavior approximated. |
| Survival health damage | WORKING | Applying damage to the Survival player decreases health in the actual runtime test. |
| Health, hunger, saturation and exhaustion | PARTIAL | Actual Survival damage reduces health while Creative damage does not. Hunger/saturation/exhaustion systems exist; complete balance, starvation and regeneration timing tests are not claimed. |
| Swimming, drowning, fall/fire/lava damage | PARTIAL | Fluid sensing and survival hazards implemented; water movement and collision behavior need interactive tests. |
| Death, inventory drops, respawn and bed spawn | PARTIAL | Death/drop/bed/respawn code exists; core world SaveGame round trip passes. Full death-and-recovery gameplay has not been executed end to end. |
| XP, armor and shield protection | PARTIAL | Numerical effects and HUD data exist; full vanilla combat formula and visible armor fidelity are incomplete. |
| Melee cooldowns, knockback and critical/jab attacks | PARTIAL | Character/mob combat hooks implemented; practical combat testing pending. |
| Bow, crossbow, trident and spear | PARTIAL | Ranged/extended-reach attacks and authored held geometry exist; projectile/draw behavior is simplified. |
| Food and status effects | PARTIAL | Useful food set restores hunger; healing/strength/speed/resistance subset implemented. All registered potion names do not imply complete status simulation. |
| Peaceful/Easy/Normal/Hard balancing | NOT IMPLEMENTED | No claim of complete difficulty scaling. |

## Crafting, farming and progression

| Feature | Status | Test notes |
|---|---|---|
| Real ingredient quantities and output counts | WORKING | 445 recipe definitions pass runtime reference checks; actual Survival log-to-planks crafting succeeds and produces four planks through the ingredient-consuming code path. |
| Survival log-to-planks crafting | WORKING | Actual finite-inventory recipe execution produces four oak planks through the ingredient-consumption path. |
| Survival recipe book / station crafting | PARTIAL | Actual inventory-station oak-log recipe succeeds and outputs four planks. Survival capture 6 visibly shows ingredient counts and the green craftable oak-planks entry. Full recipe-book interaction and every station-specific recipe/timer remain untested. |
| Authentic shaped 2×2/3×3 crafting grids | NOT IMPLEMENTED | Survival UI visibly includes a 2×2 slot layout, but crafting uses quantity-based recipe selection; recipe data does not implement authentic shaped cell matching or a complete vanilla 3×3-grid workflow. |
| Wood, stone, copper, iron, gold, diamond and netherite tools | PARTIAL | All listed tool tiers and six tool/weapon types registered with recipes and stats; recipe book behavior pending. |
| Leather/copper/iron/gold/diamond/netherite armor | PARTIAL | Armor slots/stats and material-cost recipes exist; appearance and durability fidelity simplified. |
| Furnace, blast furnace, smoker and fuel | PARTIAL | Fuel-consuming smelting recipes/station UI; fuel burn duration, progress timing and hopper automation are approximations. |
| Anvil, smithing and netherite upgrades | PARTIAL | Station hooks and upgrade recipes exist; complete repair/rename/template progression not yet confirmed. |
| Enchanting | PARTIAL | Enchantment hooks/table interaction exist; complete randomized vanilla enchanting, bookshelves and every enchantment are not implemented. |
| Brewing | PARTIAL | Awkward potion and useful effect recipes require actual ingredients/fuel; full bottle timing and every effect are incomplete. |
| Hoe farmland, seeds, growth and bone meal | PARTIAL | Farmland/crop blocks, growth hooks and sapling bone meal implemented. Sustainable harvest and visual growth checks pending. |
| Saplings/trees and leaf decay | PARTIAL | Sapling growth exists; complete decay/support rules are not confirmed. |
| Animal attraction, feeding, taming and breeding | PARTIAL | Selected species interactions exist; broad vanilla taming/baby/genetics behavior incomplete. |
| Boat mount and dismount control | WORKING | Actual runtime creates a boat, assigns the player as rider, then dismounts and clears the vehicle-control link. Driving performance is not implied. |
| Fishing, fully functional boats/minecarts and rail physics | PARTIAL | New `AstraVehicle` implements authored boat/cart geometry, boat buoyancy/steering and connected-rail cart motion. Boat mount/dismount assertions pass; driving/rails are not yet automated. Fishing remains NOT IMPLEMENTED. |
| Elytra/firework flight and mount/harness systems | PARTIAL | Elytra equips in the chest slot; Space while falling starts/toggles gliding and RMB with a rocket boosts. Ground/water cancels gliding. Code is implemented but full flight/boost validation is pending. Animal harness/mount systems remain incomplete. |

## Dimensions, bosses and systems

| Feature | Status | Test notes |
|---|---|---|
| Nether obsidian frame validation and ignition | WORKING | Runtime constructs a valid obsidian frame, ignites its interior and verifies portal blocks; an invalid empty frame is rejected. |
| Nether travel preserves inventory and dimension edits | WORKING | Runtime round trip preserves seven diamonds and independently verifies an Overworld stone edit and a Nether diamond-block edit. |
| Nether travel and return with coordinate scaling | PARTIAL | Runtime Overworld→Nether→Overworld travel preserves Survival inventory and independent block edits. Horizontal coordinate scaling is implemented but not numerically asserted in this run. |
| Readable Nether showcase scene | WORKING | Repeated actual capture visually shows fortress, lava, crimson forest and held pickaxe without the previous VSM overflow warning. This narrow scene check does not imply full five-biome fidelity. |
| Persistent Nether terrain and five biome identities | PARTIAL | Runtime dimension edit persistence passes. Repeated Nether capture visibly shows cavernous terrain, lava, crimson vegetation and fortress; all five generated biome identities are not separately visually checked. |
| Fortress, Blaze area and Bastion approximation | PARTIAL | Actual fortress blaze-spawner cell is verified and repeated Nether capture shows readable fortress geometry. Full fortress/bastion traversal, blaze-rod gathering and loot balance remain simplified and not fully played through. |
| Twelve-frame End portal activation and End travel | WORKING | Runtime activates all twelve stronghold frames, verifies portal interior and travels to the End with inventory intact. |
| Ender eyes locate stronghold and activate frames | PARTIAL | All twelve stronghold frames activate and create the End portal; End travel preserves inventory. Eye-guided locating and complete resource-gathering progression are outside the automated test. |
| End island, obsidian arrival, pillars and crystals | PARTIAL | Actual runtime verifies Dragon plus eight crystals; End capture visibly shows arena/island, pillars and glowing crystals. Arrival-platform safety and every arena geometry/progression case remain less extensively tested. |
| End arena and Dragon boss-bar presentation | WORKING | Actual End capture visibly shows the arena, pillars, glowing crystals, recognizable dragon wings/tail and a readable boss bar. Cinematic quality and the full fight remain separate partial requirements. |
| Ender Dragon fight | PARTIAL | Actual arena spawn, crystal healing/destruction, defeat progression and exit activation pass. End capture shows recognizable wings/tail and boss bar. The test uses lethal debug damage rather than a full player-driven fight; cinematic model fidelity is not claimed. |
| Crystal healing and dragon defeat unlock | WORKING | Timed runtime assertion observes damaged Dragon health increasing from crystals; crystal destruction, persistent victory flag and exit-portal activation all pass. |
| Outer islands, gateways, End City/ship and Elytra rewards | PARTIAL | Simplified late-End content hooks; complete reachable/reward/vehicle chain not verified. |
| Wither construction trigger | WORKING | Placing the soul-sand T and all three skulls actually consumes the summoning structure and adds a Wither entity. |
| Wither construction and boss combat | PARTIAL | Actual soul-sand T plus three skulls consumes the structure and creates a Wither in runtime. Complete ranged fight, drops, phases and visual quality are not covered by that assembly test. |
| Beacon effects and respawn anchors | PARTIAL | Beacon now checks a 3×3 valid mineral-block base and applies nearby speed/healing plus beam effects. This implementation is not yet behavior-tested; respawn-anchor fidelity remains incomplete. |
| All 66 registered mobs can instantiate | WORKING | Runtime loops through the entire actual MobKeys roster and verifies each spawn returns a living entity, including Dragon and Wither. |
| 66-mob roster | PARTIAL | All 66 registered mobs, including bosses, instantiate with positive health in actual gameplay. Every species behavior, silhouette and animation has not been individually inspected. |
| Priority passive/hostile/Nether mobs | PARTIAL | Final mob-gallery capture visibly verifies selected livestock, iron golem and villager family silhouettes. All 66 mobs instantiate, but every individual appearance/behavior and vanilla AI parity are not verified. |
| Creeper fuse/explosion, skeleton arrows, enderman teleport | PARTIAL | Reusable combat/AI implementations present; actual encounter tests pending. |
| Ghast/Blaze ranged attacks, slime splitting and Shulker shell | PARTIAL | Family-specific behavior implemented; visual/gameplay verification pending. |
| Warden, Creaking, Copper Golem and Sulfur Cube | PARTIAL | Species and selected specialized hooks exist; full modern mechanics, sorting and sulfur property absorption incomplete. |
| Natural spawning and entity caps | PARTIAL | Actual Nether runtime creates dimension-specific population; caps and time/biome rules exist. Long-run ecology, despawning and population behavior are not exhaustively tested. |
| Loot, pickups and XP progression | PARTIAL | Loot/pickup/XP code and saved drop-state fields exist; entity serialization passes the actual SaveGame check. Complete resource pickup/XP/death recovery loops are not separately asserted. |
| Local water-source spread | WORKING | Runtime places a supported water source, advances simulation and verifies water in an adjacent cell. |
| Water/lava flow and bucket interactions | PARTIAL | Actual placed-water source spreads into a neighboring cell. Lava, buckets, swimming, mixing and level-equivalence remain a practical approximation with less direct test coverage. |
| Day/night and dimension ambience | PARTIAL | Overworld, repeated Nether and final packaged End captures are inspected. Nether is readable after CSM/warm-light adjustments; End now has a clean black/purple sky without its previous realtime-skylight warning. Full day/night transitions and every ambience effect remain less extensively checked. |
| Rain, snowstorms, thunder, lightning and complete weather commands | NOT IMPLEMENTED | No full weather simulation claimed. |
| Redstone lever → wire → lamp | WORKING | Runtime circuit assertion verifies power reaches the lamp through wire, then switches off after lever power is removed. Powered lamp uses an independent emissive atlas mask. |
| Pistons, repeaters, TNT ignition | PARTIAL | Simplified push/propagation/TNT fuse logic exists. Lever state persistence, one-second button expiry and pressure-plate sources are implemented; these additions and timing/orientation edge cases are not all tested. |
| Comparator, observer, dispenser, dropper and hopper automation | PARTIAL | Catalog and selected interaction support; most full component behavior is incomplete. |
| TNT fuse and voxel destruction | WORKING | Runtime primes placed TNT, advances its fuse and verifies destruction of TNT and a neighboring dirt voxel. |
| TNT terrain/entity destruction and chain reactions | PARTIAL | Actual primed TNT waits for its fuse, explodes and destroys itself plus a neighboring dirt voxel. Radial entity damage, knockback and chain reactions exist but were not independently asserted. |
| Debug/admin commands and mode switcher | PARTIAL | Give/summon/time/tp/dimension/locate/save/clear/fly/renderdistance controls implemented; console input and unsupported commands documented separately. |
| Actual SaveGame serialization round trip | WORKING | Editor and packaged EXE both write and reload AstraAutomationWorld successfully; seed, inventory slot count, edited-block/entity counts and victory flag pass explicit assertions. The tested Development package saves under Builds/Windows/Unreal_Minecraft/Saved/SaveGames/. |
| Save/load world seed, edits, dimensions and player state | PARTIAL | Actual SaveGame write/reload returns matching seed, inventory slot count, >20 edits, >60 entities and the dragon-victory flag. Dimension block-edit round trip also passes. Exact equality of every health/hunger/container/player-location field is not asserted. |
| Entity persistence across save and dimensions | PARTIAL | Actual SaveGame round trip contains >60 saved entities; implementation captures/restores entity and item-drop state by dimension. Exact AI/transient state and each drop lifespan are not separately verified. |

## Mandatory visual asset gate

| Feature | Status | Test notes |
|---|---|---|
| Original generated assets; no extracted Minecraft assets | WORKING | Images/audio are generated from project-owned mathematical definitions and deterministic noise; no downloaded/ripped art is used. |
| Authored terrain families and separate top/side faces | WORKING | Atlas and actual Overworld captures visibly verify distinct grass/dirt/stone/wood surfaces and separate grass top/side treatment; the Creative catalog displays natural-material variety. |
| PBR base color, normal, roughness, metallic and emissive masks | WORKING | Actual SM6 runtime loads generated material graphs and textures. After glass correction, fresh `AstraCapture2.log` has no material compile failures; rendered surfaces and atlas are visible. |
| Cutout leaves, transparent glass and moving water | PARTIAL | Leaf cutouts visibly work and corrected glass shader compiles in fresh runtime. Water flow passes; transparency sorting and animated water appearance need their own scene inspection. |
| Animated portal/lava/glow material treatment | PARTIAL | Repeated Nether capture visibly verifies bright lava; End capture shows glowing crystals. Time-pulsed material graphs are implemented, but static screenshots do not verify every animation/distortion or portal transition effect. |
| Important mobs have articulated recognizable geometry | PARTIAL | Final mob-gallery frame verifies selected livestock, iron-golem and villager silhouettes as articulated/stylized family models; End capture verifies the Dragon silhouette. Some livestock proportions remain simplified. All 66 distinct appearances and animation states are not visually verified. |
| Convincing Ender Dragon hero asset | PARTIAL | Actual End screenshot shows a recognizable articulated dragon silhouette with visible wings and tail. The model is intentionally stylized and does not establish cinematic/realistic hero-asset quality or every animation state. |
| Convincing Wither boss asset | PARTIAL | Three-headed articulated boss assembly; final silhouette/material/VFX inspection pending. |
| Held blocks/tools are real 3D geometry | WORKING | Final Overworld and End captures visibly verify a volumetric held pickaxe; Creative capture also shows the held block behind the UI. These are actual 3D geometry. Tool detailing is stylized and every held-item variant is not individually inspected. |
| Distinct original inventory item icons | WORKING | Actual 1600×900 Creative capture verifies authored terrain tiles and hotbar silhouettes including diamond pickaxe, glass, torch and egg; assets contain generated tool/armor/food families. |
| Functional props have recognizable authored surfaces | PARTIAL | Chest, furnace, crafting, bed, TNT and station surfaces are authored. Chests now add a projecting metal latch and beds a raised pillow; final geometry screenshots remain pending. Animated lids, complete two-block beds and several station silhouettes remain simplified. |
| Styled Creative collection and hotbar | WORKING | Actual 1600×900 capture visually verifies the complete authored Creative catalog panel, category list, search field, item grid, scroll indicator and hotbar without layout clipping. |
| Styled Survival inventory layout | WORKING | Actual 1600×900 capture 6 visibly verifies inventory and 2×2 slot layout, recipe book/ingredient counts, craftable oak-planks highlight, armor/offhand slots and finite hotbar without clipping. Full craft/equip/transfer flow is not implied. |
| Styled HUD, inventory, tooltips and boss bars | PARTIAL | Creative collection/hotbar and Survival inventory are visually verified at 1600×900; End capture verifies a readable Dragon boss bar. Survival panels show recipe counts, armor/offhand slots and finite stacks without clipping. All tooltip, station and changing-health interactions remain less extensively inspected. |
| VFX for explosions, portals, boss events and pickups | PARTIAL | Instanced procedural effects and emissive materials are implemented. Explicit M_Particle instancing usage is saved and the final packaged capture log has no missing-usage/material compile errors. Exhaustive animation, explosion/portal/boss effect quality and full Niagara breadth are not claimed. |
| Original audio avoids silence | PARTIAL | 27 synthesized WAV files imported successfully as USoundWave assets, covering all currently referenced generic gameplay cue names; actual audible playback pending. |
| No missing/checkerboard materials in gameplay | PARTIAL | Inspected Overworld, Creative, Nether and End scenes show authored materials. Packaged material-load assertions pass and the final End capture log has no material compile or missing-instancing-usage errors. Every catalog variant and mob/effect has not been individually visually inspected. |
| Cinematic lighting and recording-ready performance | PARTIAL | Repeated Nether is readable without VSM overflow; final packaged End shows clean black/purple sky, glowing crystals, recognizable dragon/boss bar and held tool without prior material/skylight warnings. Both runtimes pass all 40 checks. Cinematic realism and sustained recording FPS across every scene are not fully established. |
