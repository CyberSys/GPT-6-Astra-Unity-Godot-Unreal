using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    /// <summary>One scheduler for all entity AI, procedural animation, projectiles and small voxel particles.</summary>
    public sealed class MobSystem : MonoBehaviour
    {
        public Game Game {get;private set;}
        public List<MobDef> Definitions {get;private set;}
        public List<MobEntity> Entities {get;private set;}=new List<MobEntity>();
        public MobEntity Mounted {get;private set;}
        public bool DragonWasDefeated;
        public bool IsDay => Game.DayTime>.05f&&Game.DayTime<.55f;
        public int ProjectileCount => projectiles.Count;
        readonly Dictionary<string,MobDef> registry=new Dictionary<string,MobDef>();
        readonly List<Projectile> projectiles=new List<Projectile>();
        readonly List<Bit> bits=new List<Bit>();
        readonly List<MobSave> stored=new List<MobSave>();
        readonly HashSet<int> visited=new HashSet<int>();
        readonly RaycastHit[] hits=new RaycastHit[20];
        DimensionId dimension;
        float spawnTimer=2,structureTimer=4;
        bool populated,villageSpawned,fortressSpawned,citySpawned,clearedForTravel;
        sealed class Projectile
        {
            public Transform t;public Vector3 velocity;public float damage,life;public bool player;public string kind;public MobEntity owner;
        }
        sealed class Bit {public Transform t;public Vector3 velocity;public float life,max;}

        public void Initialize(Game game)
        {
            Game=game;Definitions=MobDefinitions.Create();registry.Clear();foreach(var d in Definitions)registry[d.Key]=d;
            dimension=Game.World.Dimension;populated=false;stored.Clear();visited.Clear();
        }
        public MobEntity Spawn(string key,Vector3 position)
        {
            if(string.IsNullOrEmpty(key))return null;
            if(key.EndsWith("_spawn_egg"))key=key.Substring(0,key.Length-10);
            if(!registry.TryGetValue(key,out var def))return null;
            if(Entities.Count>=120){Game.Notify("Mob limit reached (120). Move away or remove some mobs.");return null;}
            if(def.Boss)
            {
                int livingBosses=0;
                foreach(var entity in Entities)if(entity&&!entity.Dead&&entity.Def.Boss)livingBosses++;
                if(livingBosses>=4){Game.Notify("Boss limit reached (4). Defeat or clear a boss before spawning another.");return null;}
            }
            var go=new GameObject(def.Name);go.transform.SetParent(transform,false);
            var mob=go.AddComponent<MobEntity>();mob.Initialize(this,def,position);Entities.Add(mob);
            if(def.Key=="ender_dragon")
            {
                mob.Anchor=Game.World.Dimension==DimensionId.End?new Vector3(0,57,0):position;
                mob.transform.position=mob.Anchor+new Vector3(24,22,0);
                Game.Notify("Ender Dragon summoned. Destroy End Crystals to stop healing.");
            }
            if(def.Key=="wither")Game.Notify("The Wither is charging...");
            return mob;
        }
        public void Tick(float dt)
        {
            if(Game==null||!Game.World||!Game.Player)return;dt=Mathf.Min(dt,.06f);
            if(Game.World.Dimension!=dimension)
            {
                if(!clearedForTravel)StoreCurrent();ClearObjects();dimension=Game.World.Dimension;populated=false;villageSpawned=false;fortressSpawned=false;citySpawned=false;
                RestoreCurrent();clearedForTravel=false;
            }
            if(!populated){populated=true;if(!visited.Contains((int)dimension)){Populate();visited.Add((int)dimension);}}
            for(int i=Entities.Count-1;i>=0;i--)
            {
                var mob=Entities[i];if(!mob){Entities.RemoveAt(i);continue;}
                bool expired=!mob.Tick(dt);
                bool far=mob.Natural&&!mob.Def.Boss&&mob.Def.Rig!="crystal"&&!mob.Tamed&&(mob.transform.position-Game.Player.transform.position).sqrMagnitude>220*220;
                if(expired||far){if(Mounted==mob)Dismount();Entities.RemoveAt(i);Destroy(mob.gameObject);}
            }
            TickProjectiles(dt);TickBits(dt);
            spawnTimer-=dt;if(spawnTimer<=0){spawnTimer=6;NaturalSpawn();}
            structureTimer-=dt;if(structureTimer<=0){structureTimer=8;StructureSpawns();}
        }
        public void Clear(bool preserve=true)
        {
            if(preserve)StoreCurrent();else stored.RemoveAll(s=>s.dimension==(int)dimension);
            ClearObjects();populated=false;clearedForTravel=preserve;
        }
        void ClearObjects()
        {
            Mounted=null;
            foreach(var mob in Entities)if(mob)Destroy(mob.gameObject);Entities.Clear();
            foreach(var p in projectiles)if(p.t)Destroy(p.t.gameObject);projectiles.Clear();
            foreach(var bit in bits)if(bit.t)Destroy(bit.t.gameObject);bits.Clear();
        }
        public void Mount(MobEntity mob)
        {
            Mounted=mob;Game.Notify("Riding "+mob.Def.Name+" · WASD move · Space jump / rise · Ctrl descend · Shift dismount");
        }
        public void Dismount()
        {
            if(!Mounted)return;Vector3 p=Mounted.transform.position+Mounted.transform.right*(Mounted.Def.Width+1);Mounted=null;
            Game.Player.Teleport(Game.World.FindSpawn(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z)));Game.Notify("Dismounted.");
        }
        public void DamageInRadius(Vector3 p,float radius,float damage)
        {
            // Snapshot count because a death may trigger a crystal explosion recursively.
            for(int i=Entities.Count-1;i>=0;i--)
            {
                MobEntity mob=Entities[i];if(!mob||mob.Dead)continue;
                float d=Vector3.Distance(p,mob.transform.position+Vector3.up*mob.Def.Height*.5f);
                if(d<radius)mob.Damage(damage*(1-d/radius),p);
            }
        }
        internal MobEntity FindEnemy(MobEntity source,float radius)
        {
            MobEntity best=null;float sq=radius*radius;
            foreach(var mob in Entities)
            {
                if(!mob||mob==source||mob.Dead||!mob.Def.Hostile||mob.Def.Key=="creeper"||mob.Def.Key=="enderman"||mob.Def.Boss)continue;
                float d=(mob.transform.position-source.transform.position).sqrMagnitude;if(d<sq){sq=d;best=mob;}
            }
            return best;
        }
        internal MobEntity NearestCrystal(Vector3 p,float radius)
        {
            MobEntity best=null;float sq=radius*radius;
            foreach(var mob in Entities)if(mob&&!mob.Dead&&mob.Def.Rig=="crystal"){float d=(p-mob.transform.position).sqrMagnitude;if(d<sq){sq=d;best=mob;}}
            return best;
        }

        void Populate()
        {
            Vector3 player=Game.Player.transform.position;
            if(dimension==DimensionId.End)
            {
                if(!DragonWasDefeated)
                {
                    foreach(Vector3 crystal in VoxelWorld.EndCrystalPositions())Spawn("end_crystal",crystal);
                    Spawn("ender_dragon",new Vector3(0,57,0));
                }
                for(int i=0;i<8;i++)SpawnNatural("enderman",Around(player,14+i*3,i*.8f));
            }
            else if(dimension==DimensionId.Nether)
            {
                string[] types={"piglin","hoglin","zombified_piglin","magma_cube","ghast","blaze","strider"};
                for(int i=0;i<types.Length;i++)SpawnNatural(types[i],Around(player,15+i*2,i*.9f));
            }
            else
            {
                string[] types={"pig","cow","sheep","chicken","pig","cow","sheep","horse"};
                for(int i=0;i<types.Length;i++)SpawnNatural(types[i],Around(player,9+i*1.4f,i*.83f));
                StructureSpawns();
            }
        }
        Vector3 Around(Vector3 p,float radius,float a)
        {
            int x=Mathf.RoundToInt(p.x+Mathf.Cos(a)*radius),z=Mathf.RoundToInt(p.z+Mathf.Sin(a)*radius);
            return Game.World.FindSpawn(x,z);
        }
        void SpawnNatural(string key,Vector3 p)
        {
            var mob=Spawn(key,p);if(mob){mob.Natural=true;if(mob.Def.Flying)mob.transform.position+=Vector3.up*2;}
        }
        void NaturalSpawn()
        {
            int count=0,hostiles=0;foreach(var m in Entities)if(m&&!m.Dead){count++;if(m.Def.Hostile)hostiles++;}
            if(count>=36)return;
            Vector3 player=Game.Player.transform.position;
            float a=UnityEngine.Random.value*Mathf.PI*2;Vector3 position=Around(player,UnityEngine.Random.Range(23f,48f),a);
            string biome=(Game.World.BiomeAt((int)position.x,(int)position.z)??"").ToLowerInvariant();
            string[] pool;
            if(dimension==DimensionId.End)pool=Vector3.Distance(player,Vector3.zero)>130?new[]{"enderman","shulker"}:new[]{"enderman"};
            else if(dimension==DimensionId.Nether)
            {
                if(biome.Contains("crimson"))pool=new[]{"hoglin","piglin","zombified_piglin"};
                else if(biome.Contains("warped"))pool=new[]{"enderman","strider"};
                else if(biome.Contains("soul"))pool=new[]{"ghast","skeleton","wither_skeleton"};
                else if(biome.Contains("basalt"))pool=new[]{"magma_cube","ghast","strider"};
                else pool=new[]{"piglin","zombified_piglin","ghast","magma_cube","blaze","strider"};
            }
            else if((!IsDay||player.y<30)&&hostiles<16&&Game.Difficulty>0)
            {
                if(biome.Contains("desert"))pool=new[]{"husk","parched","spider","creeper"};
                else if(biome.Contains("pale"))pool=new[]{"creaking","zombie","spider"};
                else if(biome.Contains("snow")||biome.Contains("frozen"))pool=new[]{"stray","zombie","creeper"};
                else if(biome.Contains("swamp"))pool=new[]{"slime","witch","bogged","zombie"};
                else if(player.y<5)pool=new[]{"skeleton","cave_spider","sulfur_cube"};
                else pool=new[]{"zombie","skeleton","creeper","spider","enderman","witch"};
            }
            else
            {
                if(biome.Contains("ocean")||biome.Contains("river"))pool=new[]{"cod","salmon","squid","dolphin"};
                else if(biome.Contains("desert"))pool=new[]{"rabbit","camel"};
                else if(biome.Contains("jungle"))pool=new[]{"panda","parrot","ocelot","chicken"};
                else if(biome.Contains("taiga"))pool=new[]{"wolf","fox","rabbit","sheep"};
                else if(biome.Contains("snow"))pool=new[]{"polar_bear","rabbit","goat"};
                else if(biome.Contains("swamp"))pool=new[]{"frog","slime","pig"};
                else if(biome.Contains("mushroom"))pool=new[]{"mooshroom"};
                else if(biome.Contains("savanna"))pool=new[]{"armadillo","llama","horse","pig"};
                else if(biome.Contains("mountain")||biome.Contains("peaks"))pool=new[]{"goat","llama"};
                else if(biome.Contains("forest"))pool=new[]{"wolf","fox","bee","pig","cow"};
                else pool=new[]{"pig","cow","sheep","chicken","horse","rabbit"};
            }
            string key=pool[UnityEngine.Random.Range(0,pool.Length)];
            if(registry.TryGetValue(key,out var def)&&def.Aquatic)
            {
                int waterY=Game.World.SurfaceHeight((int)position.x,(int)position.z)+1;
                for(int y=Mathf.Max(65,waterY+8);y>waterY;y--)if(Catalog.Block(Game.World.GetBlock((int)position.x,y,(int)position.z)).Key=="water"){position.y=y-.5f;break;}
                if(Catalog.Block(Game.World.GetBlock(Vector3Int.FloorToInt(position))).Key!="water")return;
            }
            SpawnNatural(key,position);
        }
        void StructureSpawns()
        {
            Vector3 player=Game.Player.transform.position;
            if(dimension==DimensionId.Overworld&&!villageSpawned)
            {
                Vector3 village=Game.World.LocateStructure("village");
                if((village-player).sqrMagnitude<160*160)
                {
                    villageSpawned=true;
                    for(int i=0;i<5;i++)SpawnNatural("villager",Game.World.FindSpawn((int)village.x-5+i*3,(int)village.z+3));
                    SpawnNatural("iron_golem",Game.World.FindSpawn((int)village.x+7,(int)village.z-2));
                    SpawnNatural("cat",Game.World.FindSpawn((int)village.x-3,(int)village.z-4));
                }
            }
            if(dimension==DimensionId.Nether&&!fortressSpawned)
            {
                Vector3 fortress=Game.World.LocateStructure("fortress");
                if((fortress-player).sqrMagnitude<120*120){fortressSpawned=true;for(int i=0;i<4;i++)SpawnNatural(i<2?"blaze":"wither_skeleton",fortress+new Vector3(i*2,2,0));}
            }
            if(dimension==DimensionId.End&&!citySpawned)
            {
                Vector3 city=Game.World.LocateStructure("end_city");
                if((city-player).sqrMagnitude<100*100){citySpawned=true;for(int i=0;i<5;i++)SpawnNatural("shulker",Game.World.FindSpawn((int)city.x+i*3-6,(int)city.z));}
            }
        }

        public void Shoot(Vector3 origin,Vector3 direction,float damage,string kind,bool fromPlayer)
        {Fire(origin,direction,damage,kind,fromPlayer,null);}
        internal void Fire(Vector3 origin,Vector3 direction,float damage,string kind,bool player,MobEntity owner)
        {
            if(projectiles.Count>=96||direction.sqrMagnitude<.01f)return;
            var t=new GameObject(kind+" projectile").transform;t.SetParent(transform,false);t.position=origin;t.rotation=Quaternion.LookRotation(direction);
            Color c=kind=="arrow"||kind=="trident"?new Color(.75f,.69f,.5f):kind=="dragon_breath"||kind=="shulker_bullet"?new Color(.72f,.37f,.85f):kind=="wither_skull"?new Color(.28f,.32f,.36f):kind=="snowball"?Color.white:new Color(1,.57f,.13f);
            Material mat=VisualAssets.PixelMaterial("projectile_"+kind,c);
            if(kind=="arrow"||kind=="trident")
            {
                MobRig.Cuboid("shaft",t,Vector3.zero,new Vector3(.045f,.045f,.7f),mat);
                MobRig.Cuboid("tip",t,new Vector3(0,0,.38f),new Vector3(.1f,.1f,.16f),VisualAssets.PixelMaterial("arrow_iron",new Color(.66f,.71f,.72f)));
                if(kind=="trident")for(int s=-1;s<=1;s+=2)MobRig.Cuboid("prong",t,new Vector3(s*.15f,0,.37f),new Vector3(.05f,.05f,.34f),mat);
                else{MobRig.Cuboid("feather",t,new Vector3(0,0,-.23f),new Vector3(.16f,.03f,.22f),mat);MobRig.Cuboid("feather",t,new Vector3(0,0,-.23f),new Vector3(.03f,.16f,.22f),mat);}
            }
            else
            {
                float size=kind=="fireball"||kind=="dragon_breath"?.42f:kind=="wither_skull"?.36f:.19f;
                MobRig.Cuboid("core",t,Vector3.zero,Vector3.one*size,mat);
                if(kind=="fireball"||kind=="flame")MobRig.Cuboid("flame",t,new Vector3(0,0,-size*.5f),Vector3.one*(size*.7f),VisualAssets.PixelMaterial("flame_gold",new Color(1,.85f,.2f)));
                if(kind=="wither_skull")for(int s=-1;s<=1;s+=2)MobRig.Cuboid("skull eye",t,new Vector3(s*.1f,.06f,.188f),new Vector3(.065f,.065f,.03f),VisualAssets.PixelMaterial("skull_eye",Color.gray));
            }
            float speed=kind=="arrow"?player?32:19:kind=="trident"?25:kind=="shulker_bullet"?5:kind=="sonic"?35:kind=="fireball"?11:17;
            projectiles.Add(new Projectile{t=t,velocity=direction.normalized*speed,damage=damage,life=8,player=player,kind=kind,owner=owner});
        }
        void TickProjectiles(float dt)
        {
            for(int i=projectiles.Count-1;i>=0;i--)
            {
                Projectile p=projectiles[i];p.life-=dt;if(!p.t||p.life<=0){RemoveProjectile(i);continue;}
                if(p.kind=="arrow"||p.kind=="trident"||p.kind=="potion")p.velocity.y-=dt*9;
                if(p.kind=="shulker_bullet"&&!p.player&&!Game.Creative)p.velocity=Vector3.Lerp(p.velocity,(Game.Player.transform.position+Vector3.up-p.t.position).normalized*5,dt*1.6f);
                Vector3 from=p.t.position,step=p.velocity*dt;bool collision=false;Vector3 at=from+step;MobEntity victim=null;bool playerHit=false;
                int count=Physics.RaycastNonAlloc(from,step.normalized,hits,step.magnitude+.08f,~0,QueryTriggerInteraction.Ignore);
                float nearest=float.MaxValue;
                for(int h=0;h<count;h++)
                {
                    var hit=hits[h];MobEntity m=hit.collider.GetComponentInParent<MobEntity>();PlayerController pc=hit.collider.GetComponentInParent<PlayerController>();
                    if(m&&(m==p.owner||m.Dead||!p.player&&p.owner&&m.Def.Key==p.owner.Def.Key))continue;
                    if(pc&&(p.player||Game.Creative))continue;
                    if(hit.distance<nearest){nearest=hit.distance;at=hit.point;victim=m;playerHit=pc;collision=true;}
                }
                if(!collision&&!p.player&&!Game.Creative&&(at-(Game.Player.transform.position+Vector3.up)).sqrMagnitude<.65f){collision=true;playerHit=true;}
                if(!collision&&Game.World.IsSolid(Vector3Int.FloorToInt(at)))collision=true;
                if(collision)
                {
                    if(victim)victim.Damage(p.damage,from-p.velocity.normalized);
                    if(playerHit)
                    {
                        Game.Player.Damage(p.damage,(p.owner?p.owner.Def.Name:p.kind)+" attack");
                        if(p.kind=="shulker_bullet"&&!Game.Player.Blocking)Game.Player.Teleport(Game.Player.transform.position+Vector3.up*2.4f);
                    }
                    if(p.kind=="fireball"||p.kind=="wither_skull")Game.Explode(at,p.kind=="fireball"?2.3f:2,p.damage);
                    else if(p.kind=="dragon_breath")
                    {DamageInRadius(at,3,5);if(!Game.Creative&&(Game.Player.transform.position-at).sqrMagnitude<9)Game.Player.Damage(5,"Dragon breath");Burst(at,new Color(.7f,.3f,.8f),24,2);}
                    else if(p.kind=="wind_charge"&&!Game.Creative&&(Game.Player.transform.position-at).sqrMagnitude<6)Game.Player.Teleport(Game.Player.transform.position+Vector3.up*2);
                    Burst(at,p.kind=="arrow"?new Color(.76f,.72f,.59f):new Color(1,.65f,.25f),4,.5f);RemoveProjectile(i);
                }
                else{p.t.position=at;p.t.rotation=Quaternion.LookRotation(p.velocity.normalized);if(p.kind!="arrow"&&p.kind!="trident"&&UnityEngine.Random.value<dt*15)Burst(at,p.kind=="dragon_breath"?new Color(.7f,.3f,.8f):new Color(.9f,.54f,.25f),1,.2f);}
            }
        }
        void RemoveProjectile(int i){if(projectiles[i].t)Destroy(projectiles[i].t.gameObject);projectiles.RemoveAt(i);}
        public bool ReflectProjectile(Vector3 origin,Vector3 direction,float reach=4)
        {
            foreach(var p in projectiles)
            {
                if(!p.t||p.kind!="fireball"||p.player)continue;
                Vector3 to=p.t.position-origin;if(to.magnitude<=reach&&Vector3.Dot(direction,to.normalized)>.75f)
                {p.player=true;p.owner=null;p.velocity=direction.normalized*24;p.damage=12;Game.Sound("bow",origin);return true;}
            }
            return false;
        }
        public void Burst(Vector3 at,Color color,int count,float power)
        {
            for(int i=0;i<count&&bits.Count<180;i++)
            {
                float size=UnityEngine.Random.Range(.045f,.12f);var go=MobRig.Cuboid("voxel particle",transform,Vector3.zero,Vector3.one*size,VisualAssets.PixelMaterial("particle_"+ColorUtility.ToHtmlStringRGB(color),color));
                go.transform.position=at+UnityEngine.Random.insideUnitSphere*.15f;Vector3 velocity=UnityEngine.Random.insideUnitSphere*power;velocity.y=Mathf.Abs(velocity.y)+power*.4f;
                float life=UnityEngine.Random.Range(.35f,.85f);bits.Add(new Bit {t=go.transform,velocity=velocity,life=life,max=life});
            }
        }
        void TickBits(float dt)
        {
            for(int i=bits.Count-1;i>=0;i--){var b=bits[i];b.life-=dt;if(!b.t||b.life<=0){if(b.t)Destroy(b.t.gameObject);bits.RemoveAt(i);continue;}b.velocity.y-=dt*4;b.t.position+=b.velocity*dt;b.t.Rotate(new Vector3(90,130,50)*dt);}
        }
        public List<MobSave> ExportState()
        {
            if(clearedForTravel)return new List<MobSave>(stored);
            var result=new List<MobSave>();foreach(var saved in stored)if(saved.dimension!=(int)dimension)result.Add(saved);
            foreach(var mob in Entities)if(mob&&!mob.Dead)result.Add(Save(mob));return result;
        }
        MobSave Save(MobEntity mob)
        {
            Vector3 p=mob.transform.position;return new MobSave{key=mob.Def.Key,x=p.x,y=p.y,z=p.z,health=mob.Health,size=mob.Size,age=mob.Age,tamed=mob.Tamed,saddled=mob.Saddled,sheared=mob.Sheared,natural=mob.Natural,absorbed=mob.AbsorbedBlock,dimension=(int)dimension};
        }
        void StoreCurrent()
        {
            stored.RemoveAll(s=>s.dimension==(int)dimension);
            foreach(var mob in Entities)if(mob&&!mob.Dead)stored.Add(Save(mob));
        }
        public void ImportState(List<MobSave> state)
        {
            ClearObjects();stored.Clear();visited.Clear();if(state!=null)foreach(var s in state){stored.Add(s);visited.Add(s.dimension);}
            dimension=Game.World.Dimension;RestoreCurrent();populated=false;clearedForTravel=false;
        }
        void RestoreCurrent()
        {
            foreach(var s in stored)
            {
                if(s.dimension!=(int)dimension)continue;
                if(DragonWasDefeated&&(s.key=="ender_dragon"||s.key=="end_crystal"))continue;
                var mob=Spawn(s.key,new Vector3(s.x,s.y,s.z));if(!mob)continue;
                mob.transform.position=new Vector3(s.x,s.y,s.z);mob.Health=Mathf.Max(1,s.health);mob.SetSize(s.size>0?s.size:1);mob.Age=s.age;mob.Tamed=s.tamed;mob.Saddled=s.saddled;mob.Sheared=s.sheared;mob.Natural=s.natural;mob.AbsorbedBlock=s.absorbed??"";mob.ShowAbsorbed();
            }
            if(Entities.Count>0)visited.Add((int)dimension);
        }
    }
}
