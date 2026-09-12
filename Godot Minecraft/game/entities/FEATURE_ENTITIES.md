# Entity implementation and verification

Implementation: Godot 4.7.2 stable, GDScript. Models are created from original, deterministic low-resolution textures and articulated cuboid parts; the dragon uses triangulated wing membranes. No copied game assets and no capsule render placeholders.

## Counts

- 66 registered mob types: all 27 distinct priority types and 39 additional types.
- End Crystal is an additional attackable entity (not a normal mob registry entry).
- Two vehicle families: boat (including the oak-boat alias) and minecart.
- Six entity GDScript files, 1,793 lines in the audited snapshot; 1,543 gameplay/model lines plus 250 validation/render-helper lines.
- Entity bounds: 112 mobs, natural-spawn threshold 38, 24 vehicles, at most 181 dropped stacks and 91 projectiles.

## Confirmed behavior and practical limits

| Feature | Status | Evidence and scope |
|---|---|---|
| All 66 mob models create and animate | WORKING | `test_entities.gd` instantiates every registry entry and ticks every rig. Priority visual sheet rendered and inspected using actual D3D12 Forward+ / NVIDIA RTX 5070. |
| Priority mob anatomy | WORKING | Quadrupeds, articulated humanoids, four-legged creeper, eight-legged spider, thin skeleton with bow, tall Enderman, hanging ghast tentacles, orbiting blaze rods, opening shulker shell, three Wither heads, dragon neck/jaw/tail/legs/wings. |
| Broad secondary species fidelity | PARTIAL | Additional species share family rigs and steering; species-specific proportions/palettes/markings are present where implemented, but this is not complete vanilla behavior or variant coverage. |
| Natural spawning and population limits | WORKING | Dimension-specific rosters, Overworld time-based hostiles, nearby passive groups, distance despawn and bounded populations. Exact biome/light/pack rules and full pathfinding are approximated. |
| Creative hostile immunity | WORKING | Tested all 66 active mobs cause zero player damage in Creative. Attack acquisition and projectile/status damage paths check Creative; parent player damage also rejects it. |
| Survival melee, knockback, damage, death and loot | WORKING | Zombie melee damage verified; reusable health, hit cooldown, drops, XP and short death animations. Difficulty scales attacks. |
| Skeleton/blaze/ghast ranged attacks and creeper fuse | WORKING | Individual chase/range/fuse code, arrows, explosive fireballs and terrain/entity explosion callbacks are wired. This is simplified aiming/pathing. |
| Enderman | PARTIAL | Tall rig, gaze/retaliation aggression, teleport and water sensitivity; does not carry/move terrain blocks. |
| Slime / magma cube | WORKING | Hop and squash animation, smaller offspring on death, separate materials and drops. |
| Shulker / witch / blaze / Wither status hits | WORKING | Homing shulker projectiles carry levitation; witch poison, blaze fire and Wither decay call the player effect hooks. Effect helper and Creative immunity regression-tested. |
| Ender Dragon | WORKING | Articulated flight, orbit/perch cycles, ranged attacks, nearest-crystal healing beam, crystal destruction damage, death effects, reward and victory callback. Separate tests verify healing/destruction/victory; integrated test verifies one dragon and ten crystals and exit-portal activation. |
| Exact dragon fight parity | PARTIAL | Breath clouds, full phase transitions, advanced collision attacks and vanilla resurrection are not reproduced. |
| Wither | WORKING | Three animated heads, flight, explosive attacks, low-health damage reduction, Nether Star and victory callback. Defeat and Nether Star tested. |
| Exact Wither targeting/phases | PARTIAL | Primarily player targeting; no full vanilla invulnerability/spawn sequence or rich multi-target behavior. |
| Animal breeding / attraction | WORKING | Appropriate common food attracts animals; feed nearby adults to produce a baby; timed growth. |
| Taming / sitting | WORKING | Wolves accept bones; cats accept the actual raw-fish item. Follow/wait toggles and saved collar state. Cat interaction regression-tested. |
| Sheep / cow interactions | WORKING | Shears produce wool; fleece regrows on grass; buckets receive milk. Shearing tested. |
| Villager / piglin trade | WORKING | Limited real transactions: wheat/emerald/bread villager trades and gold-for-loot piglin barter. Full profession/trade-screen progression is not implemented. |
| Gold armor neutrality | WORKING | Piglin behavior reads the main game's armor helper. |
| Iron / snow golems | WORKING | Defend against nearby hostile mobs. Snow golem has snow/pumpkin/stick anatomy and throws snowballs. |
| Copper golem | PARTIAL | Every three seconds calls the main mechanics' real copper-chest sorting helper and animates a successful transfer. Oxidation and complete navigation/selection rules are absent. |
| Sulfur cube | PARTIAL | Accepts only placeable blocks, displays absorbed block, stops moving, shears extract it, state/appearance persist, ordinary cubes split. Regression test rejects a sword and accepts stone. Absorbed-material physical behavior and TNT absorption are incomplete. |
| Boats | WORKING | Constructed hull/seats/paddles, water buoyancy, propulsion/turning, mount/dismount, damage/drop, persistence. Mount interaction and serialization tested. |
| Minecarts / advanced mounts | PARTIAL | Minecarts move/collide and receive powered-rail boost, but lack rail-junction guidance. Happy Ghast supports Space ascent, Ctrl descent and Shift dismount; descent is regression-tested. Seat placement is tailored in the main player script. |
| Dropped items / pickups | WORKING | Visible spinning 3D items, gravity, pickup delay, merging, timeout, pickup capacity conservation. Repeated partial pickup proven to retain exactly the uncollected remainder. |
| Durability / enchantment metadata | WORKING | Drop metadata, identical-metadata merge, save/load and pickup metadata transfer. Iron sword durability 17 / Sharpness 2 preserved by test. |
| Per-dimension entity persistence | WORKING | Main and manager save/import mob, drop and vehicle data; tamed, sitting, baby, sheared and absorbed states persist. Dimension travel and JSON save/load validated in integrated suite. |
| Exact save parity | PARTIAL | Active projectiles are transient; item despawn timer restarts on import; mounted attachment itself is cleared on load. |

## Reproducible validation

Run from the project root using the installed console executable (the GUI executable can detach and make shell exit status misleading):

```powershell
godot --headless --path . --script res://game/entities/test_entities.gd --quit-after 300
godot --path . --script res://game/entities/render_entities.gd --quit-after 180
```

Entity regression result: **ENTITY VALIDATION PASSED**. The run covers every rig, Creative immunity, Survival melee, crystal/dragon behavior, Wither loot, shearing, status hooks, item metadata and partial-pickup conservation, sulfur-block filtering, cat taming, vehicle mounting and entity/vehicle serialization.

Visual artifact: `.astra-run/entity_visual_sheet.png`. It shows 16 priority silhouettes, including the Ender Dragon and Wither. Runtime model regeneration uses `MobModel.build()`; the render helper rebuilds the models from scratch.

Read-only integrated audit reran the main self-test with verbose diagnostics: **48 checks, 0 failures**, including dimension identity, inventory preservation, dragon count, crystal count, boss persistence and exit portal. Log: `.astra-run/final-entities-integration-verbose.log`.

The two reported shutdown leaks in that integrated snapshot are **AudioStreamWAV** and **AudioStreamPlaybackWAV**, one reference each. Entity standalone validation exits without leaks; the evidence does not implicate model roots. The root developer was notified to stop/clear audio during shutdown.

## Final integration observations reported to the root developer

- Resolved during the audit: main save_game now materializes pending initial mobs/bosses before first export. This prevents immediate save/pause/quit from preserving an empty End as already initialized.
- Flying mount descent was corrected to Ctrl and regression-tested; Shift remains dismount. Main now supplies separate vehicle/animal/flying-mount seat heights.
- Dragon XP was confirmed to be granted once (1,200) in the audited implementation; main victory callback only activates/persists progression.
