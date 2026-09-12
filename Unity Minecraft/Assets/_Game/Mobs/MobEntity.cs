using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Astra
{
    [Serializable]
    public sealed class MobSave
    {
        public string key,absorbed;
        public float x,y,z,health,size,age;
        public bool tamed,saddled,sheared,natural;
        public int dimension;
    }

    public sealed class MobEntity : MonoBehaviour
    {
        public MobDef Def;
        public float Health;
        public bool Tamed,Saddled,Sheared,Dead;
        public float Size=1,Age,Love;
        public string AbsorbedBlock="",State="Idle";
        public MobRig Rig {get;private set;}
        internal MobSystem System;
        internal Vector3 Velocity,Destination,Anchor;
        internal float TimeAlive,Decision,AttackCooldown,HurtTime,Anger,DeathTime,Special,BurnTimer,NextBreeding,Phase,SoundTimer;
        internal bool Grounded,Natural,Rewarded;
        internal MobEntity Opponent;
        internal BoxCollider Hitbox;
        LineRenderer beam;
        ContainerState sortingSource,sortingDestination;
        string sortingItem;
        bool collectedForSorting;
        float sortingCooldown;
        GameObject sortingVisual;
        Game Game => System.Game;
        float Height => Def.Height*Size;

        internal void Initialize(MobSystem system,MobDef definition,Vector3 position)
        {
            System=system;Def=definition;Health=Def.Health;Anchor=position;Destination=position;transform.position=position;
            Rig=MobRig.Create(Def,transform);Hitbox=gameObject.AddComponent<BoxCollider>();Hitbox.center=new Vector3(0,Def.Height*.5f,0);Hitbox.size=new Vector3(Def.Width,Def.Height,Def.Width);
            if(Def.Rig=="dragon"){Hitbox.center=new Vector3(0,2.7f,0);Hitbox.size=new Vector3(3.2f,2.8f,5.8f);}
            Phase=UnityEngine.Random.Range(0f,6.28f);Decision=UnityEngine.Random.Range(.2f,2f);SoundTimer=UnityEngine.Random.Range(5f,15f);
        }
        public void SetSize(float size)
        { Size=Mathf.Clamp(size,.28f,2.5f);transform.localScale=Vector3.one*Size; }

        public void Damage(float amount,Vector3 source)
        {
            if(Dead||amount<=0||HurtTime>.15f)return;
            if(Def.Key=="wither"&&TimeAlive<5)return;
            Health-=amount;HurtTime=.3f;Anger=30;AttackCooldown=Mathf.Max(AttackCooldown,.3f);
            Vector3 away=transform.position-source;away.y=0;if(away.sqrMagnitude>.01f)Velocity+=away.normalized*(Def.Boss?1:3.2f);
            if(!Def.Flying)Velocity.y=Mathf.Max(Velocity.y,2.2f);
            System.Burst(transform.position+Vector3.up*Height*.6f,Def.Color,6,.8f);
            Game.Sound("mob_hurt",transform.position);
            if(Tamed)Tamed=false;
            if(Def.Key=="enderman"&&UnityEngine.Random.value<.4f)TeleportRandom();
            if(Health<=0)BeginDeath();
        }
        void BeginDeath()
        {
            if(Dead)return;Dead=true;Health=0;DeathTime=0;State="Dying";Hitbox.enabled=false;
            if(System.Mounted==this)System.Dismount();
            if(Def.Rig=="crystal")
            {
                System.Burst(transform.position+Vector3.up,Def.Color,28,4);
                Game.Explode(transform.position+Vector3.up,3,8);
                foreach(var dragon in System.Entities)if(dragon&&dragon.Def.Key=="ender_dragon"&&!dragon.Dead&&(dragon.transform.position-transform.position).sqrMagnitude<3600)dragon.Damage(10,transform.position);
            }
            if(beam)beam.enabled=false;
            Game.Sound("mob_death",transform.position);
        }
        internal bool Tick(float dt)
        {
            if(Def==null) return false;
            TimeAlive+=dt;HurtTime=Mathf.Max(0,HurtTime-dt);Anger=Mathf.Max(0,Anger-dt);Love=Mathf.Max(0,Love-dt);
            AttackCooldown-=dt;Decision-=dt;NextBreeding-=dt;SoundTimer-=dt;sortingCooldown-=dt;
            if(Dead)
            {
                DeathTime+=dt;float duration=Def.Key=="ender_dragon"?4.5f:.8f;
                if(Def.Key=="ender_dragon") {transform.position+=Vector3.up*dt*2; if(UnityEngine.Random.value<dt*25)System.Burst(transform.position+UnityEngine.Random.insideUnitSphere*4,Def.Accent,5,3);}
                Rig.Animate(TimeAlive,0,0,HurtTime,true,Sheared,0,DeathTime/duration);
                if(DeathTime>=duration){Reward();return false;}return true;
            }
            if(Age>0){Age-=dt;if(Age<=0)SetSize(1);}
            if(SoundTimer<=0){if((Game.Player.transform.position-transform.position).sqrMagnitude<256)Game.Sound("mob_"+Def.Key,transform.position);SoundTimer=UnityEngine.Random.Range(12f,25f);}
            if(Def.Rig=="crystal"){Rig.Animate(TimeAlive,0,0,0,false,false,0,0);return true;}
            if(Def.Key=="ender_dragon") {Dragon(dt);return true;}
            if(Def.Key=="wither") {Wither(dt);return true;}
            if(System.Mounted==this){MountTick(dt);return true;}
            if(Def.Key=="sulfur_cube"&&!string.IsNullOrEmpty(AbsorbedBlock)) {State="Holding "+AbsorbedBlock;Velocity.y-=20*dt;Move(Vector3.zero,dt);Rig.Animate(TimeAlive,0,0,HurtTime,false,false,0,0);return true;}

            if(Def.Key=="copper_golem"&&SortCopper(dt))
            {EnvironmentTick(dt);Rig.Animate(TimeAlive,.55f,0,HurtTime,false,false,0,0);return true;}
            Vector3 player=Game.Player.transform.position;
            Vector3 delta=player-transform.position;float distance=delta.magnitude;
            bool attackPlayer=ShouldAttackPlayer(distance);
            bool defender=Def.Key=="iron_golem"||Def.Key=="snow_golem"||Tamed&&Def.Key=="wolf";
            if(defender&&Decision<=0)Opponent=System.FindEnemy(this,16);
            if(Opponent&&(Opponent.Dead||(Opponent.transform.position-transform.position).sqrMagnitude>500))Opponent=null;
            Vector3 desired=Vector3.zero;bool inCombat=attackPlayer||Opponent;
            Vector3 target=Opponent?Opponent.transform.position:player;
            if(inCombat)
            {
                State="Attacking";Vector3 to=target-transform.position;to.y=0;float dist=to.magnitude;
                bool ranged=!string.IsNullOrEmpty(Def.Projectile);
                if(ranged)
                {
                    if(dist>11)desired=to.normalized;else if(dist<5)desired=-to.normalized;
                    if(AttackCooldown<=0&&dist<30){FireAt(target+Vector3.up*(Opponent?Opponent.Def.Height*.55f:1.15f));AttackCooldown=Def.Key=="blaze"?1.1f:Def.Key=="witch"?3:2;}
                }
                else if(dist>Def.Range*Size*.85f)desired=to.normalized;
                else if(AttackCooldown<=0&&Def.Key!="creeper")
                {
                    if(Opponent)Opponent.Damage(Def.Attack,transform.position);
                    else Game.Player.Damage(Def.Attack*(Game.Difficulty==1?.6f:Game.Difficulty==3?1.5f:1),Def.Name+" attack");
                    AttackCooldown=1.15f;System.Burst(target+Vector3.up,Def.Accent,3,.5f);
                    if(Def.Key=="enderman"&&UnityEngine.Random.value<.3f)TeleportRandom();
                }
                Face(target,dt);
            }
            else
            {
                State=Tamed?"Following":"Wandering";
                if(Tamed&&distance>4&&distance<32)desired=new Vector3(delta.x,0,delta.z).normalized;
                else if(Decision<=0)
                {
                    Decision=UnityEngine.Random.Range(2f,5f);
                    Destination=transform.position+new Vector3(UnityEngine.Random.Range(-6f,6f),0,UnityEngine.Random.Range(-6f,6f));
                    if(UnityEngine.Random.value<.35f)Destination=transform.position;
                }
                else {Vector3 to=Destination-transform.position;to.y=0;if(to.magnitude>1)desired=to.normalized*.5f;}
                if(Anger>0&&!Def.Hostile&&!Tamed&&distance<12)desired=-new Vector3(delta.x,0,delta.z).normalized;
                if(desired.sqrMagnitude>.01f)Face(transform.position+desired,dt);
            }
            if(Def.Key=="creaking"&&distance<36&&PlayerLooking(.75f)){desired=Vector3.zero;State="Frozen while watched";}
            if(Def.Key=="creeper")
            {
                bool close=attackPlayer&&distance<3;
                Special=Mathf.Clamp(Special+dt*(close?1:-1.5f),0,1.65f);
                if(close){desired*=.25f;if(Special<dt*1.5f)Game.Sound("fuse",transform.position);}
                if(Special>=1.6f){BeginDeath();Rewarded=true;Game.Explode(transform.position,3.2f,12);System.Burst(transform.position+Vector3.up,Color.gray,25,4);return true;}
            }
            if(Love>0&&NextBreeding<=0)Breed();
            if(Def.Rig=="slime"||Def.Rig=="magma"||Def.Rig=="sulfur"||Def.Key=="rabbit"||Def.Key=="frog")
            {
                Special=Mathf.Sin(TimeAlive*4);
                if(Grounded&&Mathf.Sin(TimeAlive*4)>.8f)Velocity.y=Def.Key=="rabbit"?5:6;
                if(Grounded)desired*=.15f;
            }
            if(Def.Flying)FlyingMove(desired,dt,attackPlayer?target:Destination);
            else if(Def.Aquatic)AquaticMove(desired,dt);
            else {Velocity.y-=20*dt;Move(desired*Def.Speed*(inCombat?1:1),dt);}
            EnvironmentTick(dt);
            float look=distance<10?Mathf.DeltaAngle(transform.eulerAngles.y,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg):0;
            Rig.Animate(TimeAlive+Phase,desired.magnitude,AttackCooldown>.8f?Mathf.Min(1,(AttackCooldown-.8f)*2):0,HurtTime,false,Sheared,look,Special);
            return true;
        }
        bool ShouldAttackPlayer(float distance)
        {
            if(Game.Creative||Game.Difficulty==0||Game.Player.Health<=0||distance>32||(!Def.Hostile&&!(Def.Neutral&&Anger>0)))return false;
            if(!Def.Neutral)return true;
            if(Anger>0)return true;
            switch(Def.Key)
            {
                case "enderman":if(distance<25&&PlayerLooking(.985f)){Anger=30;return true;}return false;
                case "spider":return !System.IsDay;
                case "piglin":
                    foreach(var armor in Game.Player.Armor)if(armor!=null&&!armor.Empty&&armor.id.StartsWith("golden_"))return false;
                    return true;
                default:return false;
            }
        }
        bool PlayerLooking(float dot)
        {
            Camera cam=Camera.main;if(!cam)return false;
            Vector3 to=transform.position+Vector3.up*Height*.75f-cam.transform.position;
            return Vector3.Dot(cam.transform.forward,to.normalized)>dot;
        }
        void Face(Vector3 target,float dt)
        {
            Vector3 to=target-transform.position;to.y=0;if(to.sqrMagnitude>.02f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(to),dt*5);
        }
        bool SolidAt(Vector3 p) { return Game.World.IsSolid(Vector3Int.FloorToInt(p)); }
        bool Blocked(Vector3 p)
        {
            float r=Def.Width*Size*.36f;
            for(float y=.12f;y<Height;y+=.5f)for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                if(SolidAt(p+new Vector3(x*r,y,z*r)))return true;
            return false;
        }
        void Move(Vector3 desired,float dt)
        {
            Vector3 p=transform.position;Vector3 motion=(new Vector3(Velocity.x,0,Velocity.z)+desired)*dt;
            Velocity.x=Mathf.MoveTowards(Velocity.x,0,dt*7);Velocity.z=Mathf.MoveTowards(Velocity.z,0,dt*7);
            Vector3 x=p+new Vector3(motion.x,0,0);if(!Blocked(x))p=x;else if(Grounded&&!Blocked(x+Vector3.up*1.03f)){Velocity.y=6.5f;}
            Vector3 z=p+new Vector3(0,0,motion.z);if(!Blocked(z))p=z;else if(Grounded&&!Blocked(z+Vector3.up*1.03f)){Velocity.y=6.5f;}
            if(Def.Rig=="spider"&&(Blocked(x)||Blocked(z)))Velocity.y=3;
            float dy=Velocity.y*dt;Grounded=false;
            if(dy<=0)
            {
                float destination=p.y+dy;
                for(float y=p.y-.04f;y>=destination-.44f;y-=.4f)
                {
                    Vector3 foot=new Vector3(p.x,Mathf.Max(y,destination-.04f),p.z);
                    if(SolidAt(foot)||SolidAt(foot+Vector3.right*Def.Width*Size*.28f)||SolidAt(foot-Vector3.right*Def.Width*Size*.28f))
                    {p.y=Mathf.Floor(foot.y)+1.025f;Velocity.y=0;Grounded=true;break;}
                }
                if(!Grounded)p.y=destination;
            }
            else if(!SolidAt(p+Vector3.up*(Height+dy)))p.y+=dy;else Velocity.y=0;
            transform.position=p;
        }
        void FlyingMove(Vector3 desired,float dt,Vector3 target)
        {
            float hover=Def.Rig=="ghast"||Def.Rig=="happy_ghast"?8:Def.Rig=="phantom"?7:2.3f;
            float terrain=Game.World.SurfaceHeight(Mathf.RoundToInt(transform.position.x),Mathf.RoundToInt(transform.position.z));
            float y=Game.World.Dimension==DimensionId.Nether?Mathf.Clamp(Anchor.y+hover,35,72):terrain+hover;
            Vector3 p=transform.position;Vector3 next=p+desired*Def.Speed*dt;
            if(!Blocked(next))p=next;
            p.y=Mathf.Lerp(p.y,y+Mathf.Sin(TimeAlive*1.2f)*.55f,dt*.8f);transform.position=p;
        }
        void AquaticMove(Vector3 desired,float dt)
        {
            string block=Catalog.Block(Game.World.GetBlock(Vector3Int.FloorToInt(transform.position+Vector3.up*.25f))).Key;
            if(block=="water")
            {
                Vector3 p=transform.position+desired*Def.Speed*dt;
                p.y+=Mathf.Sin(TimeAlive*1.7f+Phase)*dt*.6f;
                if(Catalog.Block(Game.World.GetBlock(Vector3Int.FloorToInt(p))).Key=="water"&&!Blocked(p))transform.position=p;
                Velocity=Vector3.zero;
            }
            else{Velocity.y-=15*dt;Move(desired*.2f,dt);if(Grounded&&Mathf.Sin(TimeAlive*4)>.9f)Velocity.y=2;}
        }
        void EnvironmentTick(float dt)
        {
            BurnTimer+=dt;
            if(BurnTimer<1)return;BurnTimer=0;
            string block=Catalog.Block(Game.World.GetBlock(Vector3Int.FloorToInt(transform.position+Vector3.up*.25f))).Key;
            bool netherImmune=Def.Key=="strider"||Def.Key=="magma_cube"||Def.Key=="blaze"||Def.Key=="ghast"||Def.Key=="wither_skeleton"||Def.Key=="zombified_piglin"||Def.Boss;
            if(block=="lava"&&!netherImmune)Damage(4,transform.position-Vector3.up);
            if(block=="lava"&&Def.Key=="strider")Velocity.y=1;
            if(Def.Key=="enderman"&&block=="water"){Damage(1,transform.position);TeleportRandom();}
            bool burns=Def.Key=="zombie"||Def.Key=="skeleton"||Def.Key=="drowned"||Def.Key=="zombie_villager"||Def.Key=="phantom";
            if(burns&&System.IsDay&&Game.World.Dimension==DimensionId.Overworld&&block!="water"&&Game.World.SurfaceHeight((int)transform.position.x,(int)transform.position.z)<transform.position.y+1)
            {Damage(1,transform.position-Vector3.up);System.Burst(transform.position+Vector3.up*Height,new Color(1,.54f,.12f),2,1);}
            if(Sheared&&TimeAlive>45&&Grounded){Sheared=false;TimeAlive=0;}
            if(transform.position.y<-80){Health=0;BeginDeath();}
        }
        void FireAt(Vector3 target)
        {
            Vector3 origin=transform.position+Vector3.up*Height*.7f+transform.forward*.65f;
            System.Fire(origin,(target-origin).normalized,Def.Attack,Def.Projectile,false,this);
            Game.Sound("bow",origin);
            if(Def.Key=="evoker"&&UnityEngine.Random.value<.3f)System.Spawn("vex",transform.position+Vector3.up*2);
        }
        void TeleportRandom()
        {
            Vector3 old=transform.position;
            int x=Mathf.RoundToInt(old.x+UnityEngine.Random.Range(-14f,14f)),z=Mathf.RoundToInt(old.z+UnityEngine.Random.Range(-14f,14f));
            Vector3 destination=Game.World.FindSpawn(x,z);
            if((destination-old).sqrMagnitude<2500){transform.position=destination;System.Burst(old+Vector3.up,Def.Accent,10,1.5f);System.Burst(destination+Vector3.up,Def.Accent,10,1.5f);}
        }
        bool SortCopper(float dt)
        {
            if(sortingSource==null&&sortingCooldown<=0)
            {
                sortingCooldown=5;
                float nearest=14*14;
                foreach(var source in Game.Containers)
                {
                    if(source.dimension!=(int)Game.World.Dimension||!source.kind.Contains("copper")||!source.kind.Contains("chest"))continue;
                    Vector3 chest=new Vector3(source.x+.5f,source.y+.5f,source.z+.5f);
                    if((chest-transform.position).sqrMagnitude>nearest)continue;
                    if(!Catalog.Block(Game.World.GetBlock(source.x,source.y,source.z)).Key.Contains("chest"))continue;
                    foreach(var stack in source.inventory.Slots)
                    {
                        if(stack==null||stack.Empty)continue;
                        foreach(var destination in Game.Containers)
                        {
                            if(destination==source||destination.dimension!=source.dimension||!destination.kind.Contains("chest")||destination.kind.Contains("copper")||destination.kind=="ender_chest")continue;
                            if(!Catalog.Block(Game.World.GetBlock(destination.x,destination.y,destination.z)).Key.Contains("chest"))continue;
                            if((new Vector3(destination.x-source.x,destination.y-source.y,destination.z-source.z)).sqrMagnitude>16*16)continue;
                            bool empty=true;foreach(var slot in destination.inventory.Slots)if(slot!=null&&!slot.Empty){empty=false;break;}
                            if(!empty&&destination.inventory.Count(stack.id)==0)continue;
                            sortingSource=source;sortingDestination=destination;sortingItem=stack.id;collectedForSorting=false;nearest=(chest-transform.position).sqrMagnitude;break;
                        }
                        if(sortingSource!=null)break;
                    }
                }
            }
            if(sortingSource==null||sortingDestination==null)return false;
            if(!Game.Containers.Contains(sortingSource)||!Game.Containers.Contains(sortingDestination)||sortingSource.inventory.Count(sortingItem)==0)
            {ResetSorting();return false;}
            ContainerState target=collectedForSorting?sortingDestination:sortingSource;
            Vector3 position=new Vector3(target.x+.5f,target.y,target.z+.5f),delta=position-transform.position;delta.y=0;
            State=collectedForSorting?"Sorting "+sortingItem:"Collecting from copper chest";
            if(delta.magnitude>1.65f){Face(position,dt);Velocity.y-=20*dt;Move(delta.normalized*Def.Speed,dt);return true;}
            if(!collectedForSorting)
            {
                collectedForSorting=true;sortingVisual=VisualAssets.CreateHeld(sortingItem,Rig.Root);
                if(sortingVisual){sortingVisual.transform.localPosition=new Vector3(.36f,.77f,.34f);sortingVisual.transform.localScale=Vector3.one*.3f;}
            }
            else
            {
                if(sortingSource.inventory.Remove(sortingItem,1))
                {
                    int remainder=sortingDestination.inventory.Add(sortingItem,1);
                    if(remainder>0)sortingSource.inventory.Add(sortingItem,remainder);
                    else{Game.Sound("pickup",transform.position);System.Burst(transform.position+Vector3.up,Def.Color,3,.4f);}
                }
                ResetSorting();sortingCooldown=3;
            }
            return true;
        }
        void ResetSorting()
        {
            sortingSource=null;sortingDestination=null;sortingItem=null;collectedForSorting=false;
            if(sortingVisual)UnityEngine.Object.Destroy(sortingVisual);sortingVisual=null;
        }
        void Breed()
        {
            NextBreeding=3;
            foreach(var mate in System.Entities)
            {
                if(!mate||mate==this||mate.Dead||mate.Def.Key!=Def.Key||mate.Love<=0||mate.Age>0||(mate.transform.position-transform.position).sqrMagnitude>25)continue;
                Love=0;mate.Love=0;NextBreeding=60;mate.NextBreeding=60;
                var child=System.Spawn(Def.Key,(transform.position+mate.transform.position)*.5f+Vector3.right*.4f);
                if(child){child.SetSize(.55f);child.Age=180;System.Burst(child.transform.position+Vector3.up,new Color(1,.3f,.48f),12,1);Game.AddXP(2);Game.Notify("A baby "+Def.Name.ToLowerInvariant()+" was born.");}
                break;
            }
        }
        public bool Interact(string item)
        {
            if(Dead)return false;item=item??"";
            if(Def.Key=="end_crystal")return false;
            if(Def.Key=="sheep"&&item=="shears"&&!Sheared)
            {Sheared=true;TimeAlive=0;Game.Drop("white_wool",UnityEngine.Random.Range(1,4),transform.position+Vector3.up);Game.Sound("shear",transform.position);return true;}
            if((Def.Key=="cow"||Def.Key=="mooshroom")&&item=="bucket")
            {if(Consume(item))Give("milk_bucket",1);Game.Notify("Filled a bucket with milk.");return true;}
            if(Def.Key=="wolf"&&item=="bone")
            {if(Consume(item)){Tamed=true;Health=Def.Health;System.Burst(transform.position+Vector3.up,Color.red,10,1);Game.Notify("Wolf tamed. It follows and defends you.");}return true;}
            if((Def.Key=="cat"||Def.Key=="ocelot")&&(item=="raw_cod"||item=="raw_salmon"))
            {if(Consume(item)){Tamed=true;System.Burst(transform.position+Vector3.up,Color.red,9,1);Game.Notify(Def.Name+" trusts you.");}return true;}
            if(Def.Key=="piglin"&&item=="gold_ingot")
            {
                if(Consume(item)){Anger=0;Give(new[]{"ender_pearl","obsidian","string","gravel","quartz"}[UnityEngine.Random.Range(0,5)],UnityEngine.Random.Range(2,5));Game.Notify("The piglin bartered for your gold.");}return true;
            }
            if((Def.Key=="villager"||Def.Key=="wandering_trader")&&(item=="emerald"||item=="wheat"||item=="coal"))
            {
                int count=item=="wheat"?12:item=="coal"?8:1;
                if(Game.Creative||Game.Player.Inventory.Count(item)>=count){if(!Game.Creative)Game.Player.Inventory.Remove(item,count);Give(item=="emerald"?"bread":"emerald",item=="emerald"?4:1);Game.AddXP(3);Game.Notify(item=="emerald"?"Traded 1 emerald for 4 bread.":"Traded "+count+" "+item+" for an emerald.");}
                else Game.Notify("Trade requires "+count+" "+item+".");return true;
            }
            if(Def.Key=="sulfur_cube")
            {
                if(item=="shears"&&!string.IsNullOrEmpty(AbsorbedBlock)){Give(AbsorbedBlock,1);AbsorbedBlock="";ClearAbsorbedVisual();Game.Notify("Recovered the absorbed block.");return true;}
                var itemDef=Catalog.Item(item);
                if(string.IsNullOrEmpty(AbsorbedBlock)&&itemDef!=null&&itemDef.Block!=0&&Consume(item))
                {AbsorbedBlock=item;ShowAbsorbed();Game.Notify("Sulfur cube absorbed "+itemDef.Name+"; carrying makes it stop hopping.");return true;}
            }
            bool rideable=Def.Rig=="horse"||Def.Rig=="camel"||Def.Rig=="llama"||Def.Key=="pig"||Def.Key=="strider"||Def.Key=="happy_ghast"||Def.Key=="nautilus";
            if(rideable&&item=="saddle")
            {if(!Saddled&&Consume(item)){Saddled=true;Tamed=true;MobRig.Cuboid("Saddle",Rig.Root,new Vector3(0,Def.Rig=="horse"?1.57f:Def.Key=="happy_ghast"?3.92f:Def.Height*.8f,0),new Vector3(.68f,.16f,.55f),VisualAssets.PixelMaterial("saddle",new Color(.44f,.22f,.12f)));}System.Mount(this);return true;}
            if(rideable&&(Saddled||Game.Creative)&&item!=Def.Food){System.Mount(this);return true;}
            if(!string.IsNullOrEmpty(Def.Food)&&item==Def.Food&&Age<=0&&NextBreeding<=0)
            {if(Consume(item)){Love=30;Health=Mathf.Min(Def.Health,Health+4);System.Burst(transform.position+Vector3.up*Height,Color.red,8,.7f);Game.Notify(Def.Name+" is ready to breed with a nearby fed mate.");}return true;}
            if(Def.Key=="villager"||Def.Key=="wandering_trader"){Game.Notify("Trades: 12 wheat / 8 coal → emerald; emerald → 4 bread.");return true;}
            if(rideable){Tamed=true;Game.Notify(Def.Name+" trusts you. Use a saddle to ride.");return true;}
            return false;
        }
        bool Consume(string item)
        {
            if(Game.Creative)return true;
            bool removed=Game.Player.Inventory.Remove(item,1);if(removed)Game.Player.RefreshHeld();return removed;
        }
        void Give(string item,int count){int extra=Game.Player.Inventory.Add(item,count);if(extra>0)Game.Drop(item,extra,transform.position+Vector3.up);}
        void ClearAbsorbedVisual(){if(Rig.CarriedBlock)for(int i=Rig.CarriedBlock.childCount-1;i>=0;i--)UnityEngine.Object.Destroy(Rig.CarriedBlock.GetChild(i).gameObject);}
        internal void ShowAbsorbed(){ClearAbsorbedVisual();if(Rig.CarriedBlock&&!string.IsNullOrEmpty(AbsorbedBlock)){var held=VisualAssets.CreateHeld(AbsorbedBlock,Rig.CarriedBlock);if(held)held.transform.localScale=Vector3.one*.6f;}}
        void MountTick(float dt)
        {
            var keys=Keyboard.current;if(keys==null||Game.InputBlocked)return;
            if(keys.leftShiftKey.wasPressedThisFrame){System.Dismount();return;}
            Camera cam=Camera.main;Vector3 forward=cam?cam.transform.forward:Game.Player.transform.forward;forward.y=0;forward.Normalize();Vector3 right=new Vector3(forward.z,0,-forward.x);
            Vector3 dir=forward*((keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0))+right*((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0));dir=Vector3.ClampMagnitude(dir,1);
            if(dir.sqrMagnitude>.01f)Face(transform.position+dir,dt);
            if(Def.Flying||Def.Aquatic){Vector3 p=transform.position+dir*Def.Speed*1.8f*dt;if(keys.spaceKey.isPressed)p.y+=Def.Speed*dt;if(keys.leftCtrlKey.isPressed)p.y-=Def.Speed*dt;if(!Blocked(p))transform.position=p;}
            else{if(keys.spaceKey.wasPressedThisFrame&&Grounded)Velocity.y=8;Velocity.y-=20*dt;Move(dir*Def.Speed*1.8f,dt);}
            Game.Player.Teleport(transform.position+Vector3.up*(Def.Key=="happy_ghast"?3.9f:Height*.77f));
            Rig.Animate(TimeAlive,dir.magnitude,0,HurtTime,false,Sheared,0,0);State="Ridden";
        }
        void Dragon(float dt)
        {
            float cycle=TimeAlive%54;bool perched=cycle>38&&cycle<47;State=perched?"Perching":"Flying";
            float a=TimeAlive*.23f+Phase;
            Vector3 center=Anchor;
            Vector3 target=perched?center+new Vector3(0,3,0):center+new Vector3(Mathf.Cos(a)*33,23+Mathf.Sin(a*.7f)*5,Mathf.Sin(a)*33);
            Vector3 delta=target-transform.position;float speed=perched?8:Def.Speed;
            transform.position=Vector3.MoveTowards(transform.position,target,dt*speed);
            if(delta.sqrMagnitude>.1f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(delta.normalized),dt*1.5f);
            if(perched)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.Euler(0,TimeAlive*5,0),dt*2);
            MobEntity crystal=System.NearestCrystal(transform.position,70);
            if(crystal){Health=Mathf.Min(Def.Health,Health+dt*1.5f);SetBeam(crystal.transform.position+Vector3.up*1.2f,transform.position+Vector3.up*2.6f);}
            else if(beam)beam.enabled=false;
            if(!Game.Creative&&Game.Difficulty>0&&AttackCooldown<=0&&(Game.Player.transform.position-transform.position).sqrMagnitude<6400)
            {FireAt(Game.Player.transform.position+Vector3.up);AttackCooldown=perched?1.6f:4;}
            if(!Game.Creative&&(Game.Player.transform.position-transform.position).sqrMagnitude<30&&AttackCooldown<1)Game.Player.Damage(10,"Ender Dragon");
            Rig.Animate(TimeAlive,perched?.08f:.7f,perched?.65f:.1f,HurtTime,false,false,0,0);
        }
        void Wither(float dt)
        {
            if(TimeAlive<5){State="Charging";Health=Def.Health;Special=TimeAlive/5;Rig.Animate(TimeAlive,0,Special,HurtTime,false,false,0,0);if(UnityEngine.Random.value<dt*10)System.Burst(transform.position+Vector3.up*2,Def.Accent,3,1);return;}
            if(TimeAlive-dt<5&&!Game.Creative)Game.Explode(transform.position+Vector3.up,4,12);
            bool armor=Health<Def.Health*.5f;State=armor?"Armored fury":"Bombarding";
            Vector3 player=Game.Player.transform.position;Vector3 desired=Vector3.zero;
            if(!Game.Creative&&Game.Difficulty>0){Vector3 to=player-transform.position;to.y=0;if(to.magnitude>8)desired=to.normalized;Face(player,dt);}
            else{desired=new Vector3(Mathf.Cos(TimeAlive*.3f),0,Mathf.Sin(TimeAlive*.3f))*.3f;Face(transform.position+desired,dt);}
            FlyingMove(desired,dt,player);
            if(!Game.Creative&&Game.Difficulty>0&&AttackCooldown<=0&&(player-transform.position).sqrMagnitude<3600)
            {
                for(int h=-1;h<=1;h++){Vector3 origin=transform.position+Vector3.up*(h==0?3:2.6f)+transform.right*h;System.Fire(origin,(player+Vector3.up-origin).normalized,armor?10:7,"wither_skull",false,this);}
                AttackCooldown=armor?1.8f:3;
            }
            if(armor&&UnityEngine.Random.value<dt*12)System.Burst(transform.position+Vector3.up*1.5f,new Color(.4f,.6f,.8f),2,.8f);
            Rig.Animate(TimeAlive,desired.magnitude,AttackCooldown>2?.4f:0,HurtTime,false,false,0,0);
        }
        void SetBeam(Vector3 start,Vector3 end)
        {
            if(!beam){beam=gameObject.AddComponent<LineRenderer>();beam.positionCount=2;beam.startWidth=.09f;beam.endWidth=.14f;beam.sharedMaterial=VisualAssets.PixelMaterial("crystal_healing_beam",new Color(.8f,.43f,.9f));beam.useWorldSpace=true;}
            beam.enabled=true;beam.SetPosition(0,start);beam.SetPosition(1,end);
        }
        void Reward()
        {
            if(Rewarded)return;Rewarded=true;
            System.Burst(transform.position+Vector3.up*Height*.5f,Def.Color,Def.Boss?32:12,Def.Boss?4:1.3f);
            foreach(string drop in Def.Drops)
            {
                if(Sheared&&drop=="white_wool")continue;
                Game.Drop(drop,drop=="nether_star"||drop=="totem_of_undying"?1:UnityEngine.Random.Range(1,3),transform.position+Vector3.up*.4f);
            }
            if(Def.Key=="wither_skeleton"&&UnityEngine.Random.value<.12f)Game.Drop("wither_skeleton_skull",1,transform.position+Vector3.up);
            if(!string.IsNullOrEmpty(AbsorbedBlock))Game.Drop(AbsorbedBlock,1,transform.position+Vector3.up);
            if(Saddled)Game.Drop("saddle",1,transform.position+Vector3.up);
            Game.AddXP(Def.XP);
            if((Def.Key=="slime"||Def.Key=="magma_cube"||Def.Key=="sulfur_cube")&&Size>.55f&&string.IsNullOrEmpty(AbsorbedBlock))
            {for(int i=0;i<3;i++){var child=System.Spawn(Def.Key,transform.position+new Vector3(Mathf.Cos(i*2.1f),.2f,Mathf.Sin(i*2.1f))*.6f);if(child){child.SetSize(Size*.5f);child.Health=Def.Health*Size*.35f;child.Velocity=Vector3.up*4;}}}
            if(Def.Key=="ender_dragon"){System.DragonWasDefeated=true;Game.AddXP(1000);Game.DragonDefeated();}
        }
    }
}
