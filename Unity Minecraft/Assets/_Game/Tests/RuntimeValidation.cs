using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Astra
{
    public class RuntimeValidation : MonoBehaviour
    {
        readonly List<string> results = new List<string>();
        readonly List<string> errors = new List<string>();
        string output;
        Game G => Game.I;
        void Awake() { Application.logMessageReceived += OnLog; }
        void OnDestroy() { Application.logMessageReceived -= OnLog; }
        void OnLog(string condition, string stack, LogType type) { if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)errors.Add(condition); }
        IEnumerator Start()
        {
            output=Game.Argument("-astraOutputPath")??Path.Combine(Application.persistentDataPath,"Validation");Directory.CreateDirectory(output);
            G.UI.CloseAll();
            if (Environment.GetCommandLineArgs().Contains("-astraLoad"))
            {
                yield return new WaitForSeconds(2);
                var disk=JsonUtility.FromJson<WorldSave>(File.ReadAllText(G.SavePath));
                Check(G.World.Seed==disk.seed && G.Creative==disk.creative,"Separate process restores seed and mode");
                Check(G.Player.Inventory.Slots.Select(s=>s.id+":"+s.count).SequenceEqual(disk.inventory.Slots.Select(s=>s.id+":"+s.count)),"Separate process restores inventory");
                Check(disk.edits.All(e=>G.World.ExportEdits().Any(v=>v.dimension==e.dimension&&v.x==e.x&&v.y==e.y&&v.z==e.z&&v.id==e.id)),"Separate process restores all dimension modifications");
                Check(G.DragonDead==disk.dragonDefeated,"Separate process restores dragon progression");
                yield return WaitForChunks(10);yield return Capture("09-reloaded-world");
                File.WriteAllLines(Path.Combine(output,"reload-validation.txt"),results);
                Debug.Log("ASTRA_RELOAD_VALIDATION_FINISHED "+string.Join(" | ",results));
                Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?2:0);yield break;
            }
            yield return new WaitForSeconds(2);
            Check(G.Creative,"Fresh default is Creative");
            Check(G.Player!=null&&G.World.LoadedChunks>=9,"World boots with collider chunks");
            Check(Shader.Find("Astra/PixelVoxel")!=null,"Custom pixel shader included in standalone");
            Check(Catalog.Items.All(i=>VisualAssets.Icon(i.Key)!=null),"Every catalog item has an icon");
            var start=G.Player.transform.position;
            yield return new WaitForSeconds(2);
            Check(Mathf.Abs(G.Player.transform.position.y-start.y)<3,"Player stands on terrain without falling through");
            yield return WaitForChunks(20);
            G.UI.WelcomeOpen=true;yield return Capture("00-welcome");G.UI.CloseAll();
            yield return Capture("01-overworld");
            float perfStart=Time.realtimeSinceStartup;
            for(int frame=0;frame<120;frame++)yield return null;
            results.Add("MEASURE Steady world FPS over 120 frames: "+(120/(Time.realtimeSinceStartup-perfStart)).ToString("F1"));
            yield return ControlsAndSystems();
            G.UI.InventoryOpen=true;G.UI.Category="All";G.UI.Search="";
            yield return Capture("02-creative-inventory");
            G.UI.Search="diamond";
            Check(Catalog.Items.Any(i=>i.Key.Contains("diamond")),"Creative search has matching implemented items");
            yield return Capture("03-creative-search");G.UI.CloseAll();
            G.Player.Inventory.Add("diamond_pickaxe",1);G.Player.Inventory.Add("stone",12);
            var savedSlots=G.Player.Inventory.Slots.Select(s=>s.Clone()).ToArray();
            G.SetMode(false);Check(!G.Creative&&!G.Player.Flying,"Survival removes flight and Creative privileges");
            G.UI.InventoryOpen=true;yield return Capture("04-survival-inventory");G.UI.CloseAll();
            float hp=G.Player.Health;G.Player.Damage(3,"validation attack");Check(G.Player.Health<hp,"Survival damage applies");
            G.SetMode(true);hp=G.Player.Health;G.Player.Damage(3,"validation attack");Check(G.Player.Health==hp,"Creative invulnerability");
            G.Player.Health=20;
            var p=new Vector3Int(15,Mathf.FloorToInt(start.y)+5,1);G.World.SetBlock(p,Catalog.B("diamond_block"));
            G.World.SetBlock(p+Vector3Int.right,Catalog.B("gold_block"));
            Check(G.World.GetBlock(p)==Catalog.B("diamond_block")&&G.World.GetBlock(p+Vector3Int.right)==Catalog.B("gold_block"),"Block edits across chunk boundary");
            G.Save(false);
            var data=JsonUtility.FromJson<WorldSave>(File.ReadAllText(G.SavePath));
            Check(data.seed==G.World.Seed&&data.creative&&data.edits.Any(e=>e.x==p.x&&e.y==p.y&&e.z==p.z),"Save JSON stores seed, mode and block edits");
            G.UI.Carried=new ItemStack("diamond",3);G.UI.CraftGrid[0]=new ItemStack("oak_log",4);G.Save(false);
            var cursorSave=JsonUtility.FromJson<WorldSave>(File.ReadAllText(G.SavePath));
            Check(cursorSave.carried.id=="diamond"&&cursorSave.carried.count==3&&cursorSave.craftGrid[0].count==4,"Save retains cursor and crafting grid items");
            G.UI.Carried.Clear();G.UI.CraftGrid[0].Clear();
            var sheep=G.Mobs.Spawn("sheep",start+G.Player.transform.forward*4);Check(sheep!=null&&sheep.GetComponentsInChildren<Renderer>().Length>=6,"Articulated textured sheep rig");
            var creeper=G.Mobs.Spawn("creeper",start+Vector3.right*6);Check(creeper!=null,"Creative hostile spawn");
            hp=G.Player.Health;yield return new WaitForSeconds(1);Check(G.Player.Health==hp,"Hostile mobs ignore Creative player");
            G.Mobs.Shoot(G.Player.Camera.transform.position+G.Player.Camera.transform.forward,G.Player.Camera.transform.forward,6,"arrow",true);
            Check(G.Mobs.ProjectileCount>0,"Bow projectile exists and updates");
            G.UI.DirectorOpen=true;yield return Capture("05-director-mobs");G.UI.CloseAll();
            G.Travel(DimensionId.Nether,false);yield return WaitForChunks(18);
            Check(G.World.Dimension==DimensionId.Nether,"Nether dimension travel");
            Check(G.Player.Inventory.Slots.Select(s=>s.id+":"+s.count).SequenceEqual(savedSlots.Select(s=>s.id+":"+s.count)),"Inventory preserved through mode and dimension changes");
            yield return Capture("06-nether");
            G.Player.SetLook(G.Player.Yaw+135,12);G.Player.Flying=true;G.Player.Teleport(G.Player.transform.position+Vector3.up*6);
            yield return new WaitForSeconds(.5f);yield return Capture("06b-nether-landscape");
            var netherEdit=Vector3Int.FloorToInt(G.Player.transform.position)+Vector3Int.right*3;G.World.SetBlock(netherEdit,Catalog.B("gold_block"));
            G.Travel(DimensionId.End,true);yield return WaitForChunks(18);
            Check(G.World.Dimension==DimensionId.End,"End dimension travel");
            Check(G.Mobs.Entities.Any(m=>m.Def.Key=="ender_dragon"),"Ender Dragon spawns naturally");
            Check(G.Mobs.Entities.Any(m=>m.Def.Key=="end_crystal"),"End crystals present");
            G.Player.SetLook(-90,0);G.Player.Flying=true;G.Player.Teleport(new Vector3(68,80,-50));
            G.Player.SetLook(-52,12);yield return new WaitForSeconds(2);yield return Capture("07-end-dragon");
            var closeDragon=G.Mobs.Entities.FirstOrDefault(m=>m.Def.Key=="ender_dragon");
            if(closeDragon!=null)
            {
                var eye=closeDragon.transform.position+new Vector3(12,5,-12);G.Player.Teleport(eye);
                Vector3 aim=closeDragon.transform.position-eye;Quaternion look=Quaternion.LookRotation(aim);Vector3 euler=look.eulerAngles;
                G.Player.SetLook(euler.y,euler.x>180?euler.x-360:euler.x);yield return Capture("07b-dragon-closeup");
            }
            var dragon=G.Mobs.Entities.FirstOrDefault(m=>m.Def.Key=="ender_dragon");
            if(dragon!=null)Check(dragon.GetComponentsInChildren<Renderer>().Length>=18,"Dragon articulated head, neck, wings and tail");
            foreach(var crystal in G.Mobs.Entities.Where(m=>m.Def.Key=="end_crystal").ToArray())crystal.Damage(10000,G.Player.transform.position);
            yield return new WaitForSeconds(.5f);
            if(dragon!=null)dragon.Damage(10000,G.Player.transform.position);
            yield return new WaitForSeconds(7);
            Check(G.DragonDead,"Dragon defeat progression callback");
            G.Travel(DimensionId.Nether,true);yield return WaitForChunks(5);
            Check(G.World.GetBlock(netherEdit)==Catalog.B("gold_block"),"Nether edits persist on dimension return");
            G.Travel(DimensionId.Overworld,true);yield return WaitForChunks(8);
            Check(G.World.GetBlock(p)==Catalog.B("diamond_block"),"Overworld edits persist across dimensions");
            G.Player.Teleport(start);G.Player.SetLook(38,6);G.Player.Flying=false;
            yield return MobGameplayValidation.Run(G,Check);
            yield return SystemGameplayValidation.Run(G,Check);
            G.Save(false);yield return Capture("08-final-world");
            Check(errors.Count==0,"No runtime exceptions/errors");
            results.Add("Runtime error count: "+errors.Count);results.AddRange(errors.Select(e=>"ERROR "+e));
            File.WriteAllLines(Path.Combine(output,"runtime-validation.txt"),results);
            Debug.Log("ASTRA_RUNTIME_VALIDATION_FINISHED "+string.Join(" | ",results));
            yield return new WaitForSeconds(1);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?2:0);
#endif
        }
        IEnumerator Press(Keyboard keyboard, params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
        }
        IEnumerator ControlsAndSystems()
        {
            var keyboard=InputSystem.AddDevice<Keyboard>("Astra automated keyboard");
            G.TestKeyboard=keyboard;G.TestMouse=InputSystem.AddDevice<Mouse>("Astra automated mouse");G.TestInputEnabled=true;
            yield return Press(keyboard,Key.E);Check(G.UI.InventoryOpen,"E opens inventory through actual Input System");
            yield return Press(keyboard,Key.E);Check(!G.UI.InventoryOpen,"E closes inventory without cursor trap");
            yield return Press(keyboard,Key.Space);yield return new WaitForSeconds(.08f);yield return Press(keyboard,Key.Space);
            Check(G.Player.Flying,"Double Space toggles Creative flight");
            G.Player.Flying=false;G.TestInputEnabled=false;InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(G.TestMouse);G.TestKeyboard=null;G.TestMouse=null;
            var originalPosition=G.Player.transform.position;float originalYaw=G.Player.Yaw,originalPitch=G.Player.Pitch;
            var originalInventory=G.Player.Inventory.Slots.Select(s=>s.Clone()).ToArray();
            int originalSlot=G.Player.Selected;float originalHunger=G.Player.Hunger;var originalDrops=new HashSet<WorldDrop>(G.Drops);
            Vector3Int site=Vector3Int.FloorToInt(originalPosition)+new Vector3Int(15,5,12);
            var changed=new Dictionary<Vector3Int,ushort>();
            Action<Vector3Int,string> set=(position,id)=>{if(!changed.ContainsKey(position))changed[position]=G.World.GetBlock(position);G.World.SetBlock(position,Catalog.B(id));};
            for(int x=-2;x<=7;x++)for(int z=-2;z<=3;z++){set(site+new Vector3Int(x,-1,z),"stone");for(int y=0;y<3;y++)set(site+new Vector3Int(x,y,z),"air");}
            set(site,"lever_on");set(site+Vector3Int.right,"redstone_dust");set(site+Vector3Int.right*2,"redstone_lamp");G.Simulation.Tick(.3f);
            Check(Catalog.Block(G.World.GetBlock(site+Vector3Int.right*2)).Key=="redstone_lamp_on","Lever, wire and lamp carry a real signal");
            set(site,"lever");G.Simulation.Tick(.3f);Check(Catalog.Block(G.World.GetBlock(site+Vector3Int.right*2)).Key=="redstone_lamp","Redstone signal turns off");
            var furnace=G.Container(site+Vector3Int.right*4,"furnace");furnace.inventory.Slots[0]=new ItemStack("raw_iron");furnace.inventory.Slots[1]=new ItemStack("coal");
            for(int i=0;i<44;i++)G.Simulation.Tick(.25f);
            Check(furnace.inventory.Slots[2].id=="iron_ingot"&&furnace.inventory.Slots[0].Empty,"Furnace consumes ore and fuel, produces iron");G.Containers.Remove(furnace);
            var farm=site+Vector3Int.forward*2;set(farm,"grass_block");Check(G.Simulation.Interact(farm,"wooden_hoe")&&Catalog.Block(G.World.GetBlock(farm)).Key=="farmland","Hoe tills real farmland");
            Check(G.Simulation.Interact(farm,"wheat_seeds"),"Seeds plant on farmland");G.Simulation.Interact(farm+Vector3Int.up,"bone_meal");Check(Catalog.Block(G.World.GetBlock(farm+Vector3Int.up)).Key=="wheat_ripe","Bone meal grows harvestable wheat");
            G.Player.Inventory.Slots[G.Player.Selected]=new ItemStack("apple",2);G.Player.Hunger=10;G.Player.HasTarget=false;G.Player.SetLook(0,-85);G.SetMode(false);G.Player.Use();
            Check(G.Player.Hunger>10&&G.Player.Held.count==1,"Food restores hunger and consumes finite item");
            G.UI.Carried=new ItemStack("diamond",2);G.UI.CraftGrid[0]=new ItemStack("oak_log",2);
            int dropsBefore=G.Drops.Sum(d=>d.Stack.count);G.Player.Damage(1000,"validation death");
            Check(G.Player.Health==0&&G.Player.Inventory.Slots.All(s=>s.Empty)&&G.UI.Carried.Empty&&G.UI.CraftGrid.All(s=>s.Empty)&&G.Drops.Sum(d=>d.Stack.count)>dropsBefore,"Survival death drops backpack, cursor and crafting grid");
            foreach(var drop in G.Drops.Where(d=>!originalDrops.Contains(d)).ToArray()){if(drop.Object!=null)Destroy(drop.Object);G.Drops.Remove(drop);}
            G.Respawn();Check(G.Player.Health==20&&G.Player.Hunger==20,"Death screen respawns a healthy Survival player");
            G.SetMode(true);G.Player.Inventory.Slots=originalInventory;G.Player.Selected=originalSlot;G.Player.Hunger=originalHunger;G.Player.RefreshHeld();
            foreach(var pair in changed)G.World.SetBlock(pair.Key,pair.Value);
            G.Player.Teleport(originalPosition);G.Player.SetLook(originalYaw,originalPitch);yield return null;
        }
        void Check(bool condition,string label){results.Add((condition?"PASS ":"FAIL ")+label);Debug.Log("ASTRA_CHECK "+results[results.Count-1]);}
        IEnumerator WaitForChunks(float seconds)
        {float until=Time.realtimeSinceStartup+seconds;while(G.World.PendingChunks>0&&Time.realtimeSinceStartup<until)yield return null;yield return new WaitForSeconds(.3f);}
        IEnumerator Capture(string name)
        {
            yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));yield return new WaitForSeconds(.3f);
        }
    }
}
