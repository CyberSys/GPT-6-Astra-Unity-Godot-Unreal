using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    public sealed class TerrainGenerator
    {
        public readonly int Seed;
        public readonly DimensionId Dimension;
        readonly Dictionary<string, ushort> ids = new Dictionary<string, ushort>();
        const ushort air = 0;
        readonly ushort bedrock, stone, deepslate, water, lava, netherrack, endstone;
        public TerrainGenerator(int seed, DimensionId dimension)
        {
            Seed = seed; Dimension = dimension;
            bedrock = B("bedrock"); stone = B("stone"); deepslate = B("deepslate"); water = B("water"); lava = B("lava"); netherrack = B("netherrack"); endstone = B("end_stone");
        }
        public ushort B(string key)
        {
            if (!ids.TryGetValue(key, out ushort id))
            {
                id = Catalog.B(key);
                if (id == 0 && key != "air") id = Catalog.B(key.EndsWith("_leaves") ? "oak_leaves" : key.EndsWith("_log") ? "oak_log" : key.EndsWith("_planks") ? "oak_planks" : "stone");
                ids[key] = id;
            }
            return id;
        }
        public string BiomeAt(int x, int z)
        {
            if (Dimension == DimensionId.End) return x * (float)x + z * (float)z < 180 * 180 ? "the_end" : "end_highlands";
            if (Dimension == DimensionId.Nether)
            {
                // Forest clearing at the origin provides a ground-level view of the cavern and lava shore.
                if (x * (float)x + z * (float)z < 48 * 48) return x < -12 ? "warped_forest" : "crimson_forest";
                // Broad provinces keep each Nether identity substantial.
                float n = WorldNoise.Noise(x / 90f, z / 90f, Seed + 615);
                float t = WorldNoise.Noise(x / 170f, z / 170f, Seed + 619);
                if (n < .29f) return "soul_sand_valley";
                if (n > .71f) return "basalt_deltas";
                if (t < .38f) return "warped_forest";
                if (t > .60f) return "crimson_forest";
                return "nether_wastes";
            }
            float dist = Mathf.Sqrt(x * (float)x + z * (float)z);
            if (dist < 190)
            {
                if (x > 52 && z < 25) return "forest";
                if (z > 88) return x < 0 ? "birch_forest" : "forest";
                return "plains";
            }
            // Deterministic distant provinces guarantee every surface biome is discoverable in the director.
            int showcaseX = Mathf.RoundToInt((x - 640) / 180f), showcaseZ = Mathf.RoundToInt((z + 450) / 180f);
            if (showcaseX >= 0 && showcaseX < 6 && showcaseZ >= 0 && showcaseZ < 5)
            {
                int index = showcaseZ * 6 + showcaseX;
                int dx = x - (640 + showcaseX * 180), dz = z - (-450 + showcaseZ * 180);
                if (index < 29 && dx * dx + dz * dz < 64 * 64) return BiomeRegistry.All[index].Key;
            }
            float continental = WorldNoise.Fractal(x / 550f, z / 550f, Seed + 47, 3);
            float temperature = WorldNoise.Noise(x / 210f, z / 210f, Seed + 100);
            float wet = WorldNoise.Noise(x / 210f, z / 210f, Seed + 301);
            float peculiar = WorldNoise.Noise(x / 90f, z / 90f, Seed + 516);
            float river = Mathf.Abs(WorldNoise.Fractal(x / 310f, z / 310f, Seed + 775, 2));
            if (continental < -.30f) return temperature < .3f ? "frozen_ocean" : temperature > .65f ? "warm_ocean" : "ocean";
            if (continental < -.25f) return temperature > .6f ? "beach" : "stony_shore";
            if (river < .022f && dist > 130) return temperature < .28f ? "frozen_river" : "river";
            if (continental > .52f) return temperature < .40f ? "frozen_peaks" : temperature > .66f ? "stony_peaks" : "jagged_peaks";
            if (continental > .32f) return peculiar > .66f ? "cherry_grove" : peculiar < .32f ? "windswept_hills" : "meadow";
            if (temperature < .23f) return wet > .48f ? "snowy_taiga" : "snowy_plains";
            if (temperature < .38f) return peculiar > .75f ? "pale_garden" : "taiga";
            if (temperature > .72f) return wet < .40f ? (peculiar > .57f ? "badlands" : "desert") : wet > .65f ? "bamboo_jungle" : "savanna";
            if (temperature > .6f) return wet > .63f ? "jungle" : wet < .3f ? "desert" : "savanna";
            if (wet > .72f) return temperature > .53f ? "mangrove_swamp" : "swamp";
            if (wet > .60f) return peculiar > .7f ? "mushroom_fields" : "dark_forest";
            if (wet > .40f) return peculiar > .52f ? "birch_forest" : "forest";
            return peculiar > .79f ? "cherry_grove" : peculiar < .17f ? "pale_garden" : "plains";
        }
        public int SurfaceHeight(int x, int z)
        {
            if (Dimension == DimensionId.End)
            {
                float d = Mathf.Sqrt(x * (float)x + z * (float)z);
                if (d < 90 + WorldNoise.Fractal(x / 32f, z / 32f, Seed + 23, 2) * 15)
                    return 56 + Mathf.RoundToInt(WorldNoise.Fractal(x / 35f, z / 35f, Seed + 81, 2) * Mathf.Clamp01(d / 30) * 8 - Mathf.Max(0, d - 65) * .3f);
                float island = OuterIsland(x, z);
                return island > 0 ? 53 + Mathf.RoundToInt(island * 12 + WorldNoise.Fractal(x / 20f, z / 20f, Seed + 820, 2) * 4) : VoxelWorld.MinY - 1;
            }
            if (Dimension == DimensionId.Nether)
            {
                float n = WorldNoise.Fractal(x / 120f, z / 120f, Seed + 91, 4);
                float floor = 40 + n * 31 + WorldNoise.Fractal(x / 25f, z / 25f, Seed + 93, 2) * 8;
                float clearing = 1 - Mathf.SmoothStep(0, 1, Mathf.Sqrt(x * (float)x + z * (float)z) / 45);
                return Mathf.RoundToInt(Mathf.Lerp(floor, 44 + WorldNoise.Fractal(x / 20f, z / 20f, Seed + 94, 2) * 3, clearing));
            }
            var b = BiomeRegistry.Get(BiomeAt(x, z));
            float h = 63 + b.Height + WorldNoise.Fractal(x / 95f, z / 95f, Seed + 52) * 14 * b.Roughness + WorldNoise.Fractal(x / 21f, z / 21f, Seed + 53, 2) * 3;
            // Blend the distant climate mountains smoothly into a broad, low rolling start region.
            float distance = Mathf.Sqrt(x * (float)x + z * (float)z);
            float lowlands = 64 + WorldNoise.Fractal(x / 105f, z / 105f, Seed + 52, 3) * 9 + WorldNoise.Fractal(x / 30f, z / 30f, Seed + 54, 2) * 2;
            float mountainBlend = Mathf.SmoothStep(0, 1, (distance - 160) / 150);
            h = Mathf.Lerp(lowlands, h, mountainBlend);
            // A gentle spawn meadow, a village plateau and a small shoreline produce a readable first view.
            float spawnBlend = 1 - Mathf.Clamp01((Mathf.Sqrt(x * (float)x + z * (float)z) - 15) / 45);
            h = Mathf.Lerp(h, 65 + WorldNoise.Noise(x / 24f, z / 24f, Seed + 541) * 2, spawnBlend);
            float villageBlend = 1 - Mathf.Clamp01((Mathf.Max(Mathf.Abs(x - 28), Mathf.Abs(z - 28)) - 22) / 12f);
            h = Mathf.Lerp(h, 65, villageBlend);
            float lake = Mathf.Sqrt((x + 38) * (float)(x + 38) / (30 * 30) + (z - 24) * (float)(z - 24) / (37 * 37));
            if (lake < 1) h = Mathf.Lerp(h, 42 + lake * 6, Mathf.SmoothStep(0, 1, (1 - lake) / .65f));
            return Mathf.Clamp(Mathf.RoundToInt(h), VoxelWorld.MinY + 10, 138);
        }
        float OuterIsland(int x, int z)
        {
            if (x * (float)x + z * (float)z < 220 * 220) return -1;
            float n = WorldNoise.Fractal(x / 90f, z / 90f, Seed + 991, 3);
            float city = 1 - Mathf.Sqrt((x - 320) * (float)(x - 320) + z * (float)z) / 65;
            return Mathf.Max(n - .04f, city);
        }
        int Ceiling(int x, int z) => Mathf.Max(SurfaceHeight(x, z) + 27, 90 + Mathf.RoundToInt(WorldNoise.Fractal(x / 85f, z / 85f, Seed + 115, 3) * 14));
        public ushort Sample(int x, int y, int z)
        {
            int h = SurfaceHeight(x, z);
            return TerrainBlock(x, y, z, h, BiomeRegistry.Get(BiomeAt(x, z)), Dimension == DimensionId.Nether ? Ceiling(x, z) : 0);
        }
        ushort TerrainBlock(int x, int y, int z, int h, BiomeDef biome, int ceiling)
        {
            if (Dimension == DimensionId.End)
            {
                if (h < VoxelWorld.MinY || y > h) return air;
                float radial = Mathf.Sqrt(x * (float)x + z * (float)z);
                int bottom = radial < 130 ? Mathf.RoundToInt(19 + radial * .24f + WorldNoise.Noise(x / 20f, z / 20f, Seed + 66) * 8) : h - Mathf.RoundToInt(7 + Mathf.Max(0, OuterIsland(x, z)) * 20);
                return y >= bottom ? endstone : air;
            }
            if (y <= VoxelWorld.MinY + (int)(WorldNoise.Hash(x, y, z, Seed) % 3)) return bedrock;
            if (Dimension == DimensionId.Nether)
            {
                if (y >= 151 + (int)(WorldNoise.Hash(x, y, z, Seed) % 4)) return bedrock;
                bool column = x * (float)x + z * (float)z > 24 * 24 && WorldNoise.Noise(x / 21f, z / 21f, Seed + 152) > .87f;
                bool solid = y <= h || y >= ceiling || column;
                if (!solid) return y <= 32 ? lava : air;
                uint ore = WorldNoise.Hash(x / 2, y / 2, z / 2, Seed + 556);
                if (y < 15 && ore % 537 == 0) return B("ancient_debris");
                if (ore % 47 == 0) return B("nether_quartz_ore");
                if (ore % 109 == 0) return B("nether_gold_ore");
                if (y == ceiling && ore % 9 == 0) return B("glowstone");
                if (y == h) return B(biome.Surface);
                if (biome.Key == "basalt_deltas") return B((ore % 3) == 0 ? "blackstone" : "basalt");
                if (biome.Key == "soul_sand_valley" && y > h - 5) return B(y == h ? "soul_sand" : "soul_soil");
                return netherrack;
            }
            if (y > h)
            {
                if (y <= VoxelWorld.SeaLevel) return biome.Key.StartsWith("frozen") && y == VoxelWorld.SeaLevel ? B("ice") : water;
                return air;
            }
            bool specialCave = CaveRoom(x, y, z, out string caveBiome);
            if (specialCave) return y < -24 ? lava : air;
            bool cave = y < h - 5 && y > VoxelWorld.MinY + 3 &&
                ((WorldNoise.Noise3(x / 23f, y / 16f, z / 23f, Seed + 991) > .70f && WorldNoise.Noise3(x / 41f, y / 23f, z / 41f, Seed + 882) > .47f)
                || (Mathf.Abs(WorldNoise.Noise3(x / 31f, y / 20f, z / 31f, Seed + 313) - .5f) < .039f && WorldNoise.Noise3(x / 14f, y / 13f, z / 14f, Seed + 673) > .6f));
            if (cave) return y < -25 ? lava : air;
            if (y == h)
            {
                if (h < VoxelWorld.SeaLevel + 2 && biome.Surface == "grass_block") return B(h < VoxelWorld.SeaLevel - 3 ? "gravel" : "sand");
                return B(biome.Surface);
            }
            if (y > h - 4) return B(biome.Filler);
            if (caveBiome != null && y < 31)
            {
                uint scatter = WorldNoise.Hash(x, y, z, Seed + 994);
                if (caveBiome == "sulfur_caves" && y % 7 < 3) return B(y % 7 == 0 ? "cinnabar" : "sulfur");
                if (caveBiome == "deep_dark" && y == -11) return B("sculk");
                if (caveBiome == "lush_caves" && y == 17) return B("moss_block");
                if (caveBiome == "dripstone_caves" && scatter % 13 == 0) return B("dripstone_block");
            }
            uint o = WorldNoise.Hash(x / 2, y / 2, z / 2, Seed + 1156);
            if (y < 0 && o % 379 == 0) return B("diamond_ore");
            if (y < 8 && o % 107 == 0) return B("redstone_ore");
            if (y < 32 && o % 183 == 0) return B("lapis_ore");
            if (y < 28 && o % 151 == 0) return B("gold_ore");
            if (h > 83 && o % 287 == 0) return B("emerald_ore");
            if (y < 62 && o % 69 == 0) return B("iron_ore");
            if (y > 12 && o % 89 == 0) return B("copper_ore");
            if (y > 3 && o % 47 == 0) return B("coal_ore");
            if (y < 0) return deepslate;
            if (o % 19 == 0) return B("granite");
            if (o % 23 == 0) return B("diorite");
            if (o % 29 == 0) return B("andesite");
            return stone;
        }
        bool CaveRoom(int x, int y, int z, out string biome)
        {
            biome = null;
            if (Mathf.Abs(z - 80) > 22) return false;
            int cx, cy;
            if (Mathf.Abs(x - 176) < 25) { biome = "sulfur_caves"; cx = 176; cy = 23; }
            else if (Mathf.Abs(x + 176) < 25) { biome = "deep_dark"; cx = -176; cy = -6; }
            else if (Mathf.Abs(x - 112) < 25) { biome = "lush_caves"; cx = 112; cy = 24; }
            else if (Mathf.Abs(x + 112) < 25) { biome = "dripstone_caves"; cx = -112; cy = 24; }
            else return false;
            return (x - cx) * (x - cx) / 576f + (y - cy) * (y - cy) / 49f + (z - 80) * (z - 80) / 400f < 1;
        }
        public void Generate(VoxelChunk chunk)
        {
            int ox = chunk.Key.x * 16, oz = chunk.Key.y * 16;
            for (int z = 0; z < 16; z++) for (int x = 0; x < 16; x++)
            {
                int wx = ox + x, wz = oz + z, h = SurfaceHeight(wx, wz);
                var biome = BiomeRegistry.Get(BiomeAt(wx, wz));
                int ceiling = Dimension == DimensionId.Nether ? Ceiling(wx, wz) : 0;
                int top = Dimension == DimensionId.Nether ? VoxelWorld.MaxY - 1 : Mathf.Max(h, Dimension == DimensionId.Overworld ? VoxelWorld.SeaLevel : h);
                for (int y = VoxelWorld.MinY; y <= top; y++) chunk.Blocks[VoxelWorld.Index(x, y, z)] = TerrainBlock(wx, y, wz, h, biome, ceiling);
            }
            Decorate(chunk);
            StructureGenerator.Stamp(chunk, this);
        }
        void Put(VoxelChunk c, int x, int y, int z, string key, bool airOnly = false)
        {
            x -= c.Key.x * 16; z -= c.Key.y * 16;
            if (x < 0 || z < 0 || x >= 16 || z >= 16 || y < VoxelWorld.MinY || y >= VoxelWorld.MaxY) return;
            int i = VoxelWorld.Index(x, y, z); if (!airOnly || c.Blocks[i] == 0) c.Blocks[i] = B(key);
        }
        void Decorate(VoxelChunk c)
        {
            int ox = c.Key.x * 16, oz = c.Key.y * 16;
            // Roots are sampled in an expanded range, so canopies agree across unloaded chunk boundaries.
            for (int z = oz - 4; z < oz + 20; z++) for (int x = ox - 4; x < ox + 20; x++)
            {
                int h = SurfaceHeight(x, z); if (h < VoxelWorld.MinY + 1 || h > 139) continue;
                uint hash = WorldNoise.Hash(x, 0, z, Seed + 7123);
                var b = BiomeRegistry.Get(BiomeAt(x, z));
                if (Dimension == DimensionId.End)
                {
                    if (Mathf.Abs(x) + Mathf.Abs(z) > 210 && hash % 119 == 0)
                    {
                        int height = 3 + (int)(hash % 5);
                        for (int y = 1; y <= height; y++) Put(c, x, h + y, z, "chorus_plant", true);
                        Put(c, x + 1, h + height - 1, z, "chorus_plant", true); Put(c, x + 1, h + height, z, "chorus_flower", true);
                        Put(c, x, h + height + 1, z, "chorus_flower", true);
                    }
                    continue;
                }
                if (Dimension == DimensionId.Overworld && (h < VoxelWorld.SeaLevel + 1 || (Mathf.Abs(x - 28) < 24 && Mathf.Abs(z - 28) < 24) || (Mathf.Abs(x) < 7 && Mathf.Abs(z) < 7))) continue;
                if (Dimension == DimensionId.Nether && (h <= 33 || x * (float)x + z * (float)z < 12 * 12)) continue;
                float chance = (hash & 0xffff) / 65535f;
                // A planted forest edge frames the spawn meadow without obstructing the player's first steps.
                if (Dimension == DimensionId.Overworld && x > 48 && x < 105 && z > -55 && z < 10) b = BiomeRegistry.Get("forest");
                if (b.TreeChance > 0 && chance < b.TreeChance)
                {
                    bool nether = Dimension == DimensionId.Nether;
                    int height = (b.Tree == "jungle" ? 8 : b.Tree == "spruce" ? 7 : 4) + (int)(hash % 3);
                    string log = b.Tree + (nether ? "_stem" : "_log"), leaves = nether ? b.Tree + "_wart_block" : b.Tree + "_leaves";
                    for (int y = 1; y <= height; y++) Put(c, x, h + y, z, log, true);
                    if (b.Tree == "spruce")
                    {
                        for (int y = 2; y <= height + 1; y++)
                        {
                            int r = (height + 2 - y) / 3 + (y % 2 == 0 ? 0 : 1);
                            for (int dz = -r; dz <= r; dz++) for (int dx = -r; dx <= r; dx++)
                                if (Mathf.Abs(dx) + Mathf.Abs(dz) <= r + 1) Put(c, x + dx, h + y, z + dz, leaves, true);
                        }
                    }
                    else
                    {
                        int rad = b.Tree == "jungle" || b.Tree == "cherry" || b.Tree == "dark_oak" ? 3 : 2;
                        for (int dy = -2; dy <= 1; dy++) for (int dz = -rad; dz <= rad; dz++) for (int dx = -rad; dx <= rad; dx++)
                            if (Mathf.Abs(dx) + Mathf.Abs(dz) < rad * 2 - (dy == 1 ? 1 : 0) && (dx != 0 || dz != 0 || dy > 0))
                                Put(c, x + dx, h + height + dy, z + dz, leaves, true);
                    }
                    if (nether) Put(c, x + 1, h + height - 1, z, "shroomlight");
                }
                else if (Dimension == DimensionId.Overworld)
                {
                    if (b.Key == "desert" && hash % 89 == 0) for (int y = 1; y <= 2 + hash % 3; y++) Put(c, x, h + y, z, "cactus");
                    else if (b.Key == "bamboo_jungle" && hash % 17 == 0) for (int y = 1; y <= 4 + hash % 6; y++) Put(c, x, h + y, z, "bamboo");
                    else if (b.Key == "mushroom_fields" && hash % 67 == 0)
                    {
                        for (int y = 1; y <= 4; y++) Put(c, x, h + y, z, "mushroom_stem");
                        for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++) Put(c, x + dx, h + 5, z + dz, "red_mushroom_block", true);
                    }
                    else if (b.Surface == "grass_block" && hash % 31 == 0) Put(c, x, h + 1, z, hash % 3 == 0 ? "poppy" : hash % 3 == 1 ? "dandelion" : "tall_grass", true);
                }
                else if (Dimension == DimensionId.Nether)
                {
                    if (b.Key == "basalt_deltas" && hash % 21 == 0) for (int y = 1; y <= 3 + hash % 9; y++) Put(c, x, h + y, z, "basalt");
                    if (hash % 71 == 0) Put(c, x, h + 1, z, b.Key == "soul_sand_valley" ? "soul_fire" : "fire", true);
                    if (hash % 23 == 0 && b.Key.EndsWith("forest")) Put(c, x, h + 1, z, b.Tree + "_fungus", true);
                }
            }
        }
    }
}
