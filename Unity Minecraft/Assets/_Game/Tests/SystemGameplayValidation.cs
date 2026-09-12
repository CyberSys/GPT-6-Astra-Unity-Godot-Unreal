using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Astra
{
    /// <summary>Isolated real fluid/TNT system regression checks. Original edits and player state are restored.</summary>
    public static class SystemGameplayValidation
    {
        public static IEnumerator Run(Game g, Action<bool, string> check)
        {
            if (g.World.Dimension != DimensionId.Overworld) { check(false,"System validation requires current Overworld; no dimension travel attempted"); yield break; }
            if (g.Simulation.PrimedTNTCount != 0) { check(false,"System validation requires no pre-existing primed TNT"); yield break; }
            var originalEdits = g.World.ExportEdits();
            var originalContainers = g.Containers.Select(c => JsonUtility.FromJson<ContainerState>(JsonUtility.ToJson(c))).ToList();
            var originalDrops = new HashSet<WorldDrop>(g.Drops);
            var originalPosition = g.Player.transform.position; float yaw = g.Player.Yaw, pitch = g.Player.Pitch, health = g.Player.Health, hunger = g.Player.Hunger;
            bool creative = g.Creative, enabled = g.enabled, flying = g.Player.Flying; int selected = g.Player.Selected;
            var originalInventory = g.Player.Inventory.Slots.Select(s => s.Clone()).ToArray();
            var oldTarget = g.Player.Target; bool oldHasTarget = g.Player.HasTarget;
            MobEntity victim = null;
            Vector3Int arena = new Vector3Int(Mathf.FloorToInt(originalPosition.x) + 24, 132, Mathf.FloorToInt(originalPosition.z) + 24);
            string output = Game.Argument("-astraOutputPath") ?? Path.Combine(Application.persistentDataPath,"Validation"); Directory.CreateDirectory(output);
            g.enabled = false; g.Creative = true; g.Player.Flying = true;
            try
            {
                // Bedrock basin isolates flow and blast, with a destructible stone floor in its center.
                for (int y = -3; y <= 7; y++) for (int z = -8; z <= 8; z++) for (int x = -8; x <= 8; x++)
                {
                    var p = arena + new Vector3Int(x,y,z); ushort id = y == -3 || Mathf.Abs(x) == 8 || Mathf.Abs(z) == 8 ? Catalog.B("bedrock") : y <= -1 ? Catalog.B("stone") : (ushort)0;
                    g.World.SetBlock(p,id);
                }
                var water = arena + new Vector3Int(-5,0,3); g.World.SetBlock(water,Catalog.B("water")); g.Simulation.QueueFluid(water); g.Simulation.Tick(.25f);
                check(g.World.GetBlock(water+Vector3Int.right)==Catalog.B("water"),"Water source spreads into adjacent supported empty cells");
                var lava = water + new Vector3Int(2,0,0); g.World.SetBlock(lava,Catalog.B("lava")); g.Simulation.QueueFluid(water+Vector3Int.right); g.Simulation.Tick(.25f);
                check(g.World.GetBlock(lava)==Catalog.B("obsidian"),"Flowing water contacting lava creates obsidian");
                // Drain the bounded queue before clearing fluid cells, so no stale fluid writes follow cleanup.
                for (int i=0;i<24;i++)g.Simulation.Tick(.25f);
                for (int y=0;y<=6;y++)for(int z=-7;z<=7;z++)for(int x=-7;x<=7;x++)g.World.SetBlock(arena+new Vector3Int(x,y,z),0);
                var mined = arena + new Vector3Int(-4,0,-3); g.World.SetBlock(mined,Catalog.B("tnt"));
                int beforeDrops=g.Drops.Where(d=>d.Stack.id=="tnt").Sum(d=>d.Stack.count);
                g.Player.Target=mined; g.Player.HasTarget=true; g.Player.BreakTarget(true);
                check(g.World.GetBlock(mined)==0 && g.Simulation.PrimedTNTCount==0,"Ordinary mined TNT breaks without priming or exploding");
                check(g.Drops.Where(d=>d.Stack.id=="tnt").Sum(d=>d.Stack.count)>beforeDrops,"Ordinary mined TNT returns a recoverable TNT item");
                g.Simulation.Tick(4.2f);
                check(g.Simulation.PrimedTNTCount==0 && g.World.GetBlock(mined+Vector3Int.down)==Catalog.B("stone"),"Mined TNT has no delayed explosion and leaves its floor intact");
                var primary = arena; var chained = arena + new Vector3Int(2,0,0);
                g.World.SetBlock(primary,Catalog.B("tnt"));g.World.SetBlock(chained,Catalog.B("tnt"));
                var damageMarker=arena+new Vector3Int(0,-1,0);
                victim=g.Mobs.Spawn("iron_golem",arena+new Vector3(0,0,2.5f));float mobHealth=victim.Health;
                Vector3 cameraFeet=arena+new Vector3(6.5f,3,-6.5f);g.Player.Teleport(cameraFeet);
                Vector3 direction=arena+new Vector3(.5f,.3f,.5f)-g.Player.Camera.transform.position;
                g.Player.SetLook(Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,-Mathf.Asin(direction.normalized.y)*Mathf.Rad2Deg);
                g.World.EnsureAround(cameraFeet,1); for(int i=0;i<8;i++)g.World.Tick(cameraFeet);
                bool ignited=g.Simulation.Interact(primary,"flint_and_steel");
                check(ignited&&g.World.GetBlock(primary)==0&&g.Simulation.PrimedTNTCount==1,"Flint and steel creates a visible primed TNT fuse entity");
                g.Simulation.Tick(.5f);
                check(g.Simulation.PrimedTNTCount==1&&g.World.GetBlock(chained)==Catalog.B("tnt"),"TNT fuse delays terrain destruction");
                g.World.EnsureAround(cameraFeet,1);
                yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(output,"12-tnt-fuse.png"));yield return new WaitForSeconds(.2f);
                g.Simulation.Tick(3.6f);
                check(g.World.GetBlock(damageMarker)==0,"Primed TNT detonates and destroys blast-susceptible voxel terrain");
                check(victim!=null&&victim.Health<mobHealth,"TNT explosion damages a nearby living mob");
                check(g.World.GetBlock(chained)==0&&g.Simulation.PrimedTNTCount>=1,"TNT blast primes adjacent TNT with a shorter chain fuse");
                for(int i=0;i<8;i++)g.World.Tick(cameraFeet);g.World.EnsureAround(cameraFeet,1);
                yield return new WaitForSeconds(.06f);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(output,"13-tnt-explosion.png"));yield return new WaitForSeconds(.2f);
                g.Simulation.Tick(1.5f);
                check(g.Simulation.PrimedTNTCount==0,"Chain TNT detonates and all primed fuse entities finish");
                check(Mathf.Approximately(g.Player.Health,health),"Creative player remains unharmed during TNT validation");
            }
            finally
            {
                if(victim!=null){g.Mobs.Entities.Remove(victim);UnityEngine.Object.Destroy(victim.gameObject);}
                // Finish any owned fuses before restoring edits, even if a check/screenshot raised an exception.
                if(g.Simulation.PrimedTNTCount>0){for(int i=0;i<4&&g.Simulation.PrimedTNTCount>0;i++)g.Simulation.Tick(5);}
                foreach(var drop in g.Drops.Where(d=>!originalDrops.Contains(d)).ToArray()){if(drop.Object!=null)UnityEngine.Object.Destroy(drop.Object);g.Drops.Remove(drop);}
                g.World.ImportEdits(originalEdits);g.Containers=originalContainers;
                g.Creative=creative;g.Player.Flying=flying;g.Player.Health=health;g.Player.Hunger=hunger;g.Player.Inventory.Slots=originalInventory;g.Player.Selected=selected;
                g.Player.Target=oldTarget;g.Player.HasTarget=oldHasTarget;g.World.EnsureAround(originalPosition,1);g.Player.Teleport(originalPosition);g.Player.SetLook(yaw,pitch);g.Player.RefreshHeld();g.enabled=enabled;
            }
            check(g.World.ExportEdits().Count==originalEdits.Count,"System validation restores prior dimension edit set and player state");
            yield return null;
        }
    }
}
