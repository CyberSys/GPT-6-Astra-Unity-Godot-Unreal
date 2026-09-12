using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Astra
{
    public class WorldSimulation : MonoBehaviour
    {
        Game game;
        float tick, cropTick;
        readonly Queue<FluidNode> fluids = new Queue<FluidNode>();
        readonly HashSet<Vector3Int> fluidVisited = new HashSet<Vector3Int>();
        readonly HashSet<Vector3Int> active = new HashSet<Vector3Int>();
        readonly Dictionary<Vector3Int, float> buttons = new Dictionary<Vector3Int, float>();
        readonly Dictionary<Vector3Int, GameObject> lights = new Dictionary<Vector3Int, GameObject>();
        readonly Dictionary<Vector3Int, ushort> pistons = new Dictionary<Vector3Int, ushort>();
        readonly List<Fuse> fuses = new List<Fuse>();
        readonly List<Vehicle> vehicles = new List<Vehicle>();
        readonly Vector3Int[] neighbors = { Vector3Int.right, Vector3Int.left, Vector3Int.forward, Vector3Int.back, Vector3Int.up, Vector3Int.down };
        public int PrimedTNTCount => fuses.Count;

        struct FluidNode { public Vector3Int p; public ushort id; public int depth; }
        class Fuse { public GameObject go; public Vector3 p; public float time; }
        class Vehicle { public GameObject go; public string kind; public Vector3 p; public bool mounted; }

        public void Initialize(Game g) { game = g; game.World.BlockChanged += Changed; game.World.ExplodedTNT += ChainTNT; OnDimensionChanged(); }
        void OnDestroy() { if (game?.World != null) { game.World.BlockChanged -= Changed; game.World.ExplodedTNT -= ChainTNT; } }
        void ChainTNT(Vector3 p) => Ignite(Vector3Int.FloorToInt(p), true);
        public void OnDimensionChanged()
        {
            fluids.Clear(); fluidVisited.Clear(); active.Clear(); buttons.Clear(); pistons.Clear();
            foreach (var l in lights.Values) if (l != null) Destroy(l); lights.Clear();
            foreach (var f in fuses) if (f.go != null) Destroy(f.go); fuses.Clear();
            foreach (var v in vehicles) if (v.go != null) Destroy(v.go); vehicles.Clear();
            foreach (var e in game.World.ExportEdits()) if (e.dimension == (int)game.World.Dimension && e.id != 0)
            {
                var p = new Vector3Int(e.x,e.y,e.z); string key = Catalog.Block(e.id).Key;
                if (IsActive(key)) active.Add(p);
            }
        }
        bool IsActive(string id) => id.Contains("redstone") || id.Contains("lever") || id.Contains("piston") || id.Contains("button") || id.Contains("pressure_plate") || id.Contains("crop") || id.Contains("ripe") || id.Contains("sapling") || id == "hopper" || id == "dispenser" || id == "dropper" || id == "repeater";
        void Changed(Vector3Int p, ushort old, ushort value)
        {
            string oldKey = Catalog.Block(old).Key, key = Catalog.Block(value).Key;
            if (IsActive(key)) active.Add(p); else active.Remove(p);
            if (lights.TryGetValue(p, out var lamp) && value == 0) { Destroy(lamp); lights.Remove(p); }
            if (Catalog.Block(value).Emission > 0 && !Catalog.Block(value).Fluid && lights.Count < 40 && key != "nether_portal")
                AddLight(p, Catalog.Block(value).Color);
        }
        public void Placed(Vector3Int p, string key)
        {
            if (key == "water" || key == "lava") QueueFluid(p);
            if (IsContainer(key)) game.Container(p, key);
            if (key.EndsWith("_door"))
            {
                if (game.World.GetBlock(p + Vector3Int.up) == 0) game.World.SetBlock(p + Vector3Int.up, Catalog.B(key));
            }
            if (key == "wither_skeleton_skull") TryWither(p);
        }
        public void Broken(Vector3Int p, string key, bool drops)
        {
            var c = game.Containers.Find(x => x.dimension == (int)game.World.Dimension && x.x == p.x && x.y == p.y && x.z == p.z);
            if (c != null && key != "ender_chest")
            {
                foreach (var s in c.inventory.Slots) if (!s.Empty) game.Drop(s, p + Vector3.one * .5f);
                game.Containers.Remove(c);
            }
            if (key.Contains("door"))
                foreach (var d in new[] { Vector3Int.up, Vector3Int.down }) if (Catalog.Block(game.World.GetBlock(p + d)).Key == key) game.World.SetBlock(p + d, 0);
            if (drops && key == "wheat_ripe") { game.Drop("wheat", 2, p + Vector3.one * .5f); game.Drop("wheat_seeds", 2, p + Vector3.one * .5f); }
        }
        public static bool IsContainer(string key) => key.Contains("chest") || key == "barrel" || key.Contains("shulker_box") || key == "hopper" || key == "dispenser" || key == "dropper";
        public bool Interact(Vector3Int p, string item)
        {
            string key = Catalog.Block(game.World.GetBlock(p)).Key;
            if (item == "flint_and_steel")
            {
                if (key == "tnt") { Ignite(p); game.Player.WearTool(); return true; }
                if (game.World.TryIgnitePortal(p)) { game.Sound("portal", p); game.Player.WearTool(); game.Notify("Nether portal ignited"); return true; }
            }
            if (item == "eye_of_ender" && key == "end_portal_frame")
            {
                if (game.World.InsertEndEye(p)) { game.Player.Consume(); game.Sound("portal", p); return true; }
            }
            if (IsContainer(key) || key.Contains("furnace") || key == "smoker" || key == "crafting_table" || key == "enchanting_table" || key == "brewing_stand" || key == "anvil" || key == "smithing_table" || key == "stonecutter" || key == "grindstone")
            {
                game.UI.OpenStation(key, p); return true;
            }
            if (key.EndsWith("_bed") || key == "bed")
            {
                if (game.World.Dimension != DimensionId.Overworld) { game.World.SetBlock(p, 0); game.Explode(p, 5, 18); }
                else
                {
                    game.SpawnPosition = game.World.FindSpawn(p.x + 1, p.z); game.SpawnDimension = game.World.Dimension;
                    if (game.DayTime < .05f || game.DayTime > .55f) { game.DayTime = .25f; game.Notify("Sweet dreams. Respawn point set."); }
                    else game.Notify("Respawn point set. Sleep here at night.");
                    game.Save(false);
                }
                return true;
            }
            if (key == "respawn_anchor")
            {
                if (game.World.Dimension == DimensionId.Nether && (game.Creative || game.Player.Inventory.Remove("glowstone", 1)))
                { game.SpawnPosition = p + new Vector3(1.5f, 1, .5f); game.SpawnDimension = DimensionId.Nether; game.Notify("Nether respawn anchor charged"); }
                else if (game.World.Dimension != DimensionId.Nether) game.Explode(p, 5, 18);
                return true;
            }
            if (key.Contains("door") || key.Contains("trapdoor") || key.Contains("fence_gate"))
            {
                bool open = key.EndsWith("_open"); string target = open ? key.Substring(0, key.Length - 5) : key + "_open";
                if (Catalog.B(target) != 0)
                {
                    game.World.SetBlock(p, Catalog.B(target));
                    foreach (var d in new[] { Vector3Int.up, Vector3Int.down }) if (Catalog.Block(game.World.GetBlock(p + d)).Key == key) game.World.SetBlock(p + d, Catalog.B(target));
                    game.Sound("place", p); return true;
                }
            }
            if (key == "lever" || key == "lever_on")
            { game.World.SetBlock(p, Catalog.B(key == "lever" ? "lever_on" : "lever")); active.Add(p); game.Sound("ui", p); return true; }
            if (key.Contains("button")) { buttons[p] = Time.time + 1; active.Add(p); return true; }
            var held = Catalog.Item(item);
            if (held?.Tool == "hoe" && (key == "grass_block" || key == "dirt" || key == "coarse_dirt"))
            { game.World.SetBlock(p, Catalog.B("farmland")); game.Player.WearTool(); game.Sound("break", p); return true; }
            if (key == "farmland" && (item == "wheat_seeds" || item == "carrot" || item == "potato" || item == "beetroot_seeds"))
            {
                var above = p + Vector3Int.up;
                if (game.World.GetBlock(above) == 0)
                {
                    string crop = item == "carrot" ? "carrot_crop" : item == "potato" ? "potato_crop" : "wheat_crop";
                    game.World.SetBlock(above, Catalog.B(crop)); active.Add(above); game.Player.Consume(); return true;
                }
            }
            if (item == "bone_meal" && (key.Contains("crop") || key.Contains("sapling"))) { Grow(p, key); game.Player.Consume(); return true; }
            if (key == "composter" && (item.Contains("seeds") || item == "wheat" || item == "apple"))
            { game.Player.Consume(); if (UnityEngine.Random.value < .4f) game.Player.Inventory.Add("bone_meal", 1); Effects.Burst(p + Vector3.up, Color.green, 8, 1); return true; }
            if (key == "beacon") { game.Player.SpeedEffect = game.Player.RegenEffect = 60; game.Notify("Beacon: regeneration and speed for 60 seconds"); Effects.Trail(p + Vector3.up, p + Vector3.up * 100, Color.cyan, 15); return true; }
            if (item == "shears" && key.Contains("leaves")) { game.World.SetBlock(p, 0); game.Drop(key, 1, p + Vector3.one * .5f); game.Player.WearTool(); return true; }
            return false;
        }
        public void Tick(float dt)
        {
            for (int i = fuses.Count - 1; i >= 0; i--)
            {
                var f = fuses[i]; f.time -= dt;
                f.go.transform.localScale = Vector3.one * (1 + Mathf.Sin(Time.time * (f.time < 1 ? 40 : 12)) * .07f);
                if (f.time <= 0) { Destroy(f.go); fuses.RemoveAt(i); game.Explode(f.p, 4, 18); }
            }
            TickVehicles(dt);
            tick += dt; cropTick += dt;
            if (tick < .25f) return; tick = 0;
            for (int i = 0; i < 36 && fluids.Count > 0; i++) Flow(fluids.Dequeue());
            TickFurnaces(.25f); TickRedstone();
            if (cropTick > 7)
            {
                cropTick = 0;
                foreach (var p in active.ToArray())
                {
                    string key = Catalog.Block(game.World.GetBlock(p)).Key;
                    if ((key.Contains("crop") || key.Contains("sapling")) && UnityEngine.Random.value < .25f) Grow(p, key);
                    if (key == "hopper") TransferHopper(p);
                }
            }
        }
        void Grow(Vector3Int p, string key)
        {
            if (key.Contains("sapling"))
            {
                string wood = key.Replace("_sapling", ""); ushort log = Catalog.B(wood + "_log"), leaf = Catalog.B(wood + "_leaves");
                if (log == 0) log = Catalog.B(wood + "_stem");
                if (log == 0 || leaf == 0) return;
                game.World.SetBlock(p, 0);
                for (int y = 0; y < 5; y++) game.World.SetBlock(p + Vector3Int.up * y, log);
                for (int y = 3; y <= 5; y++) for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++)
                { var q = p + new Vector3Int(x,y,z); if (Mathf.Abs(x) + Mathf.Abs(z) < 4 && game.World.GetBlock(q) == 0) game.World.SetBlock(q, leaf); }
            }
            else
            {
                string ripe = key.Replace("_crop", "_ripe"); if (Catalog.B(ripe) != 0) game.World.SetBlock(p, Catalog.B(ripe));
            }
            Effects.Burst(p + Vector3.up * .6f, Color.green, 12, 1.5f);
        }
        public void QueueFluid(Vector3Int p)
        {
            if (fluidVisited.Count > 8192) fluidVisited.Clear();
            fluidVisited.Remove(p); fluids.Enqueue(new FluidNode { p = p, id = game.World.GetBlock(p), depth = 0 });
        }
        void Flow(FluidNode n)
        {
            if (n.depth > 4 || fluidVisited.Contains(n.p) || fluids.Count > 1500) return;
            fluidVisited.Add(n.p);
            string key = Catalog.Block(n.id).Key; if (key != "water" && key != "lava") return;
            if (key == "water" && game.World.Dimension == DimensionId.Nether) { game.World.SetBlock(n.p, 0); return; }
            foreach (var d in neighbors)
            {
                var q = n.p + d; string other = Catalog.Block(game.World.GetBlock(q)).Key;
                if (key == "water" && other == "lava") game.World.SetBlock(q, Catalog.B("obsidian"));
                if (key == "lava" && other == "water") { game.World.SetBlock(n.p, Catalog.B("cobblestone")); return; }
            }
            var down = n.p + Vector3Int.down;
            if (game.World.GetBlock(down) == 0)
            {
                game.World.SetBlock(down, n.id); fluids.Enqueue(new FluidNode { p = down, id = n.id, depth = n.depth + 1 }); return;
            }
            foreach (var d in neighbors.Take(4))
            {
                var q = n.p + d;
                if (game.World.GetBlock(q) == 0) { game.World.SetBlock(q, n.id); fluids.Enqueue(new FluidNode { p = q, id = n.id, depth = n.depth + 1 }); }
            }
        }
        public void Ignite(Vector3Int p, bool removed = false)
        {
            if (fuses.Any(f => Vector3.Distance(f.p, p + Vector3.one * .5f) < .1f)) return;
            if (!removed) game.World.SetBlock(p, 0);
            var go = VisualAssets.CreateHeld("tnt", transform); go.transform.position = p + Vector3.one * .5f;
            fuses.Add(new Fuse { go = go, p = p + Vector3.one * .5f, time = removed ? UnityEngine.Random.Range(.4f, 1.3f) : 4 });
            game.Sound("fuse", p); Effects.Burst(p + Vector3.up, Color.gray, 8, 1);
        }
        void AddLight(Vector3Int p, Color color)
        {
            if (lights.ContainsKey(p)) return;
            var go = new GameObject("Block Light"); go.transform.SetParent(transform); go.transform.position = p + Vector3.one * .5f;
            var light = go.AddComponent<Light>(); light.type = LightType.Point; light.color = Color.Lerp(color, new Color(1,.8f,.5f), .55f); light.range = 8; light.intensity = 1.4f; light.shadows = LightShadows.None;
            lights[p] = go;
        }
        public RecipeDef Smelting(string id) => Catalog.Recipes.Find(r => r.Station == "smelting" && CraftingLogic.Ingredients(r).Any(s => CraftingLogic.Matches(s, id)));
        public float FuelSeconds(string id)
        {
            if (id == "coal" || id == "charcoal") return 80;
            if (id == "coal_block") return 800;
            if (id == "lava_bucket") return 1000;
            if (id == "blaze_rod") return 120;
            if (id.EndsWith("_log") || id.EndsWith("_planks")) return 15;
            if (id == "stick" || id.Contains("sapling")) return 5;
            return 0;
        }
        void TickFurnaces(float dt)
        {
            foreach (var c in game.Containers)
            {
                if (!c.kind.Contains("furnace") && c.kind != "smoker") continue;
                var slots = c.inventory.Slots;
                if (slots.Length < 3) continue;
                var r = slots[0].Empty ? null : Smelting(slots[0].id);
                bool can = r != null && (slots[2].Empty || slots[2].id == r.Output && slots[2].count + r.Count <= (Catalog.Item(r.Output)?.MaxStack ?? 64));
                if (c.fuel <= 0 && can && !slots[1].Empty && FuelSeconds(slots[1].id) > 0)
                { c.fuel += FuelSeconds(slots[1].id); bool bucket = slots[1].id == "lava_bucket"; slots[1].count--; if (slots[1].count <= 0) slots[1].Clear(); if (bucket) slots[1] = new ItemStack("bucket"); }
                if (c.fuel > 0)
                {
                    c.fuel = Mathf.Max(0, c.fuel - dt);
                    if (can)
                    {
                        c.progress += dt * (c.kind == "furnace" ? 1 : 2);
                        if (c.progress >= 10)
                        { c.progress -= 10; slots[0].count--; if (slots[0].count <= 0) slots[0].Clear(); if (slots[2].Empty) slots[2] = new ItemStack(r.Output, r.Count); else slots[2].count += r.Count; }
                    }
                    else c.progress = 0;
                }
                else c.progress = 0;
            }
        }
        void TickRedstone()
        {
            var powered = new Dictionary<Vector3Int, int>(); var queue = new Queue<Vector3Int>();
            foreach (var p in active.ToArray())
            {
                string key = Catalog.Block(game.World.GetBlock(p)).Key;
                bool on = key == "lever_on" || key == "redstone_block" || key == "redstone_torch" || buttons.TryGetValue(p, out float until) && Time.time < until;
                if (key.Contains("pressure_plate") && Vector3.Distance(game.Player.transform.position, p + Vector3.one * .5f) < 1.2f) on = true;
                if (on) { powered[p] = 15; queue.Enqueue(p); }
            }
            int guard = 0;
            while (queue.Count > 0 && guard++ < 1200)
            {
                var p = queue.Dequeue(); int power = powered[p]; if (power <= 1) continue;
                foreach (var d in neighbors)
                {
                    var q = p + d; string key = Catalog.Block(game.World.GetBlock(q)).Key;
                    if (key != "redstone_dust" && key != "redstone_wire" && key != "redstone_dust_on" && key != "repeater") continue;
                    if (powered.TryGetValue(q, out int prior) && prior >= power - 1) continue;
                    powered[q] = key == "repeater" ? 15 : power - 1; queue.Enqueue(q); active.Add(q);
                }
            }
            foreach (var p in active.ToArray())
            {
                string key = Catalog.Block(game.World.GetBlock(p)).Key;
                bool on = powered.ContainsKey(p) || neighbors.Any(d => powered.ContainsKey(p + d));
                if (key == "redstone_lamp" || key == "redstone_lamp_on")
                { ushort id = Catalog.B(on ? "redstone_lamp_on" : "redstone_lamp"); if (id != 0 && game.World.GetBlock(p) != id) game.World.SetBlock(p, id); }
                if ((key == "redstone_dust" || key == "redstone_dust_on") && Catalog.B("redstone_dust_on") != 0)
                { ushort id = Catalog.B(on ? "redstone_dust_on" : "redstone_dust"); if (game.World.GetBlock(p) != id) game.World.SetBlock(p, id); }
                if (key == "piston" || key == "sticky_piston")
                {
                    var front = p + Vector3Int.forward; var end = front + Vector3Int.forward;
                    if (on && !pistons.ContainsKey(p) && game.World.GetBlock(end) == 0)
                    {
                        ushort push = game.World.GetBlock(front); if (Catalog.Block(push).Hardness < 0) continue;
                        game.World.SetBlock(end, push); game.World.SetBlock(front, Catalog.B("piston_head")); pistons[p] = push;
                    }
                    else if (!on && pistons.ContainsKey(p))
                    { game.World.SetBlock(front, key == "sticky_piston" ? game.World.GetBlock(end) : (ushort)0); if (key == "sticky_piston") game.World.SetBlock(end, 0); pistons.Remove(p); }
                }
                foreach (var d in neighbors) if (on && Catalog.Block(game.World.GetBlock(p + d)).Key == "tnt") Ignite(p + d);
            }
        }
        void TransferHopper(Vector3Int p)
        {
            var from = game.Container(p, "hopper");
            var above = game.Containers.Find(c => c.dimension == (int)game.World.Dimension && c.x == p.x && c.y == p.y + 1 && c.z == p.z);
            var below = game.Containers.Find(c => c.dimension == (int)game.World.Dimension && c.x == p.x && c.y == p.y - 1 && c.z == p.z);
            TransferOne(above?.inventory, from.inventory); TransferOne(from.inventory, below?.inventory);
        }
        void TransferOne(Inventory source, Inventory destination)
        { if (source == null || destination == null) return; var s = source.Slots.FirstOrDefault(x => !x.Empty); if (s != null && destination.Add(new ItemStack(s.id) { durability = s.durability, enchant = s.enchant }) == 0) { s.count--; if (s.Empty) s.Clear(); } }
        void TryWither(Vector3Int skull)
        {
            foreach (var axis in new[] { Vector3Int.right, Vector3Int.forward }) for (int offset = -1; offset <= 1; offset++)
            {
                var center = skull + axis * offset; bool okay = true;
                for (int i = -1; i <= 1; i++)
                {
                    if (Catalog.Block(game.World.GetBlock(center + axis * i)).Key != "wither_skeleton_skull") okay = false;
                    string support = Catalog.Block(game.World.GetBlock(center + axis * i + Vector3Int.down)).Key;
                    if (support != "soul_sand" && support != "soul_soil") okay = false;
                }
                string stem = Catalog.Block(game.World.GetBlock(center + Vector3Int.down * 2)).Key;
                if (stem != "soul_sand" && stem != "soul_soil") okay = false;
                if (!okay) continue;
                var summoned = game.Mobs.Spawn("wither", center + Vector3.up);
                if (summoned == null) { game.Notify("Wither could not be summoned. The summoning blocks were preserved."); return; }
                for (int i = -1; i <= 1; i++) { game.World.SetBlock(center + axis * i, 0); game.World.SetBlock(center + axis * i + Vector3Int.down, 0); }
                game.World.SetBlock(center + Vector3Int.down * 2, 0); game.Notify("The Wither awakens"); return;
            }
        }
        public void CreateVehicle(string kind, Vector3Int p)
        {
            if (vehicles.Count >= 8) return;
            var root = new GameObject(kind); root.transform.SetParent(transform); root.transform.position = p + new Vector3(.5f,.25f,.5f);
            var material = VisualAssets.PixelMaterial(kind, kind == "minecart" ? new Color(.5f,.55f,.57f) : new Color(.6f,.39f,.19f));
            AddPart(root.transform, "Hull", new Vector3(0,0,0), new Vector3(1.3f,.12f,1.8f), material);
            AddPart(root.transform, "Port", new Vector3(-.66f,.22f,0), new Vector3(.13f,.45f,1.8f), material);
            AddPart(root.transform, "Starboard", new Vector3(.66f,.22f,0), new Vector3(.13f,.45f,1.8f), material);
            AddPart(root.transform, "Bow", new Vector3(0,.22f,.85f), new Vector3(1.4f,.45f,.14f), material);
            AddPart(root.transform, "Stern", new Vector3(0,.22f,-.85f), new Vector3(1.4f,.45f,.14f), material);
            vehicles.Add(new Vehicle { go = root, p = root.transform.position, kind = kind }); game.Notify("Vehicle placed. R nearby: board / leave. WASD: steer.");
        }
        public static GameObject AddPart(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial = material; return go;
        }
        void TickVehicles(float dt)
        {
            var k = Keyboard.current; if (k == null || game.InputBlocked) return;
            foreach (var v in vehicles)
            {
                if (k.rKey.wasPressedThisFrame && Vector3.Distance(game.Player.transform.position, v.p) < 3)
                { v.mounted = !v.mounted; game.Notify(v.mounted ? "Boarded. R to dismount." : "Dismounted"); if (!v.mounted) game.Player.Teleport(v.p + Vector3.right * 2 + Vector3.up); }
                if (!v.mounted) continue;
                v.go.transform.Rotate(0, ((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0)) * 75 * dt, 0);
                Vector3 next = v.p + v.go.transform.forward * ((k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0)) * 7 * dt;
                var below = Vector3Int.FloorToInt(next - Vector3.up * .25f); string floor = Catalog.Block(game.World.GetBlock(below)).Key;
                bool rail = floor.Contains("rail") || Catalog.Block(game.World.GetBlock(below + Vector3Int.down)).Key.Contains("rail");
                if (v.kind != "minecart" || rail)
                {
                    if (!game.World.IsSolid(Vector3Int.FloorToInt(next + Vector3.up * .4f))) v.p = next;
                    if (floor == "water") v.p.y = below.y + 1;
                    else if (!game.World.IsSolid(below)) v.p.y -= 5 * dt;
                }
                v.go.transform.position = v.p; game.Player.Teleport(v.p + Vector3.up * .35f);
            }
        }
    }
}
