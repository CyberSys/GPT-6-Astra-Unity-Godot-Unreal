"""Build all original terrain/audio assets and the ready-to-play map.
Run through UnrealEditor-Cmd Project.uproject -run=pythonscript -script=Scripts/generate_assets.py
Also works in plain bundled Python with --source-only to regenerate images/audio.
"""
from pathlib import Path
import sys, math, random, struct, zlib, wave, json
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'Scripts'))
import astra_catalog as catalog
SIZE=32
COLS=32
OUTPUT=ROOT/'Content/AstraMinecraft/Generated/Source'
OUTPUT.mkdir(parents=True,exist_ok=True)

def png(path,w,h,pixels):
    def chunk(k,d):return struct.pack('>I',len(d))+k+d+struct.pack('>I',zlib.crc32(k+d)&0xffffffff)
    raw=b''.join(b'\0'+bytes(pixels[y*w*4:(y+1)*w*4]) for y in range(h))
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(raw,8))+chunk(b'IEND',b''))

def clamp(v):return max(0,min(255,int(v)))
def noise(x,y,seed):
    n=(x*374761393+y*668265263+seed*1442695041)&0xffffffff
    n=((n^(n>>13))*1274126177)&0xffffffff
    return ((n^(n>>16))&65535)/65535.
def mix(a,b,t):return [a[i]*(1-t)+b[i]*t for i in range(3)]

def texture(t,seed):
    p=t['pattern']; base=t['color']; key=t['key']; out=[]; heights=[]; masks=[]
    for y in range(SIZE):
        for x in range(SIZE):
            n=noise(x,y,seed); coarse=noise(x//4,y//4,seed+5)
            fac=.79+n*.28+coarse*.12; c=[v*fac for v in base]; h=.48+(n-.5)*.13; a=255; rough=.86; metal=0; glow=0
            if p in ('stone','nether','bedrock','end','dirt','sand','gravel','clay','concrete','snow','sculk'):
                veins=math.sin(x*.29+math.sin(y*.37)*3+seed)*math.sin(y*.42+x*.07)
                fac += veins*.075
                if p=='bedrock':fac=.27+coarse*.75+n*.28
                if p=='end':fac=.83+n*.22-(.17 if coarse<.18 else 0)
                if p=='nether':fac=.62+n*.27+coarse*.30
                if p=='gravel':fac=.72+noise(x//2,y//2,seed+14)*.55
                if p=='sand':fac=.91+n*.14+math.sin(y*.9+x*.13)*.027
                if p=='snow':fac=.93+n*.065; rough=.5
                c=[v*fac for v in base];h=fac*.5
                if p=='sculk' and coarse>.78 and n>.7:c=[26,169,179];glow=.4
            elif p in ('grass','grass_side'):
                if p=='grass_side' and y>6+int(noise(x//2,0,seed)*5):
                    c=[v*(.77+n*.37) for v in (117,80,49)];h=.43+n*.13
                else:
                    blade=(x+y*3+int(coarse*9))%5==0
                    c=[v*(.77+n*.31+(.16 if blade else 0)) for v in base];h=.5+(.09 if blade else 0)
            elif p in ('cobble','bricks','tiles'):
                cell=8 if p=='cobble' else 16 if p=='bricks' else 8
                yy=y%8;xx=(x+(8 if (y//8)%2 else 0))%cell
                seam=xx==0 or yy==0
                edge=xx==1 or yy==1
                fac=(.44 if seam else 1.10 if edge else .78+n*.23+coarse*.13)
                c=[v*fac for v in base];h=.24 if seam else .59 if edge else .55
            elif p in ('bark','rings','planks','furrow','hay','cactus'):
                if p=='rings':
                    r=math.sqrt((x-15.5)**2+(y-15.5)**2);band=(r+math.sin(x*.6)*.3)%3
                    fac=.63 if band<.6 else .86+n*.17;h=.43 if band<.6 else .53
                elif p=='planks':
                    seam=y%8==0 or (x+(16 if y//8%2 else 0))%32==0
                    grain=math.sin(x*.37+y*1.7+noise(y,0,seed)*5)*.055
                    fac=.51 if seam else .83+n*.18+grain;h=.30 if seam else .53+grain
                else:
                    stripe=math.sin(x*.83+math.sin(y*.19)*.7+seed)*.15
                    fac=.68+n*.25+coarse*.1+stripe;h=.49+stripe
                    if p=='furrow':fac=.52 if y%8<3 else .85+n*.2
                    if p=='hay' and y in (7,8,23,24):fac=.42
                    if p=='cactus' and x%7==0 and y%6==2:c=[42,57,27]
                if p!='cactus' or not(x%7==0 and y%6==2):c=[v*fac for v in base]
            elif p in ('leaves','plant','flower'):
                leaf=noise(x//3,y//3,seed+11)
                a=0 if leaf<(.11 if p=='leaves' else .52) else 255
                fac=.62+n*.34+leaf*.34;c=[v*fac for v in base];h=.46+leaf*.16
                if p=='plant' and x in (15,16):c=[58,107,39];a=255
            elif p=='ore':
                cluster=noise(x//3,y//3,seed+4)>.79 and n>.16
                if cluster:
                    accent=t.get('accent',(183,46,34));fac=.65+n*.48
                    c=[v*fac for v in accent];h=.62;rough=.39;metal=.2
                    if n>.82:c=mix(c,[255,249,216],.22)
                else:c=[v*(.73+n*.32+coarse*.1) for v in base]
            elif p in ('crystal','metal','ice','obsidian','debris'):
                facet=(x//7+y//5+int(noise(x//7,y//5,seed)*7))%4
                fac=.76+facet*.085+n*.12
                if p=='metal':
                    rough=.33;metal=.8
                    if x in (0,31) or y in (0,31):fac=.51
                    if (x in (3,28)) and (y in (3,28)):fac=1.21
                if p=='obsidian':fac=.45+coarse*.8+n*.23;rough=.25;metal=.1
                if p=='ice':rough=.17;fac=.8+n*.06+abs(math.sin(x*.18+y*.43))*.18
                if p=='crystal':rough=.28;metal=.1
                if p=='debris':fac=.48 if (x+int(math.sin(y*.5)*3))%11<2 else .76+n*.34
                c=[v*fac for v in base];h=.40+facet*.04
            elif p in ('glass','bars','ladder','rail'):
                frame=x<2 or x>29 or y<2 or y>29
                if p=='bars':frame=x%8<2 or y in (8,23)
                if p=='ladder':frame=x in (5,6,25,26) or y%8<2
                if p=='rail':frame=x in (6,7,24,25) or y%8<3
                a=255 if frame else 18 if p=='glass' else 0
                c=[v*(.78+n*.15) for v in base]
                if p=='glass' and (x-y)%26<2:c=[211,234,239];a=135
                rough=.18 if p=='glass' else .49;metal=.4 if p in ('bars','rail') else 0
            elif p in ('water','lava','portal','magma','glow'):
                wavevalue=(math.sin(x*.24+math.sin(y*.24+seed)*2)+math.sin(y*.38+x*.09))*0.25+.5
                fac=.72+wavevalue*.4+n*.12
                if p=='magma':fac=.32 if wavevalue<.53 else 1.8;glow=.9 if wavevalue>.53 else .02
                elif p=='lava':glow=.95; c=mix([139,29,8],[255,213,44],wavevalue)
                elif p=='portal':c=mix([32,12,69],[182,78,244],wavevalue);glow=.6
                else:glow=.8 if p=='glow' else 0
                if p not in ('lava','portal'):c=[v*fac for v in base]
                rough=.19 if p=='water' else .45;h=.46+wavevalue*.13
            elif p in ('wool','sponge','mushroom','pumpkin','soul'):
                fac=.79+n*.26+coarse*.12
                if p=='wool':fac+=.045 if (x+y)%2==0 else -.045;h=.48+n*.09
                if p=='sponge' and coarse<.2:fac=.40
                if p=='mushroom' and coarse>.79:c=[220,210,182]
                else:c=[v*fac for v in base]
                if p=='pumpkin':c=[v*(fac+math.sin(x*.7)*.13) for v in base]
                if p=='soul' and ((x-9)**2+(y-9)**2<5 or (x-21)**2+(y-9)**2<5 or (x-15)**2+(y-22)**2<8):c=[45,33,26];h=.23
            elif p in ('furnace','dispenser','observer','crafting','chest','barrel','books','bed','tnt','lamp','piston','anvil','enchanting','brewing','jukebox','beacon','end_frame','skull','torch','lantern','campfire','wire','lever','repeater','hopper','door','target','heart'):
                border=x<2 or x>29 or y<2 or y>29
                c=[v*(.55 if border else .83+n*.2) for v in base];h=.28 if border else .56
                if p in ('furnace','dispenser','observer'):
                    opening=6<x<26 and 15<y<26
                    if opening:c=[31,32,30];h=.15
                    if 6<x<26 and 5<y<10:c=[50,51,48]
                    if y==26 and 8<x<25:c=[171,82,32];glow=.07
                elif p in ('chest','barrel','door'):
                    if y in (8,9,25,26) or x in (3,28):c=[77,65,46];h=.64
                    if 13<=x<=17 and 12<=y<=19:c=[208,184,98];metal=.65;rough=.3
                elif p=='crafting':
                    if x%8==0 or y%8==0:c=[65,43,28];h=.37
                    if 5<x<27 and 5<y<27 and (x-y)%15<3:c=[179,151,92]
                elif p=='books':
                    if y%16<3:c=[139,97,48]
                    else:c=[(82+(x//4*79)%130)*(.7+n*.25),(52+(x//4*43)%118)*(.7+n*.25),(43+(x//4*29)%105)*(.7+n*.25)]
                elif p=='tnt':
                    if 10<y<22:c=[227,218,191]
                    if y in (2,3,28,29):c=[88,50,31]
                    # Authored fuse bundles and bold stencil bars.
                    if 13<y<19 and x in (7,8,12,13,18,19,23,24):c=[38,38,35]
                    if x%8==0 and not 10<y<22:c=[132,35,23]
                elif p=='bed':
                    if y<9:c=[218,214,190]
                    if y>27:c=[114,82,44]
                elif p in ('lamp','beacon','end_frame','enchanting','heart'):
                    if 5<x<27 and 5<y<27:
                        c=mix(base,[237,199,113] if p=='lamp' else [73,215,195] if p in ('beacon','end_frame') else [193,96,222],.45)
                        glow=1.0 if p=='lamp' else .3 if p!='end_frame' else .03
                elif p in ('torch','lantern','campfire'):
                    if y<15:c=mix([188,72,12],[255,231,105],n);glow=.85
                    else:c=[111*(.7+n*.3),74*(.7+n*.3),37*(.7+n*.3)]
                    if p=='torch':a=255 if 11<x<21 else 0
                elif p in ('wire','repeater'):
                    active=13<x<19 or 13<y<19;c=[181,34,21] if active else [78,59,44];glow=.4 if active else 0
                elif p=='target':
                    ring=int(max(abs(x-15.5),abs(y-15.5))/4)%2;c=[191,52,37] if ring else [219,211,179]
                elif p=='skull':
                    if (6<x<12 or 20<x<26) and 9<y<17:c=[13,12,14]
                    if 10<x<22 and 23<y<28:c=[13,12,14]
            elif p in ('item','egg'):
                inside=((x-15.5)/11)**2+((y-16)/13)**2<1
                fac=.64+(1-x/32)*.33+n*.19;c=[v*fac for v in base];h=.55;wood=False
                if p=='egg':
                    if coarse>.72:c=[v*.35 for v in base]
                elif any(key.endswith('_'+tool) for tool in ('pickaxe','axe','shovel','hoe','sword','spear')) or key=='trident':
                    u=(x+y-31)*.7071;v=(y-x)*.7071
                    shaft=abs(u)<1.65 and -3<v<17
                    wood=shaft;inside=shaft
                    if key.endswith('_pickaxe'):head=(-10<u<10 and -11<v<-7) or (7<u<12 and -8<v<-1)
                    elif key.endswith('_axe'):head=(-8<u<4 and -13<v<-3) or (1<u<7 and -10<v<-4)
                    elif key.endswith('_shovel'):head=(u/5)**2+((v+8)/7)**2<1
                    elif key.endswith('_hoe'):head=(-8<u<7 and -11<v<-7) or (4<u<7 and -10<v<-3)
                    elif key.endswith('_sword'):
                        head=(abs(u)<2.2 and -17<v<4) or (abs(u)<7 and 3<v<6)
                        wood=shaft and v>6
                    elif key.endswith('_spear'):head=abs(u)<max(0,(v+19)*.4) and -19<v<-9
                    else:head=(abs(u)<1.5 and -18<v<-3) or (6<abs(u)<9 and -15<v<-5) or (abs(u)<9 and -7<v<-4)
                    inside=inside or head
                    if wood and not head:c=[122*(.75+n*.25),86*(.75+n*.25),44*(.75+n*.25)]
                    rough=.35 if head else .82;metal=.55 if head and not key.startswith(('wood','stone')) else 0
                elif key in ('bow','crossbow'):
                    curve=math.sqrt(((x-11)/.75)**2+(y-16)**2)
                    inside=(11<curve<15 and x>10) or (x==11 and 3<y<29)
                    if key=='crossbow':inside=inside or (13<x<18 and 10<y<29)
                    if x==11:c=[220,213,187]
                elif key=='shield':
                    inside=5<x<27 and 3<y<max(0,29-abs(x-16)*.52)
                    if x in (6,7,24,25) or y in (4,5,22):c=[175,183,183]
                elif key.endswith('_helmet'):
                    inside=(5<x<27 and 5<y<19) and not (10<x<22 and y>12)
                elif key.endswith('_chestplate'):
                    inside=(8<x<24 and 7<y<28) or ((3<x<10 or 22<x<29) and 7<y<17)
                    if 12<x<20 and y<12:inside=False
                elif key.endswith('_leggings'):
                    inside=(7<x<25 and 4<y<13) or ((7<x<14 or 18<x<25) and 12<y<29)
                elif key.endswith('_boots'):
                    inside=((5<x<13 or 19<x<27) and 10<y<25) or ((3<x<13 or 17<x<27) and 22<y<28)
                elif 'bucket' in key:
                    inside=(6<x<26 and 10<y<27 and x>3+y*.11 and x<29-y*.11) or (6<x<26 and 5<y<11 and (x<9 or x>23 or y<7))
                    c=[v*(.7+n*.2) for v in (185,191,188)]
                    if key!='bucket' and 8<x<24 and 11<y<19:c=[v*(.75+n*.22) for v in base]
                elif key in ('stick','blaze_rod','bone','arrow','fishing_rod'):
                    inside=abs(x+y-31)<2.5 and 5<x<27
                    if key=='arrow' and (x-25)**2+(y-6)**2<14:inside=True;c=[179,188,183]
                    if key=='bone' and ((x-6)**2+(y-25)**2<13 or (x-25)**2+(y-6)**2<13):inside=True
                elif key.endswith('_ingot') or key in ('netherite_scrap','brick','nether_brick'):
                    inside=5<x<27 and 10<y<23 and x+y>17 and x+y<49
                    if y<14:c=[v*1.18 for v in base]
                    rough=.3;metal=.7
                elif key in ('diamond','emerald','quartz','amethyst_shard','nether_star','echo_shard'):
                    inside=abs(x-16)/10+abs(y-15)/13<1
                    if x<16:c=[v*1.16 for v in base]
                    rough=.23;metal=.3
                elif key in ('book','paper','name_tag','netherite_upgrade_template'):
                    inside=6<x<26 and 4<y<28
                    if key=='book' and x>21:c=[216,210,185]
                    if key=='paper' and 10<x<21 and y%5==0:c=[151,155,140]
                elif key in ('compass','clock'):
                    inside=(x-16)**2+(y-16)**2<121
                    if (x-16)**2+(y-16)**2<80:c=[45,57,65] if key=='compass' else [75,119,154]
                    if key=='compass' and abs(x-16)<2 and 8<y<24:c=[221,67,46] if y<16 else [211,207,189]
                    rough=.32;metal=.5
                elif key.endswith('_potion') or key=='glass_bottle':
                    inside=((x-16)**2+(y-20)**2<75) or (13<x<19 and 3<y<15)
                    if y<7:c=[150,107,68]
                    if x<12 and 17<y<23:c=[218,234,234]
                elif key=='carrot' or key=='golden_carrot':
                    inside=abs(x-16)<(28-y)*.3 and 7<y<29
                    if 4<y<10 and abs(x-16)<8:inside=True;c=[78,145,43]
                elif key in ('bread','cooked_beef','cooked_porkchop','cooked_chicken','cooked_mutton','baked_potato'):
                    inside=((x-16)/13)**2+((y-17)/8)**2<1
                    if key=='bread' and (x+y)%9<2:c=[v*.65 for v in base]
                elif key in ('apple','golden_apple'):
                    inside=((x-16)/11)**2+((y-19)/10)**2<1 or (15<x<18 and 3<y<11)
                    if y<8:c=[102,77,39]
                    if x<12 and 14<y<19:c=[v*1.3 for v in base]
                elif key.endswith('_seeds') or key.endswith('_dye'):
                    inside=((x-11)/4)**2+((y-19)/6)**2<1 or ((x-22)/4)**2+((y-12)/6)**2<1 or ((x-23)/3)**2+((y-25)/4)**2<1
                elif key=='feather':inside=abs(x+y-31)<(6 if 8<x<24 else 2) and 4<x<28
                a=255 if inside else 0
                rough=min(rough,.63)
            if t['emission']>0:glow=max(glow,min(1,t['emission']*.32))
            if p=='air':a=0;c=[255,255,255]
            out.extend([clamp(v) for v in c]+[a]);heights.append(h);masks.extend([clamp(rough*255),clamp(metal*255),clamp(glow*255),255])
    normal=[]
    for y in range(SIZE):
        for x in range(SIZE):
            dx=(heights[y*SIZE+(x+1)%SIZE]-heights[y*SIZE+(x-1)%SIZE])*1.3
            dy=(heights[((y+1)%SIZE)*SIZE+x]-heights[((y-1)%SIZE)*SIZE+x])*1.3
            length=math.sqrt(dx*dx+dy*dy+1)
            normal.extend([clamp(128-dx/length*127),clamp(128-dy/length*127),clamp(128+127/length),255])
    return out,normal,masks

def generate_sources():
    catalog.write_cpp(ROOT)
    dim=SIZE*COLS
    arrays=[bytearray([100,100,100,255])*(dim*dim),bytearray([128,128,255,255])*(dim*dim),bytearray([220,0,0,255])*(dim*dim)]
    for index,t in enumerate(catalog.TILES):
        tile_arrays=texture(t,index*17+913)
        tx=index%COLS*SIZE;ty=index//COLS*SIZE
        for dst,tile in zip(arrays,tile_arrays):
            for row in range(SIZE):
                start=((ty+row)*dim+tx)*4;dst[start:start+SIZE*4]=bytes(tile[row*SIZE*4:(row+1)*SIZE*4])
    for name,arr in zip(('T_Atlas','T_Atlas_Normal','T_Atlas_ORM'),arrays):png(OUTPUT/(name+'.png'),dim,dim,arr)
    # A neutral authored microtexture keeps entity tint colors readable while adding surface depth.
    skin=[];skin_n=[];water=[]
    for y in range(128):
        for x in range(128):
            n=noise(x,y,714);v=clamp(210+n*34+math.sin(x*.39+y*.51)*5)
            skin.extend((v,v,v,255));skin_n.extend((clamp(128+(noise(x+1,y,714)-n)*20),clamp(128+(noise(x,y+1,714)-n)*20),254,255))
            f=(math.sin(x*.098+math.sin(y*.098)*2)+math.cos(y*.147+x*.049))*.18+.62
            water.extend((clamp(33+f*27),clamp(92+f*59),clamp(131+f*75),255))
    png(OUTPUT/'T_Entity.png',128,128,skin);png(OUTPUT/'T_Entity_Normal.png',128,128,skin_n);png(OUTPUT/'T_Water.png',128,128,water)
    sounds={
     'S_Hit':(.14,134,'noise'),'S_Eat':(.24,260,'noise'),'S_Ui':(.11,780,'tone'),
     'S_Break':(.20,140,'noise'),'S_Place':(.12,210,'noise'),'S_Step':(.10,94,'noise'),
     'S_Pickup':(.16,880,'tone'),'S_Click':(.08,660,'tone'),'S_Hurt':(.22,115,'hurt'),
     'S_Bow':(.16,430,'noise'),'S_Fuse':(1.0,850,'hiss'),'S_Explosion':(1.1,62,'boom'),
     'S_Portal':(2.8,83,'portal'),'S_Water':(1.8,180,'water'),'S_Lava':(1.7,72,'water'),
     'S_MobHurt':(.27,93,'hurt'),'S_Dragon':(1.8,41,'hurt'),'S_Cow':(.65,127,'hurt'),
     'S_Sheep':(.50,213,'hurt'),'S_Pig':(.38,257,'hurt'),'S_Chicken':(.23,511,'hurt'),
     'S_Zombie':(.67,76,'hurt'),'S_Skeleton':(.27,680,'noise'),'S_Enderman':(.71,74,'portal'),
     'S_Creeper':(.6,1500,'hiss'),'S_GrassStep':(.14,270,'noise'),'S_StoneStep':(.13,145,'noise')}
    for name,(duration,freq,kind) in sounds.items():
        rng=random.Random(name);rate=22050;frames=[];low=0.
        for i in range(int(duration*rate)):
            t=i/rate;progress=t/duration;n=rng.uniform(-1,1);low=.9*low+.1*n
            if kind=='tone':v=math.sin(2*math.pi*freq*t*(1+.4*progress))*.55
            elif kind=='boom':v=low*3+math.sin(2*math.pi*freq*t*(1-.65*progress))*.37
            elif kind=='portal':v=(math.sin(2*math.pi*freq*t+math.sin(t*7)*3)+math.sin(2*math.pi*(freq*1.506)*t))*.18+n*.025
            elif kind=='water':v=low*.8+math.sin(2*math.pi*(freq+math.sin(t*13)*70)*t)*.04
            elif kind=='hurt':v=math.sin(2*math.pi*freq*t*(1-.23*progress)+math.sin(t*39)*.6)*.28+low*.8
            else:v=low*1.3+n*(.09 if kind=='noise' else .18)
            env=min(1,t/.014)*((1-progress)**(.7 if kind in ('portal','water') else 2.1))
            frames.append(struct.pack('<h',max(-32767,min(32767,int(v*env*24500)))))
        with wave.open(str(OUTPUT/(name+'.wav')),'wb') as wav:
            wav.setnchannels(1);wav.setsampwidth(2);wav.setframerate(rate);wav.writeframes(b''.join(frames))
    print('Source generation complete: original atlas/PBR maps, entity maps, water and',len(sounds),'synthesized sounds.')

def generate_unreal():
    import unreal as u
    base='/Game/AstraMinecraft/Generated'
    eal=u.EditorAssetLibrary; ml=u.MaterialEditingLibrary; at=u.AssetToolsHelpers.get_asset_tools()
    for folder in ('Textures','Materials','Audio','MaterialInstances'):eal.make_directory(base+'/'+folder)
    tasks=[]
    for p in sorted(OUTPUT.glob('*')):
        if p.suffix.lower() not in ('.png','.wav'):continue
        task=u.AssetImportTask();task.filename=str(p);task.destination_path=base+('/Audio' if p.suffix=='.wav' else '/Textures')
        task.destination_name=p.stem;task.automated=True;task.replace_existing=True;task.save=True;tasks.append(task)
    at.import_asset_tasks(tasks)
    for p in OUTPUT.glob('*.png'):
        a=eal.load_asset(base+'/Textures/'+p.stem)
        if not a:raise RuntimeError('Missing imported texture '+p.stem)
        a.set_editor_property('filter',u.TextureFilter.TF_NEAREST if 'Atlas' in p.stem else u.TextureFilter.TF_DEFAULT)
        a.set_editor_property('mip_gen_settings',u.TextureMipGenSettings.TMGS_NO_MIPMAPS if 'Atlas' in p.stem else u.TextureMipGenSettings.TMGS_FROM_TEXTURE_GROUP)
        if 'Normal' in p.stem:
            a.set_editor_property('compression_settings',u.TextureCompressionSettings.TC_NORMALMAP);a.set_editor_property('srgb',False)
        elif 'ORM' in p.stem:
            a.set_editor_property('compression_settings',u.TextureCompressionSettings.TC_MASKS);a.set_editor_property('srgb',False)
        eal.save_loaded_asset(a)
    def expr(m,kind,x=0,y=0,**props):
        node=ml.create_material_expression(m,getattr(u,kind),x,y)
        for key,value in props.items():node.set_editor_property(key,value)
        return node
    def link(a,b,slot='',out=''):ml.connect_material_expressions(a,out,b,slot)
    def output(node,m,prop,out=''):ml.connect_material_property(node,out,getattr(u.MaterialProperty,'MP_'+prop))
    def scalar(m,value):return expr(m,'MaterialExpressionConstant',r=value)
    def mul(m,a,b):
        node=expr(m,'MaterialExpressionMultiply');link(a,node,'A');link(b,node,'B');return node
    def sample(m,name,sampler=None):
        node=expr(m,'MaterialExpressionTextureSample',texture=eal.load_asset(base+'/Textures/'+name))
        if sampler is not None:node.set_editor_property('sampler_type',sampler)
        return node
    def material(name):
        path=base+'/Materials/'+name
        m=eal.load_asset(path) if eal.does_asset_exist(path) else at.create_asset(name,base+'/Materials',u.Material,u.MaterialFactoryNew())
        ml.delete_all_material_expressions(m);return m
    def finish(m):
        ml.recompile_material(m);eal.save_loaded_asset(m)
    for name in ('M_Terrain','M_Glow'):
        m=material(name);m.set_editor_property('blend_mode',u.BlendMode.BLEND_MASKED);m.set_editor_property('two_sided',True)
        m.set_editor_property('opacity_mask_clip_value',.33)
        tex=sample(m,'T_Atlas');normal=sample(m,'T_Atlas_Normal',u.MaterialSamplerType.SAMPLERTYPE_NORMAL)
        orm=sample(m,'T_Atlas_ORM',u.MaterialSamplerType.SAMPLERTYPE_MASKS)
        vc=expr(m,'MaterialExpressionVertexColor');basecolor=mul(m,tex,vc)
        output(basecolor,m,'BASE_COLOR');output(tex,m,'OPACITY_MASK','A');output(normal,m,'NORMAL')
        output(orm,m,'ROUGHNESS','R');output(orm,m,'METALLIC','G')
        if name=='M_Glow':
            mask=expr(m,'MaterialExpressionComponentMask',r=False,g=False,b=True,a=False);link(orm,mask)
            time=expr(m,'MaterialExpressionTime');sine=expr(m,'MaterialExpressionSine',period=3.)
            link(time,sine);pulse=expr(m,'MaterialExpressionAdd',const_b=2.8);link(mul(m,sine,scalar(m,.25)),pulse,'A')
            output(mul(m,mul(m,basecolor,mask),pulse),m,'EMISSIVE_COLOR')
        finish(m)
    m=material('M_Water');m.set_editor_property('blend_mode',u.BlendMode.BLEND_TRANSLUCENT);m.set_editor_property('two_sided',True)
    m.set_editor_property('translucency_lighting_mode',u.TranslucencyLightingMode.TLM_SURFACE)
    tex=sample(m,'T_Water');panner=expr(m,'MaterialExpressionPanner',speed_x=.014,speed_y=.009);link(panner,tex,'UVs')
    output(tex,m,'BASE_COLOR');output(scalar(m,.62),m,'OPACITY');output(scalar(m,.14),m,'ROUGHNESS');output(scalar(m,.72),m,'SPECULAR')
    output(mul(m,tex,scalar(m,.09)),m,'EMISSIVE_COLOR');finish(m)
    m=material('M_Glass');m.set_editor_property('blend_mode',u.BlendMode.BLEND_TRANSLUCENT);m.set_editor_property('two_sided',True)
    m.set_editor_property('translucency_lighting_mode',u.TranslucencyLightingMode.TLM_SURFACE)
    tex=sample(m,'T_Atlas');output(tex,m,'BASE_COLOR')
    alpha=expr(m,'MaterialExpressionMultiply',const_b=.68);link(tex,alpha,'A',out='A')
    opacity=expr(m,'MaterialExpressionAdd',const_b=.10);link(alpha,opacity,'A')
    output(opacity,m,'OPACITY');output(scalar(m,.14),m,'ROUGHNESS');output(scalar(m,.75),m,'SPECULAR');finish(m)
    for name in ('M_Entity','M_EntityGlow'):
        m=material(name);m.set_editor_property('two_sided',True)
        tex=sample(m,'T_Entity');vc=expr(m,'MaterialExpressionVertexColor')
        tint=expr(m,'MaterialExpressionVectorParameter',parameter_name='Tint',default_value=u.LinearColor(1,1,1,1))
        color=mul(m,mul(m,tex,vc),tint);output(color,m,'BASE_COLOR')
        normal=sample(m,'T_Entity_Normal',u.MaterialSamplerType.SAMPLERTYPE_NORMAL);output(normal,m,'NORMAL')
        rough=expr(m,'MaterialExpressionScalarParameter',parameter_name='Roughness',default_value=.68);output(rough,m,'ROUGHNESS')
        metallic=expr(m,'MaterialExpressionScalarParameter',parameter_name='Metallic',default_value=0.);output(metallic,m,'METALLIC')
        if name=='M_EntityGlow':output(mul(m,color,scalar(m,2.7)),m,'EMISSIVE_COLOR')
        finish(m)
    m=material('M_Particle');m.set_editor_property('used_with_instanced_static_meshes',True)
    channels=[expr(m,'MaterialExpressionPerInstanceCustomData',data_index=i,const_default_value=1.) for i in range(3)]
    rg=expr(m,'MaterialExpressionAppendVector');link(channels[0],rg,'A');link(channels[1],rg,'B')
    rgb=expr(m,'MaterialExpressionAppendVector');link(rg,rgb,'A');link(channels[2],rgb,'B')
    varying=expr(m,'MaterialExpressionVertexInterpolator');link(rgb,varying);output(varying,m,'BASE_COLOR');output(mul(m,varying,scalar(m,.5)),m,'EMISSIVE_COLOR');output(scalar(m,.7),m,'ROUGHNESS');finish(m)
    # Useful persistent authored tint instances for item/entity/prop surfaces.
    for name,color,roughness,metalness in [('Bark',(.24,.14,.075,1),.88,0),('Iron',(.64,.69,.72,1),.28,.85),
          ('Gold',(.95,.58,.12,1),.23,.85),('Copper',(.72,.32,.15,1),.34,.75),('Diamond',(.09,.71,.69,1),.20,.4),
          ('Bone',(.76,.75,.57,1),.72,0),('Leather',(.31,.14,.075,1),.86,0)]:
        key='MI_'+name;path=base+'/MaterialInstances/'+key
        mi=eal.load_asset(path) if eal.does_asset_exist(path) else at.create_asset(key,base+'/MaterialInstances',u.MaterialInstanceConstant,u.MaterialInstanceConstantFactoryNew())
        ml.set_material_instance_parent(mi,eal.load_asset(base+'/Materials/M_Entity'))
        ml.set_material_instance_vector_parameter_value(mi,'Tint',u.LinearColor(*color))
        ml.set_material_instance_scalar_parameter_value(mi,'Roughness',roughness);ml.set_material_instance_scalar_parameter_value(mi,'Metallic',metalness);eal.save_loaded_asset(mi)
    map_path='/Game/AstraMinecraft/Maps/AstraWorld'
    eal.make_directory('/Game/AstraMinecraft/Maps')
    levels=u.get_editor_subsystem(u.LevelEditorSubsystem)
    if eal.does_asset_exist(map_path):levels.load_level(map_path)
    else:levels.new_level(map_path)
    actors=u.get_editor_subsystem(u.EditorActorSubsystem)
    for actor in actors.get_all_level_actors():
        if actor.get_actor_label().startswith('ASTRA_'):actors.destroy_actor(actor)
    def spawn(cls,name,location=(0,0,0),rotation=(0,0,0)):
        a=actors.spawn_actor_from_class(cls,u.Vector(*location),u.Rotator(*rotation));a.set_actor_label('ASTRA_'+name);return a
    sky=spawn(u.SkyAtmosphere,'SkyAtmosphere')
    sun=spawn(u.DirectionalLight,'Sun',(0,0,8000),(-35,-35,0));sun.light_component.set_editor_property('mobility',u.ComponentMobility.MOVABLE)
    sun.light_component.set_editor_property('intensity',4.5);sun.light_component.set_editor_property('light_color',u.Color(255,244,221,255))
    sun.light_component.set_editor_property('atmosphere_sun_light',True)
    sky_light=spawn(u.SkyLight,'SkyLight');sky_light.light_component.set_editor_property('mobility',u.ComponentMobility.MOVABLE)
    sky_light.light_component.set_editor_property('intensity',1.3);sky_light.light_component.set_editor_property('real_time_capture',True)
    fog=spawn(u.ExponentialHeightFog,'Fog');fc=fog.get_component_by_class(u.ExponentialHeightFogComponent)
    fc.set_editor_property('fog_density',.0009);fc.set_editor_property('fog_height_falloff',.14)
    fc.set_editor_property('fog_inscattering_luminance',u.LinearColor(.32,.46,.57,1))
    fc.set_volumetric_fog(True)
    pp=spawn(u.PostProcessVolume,'ColorGrade');pp.set_editor_property('unbound',True)
    settings=pp.get_editor_property('settings')
    settings.set_editor_property('override_auto_exposure_method',True);settings.set_editor_property('auto_exposure_method',u.AutoExposureMethod.AEM_MANUAL)
    settings.set_editor_property('override_auto_exposure_bias',True);settings.set_editor_property('auto_exposure_bias',0.)
    settings.set_editor_property('override_auto_exposure_apply_physical_camera_exposure',True);settings.set_editor_property('auto_exposure_apply_physical_camera_exposure',False)
    settings.set_editor_property('override_bloom_intensity',True);settings.set_editor_property('bloom_intensity',.24)
    settings.set_editor_property('override_vignette_intensity',True);settings.set_editor_property('vignette_intensity',.16)
    settings.set_editor_property('override_motion_blur_amount',True);settings.set_editor_property('motion_blur_amount',0.)
    pp.set_editor_property('settings',settings)
    spawn(u.PlayerStart,'PlayerStart',(0,0,6500),(0,15,0))
    world=u.get_editor_subsystem(u.UnrealEditorSubsystem).get_editor_world()
    game_mode=u.load_class(None,'/Script/Unreal_Minecraft.AstraGameMode')
    if not game_mode:raise RuntimeError('AstraGameMode class missing; build Editor target first.')
    world.get_world_settings().set_editor_property('default_game_mode',game_mode)
    levels.save_current_level();eal.save_directory(base,only_if_is_dirty=False,recursive=True)
    manifest=dict(items=len(catalog.ITEMS),blocks=sum(x['block'] for x in catalog.ITEMS),recipes=len(catalog.RECIPES),tiles=len(catalog.TILES),
                  materials=['M_Terrain','M_Glow','M_Water','M_Entity','M_EntityGlow','M_Particle','M_Glass'],map=map_path)
    (ROOT/'Saved/AstraAssetGeneration.json').write_text(json.dumps(manifest,indent=2))
    u.log('ASTRA ASSET GENERATION SUCCESS: '+json.dumps(manifest))

if __name__=='__main__':
    generate_sources()
    if '--source-only' not in sys.argv:generate_unreal()
