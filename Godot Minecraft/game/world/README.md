# Voxel world

Deterministic 16 × 16 chunks use packed voxel arrays, halo-aware hidden-face culling, separate opaque/transparent mesh surfaces, and per-chunk concave collision. Two WorkerThreadPool jobs generate data and meshes without creating per-block nodes. Initial 3 × 3 collision is installed before the player is released. Streaming radius is configurable from 2 through 10 chunks. Block edits rebuild the touched chunk and affected boundary neighbors.

The vertical range is deliberately reduced to −32 through 111 for practical GDScript streaming. Natural terrain, deterministic vegetation, and structure templates reconstruct from the seed; only player changes are saved per dimension. Water and lava support bounded short-range spreading and basic mixing. Fluid simulation is a practical approximation, and unsupported fluid cells do not yet retract when their source is removed.

`surface_height(x, z)` returns the Y coordinate of the uppermost natural solid block, so standing feet are one unit above it. Structures may rise above natural terrain. `ensure_spawn` preserves safe requested underground positions and installs nearby collision before returning a safe feet position. World block coordinates use floor division, including negative coordinates. `biome_at_position` includes the underground cave identities.

Overworld includes a grassy spawn basin, furnished village with farm/well, ruined portal, walk-down stronghold and twelve-frame portal room/library, mineshaft, and desert pyramid. The Nether has five biome palettes, cavern floor and ceiling, lava sea, fungi forests, fortress/spawners, and bastion. The End has its central island, ten obsidian pillars with crystal positions, an inactive fountain, an arrival platform, outer islands/chorus plants, city, and ship. `loot_for` supplies seeded-structure chest contents to the game's persistent container system.

Decorative shape geometry and collision include slabs, fixed-facing stairs, fences, gates, walls, doors, trapdoors, buttons, shelves, chains, chests, beds, and lanterns. Doors/gates do not infer orientation or neighboring connections in this mesher. End and Nether portal surfaces have their own thin geometry. Mobs, inventory, portal activation, and boss progression are owned by the game controller/entity modules.

Run engine integration validation:

    Godot_v4.7.2-stable_win64_console.exe --headless --path . --script game/world/test_world.gd

The test verifies 3 × 3 startup, real physics collision from above, background streaming, negative chunk coordinates, a boundary edit with rebuilt collision, all three dimensions, persistent per-dimension edits, End void, and ten crystal locations.

For reproducible rendering inspection:

    Godot_v4.7.2-stable_win64_console.exe --path . --script game/world/preview_world.gd -- overworld

Replace the final argument with `nether` or `end`. Each run saves `.astra-run/world_<dimension>.png` and exits.

Foliage at the streaming perimeter is rendered only when its trunk's chunk is inside the requested coverage. Canopy ownership changes mesh visibility without changing deterministic voxel data. Crossing a chunk boundary or changing render distance rebuilds only chunks whose foliage dependencies changed. `game/world/test_foliage.gd` exercises the exact default screenshot seed, checks that extending coverage restores supported canopies, and confirms block arrays remain identical.