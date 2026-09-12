using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Astra
{
    public class PlayerController : MonoBehaviour
    {
        public Inventory Inventory = new Inventory();
        public ItemStack[] Armor = { new ItemStack(), new ItemStack(), new ItemStack(), new ItemStack() };
        public ItemStack Offhand = new ItemStack();
        public Camera Camera;
        public CharacterController Controller;
        public float Health = 20, Hunger = 20, Saturation = 5, Oxygen = 20;
        public float Yaw, Pitch, MiningProgress, Swing, FireTime, SpeedEffect, StrengthEffect, RegenEffect, ResistEffect, NightVisionEffect;
        public int Selected, XP;
        public bool Flying, Blocking, Underwater, Swimming, Sprinting;
        public Vector3Int Target, PlaceTarget;
        public bool HasTarget;
        public string DeathReason = "";
        public int ArmorPoints => Armor.Sum(s => s.Empty ? 0 : (Catalog.Item(s.id)?.Armor ?? 0) + ((s.enchant & 2) != 0 ? 1 : 0));
        public ItemStack Held => Inventory.Slots[Mathf.Clamp(Selected, 0, 8)];
        public int Level => Mathf.FloorToInt(Mathf.Sqrt(XP / 7f));
        Game game;
        Vector3 velocity;
        float lastJump = -2, useTimer, attackTimer, exhaustion, vitalTimer, damageTimer, fallStart, footsteps, bob, equip, bowCharge;
        Vector3Int miningTarget;
        Transform view, hand;
        GameObject heldObject;
        string shownItem;
        LineRenderer outline;
        float sensitivity = .12f;
        bool deadHandled;

        public void Initialize(Game g, Vector3 p)
        {
            game = g;
            Controller = gameObject.AddComponent<CharacterController>();
            Controller.height = 1.8f; Controller.radius = .29f; Controller.center = new Vector3(0, .9f, 0);
            Controller.stepOffset = .51f; Controller.skinWidth = .025f; Controller.slopeLimit = 50;
            view = new GameObject("View").transform; view.SetParent(transform, false); view.localPosition = Vector3.up * 1.62f;
            Camera = view.gameObject.AddComponent<Camera>(); Camera.fieldOfView = 75; Camera.nearClipPlane = .035f; Camera.farClipPlane = 360;
            Camera.clearFlags = CameraClearFlags.SolidColor; Camera.backgroundColor = new Color(.46f, .71f, .96f);
            Camera.gameObject.tag = "MainCamera"; Camera.gameObject.AddComponent<AudioListener>();
            hand = new GameObject("First Person Hand").transform; hand.SetParent(view, false);
            hand.localPosition = new Vector3(.46f, -.35f, .84f); hand.localRotation = Quaternion.Euler(14, -26, -12); hand.localScale = Vector3.one * .48f;
            var lineGO = new GameObject("Block Selection"); lineGO.transform.SetParent(game.transform);
            outline = lineGO.AddComponent<LineRenderer>(); outline.useWorldSpace = true; outline.widthMultiplier = .008f;
            outline.material = VisualAssets.EffectMaterial; outline.startColor = outline.endColor = new Color(.06f, .08f, .10f, .85f);
            outline.positionCount = 0; outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Teleport(p); SetLook(38, 6); RefreshHeld();
        }
        public void SetLook(float yaw, float pitch) { Yaw = yaw; Pitch = Mathf.Clamp(pitch, -89, 89); transform.rotation = Quaternion.Euler(0, Yaw, 0); view.localRotation = Quaternion.Euler(Pitch, 0, 0); }
        public void Teleport(Vector3 p)
        {
            if (Controller != null) Controller.enabled = false;
            transform.position = p; velocity = Vector3.zero; fallStart = p.y;
            if (Controller != null) Controller.enabled = true;
        }
        public void Tick(float dt)
        {
            damageTimer -= dt; attackTimer -= dt; useTimer -= dt;
            Swing = Mathf.MoveTowards(Swing, 0, dt * 3.4f); equip = Mathf.MoveTowards(equip, 0, dt * 3);
            if (Health <= 0) { HandleDeath(); return; } deadHandled = false;
            var keyboard = game.IsTestRun ? game.TestKeyboard : Keyboard.current; var mouse = game.IsTestRun ? game.TestMouse : Mouse.current;
            if (!game.InputBlocked && keyboard != null && mouse != null)
            {
                var look = mouse.delta.ReadValue(); Yaw += look.x * sensitivity; Pitch -= look.y * sensitivity;
                SetLook(Yaw, Pitch);
                for (int i = 0; i < 9; i++) if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) Select(i);
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > .1f) Select((Selected + (scroll > 0 ? 8 : 1)) % 9);
                if (keyboard.qKey.wasPressedThisFrame && !Held.Empty)
                {
                    game.Drop(new ItemStack(Held.id, 1) { durability = Held.durability, enchant = Held.enchant }, view.position + view.forward * 1.3f);
                    if (!game.Creative) Consume();
                }
                if (keyboard.fKey.wasPressedThisFrame) { var s = Offhand; Offhand = Held; Inventory.Slots[Selected] = s; RefreshHeld(); }
                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    if (game.Creative && Time.time - lastJump < .28f) { Flying = !Flying; velocity.y = 0; game.Notify(Flying ? "Flight enabled" : "Flight disabled"); }
                    lastJump = Time.time;
                }
                Move(dt, keyboard);
                TargetBlock();
                if (mouse.middleButton.wasPressedThisFrame && game.Creative && HasTarget)
                {
                    string key = Catalog.Block(game.World.GetBlock(Target)).Key;
                    if (Catalog.Item(key) != null) { Inventory.Slots[Selected] = new ItemStack(key); RefreshHeld(); }
                }
                if (mouse.leftButton.isPressed) MineOrAttack(dt, mouse.leftButton.wasPressedThisFrame);
                else MiningProgress = 0;
                var def = Held.Empty ? null : Catalog.Item(Held.id);
                Blocking = mouse.rightButton.isPressed && (Held.id == "shield" || Offhand.id == "shield");
                if (def != null && (def.Tool == "bow" || def.Tool == "crossbow" || Held.id == "bow" || Held.id == "crossbow"))
                {
                    if (mouse.rightButton.isPressed) bowCharge = Mathf.Min(1.5f, bowCharge + dt);
                    if (mouse.rightButton.wasReleasedThisFrame && bowCharge > .12f)
                    {
                        if (game.Creative || Inventory.Remove("arrow", 1))
                        {
                            game.Mobs.Shoot(view.position + view.forward * .7f, view.forward, 4 + bowCharge * 5 + ((Held.enchant & 16) != 0 ? 3 : 0), "arrow", true);
                            game.Sound("bow", view.position); WearTool(); Swing = 1;
                        }
                        else game.Notify("You need arrows");
                        bowCharge = 0;
                    }
                }
                else if (mouse.rightButton.isPressed && useTimer <= 0) { Use(); useTimer = .23f; }
            }
            else
            {
                Blocking = false; MiningProgress = 0; outline.enabled = false;
                if (!Flying && !Controller.isGrounded) Controller.Move(Vector3.down * 3 * dt);
            }
            TickVitals(dt);
            AnimateHand(dt);
            if (transform.position.y < -48) { if (game.Creative) { var safe = game.World.FindSpawn(0, 0); game.World.EnsureAround(safe, 1); Teleport(safe); } else Damage(8 * dt, "the void", true); }
        }
        void Select(int i) { if (Selected == i) return; Selected = i; RefreshHeld(); game.Sound("ui", transform.position); }
        void Move(float dt, Keyboard k)
        {
            Underwater = Catalog.Block(game.World.GetBlock(Vector3Int.FloorToInt(view.position))).Fluid;
            var atFeet = Catalog.Block(game.World.GetBlock(Vector3Int.FloorToInt(transform.position + Vector3.up * .6f)));
            Swimming = atFeet.Fluid;
            if (game.Mobs != null && game.Mobs.Mounted != null) return;
            float x = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), z = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
            bool sneak = k.leftShiftKey.isPressed;
            Sprinting = k.leftCtrlKey.isPressed && z > 0 && (game.Creative || Hunger > 6) && !sneak;
            float speed = Flying ? Sprinting ? 18 : 10.5f : Swimming ? 3.2f : sneak ? 1.4f : Sprinting ? 5.8f : 4.3f;
            if (SpeedEffect > 0) speed *= 1.35f;
            var motion = (transform.forward * z + transform.right * x).normalized * speed;
            bool grounded = Controller.isGrounded;
            if (Flying)
            {
                velocity.y = ((k.spaceKey.isPressed ? 1 : 0) - (sneak ? 1 : 0)) * speed;
            }
            else if (Swimming)
            {
                velocity.y = Mathf.Lerp(velocity.y, k.spaceKey.isPressed ? 4 : sneak ? -3 : -1, dt * 5);
                fallStart = transform.position.y;
            }
            else
            {
                if (grounded)
                {
                    if (!game.Creative && fallStart - transform.position.y > 3.5f) Damage(Mathf.Floor(fallStart - transform.position.y - 3), "a fall");
                    fallStart = transform.position.y;
                    if (velocity.y < 0) velocity.y = -2;
                    if (k.spaceKey.wasPressedThisFrame) { velocity.y = 8.4f; exhaustion += Sprinting ? .2f : .05f; }
                }
                else if (velocity.y > 0) fallStart = transform.position.y;
                velocity.y = Mathf.Max(-45, velocity.y - 26 * dt);
                // Sneaking at a ledge keeps the player's footprint supported.
                if (sneak && grounded && motion.sqrMagnitude > 0)
                {
                    var edge = transform.position + motion.normalized * .36f + motion * dt - Vector3.up * .12f;
                    if (!game.World.IsSolid(Vector3Int.FloorToInt(edge))) motion = Vector3.zero;
                }
            }
            if (Held.id == "elytra" || Armor.Any(s => s.id == "elytra"))
            {
                if (!grounded && !Flying && !Swimming && k.spaceKey.isPressed && velocity.y < 0)
                { velocity.y = Mathf.Max(velocity.y, -2.8f); motion += view.forward * 10; }
            }
            Controller.Move((motion + Vector3.up * velocity.y) * dt);
            float targetEye = sneak && !Flying ? 1.34f : 1.62f;
            bob += motion.magnitude * dt * 1.8f;
            float bobY = grounded && !Flying && !Swimming && motion.sqrMagnitude > .1f ? Mathf.Sin(bob * 2) * .028f : 0;
            view.localPosition = Vector3.Lerp(view.localPosition, Vector3.up * (targetEye + bobY), dt * 14);
            Camera.fieldOfView = Mathf.Lerp(Camera.fieldOfView, Sprinting ? 81 : 75, dt * 5);
            if (motion.sqrMagnitude > .1f && grounded && !Flying)
            {
                footsteps += dt * speed;
                if (footsteps > 2.1f) { footsteps = 0; game.Sound("step", transform.position); }
                exhaustion += dt * (Sprinting ? .09f : .013f);
            }
        }
        public void TargetBlock()
        {
            HasTarget = RayVoxel(view.position, view.forward, game.Creative ? 6 : 4.6f, out Target, out PlaceTarget);
            outline.enabled = HasTarget;
            if (!HasTarget) return;
            Vector3 p = Target; float a = -.003f, b = 1.003f;
            Vector3[] corners = { new Vector3(a,a,a),new Vector3(b,a,a),new Vector3(b,a,b),new Vector3(a,a,b),new Vector3(a,b,a),new Vector3(b,b,a),new Vector3(b,b,b),new Vector3(a,b,b) };
            int[] path = { 0,1,2,3,0,4,5,1,5,6,2,6,7,3,7,4 };
            outline.positionCount = path.Length;
            for (int i = 0; i < path.Length; i++) outline.SetPosition(i, p + corners[path[i]]);
        }
        public bool RayVoxel(Vector3 origin, Vector3 direction, float reach, out Vector3Int hit, out Vector3Int adjacent)
        {
            hit = adjacent = Vector3Int.FloorToInt(origin); Vector3Int last = hit;
            for (float t = 0; t <= reach; t += .025f)
            {
                var cell = Vector3Int.FloorToInt(origin + direction * t);
                if (cell == last && t > 0) continue;
                var block = game.World.GetBlock(cell);
                string key = Catalog.Block(block).Key;
                if (block != 0 && !Catalog.Block(block).Fluid && key != "nether_portal" && key != "end_portal" && key != "end_gateway")
                { hit = cell; adjacent = last; return true; }
                last = cell;
            }
            return false;
        }
        void MineOrAttack(float dt, bool pressed)
        {
            if (pressed && game.Mobs.ReflectProjectile(view.position, view.forward)) { Swing = 1; return; }
            var item = Held.Empty ? null : Catalog.Item(Held.id);
            float reach = item?.Tool == "spear" || Held.id.EndsWith("_spear") ? 5.8f : 3.3f;
            if (Physics.Raycast(view.position, view.forward, out var hit, reach, ~0, QueryTriggerInteraction.Collide))
            {
                var mob = hit.collider.GetComponentInParent<MobEntity>();
                if (mob != null)
                {
                    if (attackTimer <= 0)
                    {
                        float damage = item?.Damage ?? 1;
                        if (damage < 1) damage = 1;
                        if ((Held.enchant & 1) != 0) damage += 2;
                        if (StrengthEffect > 0) damage += 3;
                        if (!Controller.isGrounded && !Swimming && !Flying && velocity.y < 0) damage *= 1.5f;
                        if ((item?.Tool == "spear" || Held.id.EndsWith("_spear")) && Sprinting) damage *= 1.6f;
                        mob.Damage(damage, transform.position); Swing = 1; attackTimer = .55f; WearTool(); exhaustion += .1f;
                    }
                    return;
                }
            }
            if (!HasTarget) { if (pressed) Swing = 1; return; }
            var def = Catalog.Block(game.World.GetBlock(Target));
            if (def.Hardness < 0 || def.Key == "bedrock" || def.Key == "end_portal_frame" || def.Key == "end_portal_frame_eye")
            { if (!game.Creative) return; }
            if (game.Creative)
            {
                if (useTimer <= 0 || pressed) { BreakTarget(false); useTimer = .15f; }
                return;
            }
            if (miningTarget != Target) { miningTarget = Target; MiningProgress = 0; }
            bool proper = item != null && !string.IsNullOrEmpty(item.Tool) && item.Tool == def.Tool;
            float speed = proper ? 2 + item.Tier * 2 : 1;
            if ((Held.enchant & 4) != 0) speed += 4;
            float seconds = Mathf.Max(.13f, def.Hardness * (proper ? 1.5f : 3f) / speed);
            if (Underwater || !Controller.isGrounded) seconds *= 3;
            MiningProgress += dt / seconds; Swing = Mathf.Max(Swing, .3f + Mathf.Sin(Time.time * 17) * .25f);
            if (MiningProgress >= 1)
            {
                bool drop = def.Tier <= 0 || proper && item.Tier >= def.Tier;
                BreakTarget(drop); MiningProgress = 0; WearTool(); exhaustion += .005f;
            }
        }
        public void BreakTarget(bool drops)
        {
            var def = Catalog.Block(game.World.GetBlock(Target));
            if (def.Id == 0) return;
            if (game.World.SetBlock(Target, 0))
            {
                game.Simulation.Broken(Target, def.Key, drops);
                if (drops)
                {
                    string id = (Held.enchant & 8) != 0 ? def.Key : string.IsNullOrEmpty(def.Drop) ? def.Key : def.Drop;
                    if (def.Key == "gravel" && (Held.enchant & 8) == 0 && UnityEngine.Random.value < .15f) id = "flint";
                    if (Catalog.Item(id) != null) game.Drop(id, id == "redstone" || id == "lapis_lazuli" ? 4 : 1, Target + Vector3.one * .5f);
                    if (def.Key.Contains("ore")) game.AddXP(1);
                }
                Effects.Burst(Target + Vector3.one * .5f, def.Color, 10, 2); game.Sound("break", Target); Swing = 1;
            }
        }
        public void Use()
        {
            string id = Held.Empty ? "" : Held.id;
            var item = Catalog.Item(id);
            bool sneak = Keyboard.current?.leftShiftKey.isPressed ?? false;
            if (Physics.Raycast(view.position, view.forward, out var hit, 5, ~0, QueryTriggerInteraction.Collide))
            {
                var mob = hit.collider.GetComponentInParent<MobEntity>();
                if (mob != null && mob.Interact(id)) { Swing = 1; return; }
            }
            if (HasTarget && !sneak && game.Simulation.Interact(Target, id)) { Swing = 1; return; }
            if (item == null) return;
            if (id == "end_crystal" && HasTarget)
            {
                string support = Catalog.Block(game.World.GetBlock(Target)).Key;
                if (support == "obsidian" || support == "bedrock") { game.Mobs.Spawn("end_crystal", PlaceTarget + new Vector3(.5f,0,.5f)); Consume(); Swing = 1; }
                else game.Notify("Place an End Crystal on obsidian or bedrock");
                return;
            }
            if (id == "glass_bottle")
            {
                for (float t = .3f; t < 5; t += .08f)
                {
                    var p = Vector3Int.FloorToInt(view.position + view.forward * t); string key = Catalog.Block(game.World.GetBlock(p)).Key;
                    if (key == "water") { ReplaceHeld("water_bottle"); Swing = 1; return; }
                    if (game.World.IsSolid(p)) break;
                }
                return;
            }
            if (id == "spyglass") { Camera.fieldOfView = 20; return; }
            if (item.Food > 0 && (Hunger < 20 || game.Creative))
            {
                Hunger = Mathf.Min(20, Hunger + item.Food); Saturation = Mathf.Min(Hunger, Saturation + item.Food * .65f);
                if (id == "golden_apple") { RegenEffect = 20; ResistEffect = 60; }
                Consume(); game.Sound("eat", view.position); Swing = 1; useTimer = .8f; return;
            }
            if (!string.IsNullOrEmpty(item.ArmorSlot) || id == "elytra")
            {
                int slot = id == "elytra" ? 1 : Array.IndexOf(new[] { "helmet", "chestplate", "leggings", "boots" }, item.ArmorSlot);
                if (slot >= 0)
                {
                    var old = Armor[slot]; Armor[slot] = Held.Clone(); Armor[slot].count = 1;
                    if (!game.Creative) { Consume(); Inventory.Add(old); } game.Notify("Equipped " + item.Name); return;
                }
            }
            if (!string.IsNullOrEmpty(item.Mob) || id.EndsWith("_spawn_egg"))
            {
                string mob = !string.IsNullOrEmpty(item.Mob) ? item.Mob : id.Replace("_spawn_egg", "");
                game.Mobs.Spawn(mob, HasTarget ? PlaceTarget + new Vector3(.5f, .02f, .5f) : transform.position + transform.forward * 3);
                Consume(); Swing = 1; return;
            }
            if (id.Contains("potion")) { Drink(id); return; }
            if (id == "ender_pearl")
            {
                if (Physics.Raycast(view.position, view.forward, out var pearlHit, 70))
                {
                    Vector3 p = pearlHit.point + pearlHit.normal * .6f;
                    p = game.World.FindSpawn(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z));
                    game.World.EnsureAround(p, 1); Teleport(p); Damage(5, "an ender pearl"); Consume(); Effects.Burst(p, Color.magenta, 25, 3);
                }
                return;
            }
            if (id == "eye_of_ender")
            {
                Vector3 stronghold = game.World.LocateStructure("stronghold");
                Vector3 direction = (stronghold - transform.position).normalized;
                Effects.Trail(view.position + view.forward, view.position + direction * 18 + Vector3.up * 5, new Color(.3f, 1, .65f), 4);
                game.Notify($"Eye of Ender points towards X {stronghold.x:F0}, Z {stronghold.z:F0}");
                if (!game.Creative && UnityEngine.Random.value < .2f) Consume(); Swing = 1; useTimer = 1; return;
            }
            if (id == "bucket" || id == "water_bucket" || id == "lava_bucket" || id == "milk_bucket")
            {
                if (id == "milk_bucket") { FireTime = SpeedEffect = StrengthEffect = RegenEffect = ResistEffect = 0; ReplaceHeld("bucket"); return; }
                if (id == "bucket")
                {
                    for (float t = .3f; t < 5; t += .08f)
                    {
                        var p = Vector3Int.FloorToInt(view.position + view.forward * t); string key = Catalog.Block(game.World.GetBlock(p)).Key;
                        if (key == "water" || key == "lava") { game.World.SetBlock(p, 0); ReplaceHeld(key + "_bucket"); return; }
                        if (game.World.IsSolid(p)) break;
                    }
                }
                else if (HasTarget)
                {
                    if (id == "water_bucket" && game.World.Dimension == DimensionId.Nether) game.Notify("Water evaporates in the Nether");
                    else { game.World.SetBlock(PlaceTarget, Catalog.B(id == "water_bucket" ? "water" : "lava")); game.Simulation.QueueFluid(PlaceTarget); }
                    ReplaceHeld("bucket"); Swing = 1;
                }
                return;
            }
            if (id == "firework_rocket")
            {
                if (Armor.Any(a => a.id == "elytra")) { Controller.Move(view.forward * 12); velocity.y = 8; Consume(); Effects.Burst(transform.position, Color.white, 16, 4); }
                return;
            }
            if (id == "boat" || id.EndsWith("_boat") || id == "minecart") { game.Simulation.CreateVehicle(id, HasTarget ? PlaceTarget : Vector3Int.FloorToInt(transform.position + transform.forward * 3)); Consume(); return; }
            if (id == "trident") { game.Mobs.Shoot(view.position + view.forward * .7f, view.forward, 9, "trident", true); WearTool(); Swing = 1; return; }
            if (id == "compass") { game.Notify($"World spawn: {game.SpawnPosition.x:F0}, {game.SpawnPosition.z:F0}"); return; }
            if (id == "clock") { game.Notify($"Time: {Mathf.FloorToInt(game.DayTime * 24):00}:{Mathf.FloorToInt(game.DayTime * 1440) % 60:00}"); return; }
            if (item.Block != 0 && HasTarget)
            {
                var def = Catalog.Block(item.Block);
                var bounds = new Bounds(PlaceTarget + Vector3.one * .5f, Vector3.one * .999f);
                if (def.Solid && Controller.bounds.Intersects(bounds)) return;
                var previous = Catalog.Block(game.World.GetBlock(PlaceTarget));
                if (previous.Solid) return;
                if (game.World.SetBlock(PlaceTarget, item.Block))
                {
                    game.Simulation.Placed(PlaceTarget, def.Key);
                    Consume(); game.Sound("place", PlaceTarget); Swing = 1;
                }
            }
        }
        void Drink(string id)
        {
            if (id.Contains("healing")) Health = Mathf.Min(20, Health + 8);
            else if (id.Contains("regeneration")) RegenEffect = 45;
            else if (id.Contains("strength")) StrengthEffect = 180;
            else if (id.Contains("speed") || id.Contains("swiftness")) SpeedEffect = 180;
            else if (id.Contains("fire_resistance")) ResistEffect = 180;
            else if (id.Contains("night_vision")) NightVisionEffect = 180;
            else if (id.Contains("poison")) Damage(4, "poison");
            ReplaceHeld("glass_bottle"); game.Sound("eat", view.position); Swing = 1;
        }
        public void ReplaceHeld(string id)
        {
            if (game.Creative) return;
            Consume(); Inventory.Add(id, 1); RefreshHeld();
        }
        public void Consume(int n = 1)
        {
            if (game.Creative || Held.Empty) return;
            Held.count -= n; if (Held.count <= 0) Held.Clear(); RefreshHeld();
        }
        public void WearTool()
        {
            if (game.Creative || Held.Empty || (Catalog.Item(Held.id)?.Durability ?? 0) <= 0) return;
            if ((Held.enchant & 32) != 0 && UnityEngine.Random.value < .5f) return;
            Held.durability--; if (Held.durability <= 0) { Held.Clear(); game.Sound("break", view.position); RefreshHeld(); }
        }
        public void Damage(float amount, string reason) => Damage(amount, reason, false);
        public void Damage(float amount, string reason, bool continuous)
        {
            if (game.Creative || Health <= 0 || amount <= 0 || !continuous && damageTimer > 0) return;
            if ((reason.Contains("fire") || reason.Contains("lava")) && ResistEffect > 0) return;
            if (Blocking && (reason.Contains("attack") || reason.Contains("arrow") || reason.Contains("mob"))) amount *= .2f;
            if (!reason.Contains("fall") && !reason.Contains("drown") && !reason.Contains("starv") && !reason.Contains("void")) amount *= 1 - Mathf.Min(20, ArmorPoints) * .035f;
            Health = Mathf.Max(0, Health - amount); damageTimer = continuous ? 0 : .45f; DeathReason = reason;
            if (!continuous) { game.Sound("hurt", transform.position); Effects.Burst(view.position + view.forward, new Color(.8f, .2f, .13f), 5, 1); }
            foreach (var a in Armor) if (!a.Empty && a.durability > 0 && --a.durability == 0) a.Clear();
            if (Health <= 0) HandleDeath();
        }
        void HandleDeath()
        {
            if (deadHandled) return; deadHandled = true;
            game.UI.CloseAll(); // Include cursor and crafting-grid items in death drops.
            foreach (var s in Inventory.Slots) if (!s.Empty) { game.Drop(s, transform.position + Vector3.up); s.Clear(); }
            foreach (var s in Armor) if (!s.Empty) { game.Drop(s, transform.position + Vector3.up); s.Clear(); }
            if (!Offhand.Empty) { game.Drop(Offhand, transform.position + Vector3.up); Offhand.Clear(); }
            XP /= 3; Flying = false; game.UI.CloseAll(); RefreshHeld(); game.Save(false);
        }
        void TickVitals(float dt)
        {
            SpeedEffect = Mathf.Max(0, SpeedEffect - dt); StrengthEffect = Mathf.Max(0, StrengthEffect - dt);
            RegenEffect = Mathf.Max(0, RegenEffect - dt); ResistEffect = Mathf.Max(0, ResistEffect - dt); NightVisionEffect = Mathf.Max(0, NightVisionEffect - dt);
            if (game.Creative) { Oxygen = 20; FireTime = 0; return; }
            var head = Catalog.Block(game.World.GetBlock(Vector3Int.FloorToInt(view.position)));
            var feet = Catalog.Block(game.World.GetBlock(Vector3Int.FloorToInt(transform.position + Vector3.up * .2f)));
            Underwater = head.Key == "water";
            if (Underwater) Oxygen = Mathf.Max(0, Oxygen - dt * 1.35f); else Oxygen = Mathf.Min(20, Oxygen + dt * 6);
            if (feet.Key == "water" || head.Key == "water") FireTime = 0;
            if (feet.Key == "lava" || head.Key == "lava" || feet.Key == "fire" || feet.Key == "magma") FireTime = 8;
            else FireTime = Mathf.Max(0, FireTime - dt);
            while (exhaustion >= 4)
            {
                exhaustion -= 4; if (Saturation > 0) Saturation = Mathf.Max(0, Saturation - 1); else Hunger = Mathf.Max(0, Hunger - 1);
            }
            vitalTimer += dt;
            if (vitalTimer >= 1)
            {
                vitalTimer = 0;
                if (Oxygen <= 0) Damage(2, "drowning");
                if (FireTime > 0) Damage(feet.Key == "lava" ? 4 : 1, "fire / lava");
                if (game.Difficulty == 0) { Hunger = Mathf.Min(20, Hunger + 1); Health = Mathf.Min(20, Health + 1); }
                if ((Hunger >= 18 && Health < 20) || RegenEffect > 0) { Health = Mathf.Min(20, Health + (RegenEffect > 0 ? 1 : .35f)); exhaustion += .5f; }
                if (Hunger <= 0 && Health > (game.Difficulty == 1 ? 10 : game.Difficulty == 2 ? 1 : 0)) Damage(1, "starvation");
            }
        }
        public void RefreshHeld()
        {
            string id = Held.Empty ? "" : Held.id;
            if (id == shownItem && heldObject != null) return;
            if (heldObject != null) Destroy(heldObject);
            shownItem = id; equip = .7f;
            if (hand == null) return;
            hand.localScale = Vector3.one * ((Catalog.Item(id)?.Block ?? 0) != 0 ? .32f : .48f);
            if (string.IsNullOrEmpty(id))
            {
                heldObject = new GameObject("Original Player Arm"); heldObject.transform.SetParent(hand,false);
                WorldSimulation.AddPart(heldObject.transform,"Skin",new Vector3(0,0,0),new Vector3(.32f,.66f,.3f),VisualAssets.PixelMaterial("player_skin",new Color(.69f,.47f,.32f)));
                WorldSimulation.AddPart(heldObject.transform,"Sleeve",new Vector3(0,-.43f,0),new Vector3(.35f,.3f,.33f),VisualAssets.PixelMaterial("player_sleeve",new Color(.22f,.48f,.61f)));
            }
            else heldObject = VisualAssets.CreateHeld(id, hand);
            foreach (var c in heldObject.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in heldObject.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void AnimateHand(float dt)
        {
            RefreshHeld(); if (hand == null) return;
            float swing = Mathf.Sin(Swing * Mathf.PI);
            hand.localPosition = new Vector3(.46f + Mathf.Sin(bob) * .016f - swing * .15f, -.35f - equip * .35f + Mathf.Cos(bob * 2) * .013f + swing * .07f, .84f - swing * .17f - bowCharge * .08f);
            hand.localRotation = Quaternion.Euler(14 - swing * 60, -26 + swing * 35, -12 + swing * 20 + (Blocking ? 45 : 0));
        }
    }
}
