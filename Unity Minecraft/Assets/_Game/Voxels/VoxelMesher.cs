using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Astra
{
    public sealed class VoxelChunk
    {
        public readonly Vector2Int Key;
        public readonly ushort[] Blocks = new ushort[16 * 16 * VoxelWorld.Height];
        public GameObject Root;
        public Mesh SolidMesh, FluidMesh, CollisionMesh;
        public int Triangles;
        public VoxelChunk(Vector2Int key) { Key = key; }
        public void Dispose()
        {
            if (Root) { Root.SetActive(false); Release(Root); }
            if (SolidMesh) Release(SolidMesh);
            if (FluidMesh) Release(FluidMesh);
            if (CollisionMesh) Release(CollisionMesh);
        }
        static void Release(Object value)
        {
            if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value);
        }
    }
    public static class VoxelMesher
    {
        static readonly Vector3Int[] Directions = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
        static readonly Vector3[][] FaceCorners =
        {
            new[]{new Vector3(1,0,0),new Vector3(1,1,0),new Vector3(1,1,1),new Vector3(1,0,1)},
            new[]{new Vector3(0,0,1),new Vector3(0,1,1),new Vector3(0,1,0),new Vector3(0,0,0)},
            new[]{new Vector3(0,1,1),new Vector3(1,1,1),new Vector3(1,1,0),new Vector3(0,1,0)},
            new[]{new Vector3(0,0,0),new Vector3(1,0,0),new Vector3(1,0,1),new Vector3(0,0,1)},
            new[]{new Vector3(1,0,1),new Vector3(1,1,1),new Vector3(0,1,1),new Vector3(0,0,1)},
            new[]{new Vector3(0,0,0),new Vector3(0,1,0),new Vector3(1,1,0),new Vector3(1,0,0)}
        };
        static readonly float[] FaceShade = { .83f, .73f, 1f, .52f, .87f, .76f };
        sealed class Buffer
        {
            public readonly List<Vector3> Vertices = new List<Vector3>(32000);
            public readonly List<int> Triangles = new List<int>(48000);
            public readonly List<Vector2> UV = new List<Vector2>(32000);
            public readonly List<Color32> Colors = new List<Color32>(32000);
            public readonly List<Vector3> Normals = new List<Vector3>(32000);
            public void Clear() { Vertices.Clear(); Triangles.Clear(); UV.Clear(); Colors.Clear(); Normals.Clear(); }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect uv, Color color, Vector3 normal, bool both = false)
            {
                int i = Vertices.Count;
                Vertices.Add(a); Vertices.Add(b); Vertices.Add(c); Vertices.Add(d);
                UV.Add(new Vector2(uv.xMin, uv.yMin)); UV.Add(new Vector2(uv.xMin, uv.yMax)); UV.Add(new Vector2(uv.xMax, uv.yMax)); UV.Add(new Vector2(uv.xMax, uv.yMin));
                for (int j = 0; j < 4; j++) { Colors.Add(color); Normals.Add(normal); }
                Triangles.Add(i); Triangles.Add(i + 1); Triangles.Add(i + 2); Triangles.Add(i); Triangles.Add(i + 2); Triangles.Add(i + 3);
                if (both) { Triangles.Add(i + 2); Triangles.Add(i + 1); Triangles.Add(i); Triangles.Add(i + 3); Triangles.Add(i + 2); Triangles.Add(i); }
            }
            public void Apply(Mesh mesh, bool render)
            {
                mesh.Clear(); mesh.indexFormat = Vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(Vertices); mesh.SetTriangles(Triangles, 0);
                if (render) { mesh.SetUVs(0, UV); mesh.SetColors(Colors); mesh.SetNormals(Normals); }
                mesh.RecalculateBounds();
            }
        }
        // Reused staging buffers keep rebuilding local blocks from allocating thousands of tiny lists.
        static readonly Buffer opaque = new Buffer(), fluids = new Buffer(), collision = new Buffer();
        static BlockDef[] definitions;
        static readonly byte[] blockLight = new byte[16 * 16 * VoxelWorld.Height];
        static readonly int[] terrainHeight = new int[256];
        static readonly Queue<int> lightQueue = new Queue<int>(8192);
        static void CalculateLighting(VoxelWorld world, VoxelChunk chunk)
        {
            System.Array.Clear(blockLight, 0, blockLight.Length); lightQueue.Clear();
            for (int z = 0; z < 16; z++) for (int x = 0; x < 16; x++) terrainHeight[z * 16 + x] = world.SurfaceHeight(chunk.Key.x * 16 + x, chunk.Key.y * 16 + z);
            for (int i = 0; i < chunk.Blocks.Length; i++)
            {
                int emission = definitions[chunk.Blocks[i]].Emission;
                if (emission > 0) { blockLight[i] = (byte)Mathf.Min(15, emission); lightQueue.Enqueue(i); }
            }
            while (lightQueue.Count > 0)
            {
                int i = lightQueue.Dequeue(); int power = blockLight[i] - 2; if (power <= 0) continue;
                int y = i / 256, z = i % 256 / 16, x = i % 16;
                foreach (var d in Directions)
                {
                    int nx = x + d.x, ny = y + d.y, nz = z + d.z;
                    if (nx < 0 || nx > 15 || nz < 0 || nz > 15 || ny < 0 || ny >= VoxelWorld.Height) continue;
                    int n = ny * 256 + nz * 16 + nx;
                    if (blockLight[n] >= power) continue;
                    var b = definitions[chunk.Blocks[n]];
                    if (b.Solid && !b.Transparent) continue;
                    blockLight[n] = (byte)power; lightQueue.Enqueue(n);
                }
            }
        }
        public static void Build(VoxelWorld world, VoxelChunk chunk, Transform parent)
        {
            if (definitions == null || definitions.Length != Catalog.Blocks.Count) definitions = Catalog.Blocks.ToArray();
            opaque.Clear(); fluids.Clear(); collision.Clear(); CalculateLighting(world, chunk);
            int ox = chunk.Key.x * 16, oz = chunk.Key.y * 16;
            for (int y = VoxelWorld.MinY; y < VoxelWorld.MaxY; y++)
                for (int z = 0; z < 16; z++) for (int x = 0; x < 16; x++)
                {
                    ushort id = chunk.Blocks[VoxelWorld.Index(x, y, z)]; if (id == 0 || id >= definitions.Length) continue;
                    BlockDef block = definitions[id]; string shape = block.Shape;
                    var pos = new Vector3(x, y, z);
                    float skyLight = world.Dimension == DimensionId.Overworld ? Mathf.Clamp01(1 - Mathf.Max(0, terrainHeight[z * 16 + x] - y - 2) * .065f) : .82f;
                    skyLight = Mathf.Max(.20f, skyLight);
                    float localLight = blockLight[VoxelWorld.Index(x, y, z)] / 15f;
                    Color light = Color.white * Mathf.Max(skyLight, localLight); light.a = 1;
                    if (block.Emission > 0) light = Color.Lerp(Color.white, block.Color, .12f);
                    if (shape == "cross")
                    {
                        var uv = VisualAssets.UV(id, 0);
                        opaque.Quad(pos + new Vector3(.1f, 0, .1f), pos + new Vector3(.1f, 1, .1f), pos + new Vector3(.9f, 1, .9f), pos + new Vector3(.9f, 0, .9f), uv, light, Vector3.up, true);
                        opaque.Quad(pos + new Vector3(.1f, 0, .9f), pos + new Vector3(.1f, 1, .9f), pos + new Vector3(.9f, 1, .1f), pos + new Vector3(.9f, 0, .1f), uv, light, Vector3.up, true);
                        continue;
                    }
                    if (shape == "fence")
                    {
                        if (block.Key.EndsWith("_fence_gate_open"))
                        {
                            Box(pos, new Vector3(.02f, 0, .35f), new Vector3(.17f, 1, .65f), id, block, opaque, false);
                            Box(pos, new Vector3(.83f, 0, .35f), new Vector3(.98f, 1, .65f), id, block, opaque, false);
                        }
                        else
                        {
                            Box(pos, new Vector3(.36f, 0, .36f), new Vector3(.64f, 1, .64f), id, block, opaque, block.Solid);
                            Box(pos, new Vector3(0, .35f, .43f), new Vector3(1, .50f, .57f), id, block, opaque, block.Solid);
                            Box(pos, new Vector3(0, .72f, .43f), new Vector3(1, .87f, .57f), id, block, opaque, block.Solid);
                        }
                        continue;
                    }
                    if (shape == "stairs")
                    {
                        Box(pos, Vector3.zero, new Vector3(1, .5f, 1), id, block, opaque, true);
                        Box(pos, new Vector3(0, .5f, .5f), Vector3.one, id, block, opaque, true);
                        continue;
                    }
                    Vector3 min = Vector3.zero, max = Vector3.one;
                    bool simpleCube = true;
                    if (shape == "slab") { max.y = .5f; simpleCube = false; }
                    else if (shape == "door") { min.z = .43f; max.z = .57f; simpleCube = false; }
                    else if (shape == "torch") { min = new Vector3(.41f, 0, .41f); max = new Vector3(.59f, .72f, .59f); simpleCube = false; }
                    else if (shape == "wire" || shape == "rail") { max.y = .035f; simpleCube = false; }
                    bool portal = block.Key == "nether_portal";
                    bool endPortal = block.Key == "end_portal" || block.Key == "end_gateway";
                    if (portal)
                    {
                        bool runsAlongZ = world.PeekBlock(ox + x, y, oz + z - 1) == id || world.PeekBlock(ox + x, y, oz + z + 1) == id;
                        if (runsAlongZ) { min.x = .46f; max.x = .54f; }
                        else { min.z = .46f; max.z = .54f; }
                        simpleCube = false;
                    }
                    if (endPortal && block.Key == "end_portal") { max.y = .13f; simpleCube = false; }
                    bool translucent = block.Fluid || portal || endPortal;
                    Buffer target = translucent ? fluids : opaque;
                    if (!simpleCube) { Box(pos, min, max, id, block, target, block.Solid); continue; }
                    if (block.Fluid && world.PeekBlock(ox + x, y + 1, oz + z) != id) max.y = .88f;
                    for (int face = 0; face < 6; face++)
                    {
                        var d = Directions[face];
                        ushort n = x + d.x >= 0 && x + d.x < 16 && z + d.z >= 0 && z + d.z < 16 && y + d.y >= VoxelWorld.MinY && y + d.y < VoxelWorld.MaxY
                            ? chunk.Blocks[VoxelWorld.Index(x + d.x, y + d.y, z + d.z)] : world.PeekBlock(ox + x + d.x, y + d.y, oz + z + d.z);
                        var neighbor = n < definitions.Length ? definitions[n] : definitions[0];
                        bool fullNeighbor = neighbor.Shape == null || neighbor.Shape == "" || neighbor.Shape == "cube";
                        bool visible = n == 0 || !fullNeighbor || !neighbor.Solid || neighbor.Transparent;
                        if (n == id && (block.Fluid || block.Transparent)) visible = false;
                        if (neighbor.Solid && !neighbor.Transparent && fullNeighbor) visible = false;
                        if (!visible) continue;
                        var corners = FaceCorners[face]; Rect uv = VisualAssets.UV(id, face);
                        float adjacentLight = 0;
                        if (x + d.x >= 0 && x + d.x < 16 && z + d.z >= 0 && z + d.z < 16 && y + d.y >= VoxelWorld.MinY && y + d.y < VoxelWorld.MaxY)
                            adjacentLight = blockLight[VoxelWorld.Index(x + d.x, y + d.y, z + d.z)] / 15f;
                        Color color = (block.Emission > 0 ? light : Color.white * Mathf.Max(skyLight, adjacentLight)) * (block.Emission > 0 ? 1 : FaceShade[face]); color.a = 1;
                        Vector3 a = pos + Vector3.Scale(corners[0], max), b = pos + Vector3.Scale(corners[1], max), c = pos + Vector3.Scale(corners[2], max), e = pos + Vector3.Scale(corners[3], max);
                        target.Quad(a, b, c, e, uv, color, d);
                        // Leaves/glass remain collidable; fluids, portals, wires and decorations never acquire terrain collision.
                        if (block.Solid) collision.Quad(a, b, c, e, uv, Color.white, d);
                    }
                }
            if (!chunk.Root)
            {
                chunk.Root = new GameObject($"Chunk {chunk.Key.x},{chunk.Key.y}");
                chunk.Root.transform.SetParent(parent, false); chunk.Root.transform.localPosition = new Vector3(ox, 0, oz);
                chunk.Root.AddComponent<MeshFilter>(); var renderer = chunk.Root.AddComponent<MeshRenderer>(); renderer.sharedMaterial = VisualAssets.VoxelMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                chunk.Root.AddComponent<MeshCollider>();
                var fluidObject = new GameObject("Water and portals"); fluidObject.transform.SetParent(chunk.Root.transform, false);
                fluidObject.AddComponent<MeshFilter>(); var fluidRenderer = fluidObject.AddComponent<MeshRenderer>(); fluidRenderer.sharedMaterial = VisualAssets.FluidMaterial;
                fluidRenderer.shadowCastingMode = ShadowCastingMode.Off;
                chunk.SolidMesh = new Mesh { name = "Voxel terrain" }; chunk.SolidMesh.MarkDynamic();
                chunk.FluidMesh = new Mesh { name = "Voxel transparent surfaces" }; chunk.FluidMesh.MarkDynamic();
                chunk.CollisionMesh = new Mesh { name = "Solid-only voxel collision" };
            }
            opaque.Apply(chunk.SolidMesh, true); fluids.Apply(chunk.FluidMesh, true); collision.Apply(chunk.CollisionMesh, false);
            chunk.Root.GetComponent<MeshFilter>().sharedMesh = chunk.SolidMesh;
            chunk.Root.transform.GetChild(0).GetComponent<MeshFilter>().sharedMesh = chunk.FluidMesh;
            var collider = chunk.Root.GetComponent<MeshCollider>(); collider.sharedMesh = null;
            if (collision.Triangles.Count > 0) collider.sharedMesh = chunk.CollisionMesh;
            chunk.Triangles = (opaque.Triangles.Count + fluids.Triangles.Count) / 3;
        }
        static void Box(Vector3 pos, Vector3 min, Vector3 max, ushort id, BlockDef block, Buffer buffer, bool solid)
        {
            for (int face = 0; face < 6; face++)
            {
                var corners = FaceCorners[face]; var size = max - min;
                Vector3 a = pos + min + Vector3.Scale(corners[0], size), b = pos + min + Vector3.Scale(corners[1], size), c = pos + min + Vector3.Scale(corners[2], size), d = pos + min + Vector3.Scale(corners[3], size);
                Color light = Color.white * (block.Emission > 0 ? 1 : FaceShade[face]); light.a = 1;
                var uv = VisualAssets.UV(id, face);
                buffer.Quad(a, b, c, d, uv, light, Directions[face]);
                if (solid) collision.Quad(a, b, c, d, uv, Color.white, Directions[face]);
            }
        }
    }
}
