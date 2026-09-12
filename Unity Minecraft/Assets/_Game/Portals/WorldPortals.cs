using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    public sealed partial class VoxelWorld
    {
        static readonly Vector3Int[] PortalAxes = { Vector3Int.right, new Vector3Int(0, 0, 1) };
        void RemoveBrokenPortal(Vector3Int removedFrame)
        {
            ushort portal = Catalog.B("nether_portal");
            var neighbors = new[] { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
            var queue = new Queue<Vector3Int>(); var seen = new HashSet<Vector3Int>();
            foreach (var direction in neighbors)
            {
                var p = removedFrame + direction;
                if (GetBlock(p) == portal && seen.Add(p)) queue.Enqueue(p);
            }
            while (queue.Count > 0 && seen.Count < 1024)
            {
                var p = queue.Dequeue(); SetBlock(p, 0);
                foreach (var direction in neighbors)
                {
                    var n = p + direction;
                    if (GetBlock(n) == portal && seen.Add(n)) queue.Enqueue(n);
                }
            }
        }
        bool PortalEmpty(Vector3Int p)
        {
            var b = Catalog.Block(GetBlock(p));
            return b.Id == 0 || b.Key == "nether_portal" || b.Key == "fire" || b.Key == "soul_fire";
        }
        public bool TryIgnitePortal(Vector3Int clicked)
        {
            if (Dimension == DimensionId.End) return false;
            foreach (var axis in PortalAxes)
                for (int dy = -1; dy <= 2; dy++) for (int side = -1; side <= 1; side++)
                {
                    var inside = clicked + Vector3Int.up * dy + axis * side;
                    if (!PortalEmpty(inside)) continue;
                    var bottom = inside; int descent = 0;
                    while (bottom.y > MinY + 1 && PortalEmpty(bottom + Vector3Int.down) && descent++ < 21) bottom += Vector3Int.down;
                    if (GetBlock(bottom + Vector3Int.down) != Catalog.B("obsidian")) continue;
                    int left = 0;
                    while (left < 21 && PortalEmpty(bottom - axis * (left + 1))) left++;
                    var start = bottom - axis * left;
                    if (GetBlock(start - axis) != Catalog.B("obsidian")) continue;
                    int width = 0;
                    while (width < 22 && PortalEmpty(start + axis * width)) width++;
                    if (width < 2 || width > 21 || GetBlock(start + axis * width) != Catalog.B("obsidian")) continue;
                    int height = 0;
                    while (height < 22 && PortalEmpty(start + Vector3Int.up * height)) height++;
                    if (height < 3 || height > 21) continue;
                    bool valid = true;
                    for (int x = 0; x < width && valid; x++)
                    {
                        if (GetBlock(start + axis * x + Vector3Int.down) != Catalog.B("obsidian") || GetBlock(start + axis * x + Vector3Int.up * height) != Catalog.B("obsidian")) valid = false;
                        for (int y = 0; y < height && valid; y++) if (!PortalEmpty(start + axis * x + Vector3Int.up * y)) valid = false;
                    }
                    for (int y = 0; y < height && valid; y++)
                        if (GetBlock(start - axis + Vector3Int.up * y) != Catalog.B("obsidian") || GetBlock(start + axis * width + Vector3Int.up * y) != Catalog.B("obsidian")) valid = false;
                    if (!valid) continue;
                    for (int x = 0; x < width; x++) for (int y = 0; y < height; y++) SetBlock(start + axis * x + Vector3Int.up * y, Catalog.B("nether_portal"));
                    return true;
                }
            return false;
        }
        public bool InsertEndEye(Vector3Int frame)
        {
            ushort empty = Catalog.B("end_portal_frame"), eye = Catalog.B("end_portal_frame_eye");
            if (GetBlock(frame) != empty) return false;
            SetBlock(frame, eye);
            for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++)
            {
                var center = frame + new Vector3Int(dx, 0, dz); bool full = true;
                for (int k = -1; k <= 1 && full; k++)
                    if (GetBlock(center + new Vector3Int(k, 0, -2)) != eye || GetBlock(center + new Vector3Int(k, 0, 2)) != eye ||
                        GetBlock(center + new Vector3Int(-2, 0, k)) != eye || GetBlock(center + new Vector3Int(2, 0, k)) != eye) full = false;
                if (!full) continue;
                for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++) SetBlock(center + new Vector3Int(x, 0, z), Catalog.B("end_portal"));
                return true;
            }
            return true;
        }
        public Vector3 CreateArrivalPortal(Vector3 near)
        {
            if (Dimension == DimensionId.End)
            {
                int x = 70, y = 58, z = 0;
                for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++)
                {
                    SetBlock(new Vector3Int(x + dx, y - 1, z + dz), Catalog.B("obsidian"));
                    for (int dy = 0; dy <= 4; dy++) SetBlock(new Vector3Int(x + dx, y + dy, z + dz), 0);
                }
                var endSpawn = new Vector3(x + .5f, y + .08f, z + .5f); EnsureAround(endSpawn, 1); return endSpawn;
            }
            // Existing active portals win within the linking radius, so return journeys preserve the original frame.
            Vector3Int closest = default; float closestDist = 128 * 128; bool found = false;
            ushort portal = Catalog.B("nether_portal");
            foreach (var pair in CurrentEdits)
            {
                if (pair.Value != portal) continue;
                float dx = pair.Key.x - near.x, dz = pair.Key.z - near.z, d = dx * dx + dz * dz;
                if (d > closestDist) continue;
                if (GetBlock(pair.Key) != portal) continue;
                if (!found || d < closestDist || (Mathf.Approximately(d, closestDist) && pair.Key.y < closest.y)) { found = true; closest = pair.Key; closestDist = d; }
            }
            if (found)
            {
                EnsureAround(closest, 1);
                while (GetBlock(closest + Vector3Int.down) == portal) closest += Vector3Int.down;
                var normal = GetBlock(closest + Vector3Int.right) == portal || GetBlock(closest + Vector3Int.left) == portal ? new Vector3Int(0, 0, 1) : Vector3Int.right;
                var safe = closest + normal * 2;
                SetBlock(safe + Vector3Int.down, Catalog.B("obsidian")); SetBlock(safe, 0); SetBlock(safe + Vector3Int.up, 0);
                Vector3 arrival = (Vector3)safe + new Vector3(.5f, .08f, .5f); EnsureAround(arrival, 1); return arrival;
            }
            int px = Mathf.FloorToInt(near.x), pz = Mathf.FloorToInt(near.z);
            var spawn = FindSpawn(px, pz); int py = Mathf.Clamp(Mathf.FloorToInt(spawn.y) - 1, MinY + 5, Dimension == DimensionId.Nether ? 100 : MaxY - 8);
            for (int z = -3; z <= 3; z++) for (int x = -3; x <= 4; x++)
            {
                SetBlock(new Vector3Int(px + x, py, pz + z), Catalog.B("obsidian"));
                for (int y = 1; y <= 6; y++) SetBlock(new Vector3Int(px + x, py + y, pz + z), 0);
            }
            for (int x = 0; x < 4; x++) for (int y = 0; y < 5; y++)
                SetBlock(new Vector3Int(px + x, py + y, pz), Catalog.B(x == 0 || x == 3 || y == 0 || y == 4 ? "obsidian" : "nether_portal"));
            var result = new Vector3(px + 1.5f, py + 1.08f, pz + 2.5f); EnsureAround(result, 1); return result;
        }
    }
}
