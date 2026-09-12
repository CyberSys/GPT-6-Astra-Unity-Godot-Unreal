# Feature matrix

This records tested behavior and practical scope, not feature parity with Minecraft Java 26.2. `WORKING` means the stated bounded behavior has actual validation evidence. `PARTIAL` means simplified behavior, incomplete coverage, or code awaiting its applicable runtime/visual check. `NOT IMPLEMENTED` means there is no corresponding gameplay system. A decorative catalog definition is not proof of its namesake mechanic.

Evidence comes from real Unity 6000.6.0f1 Editor compilation/validation, launched Windows players, and visible in-game screenshots. Final evidence: 20 Editor result groups, 66 runtime PASS / 0 FAIL, 4 separate-process reload PASS / 0 FAIL, and zero player runtime errors. The public README summarizes these results; private machine logs and test saves are intentionally excluded. Functional assertions and visual review remain separate checks.

Counts are **911 block definitions, 1,249 item definitions, 705 recipes**, and **90 mob/entity definitions including End Crystal**. Counts include decorative and state variants. Recipes comprise 490 shaped crafting, 132 shapeless crafting, 73 smelting and 10 smithing records. These are not counts of fully independent gameplay systems.

## Project, architecture and voxel core

| Feature | Status | Test notes |
|---|---|---|
| Existing project preserved, exact installed Unity used | WORKING | Unity 6000.6.0f1, URP 17.6.0; real Editor import/compile and Windows player builds succeeded. Final build configuration uses BuildOptions.None. |
| Automatic bootstrap and generated launch scene | WORKING | Runtime starts Game from generated Blocklands scene; player smoke reached ASTRA_READY without manual Inspector setup. |
| Data-driven blocks, items, recipes, mobs, biomes, structures, dimensions | WORKING | Actual catalog/ID/recipe validation passed; definitions and generators are used at runtime. |
| Full registries for every status effect/enchantment/loot policy | PARTIAL | Mob loot data exists; player effects/enchantments and some structure loot are compact code-driven approximations. |
| One Unity unit per block; 16×16 chunks; negative coordinates | WORKING | Editor checks negative floor division and edits at negative chunk boundaries. |
| Java vertical range -64 through 320 | PARTIAL | Actual supported range is Y -32 through 159, 192 blocks tall; sea level48. |
| Chunk arrays instead of one terrain GameObject per block | WORKING | One chunk root with opaque/fluid mesh objects; actual startup/collision tests passed. |
| Hidden-face culling and atlas UVs | WORKING | Meshes use neighbor data and original padded atlas; Editor validates UV bounds. Visible textured block faces confirmed. |
| Solid-only mesh collision; non-colliding fluids | WORKING | Physics.Raycast tests hit solid terrain beneath water; player remained standing in standalone. |
| Boundary block edits and neighbor remeshing | WORKING | Runtime edits both sides of chunk boundary; Editor verifies negative edits do not alias. |
| Streaming, dirty queues, render-distance controls | WORKING | World streams during smoke and dimension travel. Distance-sorted generation and localized mesh rebuilding are active. |
| Greedy meshing, vertical subchunks, Jobs/Burst generation | NOT IMPLEMENTED | Culled quads and main-thread generation/collider cooking are used. |
| Stable recording performance at all distances | PARTIAL | Entity caps and reused mesh buffers exist; no comprehensive benchmark. Higher render distance can create streaming stalls. |
| Correct safe spawn and synchronous teleport collision | WORKING | Spawn/head clearance, solid raycast support and safe Nether/End arrival tests passed. Repeated visible capture confirms the ground-level Nether clearing. |
| Full Java skylight, ambient occlusion and block lighting | PARTIAL | Directional vertex shade, terrain-depth darkness and local emission flood; no cross-chunk light propagation or shadow-map sampling in custom shader. |

## Overworld generation and structures

| Feature | Status | Test notes |
|---|---|---|
| Deterministic seed-based terrain/decorations | WORKING | Three seeds, negative chunks and differing generation visit orders produce identical voxel data. |
| Plains, hills, mountains, valleys and coastlines | PARTIAL | Multi-frequency height terrain and climate regions generate. Repeated visible capture confirms smooth green lowlands around spawn; distant biome/terrain fidelity remains simplified. |
| Ocean, warm ocean, frozen ocean, beach and stony shore | PARTIAL | Generated biome identities, sediment and ice; no full marine ecosystem/coral reef simulation. |
| Rivers and frozen rivers | PARTIAL | Noise-band river regions and frozen surfaces; no hydrological river network. |
| 29 surface biome identities | WORKING | All29 guaranteed provinces plus organic climate distribution validated. Identity presence is tested; visual/fidelity coverage is partial. |
| Forest and wood/vegetation differences | PARTIAL | Oak, birch, spruce, jungle, dark oak, acacia, mangrove, cherry/pale oak; silhouettes and materials vary, trees lack full species-specific growth rules. |
| Plains/Forest/Birch Forest/Dark Forest/Taiga/Snowy Taiga/Snowy Plains | PARTIAL | Terrain and vegetation generators wired; only a subset visually reviewed in-game. |
| Desert/Savanna/Jungle/Bamboo Jungle/Swamp/Mangrove Swamp/Badlands | PARTIAL | Surface, filler, tree density and decorations differ; no complete biome ecology. |
| Meadow/Windswept Hills/Jagged Peaks/Frozen Peaks/Stony Peaks/Cherry Grove/Pale Garden | PARTIAL | Distinct height/wood/material identities, with simplified biome edges. |
| Mushroom Fields | PARTIAL | Mycelium and giant mushroom templates; advanced mushroom ecology absent. |
| Noise caves, ores and underground lava | WORKING | Deterministic samples/chunk tests include underground generation; ore/drop references valid. Cave shape/ore distribution differs from Java. |
| Lush/Dripstone/Deep Dark/Sulfur caves | PARTIAL | Four dedicated underground chambers with matching materials and locate coordinates; no full biome-wide ecosystem. |
| Infinite Java-style structure placement | NOT IMPLEMENTED | Primary structures are deterministic fixed landmarks, not region-distributed infinitely repeated structures. |
| Village houses, roads, beds, farms, well, workstations | PARTIAL | Generated village visibly present and villagers/golem seeded. Repetitive templates and simplified bed/roof/block states. |
| Villager professions, schedules, job-site rules | PARTIAL | Direct resource trades exist; full professions, gossip, village simulation and raids absent. |
| Mineshaft | PARTIAL | Underground wooden supports, rails, chest, webs and spawner decoration; no full branching generation. |
| Stronghold and underground entrance/library | PARTIAL | Generated room, descending passage and locate target; a full Survival exploration walk-through was not completed. |
| Twelve-frame End portal activation | WORKING | Editor rejects11eyes and creates exactly3×3 portal on the12th; gameplay targeting fix permits frames to be selected. |
| Ruined portal | PARTIAL | Obsidian/crying-obsidian ruin with one missing top block, surrounding netherrack and chest; repair/ignite uses real portal validator. |
| Desert pyramid and pillager outpost | PARTIAL | Fixed code templates, loot chests and trap/tower geometry; no full structure population/encounter validation. |
| Jungle pyramid, mansion, swamp hut, igloo, shipwreck, buried treasure | NOT IMPLEMENTED | No complete generated templates/gameplay. |
| Ocean ruins/monument, Ancient City, Trail Ruins, Trial Chambers | NOT IMPLEMENTED | Related decorative blocks/mobs do not amount to these structures. |

## Blocks, inventory, modes and player

| Feature | Status | Test notes |
|---|---|---|
| Broad terrain/ores/wood/masonry/colored catalog | WORKING | 911 block definitions including air/states; IDs, drops, icons and material UVs checked in Editor. |
| Twelve wood families and sixteen color families | WORKING | Generated variants exist, are searchable/obtainable, and have original pixel-art assets. |
| Stair/slab/fence/door geometry and orientation | PARTIAL | Real mesh shapes; simplified fixed stair/door directions and fence connections. Open gates now respect non-solid states. |
| Decorative and weathered/waxed copper families | WORKING | Buildable variants/recipes exist. Does not claim automatic oxidation. |
| Copper oxidation, golem oxidation and timed waxing | NOT IMPLEMENTED | Static weathering variants and wax recipes only. |
| New default world is Creative | WORKING | Standalone assertion passed. Existing saves retain their saved mode. |
| Creative invulnerability; no ordinary hostile targeting | WORKING | Player damage ignored; nearby hostile mob did not harm Creative player during smoke. |
| Instant mining, unlimited placement/items, pick block | PARTIAL | Implemented player use/mining paths; not all physical input combinations were automated. |
| Double-Space Creative flight | WORKING | Automated actual Input System double-Space toggles flight; changing to Survival removes it. |
| Separate Survival mode; no Creative catalog privileges | WORKING | Smoke checked switching removes Creative mode and flight. UI source gates catalog/director by mode. |
| Fresh empty Survival start and difficulty selection | PARTIAL | Welcome action clears resources; Normal default and Peaceful/Easy/Normal/Hard supported, full play-through pending. |
| WASD/mouselook/jump/sprint/sneak/gravity/step-up | PARTIAL | CharacterController implementation and standing collision verified; no complete input automation. |
| Swimming/buoyancy/underwater view | PARTIAL | Fluid sampling changes movement, fog and oxygen; approximate dynamics. |
| Safe block targeting, outline and player-overlap placement guard | PARTIAL | Voxel targeting and bounding-box guard implemented; exact DDA/raycast edge cases and all shapes untested. |
| Timed Survival mining, preferred tool, tiers, durability | PARTIAL | Real hardness/tool/tier/durability path; no exhaustive resource progression test. |
| Flint from gravel and basic Survival portal prerequisites | PARTIAL | Gravel/flint drop fix exists; complete resource-to-Nether run pending. |
| Searchable Creative catalog and category tabs | WORKING | Every icon validated, runtime search match verified, actual visible UI reviewed. Mouse interaction edge cases separate below. |
| All registered items and mob/boss spawn access | WORKING | Catalog and90-definition Director wired; runtime sheep/creeper/dragon spawning confirmed. Not every species individually exercised. |
| Hotbar1–9/wheel/counts/durability/offhand | PARTIAL | HUD and slots present; underlying stack operations validated, physical input coverage incomplete. |
| Stack merge/split/drag/right-click/shift-transfer | PARTIAL | Implemented IMGUI interaction; array add/remove tested, complete UI drag scenarios untested. |
| Survival armor slots and2×2 crafting grid | PARTIAL | Mode-specific UI present and2×2 recipe matched in Editor; no player third-person armor renderer. |
| Inventory/chest/furnace/barrel/ender chest/shulker/copper chest | PARTIAL | Persistent shared container logic; colored variants share behavior. No double-chest merge or full shulker portable inventory semantics. |
| Item entities, drops, pickup delay and recovery | PARTIAL | Bounded visible drops, merging/pickup and10-minute lifetime; save JSON integration present, full death recovery untested. |
| Death screen, inventory drops, bed/anchor respawn | PARTIAL | Runtime assertions confirm death drops backpack, carried/crafting items and respawns a healthy Survival player. Bed/anchor eligibility and full manual item recovery remain simplified/partially checked. |

## Progression, survival and world interactions

| Feature | Status | Test notes |
|---|---|---|
| 705 useful recipe definitions and ingredient tags | WORKING | All outputs/inputs/tags valid; log→planks and2×2 crafting-table recipes actually matched. |
| Shaped/shapeless crafting and3×3 crafting table | PARTIAL | Matching/crafting code supports grid placement and backpack recipe book; broad recipe execution not exhaustively tested. |
| Searchable recipe book | PARTIAL | Recipe list filters by station, available grid and search; UI click-to-craft implemented. |
| Wood/stone/copper/iron/gold/diamond/netherite equipment | WORKING | Recipes/items/durability/tier data and75 genuine3D equipment meshes validated. Combat/mining balance remains approximate. |
| Furnaces/fuel/smelting, blast furnace and smoker | PARTIAL | Runtime assertion confirms consumption of real ore/fuel and production of iron. Faster variants exist; specialized food/ore filtering is simplified. |
| Smithing/netherite upgrades | PARTIAL | Diamond equipment + netherite ingot upgrades; mandatory Java upgrade-template step omitted. |
| Anvil, grindstone, stonecutter | PARTIAL | Repair/disenchant and slab cutting implemented; no anvil rename/combine costs or full stonecutter catalog. |
| Loom, lectern, cartography/fletching tables, sign editing, shelves | NOT IMPLEMENTED | Placeable decorative blocks do not have their complete workstation behavior. |
| Chiseled bookshelves, jukebox/music discs, note blocks | NOT IMPLEMENTED | Decorative definitions only; no storage-page/music sequencing systems. |
| Health, Survival damage and Creative mode separation | WORKING | Runtime damage/invulnerability and privilege assertions passed. |
| Hunger/saturation/exhaustion/regen/starvation | PARTIAL | Real counters and difficulty-dependent damage; rates are approximations. |
| Food, raw/cooked food, golden apple effects | PARTIAL | Runtime assertion confirms food restores hunger and consumes a finite item. Eating is instantaneous and food-specific side effects are incomplete. |
| Drowning/oxygen/fall/fire/lava/water extinguishing | PARTIAL | Damage/movement handlers exist; not individually automated in Survival. |
| XP and level HUD | PARTIAL | Mining/mob events award direct XP; approximate level curve, no collectible XP orb ecology. |
| Enchanting: Sharpness/Protection/Efficiency/Power/Unbreaking | PARTIAL | Lapis/level cost and real item modifiers; deterministic type-selected results rather than full random bookshelf/enchantment tables. |
| Silk Touch | PARTIAL | Mining bit hook exists; no complete legitimate enchanting acquisition path verified. |
| Fortune/Infinity/Mending/Lunge | NOT IMPLEMENTED | No complete gameplay implementations. |
| Brewing six useful potions | PARTIAL | Healing/Regeneration/Strength/Speed/Fire Resistance/Night Vision recipes and effects; direct ingredients replace multi-stage brewing/time/fuel slots. |
| Water bottle filling and spyglass | PARTIAL | Source handlers added; bottle filling/zoom awaiting full input regression. |
| Hoe farmland, wheat/carrot/potato growth, bone meal, saplings | PARTIAL | Runtime assertions confirm hoe tilling, seed planting and bone-meal growth to harvestable wheat. Bounded crop/tree ticks simplify hydration/light stages; generated crops need interaction to join active ticking. |
| Sugar cane/cactus/pumpkin/melon farming | PARTIAL | Blocks/decorations exist; complete growth/stem rules absent. |
| Leaves decay | NOT IMPLEMENTED | Generated foliage persists until broken. |
| Breeding/baby growth/shearing/milking/taming | PARTIAL | Runtime checks passed for sheep shearing/wool, wolf taming, cow milk and food-triggered baby breeding. Growth timing and every species-specific interaction are not exhaustively tested. |
| Fishing | NOT IMPLEMENTED | Original3D fishing-rod asset exists; no fishing cast/catch simulation. |
| Bucket water/lava pickup and placement | PARTIAL | Source scanning and placement paths present; no complete source-level fluid semantics. |
| Fluid flow, lava-water conversion, Nether evaporation | PARTIAL | Runtime assertions confirm supported water spread and water/lava conversion to obsidian. Bounded four-level spread simplifies source levels, drainage, infinite renewal and long waterfalls. |
| Day/night, sun/moon/stars/clouds/dimension fog | PARTIAL | Actual scene lighting/materials visible; day cycle and sky objects implemented but full cycle not visually reviewed. |
| Rain | PARTIAL | Toggle, darkened sky and short procedural streaks; no weather accumulation or robust sheltered-rain simulation. |
| Snowfall/thunder/lightning | NOT IMPLEMENTED | Snow terrain is distinct from weather. |
| Overworld sleep and dangerous beds in other dimensions | PARTIAL | Spawn setting/time skip/explosion paths; simplified one-block slab bed and sleep eligibility. |
| Respawn anchor and beacon | PARTIAL | Glowstone spawn setting and click-triggered temporary effects; charge state/pyramid validation/continuous area effects simplified. |

## Nether, End, combat, mobs and transportation

| Feature | Status | Test notes |
|---|---|---|
| Nether frame validation and actual portal fill | WORKING | X/Z orientation,2×3 minimum opening, incomplete-frame rejection and frame-break removal tested in Unity Editor. |
| Portal dwell, dimension transfer and8:1 coordinates | PARTIAL | Dwell/coordinate code wired; direct travel tested, actual player walk-in roundtrip pending. |
| Safe destination portal search/create | WORKING | Editor verified supported arrival outside active portal voxels and dimension edit persistence. |
| Inventory preserved through dimension changes | WORKING | Final release smoke verifies unchanged inventory through mode and dimension changes. A separate player process restores the inventory and all dimension edits from disk; other transient state limits are listed below. |
| Persistent cavernous Nether with five biomes | WORKING | Five biome identities, floor/ceiling and independent world state validated; corrected ground-level arrival and crimson terrain visibly confirmed. Generation remains a simplified cavern model. |
| Lava oceans/glowstone/quartz/gold/ancient debris | PARTIAL | Generated and obtainable materials with recipe links; no full Netherite mining play-through. |
| Fortress/blaze area/bastion | PARTIAL | Fixed structures and population locations; some bridges/rooms simplified. |
| Ender pearls + blaze powder + Eyes of Ender | PARTIAL | Valid loot/recipe chain and locating eye effect; complete Survival acquisition walkthrough pending. |
| End island, void, pillars and safe obsidian arrival | WORKING | Generated geometry/arrival validated; actual End scene and pillar/dragon presence captured. |
| Natural dragon and ten End Crystals | WORKING | Standalone found dragon/crystal entities and articulated dragon renderer hierarchy. |
| Dragon flight/orbit/perch/attacks/healing/crystal damage | PARTIAL | Runtime checks confirm real damage, crystal healing and healing cessation after crystal destruction. Flight/attack/perch patterns are simplified and lack complete encounter coverage. |
| Dragon defeat/XP/exit portal/gateway unlock | PARTIAL | Repeated runtime assertion passes the dragon-defeat progression callback. Exit/gateway/XP paths exist; a full manual Survival victory and post-boss traversal were not completed. |
| Outer islands, chorus, End City and ship | PARTIAL | Fixed city/ship plus seeded islands exist; no full post-boss traversal/loot playthrough. |
| Shulkers and Elytra loot | PARTIAL | End City population and End ship loot source; advanced shell/projectile/portable storage rules simplified. |
| Melee weapons, critical hits, cooldowns and knockback | PARTIAL | Real code, tier damage/sprint spear modifiers; balance/input coverage not exhaustive. |
| Bow/crossbow/trident projectiles | PARTIAL | Runtime Shoot creates updating projectile; crossbow loading and trident return/loyalty differ from Java. |
| Shield and armor mitigation | PARTIAL | Real reduction/armor slots/durability; shield coverage/source direction and armor overlays simplified. |
| Spear tiers and momentum damage | PARTIAL | Seven equipment tiers, reach and sprint damage bonus; no full charge/Lunge system. |
| TNT fuse, terrain destruction and chain reactions | WORKING | Runtime assertions confirm ordinary mining gives recoverable unprimed TNT, delayed ignition, terrain/mob damage, a shorter adjacent chain fuse and eventual fuse cleanup. |
| Creeper explosion and ghast fireballs/reflection | PARTIAL | Behavior/projectile code exists; reflection melee hook and encounter outcomes need complete verification. |
| Wither structure summon,3-head boss and Nether Star | PARTIAL | Soul T/skull validator and articulated boss exist. Runtime checks confirm charge protection, subsequent combat damage and actual Nether Star reward; full player-built summon encounter is not automated. |
| Broad90-definition entity roster | PARTIAL | All requested names obtainable;89 creatures plus End Crystal share about38 rig/AI archetypes. Definitions are not90 unique full behavior implementations. |
| Pig/Cow/Sheep/Chicken/Villager/Horse/Wolf/Iron Golem | PARTIAL | Recognizable articulated rigs; sheep renderer count/spawn tested and visible animals reviewed; all individual behaviors not exhaustively tested. |
| Zombie/Skeleton/Creeper/Spider/Enderman/Slime/Witch/Drowned | PARTIAL | Distinct chase/ranged/fuse/climb/gaze/teleport/hop patterns; approximated navigation, status and combat. |
| Ghast/Blaze/Piglin/Zombified Piglin/Hoglin/Magma Cube/Wither Skeleton/Strider | PARTIAL | Dimension spawning and models exist; floating/ranged/barter/ride subsets, no full ecological parity. |
| Natural biome/light/difficulty spawning and caps | PARTIAL | Runtime mobs populated; caps36natural/120manual/96projectiles. Rules approximate Java spawn/light/chunk behavior. |
| Enderman gaze/water behavior, skeleton spacing, spider climb, slime splits | PARTIAL | Specialized source handlers; direct behavior assertions await dedicated mob run. |
| Piglin gold neutrality and bartering | PARTIAL | Gold armor detection and resource exchange code; complete inventory/aggression rules simplified. |
| Copper golem chest sorting | WORKING | Runtime assertion confirms walking and transfer from registered copper chest to matching/empty destination without duplication. Full Java sorting/oxidation rules are outside this scope. |
| Sulfur Cube absorption/shears/pause/splitting | PARTIAL | Runtime assertion confirms absorption of a real block and shears recovery. Pause/split code exists; no full property simulation/TNT chemistry. |
| Warden/Creaking/Happy Ghast modern behavior | PARTIAL | Model/AI approximations; no vibration ecosystem, Creaking Heart linkage or ghast growth/harness progression. |
| Advanced additional species ecology, raids and animal variants | NOT IMPLEMENTED | No full allay collection, sniffer digging, bee colony/pollination, professions/raids, regional coat variants or complete marine ecology. |
| Boats and minecarts/rails | PARTIAL | Usable mount movement and water/rail checks; simplified collisions, rail routing and vehicle persistence. |
| Horse/camel/strider/Happy Ghast and other rideable mobs | PARTIAL | Runtime horse saddle/mount/dismount assertion passed. Ride controls exist for other listed species; exact control-item/growth mechanics differ. |
| Powered rails and chest minecart behavior | NOT IMPLEMENTED | Related items/blocks alone do not provide powered rail networks/mobile storage. |
| Elytra and firework boost | PARTIAL | Equip/hold checks, glide approximation and forward boost; not full Java aerodynamic controls. |

## Redstone, commands, saving, assets and completion gates

| Feature | Status | Test notes |
|---|---|---|
| Lever/button/plate/redstone block/wire/lamp circuit | PARTIAL | Runtime lever→wire→lamp circuit and signal-off assertions passed. Other power-source states and full redstone timing/orientation rules are simplified. |
| Repeater behavior | PARTIAL | Refreshes power to15; no accurate configurable delay/locking. |
| Piston/sticky piston | PARTIAL | Fixed +Z one-block push/pull; no12-block chains, orientation states or full immovable/attachment rules. |
| Hopper/container transfer | PARTIAL | Moves items between registered vertical containers at bounded tick intervals; no complete insertion/filter/redstone lock rules. |
| Comparator/observer/target/dispenser/dropper automation | NOT IMPLEMENTED | Some appear as placeable/storage blocks; complete sensing/comparison/ejection behavior absent. |
| Command console and Director | PARTIAL | /gamemode,/give,/summon,/time,/weather,/tp,/locate,/difficulty,/save,/kill,/dimension and Director exist; full malformed-input/UI coverage pending. |
| F3 debug, coordinates/seed/biome/entity/chunk/FPS display | PARTIAL | Actual overlay code; counters available, complete performance profiling not done. |
| Save seed/mode/player/inventory/vitals/time/containers | PARTIAL | Runtime JSON write and cursor/crafting-grid retention checked; all fields serialized with backup. Separate-process reload results are recorded independently; not every field has a dedicated reload assertion. |
| Save modified blocks for every dimension | WORKING | Editor export/import and standalone Overworld/Nether roundtrips passed; untouched terrain regenerated from seed. |
| Save mobs, health and interaction states by dimension | PARTIAL | MobSave imports/exports tame/saddle/baby/shear/absorbed state. Full separate-process restoration of every creature state is not individually asserted. |
| Autosave/backup and application exit save | PARTIAL |60second timer, transition/quit save and backup recovery code; corrupt-file recovery not deliberately exercised. |
| Save complete vehicle/projectile/weather/transient machine state | NOT IMPLEMENTED | Vehicles/projectiles/weather and some active circuit/fuse states are not fully serialized. |
| Original pixel atlas, top/side/bottom, ore/wood/foliage patterns | WORKING | Exported textures visually inspected; world capture shows actual textured blocks, no flat-color terrain placeholder. |
| Item icons for every catalog item | WORKING |1,249 nonempty point-filtered icons validated in real Editor and standalone; original icon sheet reviewed. |
| Held blocks/tools are genuine3D geometry | WORKING |75 mesh depth tests and actual held geometry reviewed; repeated screenshots confirm the smaller first-person item scale. |
| High-priority mobs are articulated, not capsules | PARTIAL | Sheep/dragon hierarchy checks passed; 90 rigs exported. Visible gallery confirms several animals and golems; full visual review of every important species remains incomplete. |
| Ender Dragon recognizable articulated asset gate | WORKING | Torso, neck, jaw, head, segmented tail, membranous jointed wings and legs present; actual End dragon capture reviewed. |
| Wither recognizable three-head asset gate | WORKING | Visible in-game capture reviewed: three separate skulls, ribbed body and articulated silhouette, with textured damage state. |
| Distinct Nether/End materials and animated portals | PARTIAL | Dimension materials and close-up Nether portal surface visibly confirmed. Shader provides original animated modulation; a static capture does not validate its complete animation cycle. |
| TNT recognizable texture/fuse/explosion VFX | PARTIAL | Recognizable TNT/fuse and real blast crater were reviewed in final captures 12/13; pixel burst timing and the full effect/audio cycle were not exhaustively reviewed. |
| HUD is original pixel styling, not default Unity buttons | WORKING | Actual visible UI reviewed; custom hotbar, slots, panels, icons, health/food/armor/oxygen/XP/boss bar drawing. |
| Full third-person player/entity armor overlays | NOT IMPLEMENTED | Inventory/held equipment exists, no general skinned/blocky player armor renderer. |
| Procedural walk/fly/attack/hurt/death animations | PARTIAL | Reusable rig animation in source and visible moving creatures; no exhaustive90-species animation QA. |
| Block break, pickup, damage, death, portal and boss VFX | PARTIAL | Procedural bursts/trails cover major actions; several share generic effects, no complete effect-by-effect review. |
| Original synthesized sound effects | PARTIAL | Runtime procedural footsteps/use/pickup/hurt/bow/fuse/explosion/portal audio; test runs mute audio, no dedicated listening QA. |
| Reproducible asset/scene/prefab generation | WORKING | Actual Editor exported atlas/icons/UI,75equipment prefabs,90mob prefabs and materials; Prepare/Build menus run successfully. |
| No copied/ripped Mojang game assets | WORKING | Code-generated original pixels, meshes and synthesized sounds; no extraction/download dependency. |
| Separate Unity Test Framework suites | PARTIAL | Real Editor entry-point assertions and standalone coroutine tests used; no separate NUnit EditMode/PlayMode package suite. |
| Windows standalone ready to launch | WORKING | The downloadable Windows x64 archive contains the tested BuildOptions.None release: 66 PASS / 0 FAIL and zero player errors. |
| Full prompt completion / Java26.2 parity | PARTIAL | Broad recreation with documented reductions; many stretch systems and exact state/progression rules remain incomplete. |
| Private benchmark telemetry excluded from public release | WORKING | Local session IDs, absolute paths, raw logs, token audit and test saves were deliberately removed before publication. |
