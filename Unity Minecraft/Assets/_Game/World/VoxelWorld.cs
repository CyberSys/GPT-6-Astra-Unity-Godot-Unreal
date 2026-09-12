using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    public enum DimensionId { Overworld, Nether, End }
    [Serializable] public sealed class BlockEdit { public int dimension, x, y, z; public ushort id; }

    public sealed partial class VoxelWorld : MonoBehaviour
    {
        public const int ChunkSize = 16, MinY = -32, MaxY = 160, Height = MaxY - MinY, SeaLevel = 48;
        public int Seed = 260912, RenderDistance = 5;
        public DimensionId Dimension;
        public event Action<Vector3Int, ushort, ushort> BlockChanged;
        public event Action<Vector3> ExplodedTNT;
        public int LoadedChunks => chunks.Count;
        public int PendingChunks => pending.Count + dirty.Count;
        public int TriangleCount { get; private set; }
        readonly Dictionary<Vector2Int, VoxelChunk> chunks = new Dictionary<Vector2Int, VoxelChunk>();
        readonly Dictionary<int, Dictionary<Vector3Int, ushort>> changes = new Dictionary<int, Dictionary<Vector3Int, ushort>>();
        readonly Queue<Vector2Int> pending = new Queue<Vector2Int>();
        readonly Queue<Vector2Int> dirty = new Queue<Vector2Int>();
        readonly HashSet<Vector2Int> dirtySet = new HashSet<Vector2Int>();
        readonly List<Vector2Int> prune = new List<Vector2Int>();
        TerrainGenerator generator;
        Vector2Int lastCenter = new Vector2Int(int.MaxValue, int.MaxValue);
        int lastDistance = -1;
        float pruneAt;
        public static int FloorDiv(int value, int divisor) => Mathf.FloorToInt((float)value / divisor);
        public static Vector2Int ChunkAt(int x, int z) => new Vector2Int(FloorDiv(x, 16), FloorDiv(z, 16));
        public static int Index(int x, int y, int z) => (y - MinY) * 256 + z * 16 + x;
        Dictionary<Vector3Int, ushort> CurrentEdits
        {
            get
            {
                int d = (int)Dimension;
                if (!changes.TryGetValue(d, out var result)) changes[d] = result = new Dictionary<Vector3Int, ushort>();
                return result;
            }
        }
        public void Initialize(int seed, DimensionId dimension)
        {
            Catalog.Initialize(); VisualAssets.Initialize(); ClearChunks();
            Seed = seed; Dimension = dimension; generator = new TerrainGenerator(seed, dimension);
            lastCenter = new Vector2Int(int.MaxValue, int.MaxValue); lastDistance = -1;
        }
        void ClearChunks()
        {
            foreach (var c in chunks.Values) c.Dispose();
            chunks.Clear(); pending.Clear(); dirty.Clear(); dirtySet.Clear(); TriangleCount = 0;
        }
        void OnDestroy() => ClearChunks();
        VoxelChunk GetOrCreate(Vector2Int key)
        {
            if (chunks.TryGetValue(key, out var existing)) return existing;
            var chunk = new VoxelChunk(key);
            generator.Generate(chunk);
            // Chunk-local iteration avoids serializing untouched procedural data.
            foreach (var edit in CurrentEdits)
                if (ChunkAt(edit.Key.x, edit.Key.z) == key && edit.Key.y >= MinY && edit.Key.y < MaxY)
                    chunk.Blocks[Index(edit.Key.x - key.x * 16, edit.Key.y, edit.Key.z - key.y * 16)] = edit.Value;
            chunks.Add(key, chunk); MarkDirty(key);
            MarkDirty(key + Vector2Int.left); MarkDirty(key + Vector2Int.right);
            MarkDirty(key + Vector2Int.up); MarkDirty(key + Vector2Int.down);
            return chunk;
        }
        void MarkDirty(Vector2Int key)
        {
            if (chunks.ContainsKey(key) && dirtySet.Add(key)) dirty.Enqueue(key);
        }
        public ushort GetBlock(Vector3Int p) => GetBlock(p.x, p.y, p.z);
        public ushort GetBlock(int x, int y, int z)
        {
            if (y < MinY) return Dimension == DimensionId.End ? (ushort)0 : Catalog.B("bedrock");
            if (y >= MaxY || generator == null) return 0;
            var key = ChunkAt(x, z);
            if (chunks.TryGetValue(key, out var c)) return c.Blocks[Index(x - key.x * 16, y, z - key.y * 16)];
            if (CurrentEdits.TryGetValue(new Vector3Int(x, y, z), out var id)) return id;
            return generator.Sample(x, y, z);
        }
        // Meshing only queries resident data. Adjacent chunks schedule each other's boundary rebuild on arrival.
        internal ushort PeekBlock(int x, int y, int z)
        {
            if (y < MinY) return Dimension == DimensionId.End ? (ushort)0 : Catalog.B("bedrock");
            if (y >= MaxY) return 0;
            var key = ChunkAt(x, z);
            return chunks.TryGetValue(key, out var c) ? c.Blocks[Index(x - key.x * 16, y, z - key.y * 16)] : (ushort)0;
        }
        public bool IsSolid(Vector3Int p) => Catalog.Block(GetBlock(p)).Solid;
        public bool IsModifiedBlock(Vector3Int p) => CurrentEdits.ContainsKey(p);
        public bool SetBlock(Vector3Int p, ushort id)
        {
            if (p.y < MinY || p.y >= MaxY || generator == null || id >= Catalog.Blocks.Count) return false;
            var key = ChunkAt(p.x, p.z); var c = GetOrCreate(key);
            int lx = p.x - key.x * 16, lz = p.z - key.y * 16, index = Index(lx, p.y, lz);
            ushort old = c.Blocks[index]; if (old == id) return false;
            c.Blocks[index] = id; CurrentEdits[p] = id; MarkDirty(key);
            if (lx == 0) MarkDirty(key + Vector2Int.left); if (lx == 15) MarkDirty(key + Vector2Int.right);
            if (lz == 0) MarkDirty(key + Vector2Int.down); if (lz == 15) MarkDirty(key + Vector2Int.up);
            BlockChanged?.Invoke(p, old, id);
            if (Catalog.Block(old).Key == "obsidian" && id != old) RemoveBrokenPortal(p);
            return true;
        }
        public int SurfaceHeight(int x, int z) => generator == null ? 65 : generator.SurfaceHeight(x, z);
        public string BiomeAt(int x, int z) => generator == null ? "plains" : generator.BiomeAt(x, z);
        public void Tick(Vector3 playerPosition)
        {
            if (generator == null) return;
            RenderDistance = Mathf.Clamp(RenderDistance, 2, 10);
            var center = ChunkAt(Mathf.FloorToInt(playerPosition.x), Mathf.FloorToInt(playerPosition.z));
            if (center != lastCenter || lastDistance != RenderDistance)
            {
                lastCenter = center; lastDistance = RenderDistance; pending.Clear();
                var order = new List<Vector2Int>();
                for (int z = -RenderDistance; z <= RenderDistance; z++)
                    for (int x = -RenderDistance; x <= RenderDistance; x++)
                        if (x * x + z * z <= RenderDistance * RenderDistance + RenderDistance)
                        {
                            var key = center + new Vector2Int(x, z);
                            if (!chunks.ContainsKey(key)) order.Add(key);
                        }
                order.Sort((a, b) => (a - center).sqrMagnitude.CompareTo((b - center).sqrMagnitude));
                foreach (var key in order) pending.Enqueue(key);
            }
            float start = Time.realtimeSinceStartup;
            if (pending.Count > 0) GetOrCreate(pending.Dequeue());
            int built = 0;
            while (dirty.Count > 0 && built < 2)
            {
                var key = dirty.Dequeue(); dirtySet.Remove(key);
                if (chunks.TryGetValue(key, out var c)) { Build(c); built++; }
                if (Time.realtimeSinceStartup - start > .009f) break;
            }
            if (Time.unscaledTime > pruneAt)
            {
                pruneAt = Time.unscaledTime + 1.5f; prune.Clear();
                foreach (var pair in chunks)
                    if (Mathf.Abs(pair.Key.x - center.x) > RenderDistance + 2 || Mathf.Abs(pair.Key.y - center.y) > RenderDistance + 2) prune.Add(pair.Key);
                foreach (var key in prune)
                {
                    TriangleCount -= chunks[key].Triangles; chunks[key].Dispose(); chunks.Remove(key);
                    MarkDirty(key + Vector2Int.left); MarkDirty(key + Vector2Int.right); MarkDirty(key + Vector2Int.up); MarkDirty(key + Vector2Int.down);
                }
            }
        }
        void Build(VoxelChunk c)
        {
            TriangleCount -= c.Triangles; VoxelMesher.Build(this, c, transform); TriangleCount += c.Triangles;
        }
        public void EnsureAround(Vector3 pos, int radius = 1)
        {
            if (generator == null) return;
            var center = ChunkAt(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.z));
            radius = Mathf.Clamp(radius, 0, 4);
            for (int z = -radius; z <= radius; z++) for (int x = -radius; x <= radius; x++) GetOrCreate(center + new Vector2Int(x, z));
            for (int z = -radius; z <= radius; z++) for (int x = -radius; x <= radius; x++)
            {
                var key = center + new Vector2Int(x, z); Build(chunks[key]); dirtySet.Remove(key);
            }
            // Queue may contain duplicates from the synchronous builds. Preserve only remaining dirty entries.
            var remaining = new Queue<Vector2Int>();
            while (dirty.Count > 0) { var key = dirty.Dequeue(); if (dirtySet.Contains(key)) remaining.Enqueue(key); }
            while (remaining.Count > 0) dirty.Enqueue(remaining.Dequeue());
            Physics.SyncTransforms();
        }
        public Vector3 FindSpawn(int x = 0, int z = 0)
        {
            for (int ring = 0; ring < 20; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 8); k++)
                {
                    int sx = x + Mathf.RoundToInt(Mathf.Cos(k * Mathf.PI / 4) * ring), sz = z + Mathf.RoundToInt(Mathf.Sin(k * Mathf.PI / 4) * ring);
                    GetOrCreate(ChunkAt(sx, sz));
                    int guess = Dimension == DimensionId.Nether ? SurfaceHeight(sx, sz) + 16 : MaxY - 3;
                    for (int y = Mathf.Min(guess, MaxY - 3); y >= MinY + 2; y--)
                    {
                        var below = Catalog.Block(GetBlock(sx, y, sz));
                        if (below.Solid && !below.Fluid && below.Key != "magma" && below.Key != "cactus" && below.Shape != "cross" &&
                            GetBlock(sx, y + 1, sz) == 0 && GetBlock(sx, y + 2, sz) == 0)
                            return new Vector3(sx + .5f, y + 1.08f, sz + .5f);
                    }
                }
            int safeY = Dimension == DimensionId.End ? 57 : 66;
            for (int dx = -2; dx <= 2; dx++) for (int dz = -2; dz <= 2; dz++)
            {
                SetBlock(new Vector3Int(x + dx, safeY - 1, z + dz), Catalog.B(Dimension == DimensionId.End ? "obsidian" : "cobblestone"));
                for (int y = safeY; y < safeY + 4; y++) SetBlock(new Vector3Int(x + dx, y, z + dz), 0);
            }
            return new Vector3(x + .5f, safeY + .08f, z + .5f);
        }
        public void ChangeDimension(DimensionId dimension, Vector3 near)
        {
            ClearChunks(); Dimension = dimension; generator = new TerrainGenerator(Seed, dimension);
            lastCenter = new Vector2Int(int.MaxValue, int.MaxValue); lastDistance = -1;
            EnsureAround(near, 1);
        }
        public List<BlockEdit> ExportEdits()
        {
            var result = new List<BlockEdit>();
            foreach (var dim in changes) foreach (var e in dim.Value)
                result.Add(new BlockEdit { dimension = dim.Key, x = e.Key.x, y = e.Key.y, z = e.Key.z, id = e.Value });
            return result;
        }
        public void ImportEdits(List<BlockEdit> edits)
        {
            changes.Clear();
            if (edits != null) foreach (var e in edits)
            {
                if (e.y < MinY || e.y >= MaxY || e.dimension < 0 || e.dimension > 2 || e.id >= Catalog.Blocks.Count) continue;
                if (!changes.TryGetValue(e.dimension, out var d)) changes[e.dimension] = d = new Dictionary<Vector3Int, ushort>();
                d[new Vector3Int(e.x, e.y, e.z)] = e.id;
            }
            if (generator != null)
            {
                ClearChunks(); lastCenter = new Vector2Int(int.MaxValue, int.MaxValue); lastDistance = -1;
            }
        }
        public Vector3 LocateStructure(string name) => StructureGenerator.Locate(BiomeRegistry.Normalize(name), generator);
        public Vector3 LocateBiome(string name)
        {
            name = BiomeRegistry.Normalize(name);
            if (name == "lush_caves" || name == "dripstone_caves" || name == "deep_dark" || name == "sulfur_caves")
            {
                int cx = name == "sulfur_caves" ? 176 : name == "deep_dark" ? -176 : name == "lush_caves" ? 112 : -112;
                return new Vector3(cx + .5f, name == "deep_dark" ? -9 : 19, 80.5f);
            }
            for (int r = 0; r <= 48; r++)
                for (int z = -r; z <= r; z++) for (int x = -r; x <= r; x++)
                {
                    if (Mathf.Abs(x) != r && Mathf.Abs(z) != r) continue;
                    int wx = x * 32, wz = z * 32;
                    if (BiomeAt(wx, wz) == name) return new Vector3(wx + .5f, SurfaceHeight(wx, wz) + 2, wz + .5f);
                }
            return FindSpawn();
        }
        public void Explode(Vector3 center, float radius)
        {
            int r = Mathf.CeilToInt(Mathf.Min(radius, 16)); var c = Vector3Int.FloorToInt(center);
            var tnt = new List<Vector3>();
            for (int z = -r; z <= r; z++) for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
            {
                var p = c + new Vector3Int(x, y, z); float distance = Vector3.Distance((Vector3)p + Vector3.one * .5f, center);
                if (distance > radius) continue;
                var block = Catalog.Block(GetBlock(p));
                if (block.Id == 0 || block.Key == "bedrock" || block.Key.StartsWith("end_portal") || block.BlastResistance > 100) continue;
                float power = (radius - distance) * 7 + 1;
                if (block.BlastResistance > power) continue;
                if (block.Key == "tnt") tnt.Add((Vector3)p + Vector3.one * .5f);
                SetBlock(p, 0);
            }
            foreach (var p in tnt) ExplodedTNT?.Invoke(p);
        }
        public static Vector3[] EndCrystalPositions()
        {
            var result = new Vector3[10];
            for (int i = 0; i < result.Length; i++)
                result[i] = new Vector3(Mathf.RoundToInt(Mathf.Cos(i * Mathf.PI * .2f) * 34) + .5f, 79 + i % 4 * 5, Mathf.RoundToInt(Mathf.Sin(i * Mathf.PI * .2f) * 34) + .5f);
            return result;
        }
    }
}
