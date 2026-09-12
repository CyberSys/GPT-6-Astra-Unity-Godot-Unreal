"""Original deterministic content definitions shared by C++ registry and texture generator."""
from pathlib import Path
import json
import re

ITEMS = []
RECIPES = []
TILES = []

def title(key):
    return key.replace('_', ' ').title().replace('Tnt', 'TNT')

def add(key, color, category='Natural Blocks', block=True, pattern='stone', **kw):
    d = dict(id=len(ITEMS), key=key, name=title(key), category=category, color=color,
             block=block, solid=block, transparent=False, fluid=False, hardness=1.5,
             blast=6, emission=0, stack=64, tool=0, tier=0, durability=0, food=0,
             damage=1, drop=key, use='', mob='', pattern=pattern)
    d.update(kw)
    for face in ('side', 'top', 'bottom'):
        face_pattern = d.get(face+'_pattern', pattern)
        face_color = d.get(face+'_color', color)
        lookup = (key, face_pattern, tuple(face_color))
        existing = next((i for i, t in enumerate(TILES) if t['lookup'] == lookup), None)
        if existing is None:
            existing = len(TILES)
            TILES.append(dict(lookup=lookup, key=key, pattern=face_pattern, color=face_color,
                              emission=d['emission'], transparent=d['transparent'], **{k:v for k,v in kw.items() if k in ('accent',)}))
        d['tile_'+face] = existing
    ITEMS.append(d)
    return d

def item(key, color=(180,180,180), category='Ingredients', **kw):
    return add(key, color, category, block=False, pattern=kw.pop('pattern','item'), hardness=0, **kw)

def recipe(output, ingredients, count=1, station='crafting'):
    RECIPES.append(dict(name=title(output), output=output, ingredients=ingredients, count=count, station=station))

add('air',(255,255,255),block=False,solid=False,transparent=True,hardness=0,drop='',pattern='air')
for key, color, pattern, hardness in [
 ('grass',(86,132,49),'grass_side',.6),('dirt',(123,86,55),'dirt',.5),
 ('coarse_dirt',(112,77,47),'dirt',.5),('podzol',(99,67,38),'grass_side',.5),
 ('mud',(72,65,61),'dirt',.5),('stone',(124,127,127),'stone',1.5),
 ('cobblestone',(110,115,115),'cobble',2),('deepslate',(63,68,73),'stone',3),
 ('cobbled_deepslate',(66,70,78),'cobble',3),('granite',(147,104,90),'stone',1.5),
 ('diorite',(202,203,191),'stone',1.5),('andesite',(137,140,136),'stone',1.5),
 ('tuff',(97,103,88),'stone',1.5),('calcite',(217,214,193),'stone',.75),
 ('sand',(216,200,146),'sand',.5),('red_sand',(185,97,52),'sand',.5),
 ('gravel',(130,125,118),'gravel',.6),('clay',(156,167,177),'dirt',.6),
 ('snow',(231,240,246),'snow',.2),('snow_block',(232,240,244),'snow',.2),
 ('ice',(115,174,211),'ice',.5),('packed_ice',(128,167,211),'ice',.5),
 ('blue_ice',(88,136,208),'ice',2.8),('bedrock',(43,44,43),'bedrock',-1),
 ('obsidian',(39,29,58),'obsidian',50),('crying_obsidian',(65,37,98),'obsidian',50),
 ('farmland',(98,67,38),'furrow',.6),('dirt_path',(151,125,65),'dirt',.65),
 ('moss_block',(82,112,49),'grass',.1),('rooted_dirt',(112,77,47),'bark',.5),
 ('sulfur',(192,173,49),'crystal',1.5),('potent_sulfur',(225,206,60),'crystal',2),
 ('cinnabar',(156,50,43),'ore',2),('sulfur_spike',(208,193,63),'crystal',1),
 ('dripstone_block',(130,99,81),'stone',1.5),('pointed_dripstone',(141,109,85),'crystal',1.5),
 ('sculk',(19,57,65),'sculk',.2),('sculk_catalyst',(31,72,72),'sculk',3),
 ('amethyst_block',(147,98,180),'crystal',1.5),('amethyst_cluster',(178,130,222),'crystal',1.5),
 ('sponge',(190,184,68),'sponge',.6),('wet_sponge',(140,152,56),'sponge',.6),
 ('mushroom_stem',(187,178,149),'bark',.2),('red_mushroom_block',(184,52,41),'mushroom',.2),
 ('brown_mushroom_block',(132,95,74),'mushroom',.2),('pumpkin',(199,116,31),'pumpkin',1),
 ('melon',(104,147,37),'bark',1),('hay_block',(190,163,61),'hay',.5),
 ('honey_block',(201,138,33),'glass',0),('honeycomb_block',(202,133,29),'sponge',.6),
 ('cactus',(59,127,58),'cactus',.4),('bamboo',(133,154,63),'bark',1),
]:
    kw = {}
    if key in ('grass','podzol'):
        kw.update(top_pattern='grass', top_color=(89,139,48) if key=='grass' else (108,83,42),bottom_pattern='dirt',bottom_color=(123,86,55),drop='dirt')
    if key == 'stone': kw['drop']='cobblestone'
    if key == 'deepslate': kw['drop']='cobbled_deepslate'
    if key in ('ice','blue_ice'): kw['transparent']=True
    if key in ('obsidian','crying_obsidian'): kw.update(tool=1,tier=5,blast=1200)
    if key=='bedrock': kw['blast']=3600000
    if key in ('crying_obsidian','amethyst_cluster','sculk_catalyst','potent_sulfur'): kw['emission']=.3
    if pattern in ('stone','cobble','ore','crystal','bedrock'): kw.setdefault('tool',1)
    add(key,color,pattern=pattern,hardness=hardness,**kw)

ores=[('coal',(43,43,42),'coal',1),('copper',(193,126,84),'raw_copper',2),
 ('iron',(203,161,124),'raw_iron',2),('gold',(229,192,45),'raw_gold',4),
 ('redstone',(198,39,33),'redstone',4),('lapis',(43,74,179),'lapis_lazuli',2),
 ('diamond',(76,221,214),'diamond',4),('emerald',(56,202,111),'emerald',4)]
for metal,accent,drop,tier in ores:
    for base in ('','deepslate_'):
        add(base+metal+'_ore',(67,71,76) if base else (126,130,127),pattern='ore',accent=accent,drop=drop,hardness=4.5 if base else 3,tool=1,tier=tier)
    add(metal+'_block',accent,'Building Blocks',pattern='metal' if metal in ('copper','iron','gold') else 'crystal',hardness=5,tool=1,tier=max(1,tier-1))
for metal,color in [('copper',(184,110,72)),('iron',(175,133,102)),('gold',(214,173,48))]:
    add('raw_'+metal+'_block',color,'Building Blocks',pattern='cobble',hardness=5,tool=1,tier=2)
for prefix,color in [('',(190,112,69)),('exposed_',(163,124,82)),('weathered_',(83,137,107)),('oxidized_',(63,147,121))]:
    for suffix in ('cut_copper','chiseled_copper','copper_grate','copper_bulb'):
        add(prefix+suffix,color,'Building Blocks',pattern='metal',hardness=3,tool=1,tier=2,emission=.6 if suffix=='copper_bulb' else 0)

woods=[('oak',(162,126,75),(92,68,40),(68,115,43)),('spruce',(109,79,48),(64,45,29),(45,89,65)),
 ('birch',(207,189,135),(216,211,192),(85,135,54)),('jungle',(174,125,91),(87,72,39),(49,128,45)),
 ('acacia',(176,92,52),(110,103,85),(93,123,49)),('dark_oak',(70,47,28),(48,34,22),(48,81,37)),
 ('mangrove',(134,62,54),(74,61,45),(62,108,45)),('cherry',(221,171,166),(62,36,45),(227,155,180)),
 ('pale_oak',(219,214,196),(107,102,90),(139,147,129)),('bamboo',(194,176,93),(129,145,59),(88,140,55)),
 ('crimson',(122,55,78),(79,28,47),(149,41,51)),('warped',(47,128,124),(48,82,76),(32,140,131))]
for wood,plank,bark,leaf in woods:
    add(wood+'_log',bark,pattern='bark',top_pattern='rings',top_color=plank,bottom_pattern='rings',bottom_color=plank,hardness=2,tool=2)
    add('stripped_'+wood+'_log',plank,'Building Blocks',pattern='bark',top_pattern='rings',hardness=2,tool=2)
    add(wood+'_planks',plank,'Building Blocks',pattern='planks',hardness=2,tool=2)
    add(wood+'_leaves',leaf,pattern='leaves',hardness=.2,transparent=True,drop=wood+'_sapling')
    add(wood+'_sapling',leaf,pattern='plant',hardness=0,solid=False,transparent=True,use='sapling')
    # Geometry is voxel-sized unless the runtime provides a corresponding shape.
    for suffix in ('stairs','slab','door','trapdoor','fence','fence_gate','button','pressure_plate','shelf'):
        cat='Redstone Blocks' if suffix in ('button','pressure_plate') else 'Building Blocks'
        use='door' if suffix in ('door','trapdoor','fence_gate') else 'switch' if suffix in ('button','pressure_plate') else ''
        add(wood+'_'+suffix,plank,cat,pattern='door' if suffix=='door' else 'planks',hardness=2,tool=2,use=use)
    recipe(wood+'_planks',[(wood+'_log',1)],4,'inventory')
    recipe('stick',[(wood+'_planks',2)],4,'inventory')
    recipe('crafting_table',[(wood+'_planks',4)],1,'inventory')
    recipe('chest',[(wood+'_planks',8)])
    recipe(wood+'_stairs',[(wood+'_planks',6)],4)
    recipe(wood+'_slab',[(wood+'_planks',3)],6)
    recipe(wood+'_door',[(wood+'_planks',6)],3)
    recipe(wood+'_trapdoor',[(wood+'_planks',6)],2)
    recipe(wood+'_fence',[(wood+'_planks',4),('stick',2)],3)
    recipe(wood+'_fence_gate',[(wood+'_planks',2),('stick',4)])
    recipe(wood+'_button',[(wood+'_planks',1)],1,'inventory')
    recipe(wood+'_pressure_plate',[(wood+'_planks',2)],1,'inventory')
    recipe(wood+'_shelf',[(wood+'_planks',6)],6)

for family,color in [('stone',(129,131,127)),('deepslate',(64,67,73)),('andesite',(132,136,131)),
 ('granite',(150,106,92)),('diorite',(205,203,193)),('tuff',(103,108,91)),('sandstone',(210,193,136)),
 ('red_sandstone',(190,105,57)),('blackstone',(42,41,49)),('end_stone',(218,219,162)),
 ('quartz',(226,220,209)),('purpur',(154,112,164)),('sulfur',(187,171,57)),('cinnabar',(154,52,46))]:
    for suffix,pattern in [('bricks','bricks'),('tiles','tiles'),('stairs','bricks'),('slab','bricks'),('wall','cobble')]:
        add(family+'_'+suffix,color,'Building Blocks',pattern=pattern,hardness=2,tool=1)
        ingredient=family if any(x['key']==family for x in ITEMS) else 'stone'
        recipe(family+'_'+suffix,[(ingredient,4)],4,'stonecutter')

for key,color,pattern in [
 ('netherrack',(112,45,43),'nether'),('soul_sand',(86,64,51),'soul'),('soul_soil',(76,56,44),'soul'),
 ('basalt',(72,72,77),'bark'),('blackstone',(42,42,49),'stone'),('magma',(94,37,20),'magma'),
 ('glowstone',(210,167,73),'glow'),('nether_quartz_ore',(111,44,41),'ore'),
 ('nether_gold_ore',(112,47,43),'ore'),('ancient_debris',(88,59,54),'debris'),
 ('crimson_nylium',(119,28,43),'grass'),('warped_nylium',(24,131,125),'grass'),
 ('shroomlight',(239,146,61),'glow'),('nether_bricks',(59,29,34),'bricks'),
 ('red_nether_bricks',(91,27,30),'bricks'),('end_stone',(219,221,169),'end'),
 ('purpur',(157,117,165),'tiles'),('chorus_plant',(102,73,110),'bark'),
 ('chorus_flower',(177,144,185),'flower')]:
    kw = dict(tool=1)
    if key in ('glowstone','shroomlight','magma'):kw['emission']=1
    if key=='nether_quartz_ore':kw.update(accent=(239,230,201),drop='quartz')
    if key=='nether_gold_ore':kw.update(accent=(234,188,53),drop='gold_nugget')
    if key=='ancient_debris':kw.update(tier=5,hardness=30,blast=1200)
    add(key,color,pattern=pattern,**kw)

for key,color,pattern,use in [
 ('crafting_table',(144,104,57),'crafting','crafting'),('furnace',(109,113,112),'furnace','furnace'),
 ('blast_furnace',(89,97,101),'furnace','furnace'),('smoker',(109,83,58),'furnace','furnace'),
 ('chest',(161,108,39),'chest','container'),('trapped_chest',(155,86,40),'chest','container'),
 ('barrel',(121,92,49),'barrel','container'),('ender_chest',(38,72,72),'chest','container'),
 ('shulker_box',(148,102,155),'chest','container'),('copper_chest',(171,104,66),'chest','container'),
 ('anvil',(75,76,78),'anvil','anvil'),('enchanting_table',(67,39,76),'enchanting','enchanting'),
 ('brewing_stand',(129,104,52),'brewing','brewing'),('smithing_table',(64,51,47),'crafting','smithing'),
 ('stonecutter',(139,140,132),'crafting','stonecutter'),('loom',(155,121,77),'crafting',''),
 ('grindstone',(124,120,108),'stone','anvil'),('composter',(107,81,41),'barrel','composter'),
 ('lectern',(161,126,73),'books',''),('bookshelf',(162,122,64),'books',''),
 ('chiseled_bookshelf',(146,115,66),'books','container'),('bed',(176,43,44),'bed','bed'),
 ('torch',(216,159,59),'torch',''),('soul_torch',(56,198,212),'torch',''),
 ('lantern',(240,171,65),'lantern',''),('copper_torch',(215,124,60),'torch',''),
 ('copper_lantern',(214,133,59),'lantern',''),('campfire',(141,91,36),'campfire',''),
 ('ladder',(163,120,62),'ladder',''),('scaffolding',(185,167,92),'ladder',''),
 ('glass',(186,218,224),'glass',''),('glass_pane',(193,223,230),'glass',''),
 ('tnt',(188,48,35),'tnt','tnt'),('jukebox',(128,79,49),'jukebox',''),
 ('spawner',(48,62,66),'bars','spawner'),('beacon',(92,214,215),'beacon','beacon'),
 ('respawn_anchor',(51,39,69),'obsidian','anchor'),('end_portal_frame',(76,112,102),'end_frame','end_frame'),
 ('end_crystal',(204,113,231),'crystal','crystal'),('wither_skeleton_skull',(50,49,50),'skull','skull'),
 ('iron_bars',(146,149,143),'bars',''),('copper_bars',(176,112,71),'bars',''),
 ('chain',(96,100,102),'bars',''),('rail',(118,103,79),'rail','rail'),
 ('powered_rail',(195,133,43),'rail','rail'),('creaking_heart',(177,99,42),'heart','')]:
    kw=dict(hardness=2.5,use=use)
    if key in ('torch','soul_torch','lantern','copper_torch','copper_lantern','campfire','beacon','end_crystal','respawn_anchor'):
        kw['emission']=1
    if pattern in ('glass','bars','ladder','torch','lantern','brewing','rail'):
        kw['transparent']=True
    if key in ('torch','soul_torch','copper_torch','ladder','rail','powered_rail'): kw['solid']=False
    if key=='end_portal_frame':kw.update(hardness=-1,blast=3600000)
    add(key,color,'Functional Blocks',pattern=pattern,**kw)

for key,color,pattern in [('redstone_wire',(174,28,25),'wire'),('lever',(123,113,93),'lever'),
 ('stone_button',(125,128,124),'stone'),('stone_pressure_plate',(134,136,130),'stone'),
 ('redstone_torch',(183,36,26),'torch'),('redstone_lamp',(134,83,33),'lamp'),
 ('repeater',(149,135,113),'repeater'),('comparator',(151,139,116),'repeater'),
 ('piston',(137,133,112),'piston'),('sticky_piston',(109,143,87),'piston'),
 ('observer',(115,119,116),'observer'),('target',(219,189,159),'target'),
 ('dispenser',(111,116,110),'dispenser'),('dropper',(110,115,108),'dispenser'),('hopper',(75,78,82),'hopper')]:
    add(key,color,'Redstone Blocks',pattern=pattern,solid=key not in ('redstone_wire','redstone_torch'),
        use='switch' if key in ('lever','stone_button','stone_pressure_plate') else 'redstone',emission=.2 if key=='redstone_torch' else 0)

colors=[('white',(229,229,215)),('orange',(222,125,40)),('magenta',(175,71,166)),('light_blue',(86,163,206)),
 ('yellow',(227,193,48)),('lime',(127,184,40)),('pink',(225,151,173)),('gray',(69,73,75)),
 ('light_gray',(153,155,151)),('cyan',(36,137,145)),('purple',(110,58,160)),('blue',(51,71,167)),
 ('brown',(108,73,43)),('green',(79,110,38)),('red',(160,46,41)),('black',(34,36,42))]
for color,rgb in colors:
    for suffix,pattern in [('wool','wool'),('concrete','concrete'),('terracotta','clay'),('stained_glass','glass')]:
        add(color+'_'+suffix,rgb,'Colored Blocks',pattern=pattern,hardness=.8 if suffix=='wool' else 1.5,transparent=suffix=='stained_glass')
    item(color+'_dye',rgb)
    recipe(color+'_wool',[('white_wool',1),(color+'_dye',1)],1,'inventory')
    recipe(color+'_concrete',[('sand',4),('gravel',4),(color+'_dye',1)],8)
    recipe(color+'_stained_glass',[('glass',8),(color+'_dye',1)],8)

for key,color,food in [('wheat_crop',(159,163,51),0),('carrot_crop',(76,139,45),0),('potato_crop',(90,140,49),0),
 ('nether_wart',(127,34,42),0),('sugar_cane',(117,167,71),0),('short_grass',(75,130,49),0),
 ('fern',(57,114,51),0),('dandelion',(230,201,42),0),('poppy',(197,42,39),0),
 ('blue_orchid',(77,170,218),0),('pink_petals',(226,143,172),0),('brown_mushroom',(138,99,75),0),
 ('red_mushroom',(189,48,40),0),('lily_pad',(54,107,40),0),('kelp',(61,118,45),0),
 ('seagrass',(59,131,78),0),('sweet_berry_bush',(72,117,46),0)]:
    add(key,color,pattern='plant',solid=False,transparent=True,hardness=0,drop='wheat_seeds' if key=='wheat_crop' else 'carrot' if key=='carrot_crop' else 'potato' if key=='potato_crop' else key)
for key,color,emission in [('water',(43,122,182),0),('lava',(226,98,18),1.8),
 ('nether_portal',(117,35,192),1),('end_portal',(24,44,52),.5),('end_gateway',(59,40,100),1),('fire',(240,146,35),1)]:
    add(key,color,pattern='water' if key=='water' else 'lava' if key=='lava' else 'portal',
        fluid=key in ('water','lava'),solid=False,transparent=True,hardness=-1,emission=emission,drop='',use=key)

for key,color in [('stick',(139,99,50)),('coal',(40,40,39)),('charcoal',(52,43,35)),('raw_copper',(181,112,77)),
 ('raw_iron',(191,147,116)),('raw_gold',(218,172,45)),('copper_ingot',(194,121,77)),('iron_ingot',(207,206,198)),
 ('gold_ingot',(235,191,47)),('netherite_ingot',(79,69,67)),('netherite_scrap',(113,82,73)),('iron_nugget',(179,180,171)),
 ('gold_nugget',(224,181,48)),('diamond',(79,218,215)),('emerald',(54,198,104)),('redstone',(185,30,23)),
 ('lapis_lazuli',(45,73,165)),('quartz',(221,216,199)),('amethyst_shard',(177,129,218)),('flint',(65,69,70)),
 ('string',(210,207,185)),('leather',(134,82,44)),('feather',(231,232,220)),('bone',(218,216,191)),
 ('gunpowder',(88,83,76)),('blaze_rod',(222,159,43)),('blaze_powder',(229,158,36)),('ghast_tear',(196,211,212)),
 ('slime_ball',(113,174,58)),('magma_cream',(220,130,38)),('shulker_shell',(149,102,165)),('nether_star',(224,230,196)),
 ('paper',(228,222,206)),('book',(142,82,48)),('wheat',(202,184,90)),('clay_ball',(160,170,180)),
 ('brick',(176,84,60)),('nether_brick',(86,40,40)),('bowl',(151,104,53)),('glass_bottle',(158,198,213)),
 ('honeycomb',(217,160,39)),('echo_shard',(44,136,145)),('sulfur_dust',(209,190,50)),('netherite_upgrade_template',(160,81,71))]:
    item(key,color)

tiers=[('wood',1,(157,117,66),'oak_planks',59),('stone',2,(133,137,130),'cobblestone',131),
 ('copper',3,(205,127,78),'copper_ingot',190),('iron',4,(205,209,206),'iron_ingot',250),
 ('gold',2,(236,194,50),'gold_ingot',32),('diamond',5,(82,220,213),'diamond',1561),
 ('netherite',6,(83,75,77),'netherite_ingot',2031)]
for tier,level,color,material,dur in tiers:
    for tool,kind,quantity,sticks,damage in [('pickaxe',1,3,2,2),('axe',2,3,2,5),('shovel',3,1,2,2),
         ('hoe',5,2,2,1),('sword',4,2,1,4),('spear',7,1,2,4)]:
        key=tier+'_'+tool
        item(key,color,'Combat' if kind in (4,7) else 'Tools & Utilities',tool=kind,tier=level,durability=dur,stack=1,damage=damage+level,
             use='spear' if kind==7 else 'hoe' if kind==5 else '')
        if tier=='netherite':recipe(key,[('diamond_'+tool,1),('netherite_ingot',1),('netherite_upgrade_template',1)],1,'smithing')
        else:recipe(key,[(material,quantity),('stick',sticks)])
    if tier not in ('wood','stone'):
        for armor,quantity,mult in [('helmet',5,11),('chestplate',8,16),('leggings',7,15),('boots',4,13)]:
            item(tier+'_'+armor,color,'Combat',use='armor',tier=level,durability=mult*max(5,level*4),stack=1)
            if tier=='netherite':recipe(tier+'_'+armor,[('diamond_'+armor,1),('netherite_ingot',1),('netherite_upgrade_template',1)],1,'smithing')
            else:recipe(tier+'_'+armor,[(material,quantity)])
for armor,quantity in [('helmet',5),('chestplate',8),('leggings',7),('boots',4)]:
    item('leather_'+armor,(140,89,52),'Combat',use='armor',tier=1,durability=80,stack=1)
    recipe('leather_'+armor,[('leather',quantity)])

for key,color,use in [('flint_and_steel',(129,132,122),'flint_and_steel'),('bucket',(181,188,189),'bucket'),
 ('water_bucket',(76,145,205),'water_bucket'),('lava_bucket',(225,112,27),'lava_bucket'),
 ('milk_bucket',(223,224,211),'milk_bucket'),('ender_eye',(66,168,136),'ender_eye'),
 ('ender_pearl',(42,130,117),'ender_pearl'),('bone_meal',(220,219,195),'bone_meal'),
 ('wheat_seeds',(100,142,53),'seeds'),('pumpkin_seeds',(207,193,158),'seeds'),('melon_seeds',(110,87,62),'seeds'),
 ('bow',(158,114,58),'bow'),('crossbow',(143,96,49),'crossbow'),('shield',(140,109,67),'shield'),
 ('trident',(60,165,158),'trident'),('shears',(185,188,182),'shears'),('fishing_rod',(137,101,61),'fishing'),
 ('compass',(181,186,187),'compass'),('clock',(222,190,77),'clock'),('boat',(149,111,61),'boat'),
 ('minecart',(135,144,144),'minecart'),('saddle',(130,74,44),'saddle'),('elytra',(162,163,181),'elytra'),
 ('firework_rocket',(199,80,70),'firework'),('arrow',(185,176,145),'arrow'),('name_tag',(196,169,113),'name_tag')]:
    item(key,color,'Combat' if key in ('bow','crossbow','shield','trident','arrow') else 'Tools & Utilities',use=use,
         stack=64 if key in ('bone_meal','wheat_seeds','pumpkin_seeds','melon_seeds','arrow','firework_rocket','ender_eye') else 16 if key=='ender_pearl' else 1,
         tool=6 if key in ('bow','crossbow') else 8 if key=='shears' else 0,durability=384 if key in ('bow','crossbow') else 238 if key=='shears' else 432 if key=='elytra' else 0,
         damage=8 if key=='trident' else 5 if key in ('bow','crossbow') else 1)
for key,color,food in [('apple',(192,48,35),4),('bread',(177,128,62),5),('raw_beef',(177,65,52),3),
 ('cooked_beef',(110,63,39),8),('raw_porkchop',(214,142,139),3),('cooked_porkchop',(159,104,65),8),
 ('raw_chicken',(216,178,152),2),('cooked_chicken',(179,119,63),6),('raw_mutton',(174,70,65),2),
 ('cooked_mutton',(118,65,42),6),('cod',(171,151,122),2),('cooked_cod',(170,143,98),5),
 ('salmon',(198,107,82),2),('cooked_salmon',(173,96,65),6),('potato',(181,146,79),1),
 ('baked_potato',(183,143,65),5),('carrot',(226,127,37),3),('golden_carrot',(231,182,38),6),
 ('golden_apple',(229,186,41),4),('sweet_berries',(175,48,48),2),('rotten_flesh',(131,93,51),4),
 ('chorus_fruit',(153,106,164),4),('dried_kelp',(66,89,44),1),('cookie',(168,120,56),2),
 ('pumpkin_pie',(192,126,51),8),('mushroom_stew',(156,123,82),6)]:
    item(key,color,'Food & Drinks',food=food,use='food')
for effect,color in [('water',(110,174,216)),('awkward',(131,172,196)),('healing',(225,65,106)),
 ('regeneration',(217,112,168)),('strength',(166,66,49)),('speed',(100,185,213)),
 ('fire_resistance',(225,166,50)),('night_vision',(112,85,185))]:
    item(effect+'_potion',color,'Food & Drinks',stack=1,use='potion')

# All names are shared with the data-driven entity roster; bosses remain directly test-spawnable.
MOBS='pig cow sheep chicken villager horse wolf iron_golem zombie skeleton creeper spider enderman slime witch drowned ghast blaze piglin zombified_piglin hoglin magma_cube wither_skeleton strider shulker ender_dragon wither end_crystal cat fox goat donkey llama camel mooshroom panda polar_bear rabbit frog turtle bee allay bat parrot squid glow_squid cod salmon pufferfish axolotl copper_golem snow_golem warden creaking guardian ravager pillager vindicator evoker husk stray bogged phantom silverfish endermite sulfur_cube'.split()
for i,mob in enumerate(MOBS):
    color=(70+(i*53)%150,65+(i*79)%150,60+(i*37)%150)
    item(mob+'_spawn_egg',color,'Spawn Eggs',use='spawn_egg',mob=mob,pattern='egg')

for out,ingredients,count in [
 ('furnace',[('cobblestone',8)],1),('torch',[('coal',1),('stick',1)],4),
 ('bed',[('white_wool',3),('oak_planks',3)],1),('ladder',[('stick',7)],3),
 ('bucket',[('iron_ingot',3)],1),('flint_and_steel',[('iron_ingot',1),('flint',1)],1),
 ('bow',[('stick',3),('string',3)],1),('arrow',[('flint',1),('stick',1),('feather',1)],4),
 ('crossbow',[('stick',3),('string',2),('iron_ingot',1)],1),('shield',[('oak_planks',6),('iron_ingot',1)],1),
 ('shears',[('iron_ingot',2)],1),('fishing_rod',[('stick',3),('string',2)],1),
 ('compass',[('iron_ingot',4),('redstone',1)],1),('clock',[('gold_ingot',4),('redstone',1)],1),
 ('minecart',[('iron_ingot',5)],1),('boat',[('oak_planks',5)],1),('rail',[('iron_ingot',6),('stick',1)],16),
 ('powered_rail',[('gold_ingot',6),('stick',1),('redstone',1)],6),
 ('tnt',[('gunpowder',5),('sand',4)],1),('ender_chest',[('obsidian',8),('ender_eye',1)],1),
 ('ender_eye',[('ender_pearl',1),('blaze_powder',1)],1),('blaze_powder',[('blaze_rod',1)],2),
 ('end_crystal',[('glass',7),('ender_eye',1),('ghast_tear',1)],1),
 ('beacon',[('glass',5),('nether_star',1),('obsidian',3)],1),('firework_rocket',[('paper',1),('gunpowder',1)],3),
 ('blast_furnace',[('iron_ingot',5),('furnace',1),('stone',3)],1),('smoker',[('furnace',1),('oak_log',4)],1),
 ('smithing_table',[('iron_ingot',2),('oak_planks',4)],1),('anvil',[('iron_block',3),('iron_ingot',4)],1),
 ('enchanting_table',[('book',1),('diamond',2),('obsidian',4)],1),('brewing_stand',[('blaze_rod',1),('cobblestone',3)],1),
 ('bookshelf',[('book',3),('oak_planks',6)],1),('book',[('paper',3),('leather',1)],1),
 ('paper',[('sugar_cane',3)],3),('bread',[('wheat',3)],1),('bone_meal',[('bone',1)],3),
 ('glass_bottle',[('glass',3)],3),('golden_apple',[('apple',1),('gold_ingot',8)],1),
 ('golden_carrot',[('carrot',1),('gold_nugget',8)],1),('gold_nugget',[('gold_ingot',1)],9),
 ('lantern',[('iron_nugget',8),('torch',1)],1),('iron_nugget',[('iron_ingot',1)],9),
 ('campfire',[('stick',3),('coal',1),('oak_log',3)],1),('barrel',[('oak_planks',6),('oak_slab',2)],1),
 ('copper_chest',[('chest',1),('copper_ingot',8)],1),('stonecutter',[('stone',3),('iron_ingot',1)],1),
 ('lever',[('cobblestone',1),('stick',1)],1),('redstone_wire',[('redstone',1)],1),
 ('redstone_torch',[('redstone',1),('stick',1)],1),('redstone_lamp',[('glowstone',1),('redstone',4)],1),
 ('piston',[('oak_planks',3),('cobblestone',4),('iron_ingot',1),('redstone',1)],1),
 ('sticky_piston',[('piston',1),('slime_ball',1)],1),('repeater',[('stone',3),('redstone_torch',2),('redstone',1)],1),
 ('hopper',[('iron_ingot',5),('chest',1)],1),('dispenser',[('cobblestone',7),('bow',1),('redstone',1)],1),
 ('dropper',[('cobblestone',7),('redstone',1)],1),('netherite_ingot',[('netherite_scrap',4),('gold_ingot',4)],1),
 ('shulker_box',[('shulker_shell',2),('chest',1)],1),('magma_cream',[('slime_ball',1),('blaze_powder',1)],1),
 ('mushroom_stew',[('bowl',1),('red_mushroom',1),('brown_mushroom',1)],1),
 ('bowl',[('oak_planks',3)],4),('netherite_upgrade_template',[('diamond',7),('netherrack',1),('netherite_upgrade_template',1)],2)]:
    recipe(out,ingredients,count)
for raw,cooked in [('raw_iron','iron_ingot'),('raw_copper','copper_ingot'),('raw_gold','gold_ingot'),
 ('sand','glass'),('cobblestone','stone'),('ancient_debris','netherite_scrap'),('clay_ball','brick'),
 ('netherrack','nether_brick'),('raw_beef','cooked_beef'),('raw_porkchop','cooked_porkchop'),
 ('raw_chicken','cooked_chicken'),('raw_mutton','cooked_mutton'),('cod','cooked_cod'),
 ('salmon','cooked_salmon'),('potato','baked_potato'),('oak_log','charcoal'),('kelp','dried_kelp')]:
    recipe(cooked,[(raw,1),('coal',1)],1,'furnace')
recipe('awkward_potion',[('water_potion',1),('nether_wart',1),('blaze_powder',1)],1,'brewing')
for effect,ingredient in [('healing','glistering_melon'),('regeneration','ghast_tear'),('strength','blaze_powder'),
 ('speed','sugar'),('fire_resistance','magma_cream'),('night_vision','golden_carrot')]:
    if not any(i['key']==ingredient for i in ITEMS):item(ingredient,(207,178,94))
    recipe(effect+'_potion',[('awkward_potion',1),(ingredient,1),('blaze_powder',1)],1,'brewing')
recipe('water_potion',[('glass_bottle',1),('water_bucket',1)],1,'inventory')
recipe('sugar',[('sugar_cane',1)],1,'inventory')
recipe('glistering_melon',[('melon',1),('gold_nugget',8)])
for metal,_,drop,_ in ores:
    ing=metal+'_ingot' if metal in ('copper','iron','gold') else 'lapis_lazuli' if metal=='lapis' else metal
    recipe(metal+'_block',[(ing,9)])
    recipe(ing,[(metal+'_block',1)],9,'inventory')

add('wheat_mature',(204,182,70),pattern='plant',solid=False,transparent=True,hardness=0,drop='wheat')
add('piston_head',(145,129,99),'Redstone Blocks',pattern='piston',hardness=1.5)

item('prismarine_shard',(96,169,153))

# Harvest constraints are separate from speed preferences: dirt remains hand-mineable.
for definition in ITEMS:
    if definition['block'] and definition['tool']==1 and definition['tier']==0:definition['tier']=1
    if definition['block'] and definition['pattern'] in ('dirt','sand','gravel','clay','snow','furrow','grass_side'):
        definition['tool']=3

def write_cpp(root):
    keys=[i['key'] for i in ITEMS]
    assert len(keys)==len(set(keys)), 'Duplicate content key'
    assert len(TILES)<=1024, len(TILES)
    for index,definition in enumerate(ITEMS):
        assert definition['id']==index
        assert not definition['drop'] or definition['drop'] in keys, ('Invalid drop',definition['key'],definition['drop'])
        assert definition['stack']>=1 and all(0<=definition['tile_'+face]<len(TILES) for face in ('side','top','bottom'))
    assert set(d['mob'] for d in ITEMS if d['use']=='spawn_egg')==set(MOBS)

    for r in RECIPES:
        assert r['output'] in keys, r
        for ing,n in r['ingredients']:assert ing in keys and n>0,(r,ing)
    q=lambda s:'TEXT('+json.dumps(s)+')'
    b=lambda v:'true' if v else 'false'
    lines=['// Generated by Scripts/astra_catalog.py. Original project-owned content.','#include "AstraRegistry.h"','',
      'namespace Astra {','const TArray<FAstraItemDef>& Items() {','    static const TArray<FAstraItemDef> Catalog = [] {',
      '        TArray<FAstraItemDef> Out;','        Out.Reserve(%d);'%len(ITEMS)]
    for d in ITEMS:
        rgb=d['color']
        lines.extend(['        { FAstraItemDef D;',
         f'          D.Id={d["id"]}; D.Key={q(d["key"])}; D.Name={q(d["name"])}; D.Category={q(d["category"])};',
         f'          D.Color=FLinearColor(FColor({rgb[0]},{rgb[1]},{rgb[2]})); D.bBlock={b(d["block"])}; D.bSolid={b(d["solid"])}; D.bTransparent={b(d["transparent"])}; D.bFluid={b(d["fluid"])};',
         f'          D.Hardness={float(d["hardness"])}f; D.BlastResistance={float(d["blast"])}f; D.Emission={float(d["emission"])}f;',
         f'          D.TileSide={d["tile_side"]}; D.TileTop={d["tile_top"]}; D.TileBottom={d["tile_bottom"]}; D.StackSize={d["stack"]}; D.Tool={d["tool"]}; D.Tier={d["tier"]};',
         f'          D.Durability={d["durability"]}; D.Food={d["food"]}; D.Damage={float(d["damage"])}f; D.Drop={q(d["drop"])}; D.Use={q(d["use"])}; D.Mob={q(d["mob"])};',
         '          Out.Add(MoveTemp(D)); }'])
    lines.extend(['        return Out;','    }();','    return Catalog;','}',
      'const FAstraItemDef& Def(int32 Id) { const auto& All=Items(); return All.IsValidIndex(Id)?All[Id]:All[0]; }',
      'int32 Find(const FString& Key) { static const TMap<FString,int32> Index=[] { TMap<FString,int32> M; for(const auto& D:Items()) M.Add(D.Key,D.Id); return M; }(); const int32* Id=Index.Find(Key.ToLower()); return Id?*Id:0; }',
      'const TArray<FAstraRecipe>& Recipes() { static const TArray<FAstraRecipe> Book=[] { TArray<FAstraRecipe> Out;'])
    for r in RECIPES:
        lines.append('    { FAstraRecipe R; R.Name=%s; R.Station=%s; R.Output=%s; R.Count=%d;'%(q(r['name']),q(r['station']),q(r['output']),r['count']))
        for ingredient,count in r['ingredients']:lines.append('      R.Ingredients.Emplace(%s,%d);'%(q(ingredient),count))
        lines.append('      Out.Add(MoveTemp(R)); }')
    lines.extend(['    return Out; }(); return Book; }',
      'FIntVector Cell(const FVector& P) { return FIntVector(FMath::FloorToInt(P.X/BlockSize),FMath::FloorToInt(P.Y/BlockSize),FMath::FloorToInt(P.Z/BlockSize)); }',
      'FVector Center(const FIntVector& P) { return (FVector(P)+FVector(.5))*BlockSize; }','}'])
    source='\n'.join(lines)+'\n'
    # MSVC optimization has a function complexity limit: emit small append helpers.
    item_blocks=re.findall(r'        \{ FAstraItemDef D;.*?Out.Add\(MoveTemp\(D\)\); \}',source,re.S)
    recipe_blocks=re.findall(r'    \{ FAstraRecipe R;.*?Out.Add\(MoveTemp\(R\)\); \}',source,re.S)
    helpers=[]
    for prefix,blocks,typ in [('Items',item_blocks,'FAstraItemDef'),('Recipes',recipe_blocks,'FAstraRecipe')]:
        calls=[]
        for start in range(0,len(blocks),40):
            name='Append'+prefix+str(start//40)
            helpers.append('static void '+name+'(TArray<'+typ+'>& Out) {\n'+'\n'.join(blocks[start:start+40])+'\n}')
            calls.append('        '+name+'(Out);')
        source=source.replace('\n'.join(blocks),'\n'.join(calls))
    source=source.replace('namespace Astra {','namespace Astra {\n'+'\n'.join(helpers),1)
    (root/'Source/Unreal_Minecraft/AstraRegistry.cpp').write_text(source,encoding='utf-8')
    (root/'Scripts/asset_manifest.json').write_text(json.dumps(dict(items=ITEMS,tiles=TILES,recipes=RECIPES),indent=2),encoding='utf-8')
    print('Catalog:',len(ITEMS),'items;',sum(x['block'] for x in ITEMS),'blocks;',len(RECIPES),'recipes;',len(TILES),'tiles')

if __name__=='__main__':write_cpp(Path(__file__).resolve().parents[1])
