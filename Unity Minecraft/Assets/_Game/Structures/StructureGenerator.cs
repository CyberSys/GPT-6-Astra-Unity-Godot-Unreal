using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    [Serializable] public sealed class StructureDef
    {
        public string Key; public DimensionId Dimension; public Vector3 Position;
        public StructureDef(string key, DimensionId dimension, Vector3 position) { Key = key; Dimension = dimension; Position = position; }
    }
    public static class StructureGenerator
    {
        public static readonly List<StructureDef> All = new List<StructureDef>
        {
            new StructureDef("village",DimensionId.Overworld,new Vector3(28,66,28)),
            new StructureDef("stronghold",DimensionId.Overworld,new Vector3(112,25,-76)),
            new StructureDef("ruined_portal",DimensionId.Overworld,new Vector3(48,67,-24)),
            new StructureDef("mineshaft",DimensionId.Overworld,new Vector3(-64,17,-48)),
            new StructureDef("desert_pyramid",DimensionId.Overworld,new Vector3(256,70,192)),
            new StructureDef("pillager_outpost",DimensionId.Overworld,new Vector3(-224,70,-160)),
            new StructureDef("fortress",DimensionId.Nether,new Vector3(72,57,20)),
            new StructureDef("bastion",DimensionId.Nether,new Vector3(-96,51,56)),
            new StructureDef("end_exit",DimensionId.End,new Vector3(0,57,0)),
            new StructureDef("end_gateway",DimensionId.End,new Vector3(52,62,0)),
            new StructureDef("end_city",DimensionId.End,new Vector3(320,68,0)),
            new StructureDef("end_ship",DimensionId.End,new Vector3(344,91,10))
        };
        public static Vector3 Locate(string name, TerrainGenerator terrain)
        {
            if (name == "nether_fortress") name = "fortress";
            if (name == "bastion_remnant") name = "bastion";
            if (name == "end_portal") name = "stronghold";
            if (name == "pyramid") name = "desert_pyramid";
            foreach (var s in All) if (s.Key == name)
            {
                if (name == "desert_pyramid" || name == "pillager_outpost" || name == "ruined_portal")
                    return new Vector3(s.Position.x, terrain.SurfaceHeight((int)s.Position.x, (int)s.Position.z) + 2, s.Position.z);
                return s.Position;
            }
            return new Vector3(0, terrain.SurfaceHeight(0, 0) + 2, 0);
        }
        sealed class Writer
        {
            readonly VoxelChunk c; readonly TerrainGenerator g; readonly int ox, oz;
            public Writer(VoxelChunk chunk, TerrainGenerator terrain) { c = chunk; g = terrain; ox = c.Key.x * 16; oz = c.Key.y * 16; }
            public bool Intersects(int x1, int z1, int x2, int z2) => ox <= x2 && ox + 15 >= x1 && oz <= z2 && oz + 15 >= z1;
            public void Put(int x, int y, int z, string key)
            {
                int lx = x - ox, lz = z - oz;
                if (lx < 0 || lx > 15 || lz < 0 || lz > 15 || y < VoxelWorld.MinY || y >= VoxelWorld.MaxY) return;
                c.Blocks[VoxelWorld.Index(lx, y, lz)] = key == "air" ? (ushort)0 : g.B(key);
            }
            public void Box(int x1, int y1, int z1, int x2, int y2, int z2, string key)
            {
                if (!Intersects(x1, z1, x2, z2)) return;
                ushort id = key == "air" ? (ushort)0 : g.B(key);
                for (int y = Mathf.Max(y1, VoxelWorld.MinY); y <= Mathf.Min(y2, VoxelWorld.MaxY - 1); y++)
                    for (int z = Mathf.Max(z1, oz); z <= Mathf.Min(z2, oz + 15); z++)
                        for (int x = Mathf.Max(x1, ox); x <= Mathf.Min(x2, ox + 15); x++) c.Blocks[VoxelWorld.Index(x - ox, y, z - oz)] = id;
            }
            public void Room(int x, int y, int z, int width, int height, int depth, string wall, string floor)
            {
                Box(x, y, z, x + width - 1, y + height - 1, z + depth - 1, wall);
                Box(x + 1, y + 1, z + 1, x + width - 2, y + height - 2, z + depth - 2, "air");
                Box(x, y, z, x + width - 1, y, z + depth - 1, floor);
            }
        }
        public static void Stamp(VoxelChunk chunk, TerrainGenerator terrain)
        {
            var w = new Writer(chunk, terrain);
            if (terrain.Dimension == DimensionId.Overworld)
            {
                if (w.Intersects(3, 3, 55, 56)) Village(w);
                if (w.Intersects(70, -93, 132, -67)) Stronghold(w, terrain);
                if (w.Intersects(42, -30, 56, -18)) RuinedPortal(w, terrain);
                if (w.Intersects(-99, -64, -29, -31)) Mineshaft(w);
                if (w.Intersects(239, 175, 273, 209)) Pyramid(w, terrain);
                if (w.Intersects(-231, -167, -217, -153)) Outpost(w, terrain);
            }
            else if (terrain.Dimension == DimensionId.Nether)
            {
                if (w.Intersects(36, -16, 113, 58)) Fortress(w);
                if (w.Intersects(-117, 36, -75, 79)) Bastion(w);
            }
            else End(w);
        }
        static void House(Writer w, int x, int z, string wall, bool workshop)
        {
            const int y = 65;
            w.Box(x - 1, y + 1, z - 1, x + 7, y + 12, z + 8, "air");
            w.Box(x, y - 4, z, x + 6, y, z + 7, "cobblestone");
            w.Room(x, y, z, 7, 5, 8, wall, "oak_planks");
            foreach (int dx in new[] { 0, 6 }) foreach (int dz in new[] { 0, 7 }) w.Box(x + dx, y + 1, z + dz, x + dx, y + 4, z + dz, "oak_log");
            for (int step = 0; step < 4; step++)
            {
                w.Box(x - 1 + step, y + 4 + step, z - 1, x + 7 - step, y + 4 + step, z + 8, "spruce_planks");
                if (step < 3) w.Box(x + step, y + 4 + step, z, x + 6 - step, y + 4 + step, z + 7, wall);
            }
            w.Put(x + 3, y + 1, z, "oak_door"); w.Put(x + 3, y + 2, z, "oak_door");
            w.Put(x, y + 2, z + 3, "glass"); w.Put(x + 6, y + 2, z + 3, "glass");
            w.Put(x + 2, y + 2, z + 7, "glass"); w.Put(x + 4, y + 2, z + 7, "glass");
            w.Put(x + 1, y + 1, z + 6, "red_bed"); w.Put(x + 1, y + 1, z + 5, "red_bed");
            w.Put(x + 5, y + 1, z + 6, "chest"); w.Put(x + 5, y + 1, z + 5, workshop ? "furnace" : "crafting_table");
            w.Put(x + 4, y + 1, z + 6, workshop ? "smithing_table" : "bookshelf");
            w.Put(x + 3, y + 3, z + 6, "torch");
            w.Put(x + 2, y + 2, z - 1, "torch");
        }
        static void Village(Writer w)
        {
            // Roads and foundations occupy terrain voxels and are naturally editable/persistent.
            w.Box(5, 65, 25, 52, 65, 28, "dirt_path"); w.Box(26, 65, 5, 29, 65, 53, "dirt_path");
            w.Box(5, 66, 25, 52, 69, 28, "air"); w.Box(26, 66, 5, 29, 69, 53, "air");
            House(w, 10, 10, "oak_planks", false); House(w, 34, 11, "cobblestone", true);
            House(w, 9, 34, "birch_planks", false); House(w, 36, 36, "oak_planks", false);
            w.Box(23, 65, 22, 31, 65, 31, "cobblestone");
            w.Box(25, 65, 24, 29, 66, 28, "cobblestone"); w.Box(26, 66, 25, 28, 66, 27, "water");
            foreach (int dx in new[] { 25, 29 }) foreach (int dz in new[] { 24, 28 }) w.Box(dx, 67, dz, dx, 69, dz, "oak_fence");
            w.Box(24, 70, 23, 30, 70, 29, "oak_slab"); w.Put(27, 69, 26, "bell");
            w.Box(34, 65, 47, 49, 65, 55, "oak_log"); w.Box(35, 65, 48, 48, 65, 54, "farmland");
            w.Box(35, 65, 51, 48, 65, 51, "water");
            for (int z = 48; z <= 54; z++) if (z != 51) for (int x = 35; x <= 48; x++) w.Put(x, 66, z, x < 42 ? "wheat_crop" : "carrot_crop");
            foreach (var p in new[] { new Vector2Int(22, 19), new Vector2Int(31, 35), new Vector2Int(45, 23) })
            {
                w.Box(p.x, 66, p.y, p.x, 68, p.y, "oak_fence"); w.Put(p.x, 69, p.y, "lantern");
            }
        }
        static void Stronghold(Writer w, TerrainGenerator g)
        {
            w.Room(99, 21, -92, 27, 10, 25, "stone_bricks", "mossy_stone_bricks");
            w.Box(101, 22, -90, 123, 22, -69, "stone_bricks");
            // Open library and treasure alcoves lead into the portal chamber.
            w.Box(101, 23, -90, 105, 25, -89, "bookshelf"); w.Box(120, 23, -89, 123, 25, -89, "bookshelf");
            w.Put(103, 23, -87, "chest"); w.Put(121, 23, -87, "chest");
            w.Box(108, 22, -84, 116, 23, -76, "stone_bricks"); w.Box(111, 23, -81, 113, 23, -79, "lava");
            for (int k = -1; k <= 1; k++)
            {
                w.Put(112 + k, 24, -82, "end_portal_frame"); w.Put(112 + k, 24, -78, "end_portal_frame");
                w.Put(110, 24, -80 + k, "end_portal_frame"); w.Put(114, 24, -80 + k, "end_portal_frame");
            }
            w.Put(111, 24, -82, "end_portal_frame_eye"); w.Put(114, 24, -79, "end_portal_frame_eye");
            w.Put(112, 23, -72, "spawner");
            foreach (int x in new[] { 101, 108, 117, 123 }) { w.Put(x, 25, -90, "torch"); w.Put(x, 25, -69, "torch"); }
            // A long descending access passage permits Survival entry without mandatory blind digging.
            for (int step = 0; step < 43; step++)
            {
                int x = 72 + step, y = 65 - step;
                if (x > 100) { x = 100; y = 65 - step; }
                // First segment slopes east; the lower portion becomes a marked staircase into the room.
                int sx = 72 + Mathf.Min(step, 28), sz = -80 + Mathf.Max(0, step - 28);
                w.Box(sx - 1, y, sz - 1, sx + 1, y, sz + 1, "stone_bricks");
                w.Box(sx - 1, y + 1, sz - 1, sx + 1, y + 4, sz + 1, "air");
                if (step % 7 == 0) w.Put(sx - 1, y + 2, sz, "torch");
            }
            w.Box(98, 23, -70, 102, 26, -67, "air");
            w.Box(70, 66, -83, 76, 72, -77, "stone_bricks"); w.Box(71, 66, -82, 75, 71, -78, "air");
            w.Box(72, 66, -83, 74, 69, -83, "air"); w.Put(71, 69, -83, "torch"); w.Put(75, 69, -83, "torch");
        }
        static void RuinedPortal(Writer w, TerrainGenerator g)
        {
            int y = g.SurfaceHeight(48, -24) + 1;
            w.Box(43, y - 2, -28, 54, y - 1, -20, "netherrack");
            w.Box(46, y, -24, 49, y + 4, -24, "obsidian"); w.Box(47, y + 1, -24, 48, y + 3, -24, "air");
            w.Put(48, y + 4, -24, "air"); w.Put(49, y + 4, -24, "crying_obsidian");
            w.Put(45, y, -26, "magma"); w.Put(51, y, -22, "gold_block"); w.Put(52, y, -25, "chest");
            w.Put(45, y, -23, "crying_obsidian");
        }
        static void Mineshaft(Writer w)
        {
            w.Box(-99, 15, -50, -29, 20, -46, "air"); w.Box(-66, 15, -64, -62, 20, -31, "air");
            w.Box(-99, 15, -50, -29, 15, -46, "oak_planks"); w.Box(-66, 15, -64, -62, 15, -31, "oak_planks");
            for (int x = -96; x <= -30; x += 6)
            {
                w.Box(x, 16, -50, x, 18, -50, "oak_fence"); w.Box(x, 16, -46, x, 18, -46, "oak_fence");
                w.Box(x, 19, -50, x, 19, -46, "oak_planks"); w.Put(x, 18, -49, "torch");
            }
            w.Box(-98, 16, -48, -30, 16, -48, "rail"); w.Put(-91, 16, -47, "chest"); w.Put(-65, 16, -58, "spawner");
            w.Put(-65, 18, -59, "cobweb"); w.Put(-63, 19, -58, "cobweb");
        }
        static void Pyramid(Writer w, TerrainGenerator g)
        {
            int y = g.SurfaceHeight(256, 192);
            for (int i = 0; i < 15; i++) w.Box(241 + i, y + i, 177 + i, 271 - i, y + i, 207 - i, "sandstone");
            w.Box(250, y + 1, 186, 262, y + 7, 198, "air"); w.Box(255, y + 1, 177, 257, y + 4, 188, "air");
            w.Box(254, y, 190, 258, y, 194, "orange_terracotta"); w.Put(256, y, 192, "blue_terracotta");
            w.Room(252, y - 9, 188, 9, 7, 9, "sandstone", "sandstone");
            foreach (var p in new[] { new Vector2Int(253, 189), new Vector2Int(259, 189), new Vector2Int(253, 195), new Vector2Int(259, 195) }) w.Put(p.x, y - 8, p.y, "chest");
            w.Put(256, y - 8, 192, "stone_pressure_plate"); w.Box(255, y - 10, 191, 257, y - 10, 193, "tnt");
        }
        static void Outpost(Writer w, TerrainGenerator g)
        {
            int y = g.SurfaceHeight(-224, -160);
            w.Room(-230, y, -166, 13, 18, 13, "dark_oak_planks", "cobblestone");
            w.Box(-229, y + 1, -165, -219, y + 16, -155, "air");
            for (int level = 0; level < 3; level++) w.Box(-230, y + level * 6, -166, -218, y + level * 6, -154, "dark_oak_planks");
            w.Box(-225, y + 1, -166, -223, y + 3, -166, "air");
            w.Box(-230, y + 13, -166, -218, y + 15, -154, "air");
            foreach (int x in new[] { -230, -218 }) foreach (int z in new[] { -166, -154 }) w.Box(x, y, z, x, y + 18, z, "dark_oak_log");
            w.Put(-222, y + 13, -158, "chest"); w.Box(-228, y + 1, -164, -228, y + 13, -164, "ladder");
        }
        static void Fortress(Writer w)
        {
            w.Box(37, 54, 16, 112, 55, 24, "nether_bricks"); w.Box(68, 54, -16, 76, 55, 58, "nether_bricks");
            w.Box(37, 56, 17, 112, 63, 23, "air"); w.Box(69, 56, -16, 75, 63, 58, "air");
            w.Box(37, 56, 16, 112, 56, 16, "nether_brick_fence"); w.Box(37, 56, 24, 112, 56, 24, "nether_brick_fence");
            for (int x = 42; x <= 108; x += 16) w.Box(x, 12, 18, x + 3, 54, 22, "nether_bricks");
            w.Room(94, 54, 11, 17, 10, 19, "nether_bricks", "nether_bricks");
            w.Box(94, 56, 18, 96, 60, 22, "air"); w.Put(104, 56, 22, "chest");
            w.Box(98, 55, 14, 107, 55, 17, "soul_sand"); w.Box(98, 56, 14, 107, 56, 17, "nether_wart");
            w.Box(65, 54, -15, 79, 55, -2, "nether_bricks");
            w.Box(65, 56, -15, 79, 56, -15, "nether_brick_fence"); w.Put(72, 56, -10, "spawner");
            w.Put(67, 57, -13, "glowstone"); w.Put(77, 57, -13, "glowstone");
        }
        static void Bastion(Writer w)
        {
            w.Room(-114, 35, 39, 37, 34, 37, "blackstone", "polished_blackstone_bricks");
            w.Box(-110, 40, 43, -82, 67, 71, "air");
            w.Box(-110, 42, 43, -82, 42, 71, "lava");
            w.Box(-102, 44, 49, -91, 48, 60, "polished_blackstone_bricks");
            w.Box(-100, 49, 51, -93, 50, 58, "gold_block"); w.Put(-98, 51, 54, "chest");
            w.Box(-114, 50, 43, -80, 51, 46, "polished_blackstone_bricks");
            w.Box(-99, 48, 39, -95, 53, 53, "blackstone"); w.Box(-98, 49, 39, -96, 55, 53, "air");
            for (int i = 0; i < 12; i++) w.Box(-101 - i, 48 + i, 48, -99 - i, 48 + i, 50, "blackstone");
            w.Box(-113, 68, 39, -108, 75, 45, "blackstone"); w.Box(-84, 68, 68, -78, 77, 75, "blackstone");
            w.Put(-104, 52, 45, "lantern"); w.Put(-84, 52, 45, "chest");
        }
        static void End(Writer w)
        {
            if (w.Intersects(-42, -42, 42, 42))
            {
                var positions = VoxelWorld.EndCrystalPositions();
                for (int i = 0; i < positions.Length; i++)
                {
                    int cx = Mathf.FloorToInt(positions[i].x), cz = Mathf.FloorToInt(positions[i].z), top = (int)positions[i].y - 1;
                    int radius = 2 + i % 2;
                    for (int z = -radius; z <= radius; z++) for (int x = -radius; x <= radius; x++)
                        if (x * x + z * z <= radius * radius + 1) w.Box(cx + x, 45, cz + z, cx + x, top, cz + z, "obsidian");
                    w.Put(cx, top, cz, "bedrock");
                    if (i == 2 || i == 7)
                    {
                        w.Box(cx - 2, top + 1, cz - 2, cx + 2, top + 4, cz + 2, "iron_bars");
                        w.Box(cx - 1, top + 1, cz - 1, cx + 1, top + 3, cz + 1, "air");
                    }
                }
            }
            if (w.Intersects(-5, -5, 5, 5))
            {
                for (int z = -4; z <= 4; z++) for (int x = -4; x <= 4; x++)
                    if (x * x + z * z <= 16) w.Put(x, 56, z, "bedrock");
                for (int z = -2; z <= 2; z++) for (int x = -2; x <= 2; x++)
                    if (Mathf.Abs(x) == 2 || Mathf.Abs(z) == 2) w.Put(x, 57, z, "bedrock");
                w.Box(-1, 57, -1, 1, 57, 1, "air"); w.Box(0, 58, 0, 0, 61, 0, "bedrock");
                w.Put(1, 60, 0, "torch"); w.Put(-1, 60, 0, "torch"); w.Put(0, 60, 1, "torch"); w.Put(0, 60, -1, "torch");
            }
            // Gateway frame is dormant until the dragon victory event fills the center.
            if (w.Intersects(50, -2, 54, 2))
            {
                w.Put(52, 60, 0, "bedrock"); w.Put(52, 64, 0, "bedrock");
                w.Put(51, 61, 0, "bedrock"); w.Put(53, 61, 0, "bedrock"); w.Put(52, 61, 1, "bedrock"); w.Put(52, 61, -1, "bedrock");
                w.Put(51, 63, 0, "bedrock"); w.Put(53, 63, 0, "bedrock"); w.Put(52, 63, 1, "bedrock"); w.Put(52, 63, -1, "bedrock");
            }
            if (w.Intersects(303, -15, 359, 20))
            {
                EndTower(w, 314, -6, 64, 27);
                EndTower(w, 305, 10, 73, 21);
                EndTower(w, 330, -12, 81, 26);
                w.Box(312, 85, -1, 340, 85, 1, "purpur_block"); w.Box(310, 79, 1, 312, 79, 14, "purpur_block");
                w.Box(340, 88, 7, 354, 90, 13, "purpur_block"); w.Box(338, 89, 8, 356, 89, 12, "purpur_block");
                w.Box(341, 91, 8, 353, 91, 12, "air"); w.Box(347, 91, 10, 347, 103, 10, "purpur_pillar");
                w.Box(342, 97, 10, 352, 100, 10, "white_wool"); w.Put(344, 91, 10, "chest"); w.Put(351, 91, 10, "brewing_stand");
            }
        }
        static void EndTower(Writer w, int x, int z, int y, int height)
        {
            w.Room(x, y, z, 11, height, 11, "purpur_block", "end_stone_bricks");
            w.Box(x + 1, y + 1, z + 1, x + 9, y + height - 2, z + 9, "air");
            for (int floor = y + 6; floor < y + height; floor += 6)
            {
                w.Box(x - 1, floor, z - 1, x + 11, floor, z + 11, "purpur_slab");
                w.Box(x + 3, floor - 3, z, x + 7, floor - 2, z, "glass");
                w.Box(x, floor - 3, z + 3, x, floor - 2, z + 7, "glass");
            }
            w.Box(x + 4, y + 1, z, x + 6, y + 3, z, "air");
            w.Box(x + 2, y + 1, z + 1, x + 2, y + height - 2, z + 1, "ladder");
            w.Put(x + 8, y + height - 5, z + 8, "chest"); w.Put(x + 4, y + height - 5, z + 8, "end_rod");
            for (int i = 0; i < 3; i++) w.Box(x - 2 + i, y + height + i, z - 2 + i, x + 12 - i, y + height + i, z + 12 - i, "purpur_block");
        }
    }
}
