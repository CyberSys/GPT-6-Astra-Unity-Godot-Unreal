using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;

namespace Astra
{
    /// <summary>Actual mob gameplay checks. Uses bounded fixed simulation steps and restores the test fixture.</summary>
    public static class MobGameplayValidation
    {
        public static IEnumerator Run(Game g,Action<bool,string> check)
        {
            if(g==null||g.Mobs==null||g.Player==null){check(false,"Mob gameplay fixture has a running game");yield break;}
            bool wasCreative=g.Creative,wasFlying=g.Player.Flying;
            float health=g.Player.Health,hunger=g.Player.Hunger,saturation=g.Player.Saturation;
            float yaw=g.Player.Yaw,pitch=g.Player.Pitch;
            int xp=g.Player.XP;
            Vector3 playerPosition=g.Player.transform.position;
            Inventory originalInventory=g.Player.Inventory;
            var originalEntities=new HashSet<MobEntity>(g.Mobs.Entities);
            var originalDrops=new HashSet<WorldDrop>(g.Drops);
            var originalContainers=new HashSet<ContainerState>(g.Containers);
            var blocks=new Dictionary<Vector3Int,ushort>();
            Vector3Int floor=new Vector3Int(Mathf.FloorToInt(playerPosition.x)+16,Mathf.Clamp(Mathf.FloorToInt(playerPosition.y)+14,4,VoxelWorld.MaxY-24),Mathf.FloorToInt(playerPosition.z)+8);
            Action<Vector3Int,ushort> write=(p,id)=>{if(!blocks.ContainsKey(p))blocks.Add(p,g.World.GetBlock(p));g.World.SetBlock(p,id);};
            MobEntity wither=null,dragon=null,crystal=null;
            try
            {
                g.Creative=true;g.Player.Flying=true;g.Player.Inventory=new Inventory();g.Player.Health=20;g.UI.CloseAll();
                g.World.EnsureAround(floor,1);
                // The arena is above the local terrain. Save every modified cell before building it.
                for(int x=-4;x<=4;x++)for(int z=-3;z<=3;z++)
                {
                    write(floor+new Vector3Int(x,0,z),Catalog.B("stone"));
                    for(int y=1;y<=4;y++)write(floor+new Vector3Int(x,y,z),0);
                }
                Vector3 center=(Vector3)floor+new Vector3(.5f,1.03f,.5f);
                g.Player.Teleport(center+new Vector3(0,4,5));
                var sheep=g.Mobs.Spawn("sheep",center+Vector3.left*3);
                int wool=g.Drops.Where(d=>d.Stack.id=="white_wool").Sum(d=>d.Stack.count);
                bool sheared=sheep!=null&&sheep.Interact("shears");
                if(sheep!=null)sheep.Tick(.05f);
                check(sheared&&sheep.Sheared&&g.Drops.Where(d=>d.Stack.id=="white_wool").Sum(d=>d.Stack.count)>wool&&sheep.Rig.Wool.All(w=>!w.gameObject.activeSelf),"Sheep shearing removes fleece and drops usable wool");
                var wolf=g.Mobs.Spawn("wolf",center+new Vector3(-3,0,2));
                check(wolf!=null&&wolf.Interact("bone")&&wolf.Tamed,"Bone interaction tames a wolf");
                var cow=g.Mobs.Spawn("cow",center+new Vector3(3,0,2));
                check(cow!=null&&cow.Interact("bucket")&&g.Player.Inventory.Count("milk_bucket")==1,"Cow interaction produces a milk bucket");
                var pigA=g.Mobs.Spawn("pig",center+new Vector3(-1,0,2));
                var pigB=g.Mobs.Spawn("pig",center+new Vector3(1,0,2));
                bool fed=pigA!=null&&pigB!=null&&pigA.Interact("carrot")&&pigB.Interact("carrot");
                if(fed)pigA.Tick(.05f);
                check(fed&&g.Mobs.Entities.Any(m=>m!=null&&!originalEntities.Contains(m)&&m.Def.Key=="pig"&&m.Age>0&&m.Size<1),"Fed animals breed an articulated baby");
                var sulfur=g.Mobs.Spawn("sulfur_cube",center+new Vector3(3,0,-2));
                bool absorbed=sulfur!=null&&sulfur.Interact("stone")&&sulfur.AbsorbedBlock=="stone";
                bool recovered=absorbed&&sulfur.Interact("shears")&&string.IsNullOrEmpty(sulfur.AbsorbedBlock)&&g.Player.Inventory.Count("stone")==1;
                check(recovered,"Sulfur cube absorbs a real block and shears recover it");
                var horse=g.Mobs.Spawn("horse",center+new Vector3(3,0,0));
                bool mounted=horse!=null&&horse.Interact("saddle")&&horse.Saddled&&g.Mobs.Mounted==horse;
                g.Mobs.Dismount();g.Player.Teleport(center+new Vector3(0,4,5));
                check(mounted&&g.Mobs.Mounted==null,"Saddle interaction mounts and dismounts a horse");

                Vector3Int sourcePosition=floor+new Vector3Int(-2,1,-1),destinationPosition=floor+new Vector3Int(2,1,-1);
                write(sourcePosition,Catalog.B("copper_chest"));write(destinationPosition,Catalog.B("chest"));
                var source=g.Container(sourcePosition,"copper_chest");var destination=g.Container(destinationPosition,"chest");
                source.inventory.Clear();destination.inventory.Clear();source.inventory.Add("iron_ingot",4);
                var golem=g.Mobs.Spawn("copper_golem",center+new Vector3(-2,0,1));Vector3 golemStart=golem?golem.transform.position:Vector3.zero;
                for(int step=0;step<200&&golem&&destination.inventory.Count("iron_ingot")==0;step++)
                {golem.Tick(.05f);if(step%15==0)yield return null;}
                check(golem!=null&&destination.inventory.Count("iron_ingot")>0&&source.inventory.Count("iron_ingot")+destination.inventory.Count("iron_ingot")==4&&(golem.transform.position-golemStart).sqrMagnitude>.1f,"Copper golem walks and sorts copper chest items without duplication");

                // Dragon healing is independent from the main End victory test. The local dragon is removed without a progression callback.
                dragon=g.Mobs.Spawn("ender_dragon",center+Vector3.up*10);
                Vector3 crystalPosition=center+Vector3.up*12;
                Vector3Int explosionCenter=Vector3Int.FloorToInt(crystalPosition+Vector3.up);
                for(int x=-4;x<=4;x++)for(int y=-4;y<=4;y++)for(int z=-4;z<=4;z++)
                {Vector3Int p=explosionCenter+new Vector3Int(x,y,z);if(!blocks.ContainsKey(p))blocks.Add(p,g.World.GetBlock(p));}
                crystal=g.Mobs.Spawn("end_crystal",crystalPosition);
                if(dragon!=null)
                {
                    float full=dragon.Health;dragon.Damage(30,center);float injured=dragon.Health;
                    check(injured<full,"Dragon accepts real combat damage");
                    for(int step=0;step<25;step++)dragon.Tick(.05f);
                    check(crystal!=null&&dragon.Health>injured+.5f,"A nearby End Crystal actually heals the dragon");
                    if(crystal!=null)crystal.Damage(10000,center);
                    float afterCrystal=dragon.Health;
                    for(int step=0;step<25;step++)dragon.Tick(.05f);
                    check(crystal!=null&&crystal.Dead&&Mathf.Abs(dragon.Health-afterCrystal)<.01f,"Destroyed End Crystal stops healing the dragon");
                    // Exercise the existing hurt cooldown instead of bypassing health directly.
                    dragon.Damage(8,center);float firstHit=dragon.Health;dragon.Damage(8,center);
                    check(Mathf.Abs(dragon.Health-firstHit)<.01f,"Mob hurt window rejects duplicate immediate hits");
                    for(int step=0;step<8;step++)dragon.Tick(.05f);
                    dragon.Damage(8,center);check(dragon.Health<firstHit-7,"Damage applies again after mob hurt cooldown");
                }
                else{check(false,"Dragon accepts real combat damage");check(false,"A nearby End Crystal actually heals the dragon");check(false,"Destroyed End Crystal stops healing the dragon");}

                wither=g.Mobs.Spawn("wither",center+new Vector3(-9,5,0));
                if(wither!=null)
                {
                    float full=wither.Health;wither.Damage(30,center);
                    check(Mathf.Abs(wither.Health-full)<.01f,"Wither is protected during its summoning charge");
                    for(int step=0;step<108;step++){wither.Tick(.05f);if(step%15==0)yield return null;}
                    wither.Damage(30,center);float injured=wither.Health;
                    check(injured<full&&wither.State!="Charging","Wither completes charge and accepts combat damage");
                    yield return new WaitForSeconds(.4f);
                    yield return Capture(g,wither.transform.position+Vector3.up*1.85f,wither.transform.forward*7+wither.transform.right*3+Vector3.up*1.8f,"10-wither");
                    for(int step=0;step<8;step++)wither.Tick(.05f);
                    int stars=g.Player.Inventory.Count("nether_star")+g.Drops.Where(d=>d.Stack.id=="nether_star").Sum(d=>d.Stack.count);
                    wither.Damage(10000,center);
                    for(int step=0;step<22&&wither;step++){bool alive=wither.Tick(.05f);if(!alive)break;}
                    int reward=g.Player.Inventory.Count("nether_star")+g.Drops.Where(d=>d.Stack.id=="nether_star").Sum(d=>d.Stack.count);
                    check(wither.Dead&&reward>stars,"Wither death awards a real Nether Star item");
                }
                else{check(false,"Wither is protected during its summoning charge");check(false,"Wither completes charge and accepts combat damage");check(false,"Wither death awards a real Nether Star item");}
                yield return Capture(g,center+new Vector3(0,.65f,.2f),new Vector3(8,5,10),"11-mobs-gallery");
            }
            finally
            {
                if(g.Mobs.Mounted!=null&&!originalEntities.Contains(g.Mobs.Mounted))g.Mobs.Dismount();
                for(int i=g.Mobs.Entities.Count-1;i>=0;i--)
                {
                    MobEntity mob=g.Mobs.Entities[i];if(mob==null||originalEntities.Contains(mob))continue;
                    g.Mobs.Entities.RemoveAt(i);UnityEngine.Object.Destroy(mob.gameObject);
                }
                for(int i=g.Drops.Count-1;i>=0;i--)if(!originalDrops.Contains(g.Drops[i])){UnityEngine.Object.Destroy(g.Drops[i].Object);g.Drops.RemoveAt(i);}
                g.Containers.RemoveAll(c=>!originalContainers.Contains(c));
                foreach(var pair in blocks)if(g.World.GetBlock(pair.Key)!=pair.Value)g.World.SetBlock(pair.Key,pair.Value);
                g.Player.Inventory=originalInventory;g.Creative=wasCreative;g.Player.Flying=wasFlying;g.Player.Health=health;g.Player.Hunger=hunger;g.Player.Saturation=saturation;g.Player.XP=xp;
                g.Player.Teleport(playerPosition);g.Player.SetLook(yaw,pitch);g.Player.RefreshHeld();
            }
        }
        static IEnumerator Capture(Game g,Vector3 focus,Vector3 cameraOffset,string name)
        {
            string output=Game.Argument("-astraOutputPath")??Path.Combine(Application.persistentDataPath,"Validation");
            Directory.CreateDirectory(output);
            Vector3 eye=focus+cameraOffset;
            g.Player.Flying=true;g.Player.Teleport(eye-Vector3.up*1.62f);
            Vector3 direction=(focus-eye).normalized;
            g.Player.SetLook(Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,-Mathf.Asin(direction.y)*Mathf.Rad2Deg);
            g.UI.CloseAll();
            yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));
            yield return new WaitForSeconds(.25f);
        }
    }
}
