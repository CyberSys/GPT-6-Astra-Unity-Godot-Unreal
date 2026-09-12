# Feature matrix

`WORKING` means the scoped behavior below is connected to playable code and checked in engine tests or actual rendering. `PARTIAL` means a useful approximation or incomplete family; it does not mean Java Edition parity. Decorative entries are allowed as building material but are not represented as complete workstation systems.

| Feature | Status | Test notes / practical scope |
|---|---|---|
| Existing project; Godot 4.7.2; GDScript; Forward+ | WORKING | Existing root retained; real D3D12 Forward+ startup, import/parse and gameplay checks pass. |
| Main scene, bootstrap, Input Map, no manual wiring | WORKING | F5 launches game/main.tscn; runtime setup creates nodes/actions. |
| Default Creative | WORKING | Fresh launch asserted; separate Survival inventory. |
| 16×16 packed chunks; hidden-face culling | WORKING | Meshes and collisions per chunk; no node per terrain voxel. |
| Background streaming; local/boundary rebuilds | WORKING | Two workers; negative-coordinate border edits verified by real physics rays. |
| Render distance / window settings | WORKING | UI 2–8 chunks; stationary distance change updates coverage. |
| Modern full vertical range | PARTIAL | Y −32..111 instead of −64..320. |
| Deterministic seeded world generation | WORKING | Seed roundtrip, dimension edits, repeat setup and cache consistency tested. |
| Terrain, hills, coast/ocean, rivers, mountains | WORKING | Multi-noise heights, safe initial basin, meandering/frozen rivers. |
| Plains, forests, birch, taiga, desert, savanna, jungle | PARTIAL | Distinct generated terrain/tree palettes; distribution/proportions simplified. |
| Snow, badlands, swamp, cherry, pale, mushroom biomes | PARTIAL | Generation identities and vegetation; not every requested variant. |
| Mangrove/bamboo/warm and frozen oceans | PARTIAL | Limited vegetation/palette approximations; no full ecology. |
| Caves, ore distribution, underground lava | WORKING | Seeded cavities, ore bands and hazards; simplified geological rules. |
| Lush, Dripstone, Deep Dark, Sulfur caves | PARTIAL | Cave identity/decor exists; full biome mechanics absent. |
| Broad block catalog | WORKING | 527 block IDs including air/internal states; 780 item entries. References validated. |
| Original pixel atlas, grass faces, ores, wood grain | WORKING | Reproducible 16px tiles, actual textured world visually reviewed. |
| Wood/color/stone/copper/Nether/End families | WORKING | Data-generated textured variants and many recipes. |
| Slabs/stairs/fences/walls/doors/trapdoors | PARTIAL | Actual geometry/collision; fixed orientation and incomplete connections. |
| Copper oxidation/waxing | NOT IMPLEMENTED | Oxidation appearance variants are decorative fixed states. |
| Sulfur/cinnabar/potent sulfur/spikes | PARTIAL | Textured blocks and cave decor; no complete geyser/pool chemistry. |
| Walking, sprinting, jumping, mouse look | WORKING | Actual CharacterBody3D; player grounded in integration test. |
| Sneaking / edge protection | WORKING | Slower movement and local ledge check. |
| Step-up / auto-jump | PARTIAL | Ordinary jumping and shape collision; no complete automatic step solver. |
| Creative double-Space flight | WORKING | Explicitly tested in graphical progression run. |
| Swimming, oxygen, drowning, lava/fire/fall damage | WORKING | Connected movement/status simulation; damage and fluid collection tested. |
| Ladder/scaffolding climbing | PARTIAL | Simple climb/hold behavior; no full scaffolding construction rules. |
| Head bob, 3D held item, swing feedback | WORKING | Actual textured block/extruded tool geometry; camera screenshots reviewed. |
| Target ray/outline/adjacent face placement | WORKING | DDA normals and real block edits tested. |
| Placement cannot intersect player | WORKING | Player-AABB rejection; border update covered by world suite. |
| Creative instant mining/unlimited use/invulnerability | WORKING | Automated quantity/mine/damage assertions. |
| Survival hardness, preferred tools, harvest tier | WORKING | Timed mining, correct ore/obsidian tier checks and drops. |
| Mining crack textures | PARTIAL | Visible progress bar and debris/swing; no crack atlas overlay. |
| Creative search/category catalog | WORKING | UI opened/rendered; search filters actual slots, every item entry accessible. |
| Every implemented mob/boss directly spawnable | WORKING | 66 spawn eggs plus boss buttons and /summon. |
| Survival hides Creative catalog | WORKING | Separate Survival grid/book; admin testing commands remain available. |
| Slot dragging/splitting/shift transfer/hotbar/offhand | WORKING | Cursor-based moves, right-click splits, transfer and metadata preservation. |
| Stack transactions / full backpack safety | WORKING | Actual craft-result button and partial pickup regression tests pass. |
| Equipment and armor damage reduction | PARTIAL | Armor slots/protection work; full wear rules and visible armor overlays absent. |
| Physical 2×2 / 3×3 crafting grids | WORKING | Shaped, shifted and mirrored matches; invalid arrangement rejected. |
| Recipe book / family-generated recipes | WORKING | 474 valid recipes; actual resource-consumption tests. Many recipes simplified. |
| Furnace, fuel, output and persistence | WORKING | Raw iron becomes ingot after elapsed fuelled processing. |
| Blast furnace / smoker | PARTIAL | Shared furnace behavior and timings, not strict vanilla recipe/speed separation. |
| Chests/barrels/shulker storage | WORKING | Persistent containers; structure loot; transfers tested. |
| Ender chest | WORKING | Shared container key across blocks/dimensions. |
| Double chests, shulker contents retained as item | NOT IMPLEMENTED | Containers persist at block coordinates only. |
| Tool/weapon/armor tiers incl copper/netherite | WORKING | Data-backed progression/recipes, durability and mining requirements. |
| Combat cooldown, knockback and mob damage | WORKING | Melee occlusion, Survival damage and mob deaths tested. |
| Bow/crossbow/arrows | PARTIAL | Working projectiles, hits, ammo/durability; simplified draw/loading timing. |
| Shield | PARTIAL | Held/offhand blocking reduces damage; direction/durability approximated. |
| Spear/trident | PARTIAL | Real models, spear reach/movement bonus, trident projectile; no full charge/enchantment rules. |
| Health/hunger/saturation/regeneration/XP | PARTIAL | Functional survival loop/HUD; approximate numeric progression and difficulty. |
| Food set | WORKING | Raw/cooked foods, bread, produce; restores hunger/saturation. |
| Death/respawn/drop recovery | WORKING | Actual death, armor/offhand drops, metadata recovery and respawn tests. |
| Totem of undying | WORKING | Fatal damage prevented, totem consumed and effects applied; regression test. |
| Farming hoe/seeds/crops/bone meal | PARTIAL | Wheat/carrot/potato growth and harvest; moisture, random-tick economy simplified. |
| Sapling trees / leaves decay | PARTIAL | Saplings grow trees; full leaf-decay algorithm absent. |
| Sugar cane/cactus/pumpkin/melon farming | PARTIAL | Natural/placed blocks; incomplete growth and seed pipelines. |
| Breeding, taming, shearing, milking | WORKING | Species interactions, baby spawn/growth, sheep regrowth and milk effects. |
| Villager trades and piglin barter | PARTIAL | Real item exchange; limited offers, no full profession economy. |
| Fishing | PARTIAL | Cast into water, delayed catch, durability; no full bobber/bite minigame. |
| Spyglass, compass, clock | PARTIAL | Working zoom/coordinate/time uses; simplified presentation. |
| Name tags/anvil rename and lead | PARTIAL | Visible persistent names and follower behavior; no physical rope/leash path rules. |
| Brush archaeology | PARTIAL | One brushed find per tracked sand/gravel cell; no full archaeology content. |
| Fluid sources, buckets, bounded flow/mixing | PARTIAL | Actual natural water/lava targeting, collection, placement, mixing tests; no complete flow-level retraction. |
| Nether evaporation / water extinguishing | WORKING | Nether bucket placement evaporates; water clears burning. |
| Day/night, square sun/moon, stars, fog | WORKING | Runtime sky/light cycle, time controls and generated celestial geometry. |
| Rain/snow/thunder | PARTIAL | Rain streaks and weather fog; no full snow accumulation/thunder/lightning. |
| Beds / spawn / night skip / explosive wrong dimension | WORKING | Connected mechanics and persistent spawn data. |
| Respawn anchor | PARTIAL | Charge and Nether spawn; charge consumption/validation simplified. |
| Mob framework / natural population cap | WORKING | 66 rigs instantiated/animated in tests; capped spawning, health/drops/status. |
| Priority passive/hostile/Nether/End silhouettes | WORKING | Actual articulated pixel-textured rigs visually inspected; no capsule final models. |
| Full individual behavior for all 66 species | PARTIAL | Family AI for secondary mobs; see entities feature document. |
| Zombie/skeleton/creeper/spider/enderman/slime specials | WORKING | Chase/arrows/fuse+terrain explosion/climb/teleport/splitting approximations tested. |
| Ghast/blaze/piglin/hoglin/strider | PARTIAL | Flying fireballs, reflection, rods, barter, ground AI/lava mount; broad vanilla behavior incomplete. |
| Shulker/Wither/witch status projectiles | WORKING | Homing levitation, Wither decay, poison and fire effect hooks. |
| Warden/Creaking | PARTIAL | Dangerous ranged attack/look-dependent motion; no full vibration/heart system. |
| Copper golem | PARTIAL | Real nearby copper-chest transfer with animation; simplified sorting/routing/oxidation. |
| Sulfur Cube | PARTIAL | Absorb/remove real block, pause AI, split; block-dependent physics and geysers incomplete. |
| Happy Ghast | PARTIAL | Ride/fly/descend controls; dried-ghast growth pipeline absent. |
| Every requested modern/secondary mob | NOT IMPLEMENTED | 66 selected species; remaining variants/roster not claimed. |
| Loot tables, item drops, XP | WORKING | Data references validated; physics pickups, partial-stack safety and metadata save tested. |
| Village / furnished houses / farms / golem | WORKING | Generated village near initial spawn with villagers and loot. |
| Mineshaft / pyramid / ruined portal | PARTIAL | Real simplified generated structures and chest relationships. |
| Stronghold with walk-down approach and portal room | WORKING | Generated 12 frames, actual activation and safe locator verified. |
| Mansion/outpost/monument/ancient city/trial chambers/etc. | NOT IMPLEMENTED | Remaining large structure list deferred. |
| Built/ignited Nether portal; dwell and return | WORKING | Actual constructed frame tested; inventories/edits persist through travel. |
| Portal linking / 8:1 coordinate scaling | PARTIAL | New links scale coordinates; remembered return point; no full search/link network. |
| Nether cavern/lava/ceiling/five biome identities | WORKING | Separate persistent seed-based world; actual graphics reviewed. |
| Fortress/blaze area/bastion/ancient debris | WORKING | Generated locations, mobs, ore and progression loot. |
| Pearls + blaze powder -> eyes -> 12-frame End portal | WORKING | Actual Survival crafting/consumption and active 3×3 portal tested. |
| Eyes of Ender guidance | PARTIAL | Coordinates/distance and particles; no full flying-eye entity. |
| End island/void/pillars/crystals/arrival platform | WORKING | Ten crystal locations, real void, safe arrival and dimension tests. |
| Ender Dragon combat | WORKING | Articulated wings/neck/tail/jaw, orbit/perch/ranged behavior, health bar, crystal healing/death tested. |
| Dragon exit/gateway/outer islands/city/ship | WORKING | Victory opens portals; actual structures with shulkers/Elytra loot and safe locators. |
| Full boss phases, gateways/respawn ritual parity | PARTIAL | Boss behavior and reward simplified; no complete dragon resummoning ritual. |
| Elytra/fireworks | PARTIAL | Equippable glide/boost implementation; aerodynamic/rocket behavior approximate. |
| Wither construction and boss | WORKING | Soul-sand T + 3 skulls consumed, boss spawns/attacks/drops star; tested. |
| Beacon | PARTIAL | Functional temporary speed/regeneration; no full pyramid/beam/effect UI. |
| Lever → dust → lamp; redstone block/torch | WORKING | Real propagation and on/off lamp tested. |
| Buttons/plates/repeaters/comparators/pistons | PARTIAL | Coarse power behavior / single-direction push; no vanilla timing or full retract/comparison semantics. |
| Hopper | WORKING | Real one-item transfer between above/below containers, metadata tested. |
| Observer/dispenser/dropper/target automation | PARTIAL | Placeable/storage variants; complete automation behavior deferred. |
| TNT/Creeper/Ghast explosions | WORKING | Visible fuse/VFX/sound, entity damage, terrain destruction, chain ignition. |
| XP/enchanting/anvil/smithing | PARTIAL | Real costs and useful enchant effects/repair/netherite upgrades; full enchant economy/repair formulas absent. |
| Brewing/potions | PARTIAL | Working useful effects/fuel/ingredients; direct recipe processing, no full brewing chain UI. |
| Boat | WORKING | Drive, buoyancy, paddle animation, mount/dismount, break/drop and save tested. |
| Minecart and rails | PARTIAL | Drive/collision/powered boost; full rail guidance/junctions absent. |
| Horse/strider/Happy Ghast riding | PARTIAL | Controllable ride behavior with simplified equipment rules. |
| Other vehicles / chest minecart | NOT IMPLEMENTED | No complete transport catalog. |
| Commands / debug / dimension/structure shortcuts | WORKING | /gamemode /give /summon /time /weather /tp /locate /dimension /kill /difficulty /seed /save /clear. |
| /locate biome | NOT IMPLEMENTED | Structure teleport shortcut exists; biome locator absent. |
| Original procedural audio | WORKING | Synthesized footsteps, interactions, pickups, hurt, fuse/explosion/portal; no copied audio. |
| Full creature voices/music/ambience | PARTIAL | Shared sound vocabulary; no music score/full per-species audio. |
| Seed+edits+inventories+containers+dimensions save | WORKING | Atomic JSON with backup; actual roundtrip/metadata tests. |
| All transient state persisted | PARTIAL | Projectiles, active explosion timers, complete fluid queues and every short effect not fully serialized. |
| New worlds / saved-world selection | WORKING | Separate slots, active slot file, previous worlds retained. |
| Full workstation behaviors (loom/grindstone/lectern/etc.) | NOT IMPLEMENTED | Remaining catalog blocks are decorative/placeable only. |
| Original asset regeneration | WORKING | Deterministic headless generator; repeated regeneration/import passes. |
| Asset gate: textured blocks, distinct dimensions | WORKING | Overworld/Nether/End screenshots reviewed on actual renderer. |
| Asset gate: 3D held tools and mob rigs | WORKING | Extruded tools and articulated rigs; boss silhouettes reviewed. |
| Asset gate: icons and original styled HUD | WORKING | Creative/Survival screenshots reviewed; no default Godot panel theme. |
| Asset gate: TNT/portal animation/VFX | WORKING | Atlas shader, fuse geometry and original particles; actual Forward+ shader compilation. |
| Windows export | PARTIAL | Preset ready; export templates absent; editor project runs. |
| Documentation / baseline and final Git history | WORKING | Source project, run guide, tests, feature matrix and session report retained. |

The automated suites validate representative behavior and important failure cases, not every permutation among hundreds of items. Full Minecraft 26.2 parity is explicitly not claimed. Secondary content can share behavior and some requested systems remain unimplemented as listed above.
