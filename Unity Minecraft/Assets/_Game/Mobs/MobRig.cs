using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    /// <summary>Original cuboid creatures, with joint pivots independent of the voxel geometry.</summary>
    public sealed class MobRig
    {
        public Transform Root, Head, Jaw, Shell, CarriedBlock;
        public readonly List<Transform> Wool = new List<Transform>();
        readonly List<Joint> joints = new List<Joint>();
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly MobDef def;
        static Mesh cube;
        readonly MaterialPropertyBlock flash = new MaterialPropertyBlock();
        struct Joint { public Transform t; public Vector3 pos; public Quaternion rot; public string group; public float phase; }

        MobRig(MobDef d,Transform parent)
        {
            def=d; Root=new GameObject("Articulated "+d.Name).transform; Root.SetParent(parent,false);
            Build();
            if(d.Key=="ghastling") Root.localScale=Vector3.one*.42f;
            if(d.Key=="cave_spider") Root.localScale=Vector3.one*.65f;
            if(d.Key=="elder_guardian") Root.localScale=Vector3.one*1.8f;
        }
        public static MobRig Create(MobDef d,Transform parent) { return new MobRig(d,parent); }

        public static Mesh CubeMesh
        {
            get
            {
                if(cube) return cube;
                cube=new Mesh {name="Astra articulated cuboid"};
                Vector3[] normals={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
                var v=new List<Vector3>(); var n=new List<Vector3>(); var uv=new List<Vector2>(); var tr=new List<int>();
                for(int f=0;f<6;f++)
                {
                    Vector3 normal=normals[f]; Vector3 u=f<2?Vector3.forward:Vector3.right;
                    Vector3 w=Vector3.Cross(normal,u); int b=v.Count;
                    v.Add((normal-u-w)*.5f); v.Add((normal+u-w)*.5f); v.Add((normal+u+w)*.5f); v.Add((normal-u+w)*.5f);
                    for(int i=0;i<4;i++)n.Add(normal);
                    uv.Add(new Vector2(0,0));uv.Add(new Vector2(1,0));uv.Add(new Vector2(1,1));uv.Add(new Vector2(0,1));
                    tr.Add(b);tr.Add(b+1);tr.Add(b+2);tr.Add(b);tr.Add(b+2);tr.Add(b+3);
                }
                cube.SetVertices(v);cube.SetNormals(n);cube.SetUVs(0,uv);cube.SetTriangles(tr,0);cube.RecalculateBounds();
                return cube;
            }
        }
        public static GameObject Cuboid(string name,Transform parent,Vector3 center,Vector3 size,Material material)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=center;go.transform.localScale=size;
            go.AddComponent<MeshFilter>().sharedMesh=CubeMesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            return go;
        }
        Material Mat(string part,Color c) { return VisualAssets.PixelMaterial("mob_"+def.Key+"_"+part,c); }
        Transform Box(string name,Vector3 pos,Vector3 size,Color c,Transform parent=null)
        {
            var go=Cuboid(name,parent?parent:Root,pos,size,Mat(name,c));renderers.Add(go.GetComponent<Renderer>());return go.transform;
        }
        Transform Bone(string name,Vector3 pos,Vector3 size,Color c,string group="",float phase=0,Vector3 offset=default,Transform parent=null)
        {
            Transform t=new GameObject(name+" joint").transform;t.SetParent(parent?parent:Root,false);t.localPosition=pos;
            Box(name,offset,size,c,t);joints.Add(new Joint {t=t,pos=pos,rot=t.localRotation,group=group,phase=phase});return t;
        }
        Color C => def.Color; Color A => def.Accent;
        static readonly Color Black=new Color(.085f,.09f,.09f), Ivory=new Color(.86f,.84f,.71f);
        void Eyes(Transform head,float width,float height,float z,bool glow=false,float eye=.1f)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Box("eye white",new Vector3(s*width,height,z),new Vector3(eye*1.5f,eye,.045f),glow?A:Ivory,head);
                Box("pupil",new Vector3(s*(width-.025f),height,z+.025f),new Vector3(eye*.62f,eye*.85f,.025f),glow?A:Black,head);
            }
        }
        void Leg(string name,Vector3 pos,float length,float width,Color color,float phase,Transform parent=null)
        { Bone(name,pos,new Vector3(width,length,width),color,"leg",phase,new Vector3(0,-length*.5f,0),parent); }
        void FourLegs(float bodyY,float length,float spreadX,float spreadZ,float width,Color color)
        {
            int i=0;for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)Leg("leg "+i++,new Vector3(x*spreadX,bodyY,z*spreadZ),length,width,color,x*z>0?0:Mathf.PI);
        }
        void Build()
        {
            switch(def.Rig)
            {
                case "pig": case "cow": case "sheep": case "goat": case "hoglin": case "bear": case "sniffer": case "ravager": Quadruped();break;
                case "horse": case "camel": case "llama": Horse();break;
                case "cat": case "wolf": case "fox": Canine();break;
                case "humanoid": case "skeleton": case "enderman": case "villager": case "witch": case "piglin": case "golem": case "copper_golem": case "warden": case "creaking": Humanoid();break;
                case "creeper": Creeper();break;
                case "spider": Spider();break;
                case "chicken": case "parrot": Bird();break;
                case "ghast": case "happy_ghast": Ghast();break;
                case "blaze": case "breeze": Blaze();break;
                case "slime": case "magma": case "sulfur": Slime();break;
                case "shulker": Shulker();break;
                case "dragon": Dragon();break;
                case "wither": Wither();break;
                case "crystal": Crystal();break;
                case "squid": Squid();break;
                case "fish": case "dolphin": case "pufferfish": case "tadpole": case "nautilus": Fish();break;
                case "guardian": Guardian();break;
                case "bat": case "phantom": case "fairy": case "bee": Flyer();break;
                case "snow_golem": SnowGolem();break;
                case "strider": Strider();break;
                case "silverfish": Silverfish();break;
                default: SmallAnimal();break;
            }
        }
        void Quadruped()
        {
            bool pig=def.Rig=="pig",large=def.Rig=="hoglin"||def.Rig=="bear"||def.Rig=="sniffer"||def.Rig=="ravager";
            float y=pig?.62f:large?1.04f:.95f, w=large?1.25f:.78f, len=large?1.8f:1.1f;
            Box("body",new Vector3(0,y,0),new Vector3(w,large?.95f:.7f,len),C);
            float headSize=pig?.53f:large?.85f:.55f;
            Head=Bone("head",new Vector3(0,y+.18f,len*.52f),new Vector3(headSize,headSize,headSize),C,"head");
            Box("muzzle",new Vector3(0,-.09f,headSize*.5f),new Vector3(headSize*.82f,.24f,.2f),A,Head);
            Eyes(Head,headSize*.27f,.08f,headSize*.52f,eye:headSize*.15f);
            FourLegs(y-.22f,y-.26f,w*.34f,len*.34f,pig?.2f:.22f,large?A:C);
            for(int s=-1;s<=1;s+=2)
            {
                Box("ear",new Vector3(s*headSize*.55f,headSize*.33f,0),new Vector3(.18f,.25f,.1f),C,Head);
                if(def.Rig=="cow"||def.Rig=="goat"||def.Rig=="ravager")Box("horn",new Vector3(s*headSize*.44f,headSize*.68f,0),new Vector3(.12f,.32f,.12f),Ivory,Head);
                if(def.Rig=="hoglin")Box("tusk",new Vector3(s*.3f,-.25f,.48f),new Vector3(.16f,.4f,.14f),Ivory,Head);
            }
            Bone("tail",new Vector3(0,y,-len*.51f),new Vector3(.11f,.12f,.38f),A,"tail",0,new Vector3(0,0,-.18f));
            if(def.Rig=="cow")
            {
                for(int s=-1;s<=1;s+=2)for(int i=0;i<3;i++)Box("hide patch",new Vector3(s*.397f,y+(i%2==0?.16f:-.12f),-.35f+i*.29f),new Vector3(.025f,.28f,.25f),A);
                Box("udder",new Vector3(0,.49f,-.23f),new Vector3(.36f,.16f,.32f),new Color(.82f,.54f,.51f));
            }
            if(def.Rig=="sheep")Wool.Add(Box("wool coat",new Vector3(0,y,0),new Vector3(.93f,.86f,1.22f),C));
            if(def.Key=="mooshroom")for(int i=0;i<3;i++){Box("mushroom stem",new Vector3((i%2)*.35f-.15f,1.42f,-.35f+i*.3f),new Vector3(.08f,.23f,.08f),Ivory);Box("mushroom cap",new Vector3((i%2)*.35f-.15f,1.57f,-.35f+i*.3f),new Vector3(.35f,.12f,.32f),C);}
            if(def.Rig=="sniffer"){Box("moss back",new Vector3(0,1.6f,-.15f),new Vector3(1.27f,.2f,1.55f),C);Box("wide nose",new Vector3(0,-.02f,.55f),new Vector3(.92f,.4f,.3f),A,Head);}
            if(def.Key=="panda")for(int s=-1;s<=1;s+=2)Box("black eye marking",new Vector3(s*.21f,.07f,.435f),new Vector3(.2f,.2f,.025f),A,Head);
        }
        void Horse()
        {
            bool camel=def.Rig=="camel",llama=def.Rig=="llama"; float y=camel?1.25f:1.12f;
            Box("body",new Vector3(0,y,0),new Vector3(.82f,.8f,1.55f),C);FourLegs(y-.25f,y-.3f,.3f,.55f,.19f,A);
            Bone("neck",new Vector3(0,y+.28f,.57f),new Vector3(.4f,llama?.85f:.63f,.45f),C,"neck",0,new Vector3(0,.18f,0));
            Head=Bone("head",new Vector3(0,y+(llama?.78f:.63f),.76f),new Vector3(.44f,.46f,.75f),C,"head");
            Box("muzzle",new Vector3(0,-.12f,.4f),new Vector3(.45f,.27f,.25f),A,Head);Eyes(Head,.19f,.1f,.39f,eye:.075f);
            for(int s=-1;s<=1;s+=2)Box("ear",new Vector3(s*.16f,.39f,-.2f),new Vector3(.13f,def.Key=="donkey"||llama?.45f:.3f,.15f),C,Head);
            Box("mane",new Vector3(0,y+.52f,.4f),new Vector3(.13f,.7f,.13f),A);
            Bone("tail",new Vector3(0,y+.1f,-.78f),new Vector3(.19f,.64f,.16f),A,"tail",0,new Vector3(0,-.27f,-.1f));
            if(camel)Box("hump",new Vector3(0,y+.52f,-.22f),new Vector3(.54f,.46f,.7f),C);
            if(def.Key=="trader_llama"){Box("blanket",new Vector3(0,y+.24f,0),new Vector3(.86f,.5f,.72f),A);Box("gold blanket stripe",new Vector3(0,y+.51f,0),new Vector3(.9f,.06f,.11f),new Color(.78f,.61f,.24f));}
        }
        void Canine()
        {
            bool cat=def.Rig=="cat"||def.Rig=="fox";float y=cat?.45f:.62f;
            Box("body",new Vector3(0,y,0),new Vector3(cat?.38f:.48f,.4f,.95f),C);FourLegs(y-.1f,y-.13f,cat?.14f:.18f,.32f,.11f,C);
            Head=Bone("head",new Vector3(0,y+.14f,.51f),new Vector3(.4f,.38f,.4f),C,"head");Eyes(Head,.11f,.03f,.205f,eye:.075f);
            Box("muzzle",new Vector3(0,-.08f,.26f),new Vector3(.25f,.15f,.2f),A,Head);Box("nose",new Vector3(0,-.02f,.37f),new Vector3(.1f,.06f,.025f),Black,Head);
            for(int s=-1;s<=1;s+=2)Box("ear",new Vector3(s*.14f,.27f,-.08f),new Vector3(.12f,.2f,.1f),A,Head);
            Bone("tail",new Vector3(0,y+.08f,-.49f),new Vector3(cat?.14f:.17f,.14f,cat?.73f:.57f),A,"tail",0,new Vector3(0,.05f,-.27f));
            if(def.Key=="ocelot")for(int i=0;i<6;i++)Box("coat spot",new Vector3(i%2==0?.195f:-.195f,y,-.38f+(i/2)*.3f),new Vector3(.025f,.1f,.09f),A);
        }
        void Humanoid()
        {
            bool end=def.Rig=="enderman",skel=def.Rig=="skeleton",golem=def.Rig=="golem",ward=def.Rig=="warden",wood=def.Rig=="creaking",small=def.Rig=="copper_golem";
            float scale=golem||ward||wood?1.4f:small?.72f:1, leg=end?1.35f:.72f*scale, body=end?.76f:.64f*scale, width=golem||ward?1.04f:skel?.36f:.6f*scale;
            Box("torso",new Vector3(0,leg+body*.5f,0),new Vector3(width,body,.36f*scale),end?C:A);
            Leg("left leg",new Vector3(-width*.25f,leg,0),leg,skel||end?.13f:.23f*scale,C,0);
            Leg("right leg",new Vector3(width*.25f,leg,0),leg,skel||end?.13f:.13f*scale+.1f,C,Mathf.PI);
            float arm=end?1.44f:golem||ward?1.15f:.72f*scale;
            for(int s=-1;s<=1;s+=2)Bone("arm "+s,new Vector3(s*(width*.5f+.1f),leg+body-.08f,0),new Vector3(skel||end?.12f:.22f*scale,arm,.22f*scale),C,"arm",s<0?0:Mathf.PI,new Vector3(0,-arm*.48f,0));
            float hs=end?.5f:.5f*scale;
            Head=Bone("head",new Vector3(0,leg+body+hs*.48f,0),new Vector3(hs,hs,hs),C,"head");Eyes(Head,hs*.26f,.04f,hs*.51f,end||ward||wood,hs*.16f);
            if(def.Rig=="villager"||def.Rig=="witch"||golem)
            {
                Box("nose",new Vector3(0,-.08f,hs*.62f),new Vector3(.14f*scale,.25f*scale,.2f*scale),C,Head);
                Box("eyebrow",new Vector3(0,.14f,hs*.52f),new Vector3(hs*.76f,.065f,.045f),A,Head);
                if(!golem){Box("robe",new Vector3(0,.75f,0),new Vector3(.64f,.8f,.42f),A);Box("folded arms",new Vector3(0,1.23f,.3f),new Vector3(.62f,.2f,.2f),C);}
            }
            if(def.Rig=="witch")
            {
                Box("hat brim",new Vector3(0,.31f,0),new Vector3(.85f,.12f,.85f),A,Head);
                for(int i=0;i<3;i++)Box("hat tier",new Vector3(i*.04f,.46f+i*.19f,0),new Vector3(.5f-i*.13f,.23f,.5f-i*.13f),A,Head);
            }
            if(skel)
            {
                Box("jaw",new Vector3(0,-.2f,.04f),new Vector3(.4f,.14f,.48f),C,Head);
                for(int i=0;i<3;i++)Box("rib",new Vector3(0,leg+.16f+i*.18f,.19f),new Vector3(.55f,.075f,.07f),C);
                Held(def.Projectile=="arrow"?"bow":"stone_sword",new Vector3(.41f,.75f,.32f));
            }
            if(def.Rig=="piglin")
            {
                Box("snout",new Vector3(0,-.04f,.32f),new Vector3(.35f,.21f,.2f),C,Head);
                for(int s=-1;s<=1;s+=2){Box("ear",new Vector3(s*.34f,.06f,0),new Vector3(.22f,.28f,.1f),C,Head);Box("tusk",new Vector3(s*.16f,-.14f,.43f),new Vector3(.075f,.2f,.075f),Ivory,Head);}
                Held("golden_sword",new Vector3(.45f,.6f,.25f));
            }
            if(golem)for(int i=0;i<5;i++)Box("vines",new Vector3(-.28f+(i%2)*.1f,1.05f+i*.2f,.267f),new Vector3(.13f,.24f,.025f),A);
            if(small){Box("antenna",new Vector3(0,.35f,0),new Vector3(.1f,.34f,.1f),A,Head);Box("antenna tip",new Vector3(0,.56f,0),new Vector3(.23f,.1f,.23f),C,Head);}
            if(ward)
            {
                for(int s=-1;s<=1;s+=2){Box("sensor",new Vector3(s*.53f,.1f,0),new Vector3(.42f,.12f,.13f),A,Head);Box("sensor tip",new Vector3(s*.7f,.23f,0),new Vector3(.12f,.35f,.13f),A,Head);}
                for(int i=0;i<4;i++)Box("glowing rib",new Vector3(0,1.3f+i*.14f,.27f),new Vector3(.62f,.055f,.04f),A);
            }
            if(wood){Box("branch",new Vector3(.48f,2.18f,0),new Vector3(.17f,.85f,.17f),C);Box("branch fork",new Vector3(.67f,2.45f,0),new Vector3(.43f,.13f,.13f),C);}
            if(def.Key=="pillager")Held("crossbow",new Vector3(0,1.15f,.52f));
            if(def.Key=="vindicator")Held("iron_axe",new Vector3(.42f,.74f,.25f));
            if(def.Key=="drowned")Held("trident",new Vector3(.43f,.73f,.25f));
        }
        void Held(string item,Vector3 pos)
        {
            var held=VisualAssets.CreateHeld(item,Root);if(!held)return;held.transform.localPosition=pos;held.transform.localScale=Vector3.one*.75f;held.transform.localEulerAngles=new Vector3(0,0,-15);
        }
        void Creeper()
        {
            Box("torso",new Vector3(0,.87f,0),new Vector3(.54f,.84f,.4f),C);
            Head=Bone("head",new Vector3(0,1.48f,0),new Vector3(.65f,.65f,.65f),C,"head");
            FourLegs(.38f,.38f,.2f,.2f,.26f,C);
            for(int s=-1;s<=1;s+=2)Box("dark eye",new Vector3(s*.16f,.08f,.332f),new Vector3(.17f,.15f,.025f),Black,Head);
            Box("mouth center",new Vector3(0,-.12f,.335f),new Vector3(.23f,.17f,.025f),Black,Head);
            for(int s=-1;s<=1;s+=2)Box("mouth corner",new Vector3(s*.14f,-.2f,.335f),new Vector3(.1f,.18f,.025f),Black,Head);
        }
        void Spider()
        {
            Box("abdomen",new Vector3(0,.43f,-.35f),new Vector3(.78f,.56f,.86f),C);Box("thorax",new Vector3(0,.41f,.23f),new Vector3(.43f,.37f,.45f),C);
            Head=Bone("head",new Vector3(0,.4f,.53f),new Vector3(.48f,.4f,.38f),C,"head");Eyes(Head,.14f,.08f,.21f,true,.08f);
            for(int s=-1;s<=1;s+=2)for(int i=0;i<4;i++)
            {
                var leg=Bone("spider leg",new Vector3(s*.22f,.4f,-.42f+i*.25f),new Vector3(.65f,.09f,.095f),C,"spider",i*.9f+s,new Vector3(s*.3f,.03f,0));
                Box("outer leg",new Vector3(s*.65f,-.12f,.03f),new Vector3(.11f,.45f,.11f),C,leg);
            }
        }
        void Bird()
        {
            bool parrot=def.Rig=="parrot";Box("body",new Vector3(0,.42f,0),new Vector3(.4f,.43f,.49f),C);
            Head=Bone("head",new Vector3(0,.77f,.19f),new Vector3(.31f,.36f,.32f),C,"head");Eyes(Head,.1f,.06f,.175f,eye:.045f);
            Box("beak",new Vector3(0,-.05f,.24f),new Vector3(.19f,.1f,.17f),new Color(.85f,.66f,.23f),Head);
            if(!parrot)Box("wattle",new Vector3(0,-.18f,.22f),new Vector3(.13f,.19f,.1f),A,Head);
            for(int s=-1;s<=1;s+=2){Leg("bird leg",new Vector3(s*.11f,.23f,0),.23f,.055f,new Color(.73f,.55f,.25f),s<0?0:Mathf.PI);Bone("wing",new Vector3(s*.24f,.59f,0),new Vector3(.09f,.32f,.4f),parrot?A:C,"wing",s,new Vector3(s*.04f,-.13f,0));}
            Bone("tail",new Vector3(0,.43f,-.25f),new Vector3(.18f,.06f,parrot?.48f:.15f),A,"tail",0,new Vector3(0,0,-.2f));
        }
        void Ghast()
        {
            Box("body",new Vector3(0,2.3f,0),new Vector3(3.2f,3.2f,3.2f),C);
            for(int s=-1;s<=1;s+=2){Box("eye",new Vector3(s*.62f,2.45f,1.61f),new Vector3(.44f,.25f,.04f),Black);Box("eye trail",new Vector3(s*.62f,2.07f,1.62f),new Vector3(.16f,.55f,.04f),A);}
            Box("mouth",new Vector3(0,1.72f,1.63f),new Vector3(.65f,def.Rig=="happy_ghast"?.14f:.36f,.04f),Black);
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)Bone("tentacle",new Vector3(x*.96f,.73f,z*.96f),new Vector3(.25f,1.05f+(x+z+2)*.09f,.25f),C,"tentacle",x+z*3,new Vector3(0,-.43f,0));
            if(def.Rig=="happy_ghast") {Box("goggles bridge",new Vector3(0,2.49f,1.67f),new Vector3(1.9f,.15f,.1f),A);for(int s=-1;s<=1;s+=2)Box("goggle frame",new Vector3(s*.64f,2.53f,1.68f),new Vector3(.65f,.48f,.09f),A);}
        }
        void Blaze()
        {
            Head=Bone("head",new Vector3(0,1.38f,0),new Vector3(.55f,.55f,.55f),C,"head");Eyes(Head,.14f,.02f,.29f,true,.1f);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI*2/4,r=.55f+(i/4)*.06f;
                Bone("orbiting rod",new Vector3(Mathf.Sin(a)*r,.35f+(i/4)*.49f,Mathf.Cos(a)*r),new Vector3(.14f,.47f,.14f),i%2==0?C:A,"rod",i*Mathf.PI*.5f);
            }
        }
        void Slime()
        {
            bool magma=def.Rig=="magma";
            if(magma)for(int i=0;i<5;i++)Bone("magma layer",new Vector3(0,.13f+i*.23f,0),new Vector3(1.16f,.2f,1.16f),i%2==0?C:A,"layer",i);
            else Box("gel body",new Vector3(0,.61f,0),new Vector3(1.2f,1.2f,1.2f),C);
            for(int s=-1;s<=1;s+=2)Box("eye",new Vector3(s*.27f,.79f,.615f),new Vector3(.22f,.2f,.025f),A);
            Box("mouth",new Vector3(0,.37f,.615f),new Vector3(.26f,.1f,.025f),A);
            CarriedBlock=new GameObject("Absorbed block attachment").transform;CarriedBlock.SetParent(Root,false);CarriedBlock.localPosition=new Vector3(0,.7f,.66f);
        }
        void Shulker()
        {
            Box("shell base",new Vector3(0,.29f,0),new Vector3(1,.58f,1),C);
            Head=Bone("head",new Vector3(0,.67f,0),new Vector3(.47f,.47f,.47f),A,"head");Eyes(Head,.13f,.02f,.25f,eye:.07f);
            Shell=Bone("shell lid",new Vector3(0,.86f,0),new Vector3(1.03f,.5f,1.03f),C,"shell");
        }
        void Dragon()
        {
            Box("torso",new Vector3(0,2.6f,0),new Vector3(2.4f,2.25f,4.8f),C);
            for(int i=0;i<5;i++)Box("back spine",new Vector3(0,3.87f,-1.8f+i*.85f),new Vector3(.25f,.45f,.32f),A);
            Transform neck=Root;
            for(int i=0;i<3;i++)neck=Bone("neck "+i,i==0?new Vector3(0,2.83f,2.2f):new Vector3(0,0,.92f),new Vector3(.86f,.83f,1.1f),C,"neck",i,new Vector3(0,0,.43f),neck);
            Head=Bone("dragon head",new Vector3(0,0,1.25f),new Vector3(1.55f,1.15f,1.75f),C,"head",0,default,neck);
            Box("snout",new Vector3(0,-.19f,1.12f),new Vector3(1.3f,.61f,1.25f),C,Head);
            Eyes(Head,.79f,.16f,.56f,true,.2f);
            for(int s=-1;s<=1;s+=2){Box("dragon eye side",new Vector3(s*.792f,.2f,.3f),new Vector3(.035f,.2f,.43f),A,Head);Box("horn",new Vector3(s*.54f,.82f,-.56f),new Vector3(.27f,.72f,.25f),A,Head);Box("nostril",new Vector3(s*.35f,.05f,1.77f),new Vector3(.19f,.1f,.025f),Black,Head);}
            Jaw=Bone("jaw",new Vector3(0,-.59f,.2f),new Vector3(1.27f,.25f,2.32f),C,"jaw",0,new Vector3(0,-.05f,.48f),Head);
            for(int s=-1;s<=1;s+=2)
            {
                Transform wing=Bone("wing shoulder "+s,new Vector3(s*1.07f,3.08f,.55f),new Vector3(4,.22f,.24f),A,"dragonwing",s,new Vector3(s*1.92f,0,0));
                Box("wing finger",new Vector3(s*4.75f,0,-.75f),new Vector3(2.2f,.13f,.16f),A,wing).localEulerAngles=new Vector3(0,s*32,0);
                var sail=new GameObject("Pixel membrane");sail.transform.SetParent(wing,false);var mesh=new Mesh {name="Dragon wing membrane"};
                Vector3[] v={new Vector3(s*.1f,0,0),new Vector3(s*4,0,0),new Vector3(s*5.7f,0,-1.35f),new Vector3(s*3.25f,0,-2.7f),new Vector3(s*.5f,0,-2.25f)};
                mesh.vertices=v;mesh.uv=new[]{new Vector2(0,1),new Vector2(.65f,1),new Vector2(1,.6f),new Vector2(.55f,0),new Vector2(0,0)};
                mesh.triangles=new[]{0,1,2,0,2,3,0,3,4,2,1,0,3,2,0,4,3,0};mesh.RecalculateNormals();mesh.RecalculateBounds();
                sail.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=sail.AddComponent<MeshRenderer>();renderer.sharedMaterial=Mat("wing membrane",new Color(.19f,.16f,.23f));renderers.Add(renderer);
                for(int i=0;i<2;i++)
                {
                    Transform limb=Bone("dragon leg",new Vector3(s*.91f,1.86f,i==0?1.45f:-1.7f),new Vector3(.48f,1.15f,.5f),C,"leg",i*Mathf.PI+s,new Vector3(0,-.4f,0));
                    Box("foot",new Vector3(0,-1,.22f),new Vector3(.54f,.3f,.95f),C,limb);
                    for(int c=-1;c<=1;c++)Box("claw",new Vector3(c*.19f,-1,.78f),new Vector3(.12f,.14f,.23f),Ivory,limb);
                }
            }
            Transform tail=Root;
            for(int i=0;i<7;i++)
            {
                float width=1.15f-i*.115f;tail=Bone("tail segment "+i,i==0?new Vector3(0,2.6f,-2.42f):new Vector3(0,0,-1.05f),new Vector3(width,width,1.25f),C,"tail",i,new Vector3(0,0,-.54f),tail);
                Box("tail spine",new Vector3(0,width*.57f,-.46f),new Vector3(.15f,.35f,.24f),A,tail);
            }
        }
        void Wither()
        {
            Box("spinal torso",new Vector3(0,1.6f,0),new Vector3(.45f,1.65f,.43f),C);Box("shoulder crossbar",new Vector3(0,2.44f,0),new Vector3(2.65f,.37f,.43f),C);
            for(int i=0;i<3;i++)Box("rib",new Vector3(0,1.12f+i*.33f,.15f),new Vector3(1.1f-i*.13f,.13f,.18f),C);
            for(int i=-1;i<=1;i++)
            {
                var h=Bone("wither skull "+i,new Vector3(i*1.16f,2.83f+(i==0?.3f:0),0),new Vector3(.83f,.83f,.83f),C,"head",i);
                Eyes(h,.21f,.13f,.43f,true,.15f);Box("teeth",new Vector3(0,-.22f,.425f),new Vector3(.5f,.1f,.03f),A,h);if(i==0)Head=h;
            }
            for(int i=0;i<3;i++)Bone("wither tail",new Vector3(0,.91f-i*.25f,-i*.16f),new Vector3(.31f-i*.05f,.32f,.32f),C,"tail",i);
        }
        void Crystal()
        {
            Box("pedestal",new Vector3(0,.12f,0),new Vector3(1,.24f,1),new Color(.21f,.22f,.25f));
            var core=Bone("crystal core",new Vector3(0,1.06f,0),new Vector3(.53f,.53f,.53f),C,"crystal");core.localEulerAngles=new Vector3(35,45,0);
            for(int a=0;a<3;a++)
            {
                var ring=new GameObject("crystal cage").transform;ring.SetParent(Root,false);ring.localPosition=new Vector3(0,1.05f,0);ring.localEulerAngles=new Vector3(a*60,a*45,45);
                for(int s=-1;s<=1;s+=2){Box("cage edge",new Vector3(s*.48f,0,0),new Vector3(.055f,1,.055f),A,ring);Box("cage edge",new Vector3(0,s*.48f,0),new Vector3(1,.055f,.055f),A,ring);}
                joints.Add(new Joint {t=ring,pos=ring.localPosition,rot=ring.localRotation,group="crystal",phase=a});
            }
        }
        void Squid()
        {
            Head=Bone("mantle",new Vector3(0,1.15f,0),new Vector3(.85f,1,.85f),C,"head");Eyes(Head,.24f,-.1f,.44f,def.Key=="glow_squid",.12f);
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Bone("arm",new Vector3(Mathf.Sin(a)*.34f,.68f,Mathf.Cos(a)*.34f),new Vector3(.13f,.93f,.13f),C,"tentacle",i,new Vector3(0,-.4f,0));}
        }
        void Fish()
        {
            bool dolphin=def.Rig=="dolphin",puffer=def.Rig=="pufferfish",nautilus=def.Rig=="nautilus";float size=dolphin?1.4f:nautilus?.7f:.6f;
            Box("body",new Vector3(0,.34f,0),new Vector3(puffer?.55f:.28f,.35f,size),C);
            Head=Bone("head",new Vector3(0,.35f,size*.42f),new Vector3(.29f,.32f,.25f),C,"head");Eyes(Head,.11f,.04f,.14f,eye:.045f);
            Bone("tail",new Vector3(0,.35f,-size*.5f),new Vector3(dolphin?.65f:.05f,dolphin?.05f:.4f,.28f),A,"tail",0,new Vector3(0,0,-.13f));
            for(int s=-1;s<=1;s+=2)Bone("fin",new Vector3(s*.19f,.31f,0),new Vector3(.24f,.035f,.27f),A,"wing",s,new Vector3(s*.07f,0,-.04f));
            Box("dorsal fin",new Vector3(0,.6f,-.1f),new Vector3(.035f,.28f,.32f),A);
            if(nautilus){Box("spiral shell",new Vector3(0,.5f,-.18f),new Vector3(.8f,.77f,.67f),A);Box("shell center",new Vector3(.41f,.51f,-.18f),new Vector3(.035f,.34f,.32f),C);for(int i=0;i<5;i++)Bone("tentacle",new Vector3((i-2)*.1f,.25f,.45f),new Vector3(.055f,.06f,.47f),C,"tail",i);}
            if(puffer)for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Box("spike",new Vector3(Mathf.Cos(a)*.32f,.34f+Mathf.Sin(a)*.32f,0),new Vector3(.08f,.13f,.08f),A);}
        }
        void Guardian()
        {
            Box("armored body",new Vector3(0,.7f,0),new Vector3(1,1,.9f),C);
            Box("single eye",new Vector3(0,.78f,.47f),new Vector3(.48f,.38f,.05f),Ivory);Box("pupil",new Vector3(0,.78f,.51f),new Vector3(.16f,.25f,.03f),Black);
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Bone("spike",new Vector3(Mathf.Cos(a)*.6f,.7f+Mathf.Sin(a)*.6f,0),new Vector3(.16f,.35f,.16f),A,"spike",i);}
            Bone("tail",new Vector3(0,.68f,-.6f),new Vector3(.2f,.2f,.8f),C,"tail",0,new Vector3(0,0,-.2f));
        }
        void Flyer()
        {
            bool bee=def.Rig=="bee",fairy=def.Rig=="fairy",phantom=def.Rig=="phantom";
            Box("body",new Vector3(0,.5f,0),new Vector3(bee?.56f:.25f,bee?.48f:.49f,bee?.8f:phantom?1.25f:.3f),C);
            Head=Bone("head",new Vector3(0,.8f,bee?.37f:phantom?.64f:.08f),new Vector3(.36f,.34f,.34f),C,"head");Eyes(Head,.1f,.01f,.18f,fairy||phantom,.07f);
            for(int s=-1;s<=1;s+=2)
            {
                float wing=phantom?1.7f:bee?.5f:.7f;
                Bone("wing",new Vector3(s*.16f,.63f,-.1f),new Vector3(wing,.035f,phantom?.75f:.36f),A,"wing",s,new Vector3(s*wing*.48f,0,0));
                if(fairy){Leg("fairy leg",new Vector3(s*.075f,.3f,0),.23f,.08f,C,s);Bone("fairy arm",new Vector3(s*.2f,.54f,.05f),new Vector3(.07f,.28f,.08f),C,"arm",s);}
            }
            if(bee)for(int i=0;i<3;i++)Box("bee stripe",new Vector3(0,.5f,-.3f+i*.25f),new Vector3(.575f,.49f,.1f),A);
            if(def.Rig=="bat")for(int s=-1;s<=1;s+=2)Box("bat ear",new Vector3(s*.13f,.25f,0),new Vector3(.13f,.27f,.12f),A,Head);
        }
        void SnowGolem()
        {
            Box("snow base",new Vector3(0,.4f,0),new Vector3(.84f,.8f,.84f),C);Box("snow torso",new Vector3(0,1.04f,0),new Vector3(.63f,.62f,.63f),C);
            Head=Bone("pumpkin head",new Vector3(0,1.65f,0),new Vector3(.64f,.64f,.64f),A,"head");Eyes(Head,.17f,.07f,.33f,eye:.1f);
            for(int i=0;i<3;i++)Box("coal button",new Vector3(0,.5f+i*.29f,.43f),new Vector3(.1f,.1f,.03f),Black);
            for(int s=-1;s<=1;s+=2)Bone("twig arm",new Vector3(s*.31f,1.2f,0),new Vector3(.65f,.09f,.09f),new Color(.43f,.31f,.18f),"arm",s,new Vector3(s*.28f,0,0));
        }
        void Strider()
        {
            Head=Bone("body head",new Vector3(0,1.23f,0),new Vector3(1,1,.9f),C,"head");Eyes(Head,.25f,.02f,.46f,eye:.13f);
            for(int s=-1;s<=1;s+=2){Leg("strider leg",new Vector3(s*.3f,.77f,0),.77f,.16f,A,s<0?0:Mathf.PI);for(int i=0;i<3;i++)Box("bristle",new Vector3(s*.69f,-.2f+i*.17f,0),new Vector3(.4f,.04f,.035f),A,Head);}
        }
        void Silverfish()
        {
            for(int i=0;i<6;i++)Bone("segment",new Vector3(0,.2f,.4f-i*.17f),new Vector3(.3f-i*.025f,.22f,.19f),i%2==0?C:A,"segment",i);
            for(int s=-1;s<=1;s+=2)for(int i=0;i<4;i++)Bone("tiny leg",new Vector3(s*.18f,.13f,.25f-i*.2f),new Vector3(.22f,.045f,.045f),A,"spider",i+s);
        }
        void SmallAnimal()
        {
            bool rabbit=def.Rig=="rabbit",frog=def.Rig=="frog",axolotl=def.Rig=="axolotl",turtle=def.Rig=="turtle";
            float y=rabbit?.32f:.26f;
            Box("body",new Vector3(0,y,0),new Vector3(.62f,.43f,axolotl?1:.73f),C);FourLegs(.18f,.18f,.28f,.23f,.13f,A);
            Head=Bone("head",new Vector3(0,y+.17f,.4f),new Vector3(frog?.57f:.4f,.34f,.37f),C,"head");Eyes(Head,frog?.21f:.11f,.09f,.2f,eye:.07f);
            if(rabbit)for(int s=-1;s<=1;s+=2)Box("long ear",new Vector3(s*.12f,.38f,-.04f),new Vector3(.13f,.5f,.1f),A,Head);
            if(turtle||def.Rig=="armadillo")Box("shell",new Vector3(0,.5f,-.05f),new Vector3(.74f,.25f,.83f),A);
            if(axolotl)for(int s=-1;s<=1;s+=2)for(int i=0;i<3;i++)Box("external gill",new Vector3(s*(.27f+i*.045f),-.09f+i*.13f,0),new Vector3(.27f,.065f,.05f),A,Head);
            if(axolotl)Bone("tail",new Vector3(0,.27f,-.6f),new Vector3(.09f,.36f,.68f),A,"tail",0,new Vector3(0,0,-.25f));
        }

        public void Animate(float time,float speed,float attack,float hurt,bool dead,bool sheared,float look,float special)
        {
            float stride=Mathf.Clamp01(speed)*Mathf.Sin(time*8),idle=Mathf.Sin(time*2)*2;
            foreach(var j in joints)
            {
                if(!j.t)continue;Vector3 angles=Vector3.zero;Vector3 pos=j.pos;
                switch(j.group)
                {
                    case "leg":angles.x=Mathf.Sin(time*8+j.phase)*32*Mathf.Clamp01(speed);break;
                    case "arm":angles.x=-Mathf.Sin(time*8+j.phase)*28*speed-attack*75;if(def.Rig=="humanoid")angles.x-=55;break;
                    case "head":angles.y=Mathf.Clamp(look,-35,35)+idle;angles.x=attack*-12;break;
                    case "wing":angles.z=j.phase*(12+Mathf.Sin(time*(def.Rig=="bee"?30:12))*30);break;
                    case "dragonwing":angles.z=j.phase*(-8+Mathf.Sin(time*4)*31);angles.y=j.phase*Mathf.Sin(time*4)*6;break;
                    case "tail":angles.y=Mathf.Sin(time*3-j.phase*.45f)*10;angles.x=def.Rig=="dragon"?Mathf.Sin(time*2-j.phase*.4f)*3:idle;break;
                    case "neck":angles.x=Mathf.Sin(time*2+j.phase)*3;break;
                    case "jaw":angles.x=8+attack*26+Mathf.Sin(time*2)*3;break;
                    case "tentacle":angles.x=Mathf.Sin(time*3+j.phase)*18;angles.z=Mathf.Cos(time*2+j.phase)*10;break;
                    case "spider":angles.y=Mathf.Sin(time*8+j.phase)*22*speed;angles.z=Mathf.Cos(time*8+j.phase)*9*speed;break;
                    case "rod":float a=time*(j.phase%2==0?1:-1)+j.phase;pos.x=Mathf.Sin(a)*(.6f+Mathf.Sin(time)*.06f);pos.z=Mathf.Cos(a)*.6f;pos.y+=Mathf.Sin(time*3+j.phase)*.08f;break;
                    case "layer":pos.y+=Mathf.Max(0,Mathf.Sin(time*4))*j.phase*.075f;break;
                    case "shell":pos.y+=.25f+Mathf.Sin(time*1.2f)*.22f;angles.y=Mathf.Sin(time)*5;break;
                    case "crystal":angles=new Vector3(time*27+j.phase*45,time*43,Mathf.Sin(time)*25);pos.y+=Mathf.Sin(time*2+j.phase)*.07f;break;
                    case "spike":pos+=j.pos.normalized*Mathf.Sin(time*3+j.phase)*.06f;break;
                    case "segment":pos.x+=Mathf.Sin(time*7-j.phase)*.035f*speed;break;
                }
                j.t.localPosition=pos;j.t.localRotation=j.rot*Quaternion.Euler(angles);
            }
            if(def.Rig=="slime"||def.Rig=="magma"||def.Rig=="sulfur")Root.localScale=new Vector3(1+special*.14f,1-special*.2f,1+special*.14f);
            if(def.Rig=="creeper")Root.localScale=Vector3.one*(1+special*.15f);
            foreach(var wool in Wool)if(wool)wool.gameObject.SetActive(!sheared);
            if(dead)Root.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(0,88,special));
            if(hurt>0)
            {
                flash.SetColor("_BaseColor",new Color(1,.32f,.32f));flash.SetColor("_Color",new Color(1,.32f,.32f));
                foreach(var r in renderers)if(r)r.SetPropertyBlock(flash);
            }
            else foreach(var r in renderers)if(r)r.SetPropertyBlock(null);
        }
    }
}
