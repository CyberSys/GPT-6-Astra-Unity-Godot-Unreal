using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Astra
{
    [Serializable] public class ContainerState
    {
        public int dimension, x, y, z;
        public string kind;
        public Inventory inventory = new Inventory(27);
        public float fuel, progress;
    }
    [Serializable] public class WorldSave
    {
        public int version = 1, seed, dimension, difficulty = 2, selected;
        public bool creative = true, dragonDefeated;
        public Vector3 position, spawn;
        public int spawnDimension;
        public float yaw, pitch, health = 20, hunger = 20, saturation = 5, daytime = .28f;
        public int xp;
        public Inventory inventory;
        public ItemStack[] armor;
        public ItemStack offhand, carried;
        public ItemStack[] craftGrid;
        public List<BlockEdit> edits = new List<BlockEdit>();
        public List<ContainerState> containers = new List<ContainerState>();
        public List<SavedDrop> drops = new List<SavedDrop>();
        public List<MobSave> mobs = new List<MobSave>();
        public string savedAt;
    }
    [Serializable] public class SavedDrop { public int dimension; public Vector3 position; public ItemStack item; public float age; }

    [DefaultExecutionOrder(-100)]
    public class Game : MonoBehaviour
    {
        public static Game I;
        public VoxelWorld World;
        public PlayerController Player;
        public MobSystem Mobs;
        public GameUI UI;
        public WorldSimulation Simulation;
        public Atmosphere Atmosphere;
        public bool Creative = true, Initialized, DragonDead;
        public int Difficulty = 2;
        public float DayTime = .28f;
        public Vector3 SpawnPosition;
        public DimensionId SpawnDimension;
        public string LoadingText = "Preparing the world...";
        public List<ContainerState> Containers = new List<ContainerState>();
        [NonSerialized] public List<WorldDrop> Drops = new List<WorldDrop>();
        readonly List<SavedDrop> storedDrops = new List<SavedDrop>();
        public bool Paused => UI != null && (UI.PauseOpen || Player != null && Player.Health <= 0);
        public bool InputBlocked => !Initialized || UI == null || UI.AnyOpen || Player.Health <= 0 || IsTestRun && !TestInputEnabled;
        public string SavePath { get; private set; }
        public bool IsTestRun { get; private set; }
        public bool TestInputEnabled;
        [NonSerialized] public Keyboard TestKeyboard;
        [NonSerialized] public Mouse TestMouse;
        float autosave, portalDwell, portalCooldown = 3;
        Vector3 overworldReturn;
        WorldSave loaded;
        Light sunlight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindAnyObjectByType<Game>() == null) new GameObject("Astra Blocklands").AddComponent<Game>();
        }
        void Awake()
        {
            I = this;
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 0;
            Physics.gravity = new Vector3(0, -24, 0);
            Catalog.Initialize(); VisualAssets.Initialize();
            IsTestRun = Environment.GetCommandLineArgs().Any(a => a == "-astraSmoke" || a == "-astraVisual");
            string overridePath = Argument("-astraSavePath");
            SavePath = !string.IsNullOrEmpty(overridePath) ? Path.GetFullPath(overridePath) : Path.Combine(Application.persistentDataPath, "Worlds", "benchmark", "world.json");
            foreach (var cam in FindObjectsByType<Camera>()) cam.gameObject.SetActive(false);
            foreach (var light in FindObjectsByType<Light>()) light.gameObject.SetActive(false);
            UI = gameObject.AddComponent<GameUI>();
        }
        IEnumerator Start()
        {
            yield return null;
            TryReadSave();
            var worldGO = new GameObject("Voxel World"); worldGO.transform.SetParent(transform);
            World = worldGO.AddComponent<VoxelWorld>();
            World.RenderDistance = PlayerPrefs.GetInt("Astra.RenderDistance", 5);
            World.Initialize(loaded?.seed ?? 260212, (DimensionId)(loaded?.dimension ?? 0));
            if (loaded != null) World.ImportEdits(loaded.edits);
            LoadingText = "Building terrain and structures...";
            yield return null;
            Creative = loaded?.creative ?? true; Difficulty = loaded?.difficulty ?? 2;
            DragonDead = loaded?.dragonDefeated ?? false; DayTime = loaded?.daytime ?? .28f;
            Containers = loaded?.containers ?? new List<ContainerState>();
            foreach (var c in Containers) c.inventory.Normalize();
            var p = loaded?.position ?? World.FindSpawn(0, 0);
            World.EnsureAround(p, 1);
            var playerGO = new GameObject("Player"); playerGO.transform.SetParent(transform);
            Player = playerGO.AddComponent<PlayerController>(); Player.Initialize(this, p);
            SpawnPosition = loaded?.spawn ?? p; SpawnDimension = (DimensionId)(loaded?.spawnDimension ?? 0);
            if (loaded != null)
            {
                Player.Inventory = loaded.inventory ?? new Inventory(); Player.Inventory.Normalize();
                Player.Health = loaded.health; Player.Hunger = loaded.hunger; Player.Saturation = loaded.saturation; Player.XP = loaded.xp;
                Player.Selected = Mathf.Clamp(loaded.selected, 0, 8); Player.Armor = loaded.armor ?? Player.Armor;
                for (int i = 0; i < Player.Armor.Length; i++) if (Player.Armor[i] == null) Player.Armor[i] = new ItemStack();
                Player.Offhand = loaded.offhand ?? new ItemStack(); Player.SetLook(loaded.yaw, loaded.pitch);
            }
            else GiveCreativeStarter();
            if (loaded != null)
            {
                RestoreInventoryStack(loaded.carried);
                if (loaded.craftGrid != null) foreach (var stack in loaded.craftGrid) RestoreInventoryStack(stack);
            }
            Mobs = gameObject.AddComponent<MobSystem>(); Mobs.DragonWasDefeated = DragonDead; Mobs.Initialize(this);
            if (loaded?.mobs != null && loaded.mobs.Count > 0) Mobs.ImportState(loaded.mobs);
            Simulation = gameObject.AddComponent<WorldSimulation>(); Simulation.Initialize(this);
            Atmosphere = gameObject.AddComponent<Atmosphere>(); Atmosphere.Initialize(this);
            if (loaded?.drops != null) foreach (var d in loaded.drops)
                if (d.dimension == (int)World.Dimension) Drop(d.item, d.position, d.age); else storedDrops.Add(d);
            Initialized = true;
            UI.WelcomeOpen = !IsTestRun && loaded == null;
            Player.RefreshHeld();
            Notify("Welcome to Blocklands. E: inventory  |  F4: game mode  |  F8: director");
            Debug.Log($"ASTRA_READY seed={World.Seed} mode={(Creative ? "Creative" : "Survival")} blocks={Catalog.Blocks.Count} items={Catalog.Items.Count} recipes={Catalog.Recipes.Count} mobs={Mobs.Definitions.Count}");
            if (IsTestRun) gameObject.AddComponent<RuntimeValidation>();
        }
        void RestoreInventoryStack(ItemStack stack)
        {
            if (stack == null || stack.Empty) return;
            int left = Player.Inventory.Add(stack);
            if (left > 0) { var remainder = stack.Clone(); remainder.count = left; Drop(remainder, Player.transform.position + Vector3.up); }
        }
        public static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
        void Update()
        {
            if (!Initialized) return;
            bool focus = !InputBlocked && Application.isFocused;
            Cursor.lockState = focus ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !focus;
            UI.HandleInput();
            if (Paused) return;
            float dt = Mathf.Min(Time.deltaTime, .1f);
            World.Tick(Player.transform.position);
            Player.Tick(dt);
            Mobs.Tick(dt);
            Simulation.Tick(dt);
            DayTime = Mathf.Repeat(DayTime + dt / 1200f, 1);
            Atmosphere.Tick(dt);
            TickDrops(dt);
            TickPortal(dt);
            autosave += dt;
            if (autosave > 60) { autosave = 0; Save(false); }
        }
        void TickPortal(float dt)
        {
            portalCooldown -= dt;
            string key = Catalog.Block(World.GetBlock(Vector3Int.FloorToInt(Player.transform.position + Vector3.up * .3f))).Key;
            if (key != "nether_portal" && key != "end_portal" && key != "end_gateway")
            {
                key = Catalog.Block(World.GetBlock(Vector3Int.FloorToInt(Player.transform.position - Vector3.up * .1f))).Key;
                if (key != "end_portal" && key != "end_gateway") { portalDwell = 0; return; }
            }
            if (portalCooldown > 0) return;
            portalDwell += dt;
            if (portalDwell < (key == "nether_portal" ? Creative ? .8f : 3f : .2f)) return;
            portalDwell = 0;
            if (key == "end_gateway")
            {
                Player.Teleport(World.LocateStructure("end_city") + Vector3.up * 5); portalCooldown = 4;
            }
            else if (key == "end_portal") Travel(World.Dimension == DimensionId.End ? DimensionId.Overworld : DimensionId.End);
            else Travel(World.Dimension == DimensionId.Nether ? DimensionId.Overworld : DimensionId.Nether);
        }
        public void Travel(DimensionId target, bool direct = false)
        {
            if (!Initialized || target == World.Dimension) return;
            var origin = Player.transform.position;
            var old = World.Dimension;
            if (old == DimensionId.Overworld) overworldReturn = origin;
            Save(false);
            Mobs.Clear(); StoreDrops(); ClearDrops();
            Vector3 near = origin;
            if (target == DimensionId.Nether) near = new Vector3(origin.x / 8, 50, origin.z / 8);
            else if (old == DimensionId.Nether && target == DimensionId.Overworld) near = new Vector3(origin.x * 8, 70, origin.z * 8);
            else if (target == DimensionId.End) near = new Vector3(80, 65, 0);
            else near = overworldReturn == Vector3.zero ? SpawnPosition : overworldReturn;
            World.ChangeDimension(target, near);
            Vector3 destination;
            if (target == DimensionId.End) destination = World.CreateArrivalPortal(near);
            else if (!direct && (old == DimensionId.Nether || target == DimensionId.Nether)) destination = World.CreateArrivalPortal(near);
            else destination = World.FindSpawn(Mathf.RoundToInt(near.x), Mathf.RoundToInt(near.z));
            World.EnsureAround(destination, 1); Player.Teleport(destination);
            portalCooldown = 5; Simulation.OnDimensionChanged(); RestoreDrops();
            Sound("portal", destination); Notify("Entered " + target); Save(false);
        }
        public void SetMode(bool creative, bool fresh = false)
        {
            Creative = creative; Player.Flying = false; Player.Blocking = false;
            UI.CloseAll();
            if (fresh)
            {
                Player.Inventory.Clear(); foreach (var a in Player.Armor) a.Clear(); Player.Offhand.Clear();
                Player.Health = Player.Hunger = 20; Player.Saturation = 5; Player.XP = 0;
                if (creative) GiveCreativeStarter();
            }
            Notify(creative ? "Game mode: Creative" : "Game mode: Survival / " + new[] { "Peaceful", "Easy", "Normal", "Hard" }[Difficulty]);
            Player.RefreshHeld();
        }
        void GiveCreativeStarter()
        {
            if (Player == null) return;
            string[] starter = { "grass_block", "oak_planks", "cobblestone", "glass", "torch", "diamond_pickaxe", "obsidian", "flint_and_steel", "pig_spawn_egg" };
            for (int i = 0; i < starter.Length; i++) if (Catalog.Item(starter[i]) != null) Player.Inventory.Slots[i] = new ItemStack(starter[i], 1);
        }
        public ContainerState Container(Vector3Int p, string kind)
        {
            bool shared = kind == "ender_chest";
            var c = Containers.Find(x => shared ? x.kind == kind : x.dimension == (int)World.Dimension && x.x == p.x && x.y == p.y && x.z == p.z);
            if (c != null) return c;
            c = new ContainerState { dimension = (int)World.Dimension, x = p.x, y = p.y, z = p.z, kind = kind };
            if (kind.Contains("furnace") || kind == "smoker") c.inventory = new Inventory(3);
            Containers.Add(c);
            if (WorldSimulation.IsContainer(kind) && !World.IsModifiedBlock(p))
            {
                if (World.Dimension == DimensionId.End) { c.inventory.Add("elytra", 1); c.inventory.Add("firework_rocket", 24); c.inventory.Add("diamond", 4); }
                else if (World.Dimension == DimensionId.Nether)
                { c.inventory.Add("nether_wart", 8); c.inventory.Add("gold_ingot", 6); c.inventory.Add("obsidian", 5); c.inventory.Add("diamond", 2); }
                else { c.inventory.Add("bread", 5); c.inventory.Add("iron_ingot", 4); c.inventory.Add("torch", 6); c.inventory.Add("apple", 3); if (p.y < 40) { c.inventory.Add("ender_pearl", 1); c.inventory.Add("book", 3); } }
            }
            return c;
        }
        public void Notify(string text) { if (UI != null) UI.Notify(text); }
        public void Sound(string key, Vector3 p) => ProceduralAudio.Play(key, p);
        public void AddXP(int amount) { Player.XP += amount; Sound("pickup", Player.transform.position); }
        public void Drop(string id, int count, Vector3 position) => Drop(new ItemStack(id, count), position);
        public void Drop(ItemStack stack, Vector3 position, float age = 0)
        {
            if (stack.Empty || Catalog.Item(stack.id) == null) return;
            if (Drops.Count >= 160)
            {
                var existing = Drops.Find(d => d.Stack.id == stack.id && Vector3.Distance(d.Position, position) < 5);
                if (existing != null) { existing.Stack.count += stack.count; return; }
                Destroy(Drops[0].Object); Drops.RemoveAt(0);
            }
            var go = VisualAssets.CreateHeld(stack.id, transform); go.name = "Drop " + stack.id;
            go.transform.position = position; go.transform.localScale = Vector3.one * .22f;
            Drops.Add(new WorldDrop { Stack = stack.Clone(), Object = go, Position = position, Age = age, Velocity = new Vector3(UnityEngine.Random.Range(-1f, 1f), 2, UnityEngine.Random.Range(-1f, 1f)) });
        }
        void TickDrops(float dt)
        {
            for (int i = Drops.Count - 1; i >= 0; i--)
            {
                var d = Drops[i]; d.Age += dt;
                if (d.Age > 600) { Destroy(d.Object); Drops.RemoveAt(i); continue; }
                d.Velocity.y -= 14 * dt;
                Vector3 next = d.Position + d.Velocity * dt;
                if (World.IsSolid(Vector3Int.FloorToInt(next - Vector3.up * .15f)))
                { next.y = Mathf.Floor(next.y - .15f) + 1.18f; d.Velocity = Vector3.zero; }
                d.Position = next;
                d.Object.transform.position = next + Vector3.up * (Mathf.Sin(d.Age * 3) * .07f);
                d.Object.transform.Rotate(0, dt * 60, 0, Space.World);
                float distance = Vector3.Distance(Player.transform.position + Vector3.up * .6f, next);
                if (d.Age > 1 && distance < 1.8f && Player.Health > 0)
                {
                    int left = Player.Inventory.Add(d.Stack);
                    if (left != d.Stack.count) { Sound("pickup", next); d.Stack.count = left; }
                    if (left == 0) { Destroy(d.Object); Drops.RemoveAt(i); }
                }
            }
        }
        void ClearDrops() { foreach (var d in Drops) Destroy(d.Object); Drops.Clear(); }
        void StoreDrops()
        {
            storedDrops.RemoveAll(d => d.dimension == (int)World.Dimension);
            foreach (var d in Drops) storedDrops.Add(new SavedDrop { dimension = (int)World.Dimension, position = d.Position, item = d.Stack.Clone(), age = d.Age });
        }
        void RestoreDrops()
        {
            foreach (var d in storedDrops.Where(d => d.dimension == (int)World.Dimension).ToArray()) { Drop(d.item, d.position, d.age); storedDrops.Remove(d); }
        }
        public void Explode(Vector3 p, float radius, float damage)
        {
            World.Explode(p, radius); Mobs.DamageInRadius(p, radius * 2, damage);
            float distance = Vector3.Distance(Player.transform.position, p);
            if (distance < radius * 2) Player.Damage(damage * (1 - distance / (radius * 2)), "explosion");
            Effects.Burst(p, new Color(1, .6f, .18f), 50, radius * 1.3f);
            Sound("explosion", p);
        }
        public void DragonDefeated()
        {
            DragonDead = true; Mobs.DragonWasDefeated = true;
            var exit = Vector3Int.RoundToInt(World.LocateStructure("end_exit"));
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) World.SetBlock(exit + new Vector3Int(x, 0, z), Catalog.B("end_portal"));
            World.SetBlock(Vector3Int.RoundToInt(World.LocateStructure("end_gateway")), Catalog.B("end_gateway"));
            AddXP(1200); Notify("FREE THE END — the exit portal and outer island gateway are open!"); Save(false);
        }
        public void Respawn()
        {
            if (World.Dimension != SpawnDimension) { Mobs.Clear(); ClearDrops(); World.ChangeDimension(SpawnDimension, SpawnPosition); Simulation.OnDimensionChanged(); }
            var feet = Vector3Int.FloorToInt(SpawnPosition);
            Vector3 p = World.IsSolid(feet) || World.IsSolid(feet + Vector3Int.up) ? World.FindSpawn(0, 0) : SpawnPosition;
            World.EnsureAround(p, 1); Player.Teleport(p); Player.Health = Player.Hunger = 20; Player.Saturation = 5; Player.Oxygen = 20; Player.FireTime = Player.SpeedEffect = Player.StrengthEffect = Player.RegenEffect = Player.ResistEffect = Player.NightVisionEffect = 0;
            UI.CloseAll();
        }
        public void Save(bool message = true)
        {
            if (!Initialized) return;
            try
            {
                var data = new WorldSave
                {
                    seed = World.Seed, dimension = (int)World.Dimension, creative = Creative, difficulty = Difficulty,
                    position = Player.transform.position, yaw = Player.Yaw, pitch = Player.Pitch, spawn = SpawnPosition, spawnDimension = (int)SpawnDimension,
                    selected = Player.Selected, inventory = Player.Inventory, armor = Player.Armor, offhand = Player.Offhand, carried = UI.Carried, craftGrid = UI.CraftGrid,
                    health = Player.Health, hunger = Player.Hunger, saturation = Player.Saturation, xp = Player.XP,
                    daytime = DayTime, dragonDefeated = DragonDead, edits = World.ExportEdits(), containers = Containers, mobs = Mobs.ExportState(),
                    savedAt = DateTimeOffset.Now.ToString("O")
                };
                foreach (var d in Drops) data.drops.Add(new SavedDrop { dimension = (int)World.Dimension, position = d.Position, item = d.Stack, age = d.Age });
                data.drops.AddRange(storedDrops.Where(d => d.dimension != (int)World.Dimension));
                Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
                string tmp = SavePath + ".tmp"; File.WriteAllText(tmp, JsonUtility.ToJson(data));
                if (File.Exists(SavePath)) File.Copy(SavePath, SavePath + ".bak", true);
                File.Copy(tmp, SavePath, true); File.Delete(tmp);
                if (message) Notify("World saved");
            }
            catch (Exception e) { Debug.LogError("Save failed: " + e); Notify("Save failed: " + e.Message); }
        }
        void TryReadSave()
        {
            if (IsTestRun && !Environment.GetCommandLineArgs().Contains("-astraLoad")) return;
            if (!File.Exists(SavePath)) return;
            try { loaded = JsonUtility.FromJson<WorldSave>(File.ReadAllText(SavePath)); }
            catch (Exception e)
            {
                Debug.LogWarning("Main save could not be read: " + e.Message);
                try { loaded = JsonUtility.FromJson<WorldSave>(File.ReadAllText(SavePath + ".bak")); Notify("Recovered backup save"); } catch { loaded = null; }
            }
        }
        void OnApplicationQuit() { Save(false); Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        void OnApplicationFocus(bool focus) { if (!focus && Initialized && !IsTestRun) UI.PauseOpen = true; }
    }
    public class WorldDrop { public ItemStack Stack; public GameObject Object; public Vector3 Position, Velocity; public float Age; }
}
