#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astra.Editor
{
    public static class WorldValidation
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("World validation failed: " + message);
        }
        public static string[] Run()
        {
            Catalog.Initialize(); VisualAssets.Initialize();
            var results = new List<string>();
            Check(VoxelWorld.ChunkAt(-1, -1) == new Vector2Int(-1, -1), "negative coordinate floor division");
            Check(VoxelWorld.ChunkAt(-16, -17) == new Vector2Int(-1, -2), "negative chunk boundary division");
            results.Add("PASS negative block/chunk coordinates");
            foreach (int seed in new[] { 260212, 91827, -713 })
            {
                var a = new TerrainGenerator(seed, DimensionId.Overworld);
                var b = new TerrainGenerator(seed, DimensionId.Overworld);
                for (int z = -96; z <= 96; z += 24) for (int x = -96; x <= 96; x += 24)
                    for (int y = -28; y < 110; y += 13)
                        Check(a.Sample(x, y, z) == b.Sample(x, y, z), "deterministic samples seed " + seed);
                var ca = new VoxelChunk(new Vector2Int(-1, 0)); var cb = new VoxelChunk(new Vector2Int(-1, 0));
                a.Generate(ca); b.Generate(new VoxelChunk(new Vector2Int(4, -3))); b.Generate(cb);
                for (int i = 0; i < ca.Blocks.Length; i++) Check(ca.Blocks[i] == cb.Blocks[i], "chunk generation order dependence");
            }
            results.Add("PASS terrain and decoration determinism across three seeds and generation orders");
            var all = new HashSet<string>(); var overworld = new TerrainGenerator(260212, DimensionId.Overworld);
            for (int z = 0; z < 5; z++) for (int x = 0; x < 6; x++) all.Add(overworld.BiomeAt(640 + x * 180, -450 + z * 180));
            Check(all.Count >= 29, "all 29 surface biomes discoverable");
            var nether = new TerrainGenerator(260212, DimensionId.Nether); var netherBiomes = new HashSet<string>();
            for (int z = -640; z <= 640; z += 32) for (int x = -640; x <= 640; x += 32) netherBiomes.Add(nether.BiomeAt(x, z));
            Check(netherBiomes.Count == 5, "five Nether biomes");
            Check(nether.Sample(0, 158, 0) == Catalog.B("bedrock"), "Nether bedrock ceiling");
            for (int z = -128; z <= 128; z += 8) for (int x = -128; x <= 128; x += 8)
            {
                Check(overworld.SurfaceHeight(x, z) <= 80, "start region has no abrupt mountain roof");
                Check(!overworld.BiomeAt(x, z).Contains("frozen") && !overworld.BiomeAt(x, z).Contains("peaks"), "temperate start region");
            }
            Check(nether.SurfaceHeight(0, 0) >= 40 && nether.SurfaceHeight(0, 0) <= 48, "Nether arrival clearing ground level");
            Check(nether.Sample(0, 105, 0) != 0, "Nether roof within visible cavern range");
            results.Add("PASS 29 distinct Overworld surface biomes and five Nether biome identities");
            var worldObject = new GameObject("Astra world validation (temporary)");
            try
            {
                var world = worldObject.AddComponent<VoxelWorld>(); world.Initialize(260212, DimensionId.Overworld);
                var negative = new Vector3Int(-1, 108, -17);
                world.SetBlock(negative, Catalog.B("diamond_block"));
                Check(world.GetBlock(negative) == Catalog.B("diamond_block"), "negative coordinate block edit");
                Check(world.GetBlock(negative + Vector3Int.right) != Catalog.B("diamond_block"), "edit does not alias neighboring chunk");
                BuildPortal(world, new Vector3Int(0, 110, 0), Vector3Int.right);
                Check(world.TryIgnitePortal(new Vector3Int(0, 111, 0)), "valid X-aligned Nether portal activation");
                for (int x = 1; x <= 2; x++) for (int y = 111; y <= 113; y++) Check(world.GetBlock(x, y, 0) == Catalog.B("nether_portal"), "portal opening filled");
                BuildPortal(world, new Vector3Int(12, 110, 12), new Vector3Int(0, 0, 1));
                Check(world.TryIgnitePortal(new Vector3Int(12, 111, 12)), "valid Z-aligned Nether portal activation");
                world.SetBlock(new Vector3Int(0, 112, 0), 0);
                Check(world.GetBlock(1, 112, 0) == 0, "portal deactivation after frame break");
                BuildPortal(world, new Vector3Int(20, 110, 0), Vector3Int.right);
                world.SetBlock(new Vector3Int(21, 114, 0), 0);
                Check(!world.TryIgnitePortal(new Vector3Int(20, 111, 0)), "incomplete frame rejection");
                results.Add("PASS both portal orientations, frame validation, fill, and destruction");
                var center = new Vector3Int(-12, 115, 12); var frames = new List<Vector3Int>();
                for (int i = -1; i <= 1; i++)
                {
                    frames.Add(center + new Vector3Int(i, 0, -2)); frames.Add(center + new Vector3Int(i, 0, 2));
                    frames.Add(center + new Vector3Int(-2, 0, i)); frames.Add(center + new Vector3Int(2, 0, i));
                }
                foreach (var p in frames) world.SetBlock(p, Catalog.B("end_portal_frame"));
                for (int i = 0; i < frames.Count - 1; i++) Check(world.InsertEndEye(frames[i]), "eye insertion");
                Check(world.GetBlock(center) != Catalog.B("end_portal"), "eleven eyes do not activate portal");
                Check(world.InsertEndEye(frames[frames.Count - 1]), "twelfth eye insertion");
                for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++) Check(world.GetBlock(center + new Vector3Int(x, 0, z)) == Catalog.B("end_portal"), "End portal 3x3 fill");
                results.Add("PASS End ring requires all twelve eyes and produces exactly 3x3 portal");
                var spawn = world.FindSpawn(0, 0); world.EnsureAround(spawn, 1);
                Check(world.IsSolid(Vector3Int.FloorToInt(spawn - Vector3.up * .15f)), "spawn floor solid");
                Check(!world.IsSolid(Vector3Int.FloorToInt(spawn)), "spawn feet clearance");
                Check(!world.IsSolid(Vector3Int.FloorToInt(spawn + Vector3.up)), "spawn head clearance");
                Physics.SyncTransforms();
                Check(Physics.Raycast(spawn + Vector3.up * .2f, Vector3.down, out var ground, 2), "spawn mesh collision present");
                world.SetBlock(new Vector3Int(5, 109, 5), Catalog.B("stone"));
                for (int y = 110; y <= 113; y++) world.SetBlock(new Vector3Int(5, y, 5), y <= 112 ? Catalog.B("water") : (ushort)0);
                world.EnsureAround(new Vector3(5, 113, 5), 0); Physics.SyncTransforms();
                Check(Physics.Raycast(new Vector3(5.5f, 114, 5.5f), Vector3.down, out var waterGround, 8), "fluid column floor collision");
                Check(Mathf.Abs(waterGround.point.y - 110) < .05f, "fluids excluded from collision mesh");
                results.Add("PASS synchronous spawn safety and solid-only terrain collision");
                var exports = world.ExportEdits();
                world.ChangeDimension(DimensionId.Nether, new Vector3(0, 60, 0));
                world.SetBlock(negative, Catalog.B("gold_block"));
                Check(world.GetBlock(negative) == Catalog.B("gold_block"), "Nether edit");
                var portalArrival = world.CreateArrivalPortal(new Vector3(0, 60, 0));
                Check(Catalog.Block(world.GetBlock(Vector3Int.FloorToInt(portalArrival))).Key != "nether_portal", "arrival outside portal dwell volume");
                Check(world.IsSolid(Vector3Int.FloorToInt(portalArrival - Vector3.up * .15f)), "arrival supported");
                world.ChangeDimension(DimensionId.Overworld, spawn);
                Check(world.GetBlock(negative) == Catalog.B("diamond_block"), "Overworld edits survive dimension roundtrip");
                exports = world.ExportEdits(); world.ImportEdits(exports);
                Check(world.GetBlock(negative) == Catalog.B("diamond_block"), "save import restores Overworld edits");
                world.ChangeDimension(DimensionId.Nether, portalArrival);
                Check(world.GetBlock(negative) == Catalog.B("gold_block"), "save import restores Nether edits");
                world.ChangeDimension(DimensionId.End, new Vector3(70, 58, 0));
                var endArrival = world.CreateArrivalPortal(Vector3.zero);
                Check(world.GetBlock(Vector3Int.FloorToInt(endArrival - Vector3.up * .15f)) == Catalog.B("obsidian"), "End obsidian arrival platform");
                results.Add("PASS independent dimension edits, save roundtrip and safe Nether/End arrivals");
                Debug.Log("ASTRA_WORLD_VALIDATION " + string.Join(" | ", results));
            }
            finally { UnityEngine.Object.DestroyImmediate(worldObject); }
            return results.ToArray();
        }
        static void BuildPortal(VoxelWorld world, Vector3Int origin, Vector3Int axis)
        {
            for (int x = 0; x < 4; x++) for (int y = 0; y < 5; y++)
                world.SetBlock(origin + axis * x + Vector3Int.up * y, x == 0 || x == 3 || y == 0 || y == 4 ? Catalog.B("obsidian") : (ushort)0);
        }
    }
}
#endif
