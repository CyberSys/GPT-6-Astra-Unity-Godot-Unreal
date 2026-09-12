extends RefCounted
class_name GameRegistry

## Original procedural content, independent of imported third-party resources.
const TILE := 16
const COLS := 32
var blocks: Array[Dictionary] = []
var items: Dictionary = {}
var recipes: Array[Dictionary] = []
var mob_defs: Dictionary = {}
var biomes: Dictionary = {}
var dimensions: Dictionary = {}
var structures: Dictionary = {}
var effects: Dictionary = {}
var enchantments: Dictionary = {}
var loot_tables: Dictionary = {}
var atlas: Texture2D
var atlas_image: Image
var _ids: Dictionary = {}
var _tiles: Array[Dictionary] = []
var _icons: Dictionary = {}
var _item_images: Dictionary = {}
var _materials: Dictionary = {}
var _meshes: Dictionary = {}
var _ready := false

func setup() -> void:
	if _ready:
		return
	_ready = true
	_register_blocks()
	_register_items()
	_register_mobs()
	_register_recipes()
	_register_world_data()
	_build_atlas()

func id(key: String) -> int:
	return int(_ids.get(key, 0))

func block(number: int) -> Dictionary:
	return blocks[number] if number >= 0 and number < blocks.size() else blocks[0]

func item(key: String) -> Dictionary:
	return items.get(key, {"key":key,"name":key.capitalize(),"category":"Ingredients","stack":64,"block":-1,"tool":"","tier":0,"durability":0,"damage":1.0,"food":0.0,"spawn_mob":""})

func _block(key: String, color: Color, pattern: String = "stone", category: String = "Building Blocks", options: Dictionary = {}) -> void:
	var n := blocks.size()
	_ids[key] = n
	var definition := {"key":key,"name":key.capitalize(),"color":color,"solid":true,"transparent":false,"hardness":1.5,"tool":"pickaxe","tier":0,"drop":key,"category":category,"emission":0.0,"fluid":false,"blast_resistance":6.0,"pattern":pattern}
	definition.merge(options, true)
	var side := _tile(color, pattern, key)
	var top := side
	var bottom := side
	if pattern == "grass":
		top = _tile(color, "grass_top", key)
		bottom = _tile(Color("795239"), "dirt", key)
	elif pattern == "log":
		top = _tile(color.lightened(0.16), "rings", key)
		bottom = top
	elif pattern == "machine" or pattern == "chest" or pattern == "bookshelf":
		top = _tile(color, "panels", key)
		bottom = top
	elif pattern == "farmland":
		top = _tile(color, "farmland_top", key)
		bottom = _tile(color, "dirt", key)
	definition["tiles"] = [side,side,top,bottom,side,side]
	blocks.append(definition)
	if n > 0 and not key in ["lever_on","redstone_lamp_on","end_portal_frame_filled","wheat_mature"]:
		_item(key, category, color, {"block":n,"pattern":pattern})

func _item(key: String, category: String, color: Color, options: Dictionary = {}) -> void:
	var definition := {"key":key,"name":key.capitalize(),"category":category,"stack":64,"block":-1,"tool":"","tier":0,"durability":0,"damage":1.0,"food":0.0,"saturation":0.0,"spawn_mob":"","color":color}
	definition.merge(options, true)
	items[key] = definition

func _tile(color: Color, pattern: String, key: String) -> int:
	var n := _tiles.size()
	_tiles.append({"color":color,"pattern":pattern,"key":key})
	return n

func _register_blocks() -> void:
	_block("air", Color.TRANSPARENT, "empty", "Natural Blocks", {"solid":false,"transparent":true,"hardness":0.0,"drop":""})
	var natural := {
		"grass":["679944","grass"],"dirt":["805638","dirt"],"coarse_dirt":["795038","dirt"],"podzol":["966137","grass"],"mud":["494148","dirt"],
		"stone":["878985","stone"],"cobblestone":["777e7b","cobble"],"deepslate":["45484e","stone"],"cobbled_deepslate":["3e444b","cobble"],
		"granite":["a37869","stone"],"diorite":["b4b5b0","stone"],"andesite":["808584","stone"],"tuff":["666d64","cobble"],"calcite":["d7d7cd","stone"],
		"sand":["dfca8f","sand"],"red_sand":["bd6b32","sand"],"gravel":["8a8682","gravel"],"clay":["929fba","dirt"],"snow":["eaf3f1","sand"],"snow_block":["e6f0f3","sand"],
		"ice":["80acd8","glass"],"packed_ice":["78a4d1","stone"],"blue_ice":["5596c5","stone"],"bedrock":["323336","bedrock"],"obsidian":["291e3c","obsidian"],"crying_obsidian":["46306b","obsidian"],
		"moss_block":["648338","grass_top"],"rooted_dirt":["8f6140","dirt"],"dripstone_block":["98765f","stone"],"sponge":["c3ba3e","sponge"],
		"netherrack":["793b3b","nether"],"soul_sand":["624938","soul"],"soul_soil":["554239","dirt"],"basalt":["525153","log"],"blackstone":["35333c","cobble"],"magma":["a14a28","magma"],
		"glowstone":["ddb768","glow"],"crimson_nylium":["9b3545","grass"],"warped_nylium":["2c9c93","grass"],"shroomlight":["f6aa58","glow"],"end_stone":["dbdc9b","end"],"purpur":["ae7daa","brick"],
		"sulfur":["d1c94c","crystal"],"potent_sulfur":["e8eb52","glow"],"cinnabar":["b63a34","crystal"],"sculk":["16454a","sculk"],"sculk_catalyst":["1c6464","sculk"],"amethyst_block":["9867bc","crystal"]}
	for key in natural:
		var opt := {}
		if key in ["grass","dirt","coarse_dirt","podzol","mud","sand","red_sand","gravel","clay","snow","snow_block","moss_block","rooted_dirt","soul_sand","soul_soil"]:
			opt = {"tool":"shovel","hardness":0.55}
		if key == "grass": opt["drop"] = "dirt"
		if key == "stone": opt["drop"] = "cobblestone"
		if key == "bedrock": opt["hardness"] = -1.0
		if key in ["obsidian","crying_obsidian"]: opt.merge({"hardness":12.0,"tier":5})
		if key == "ice": opt.merge({"transparent":true,"hardness":0.5})
		if key in ["glowstone","magma","shroomlight","potent_sulfur"]: opt["emission"] = 1.0
		_block(key, Color(natural[key][0]), natural[key][1], "Natural Blocks", opt)
	_block("water", Color("397aceab"), "water", "Natural Blocks", {"solid":false,"transparent":true,"fluid":true,"hardness":-1.0,"drop":""})
	_block("lava", Color("fa781c"), "lava", "Natural Blocks", {"solid":false,"transparent":true,"fluid":true,"hardness":-1.0,"emission":2.5,"drop":""})
	var metals := {"coal":"343238","copper":"cb815a","iron":"dbc4a9","gold":"f2cc48","redstone":"d92629","lapis":"356abe","diamond":"52d9d3","emerald":"31bd68"}
	for metal in metals:
		var drop: String = {"coal":"coal","copper":"raw_copper","iron":"raw_iron","gold":"raw_gold","redstone":"redstone","lapis":"lapis_lazuli","diamond":"diamond","emerald":"emerald"}[metal]
		var tier: int = 1 if metal == "coal" else (2 if metal in ["copper","iron","lapis"] else 4)
		for prefix in ["", "deepslate_"]:
			_block(prefix + metal + "_ore", Color(metals[metal]), "ore_deep" if prefix != "" else "ore", "Natural Blocks", {"hardness":3.2,"tier":tier,"drop":drop})
		_block(metal + "_block", Color(metals[metal]), "resource", "Building Blocks", {"hardness":4.0,"tier":tier})
		if metal in ["copper","iron","gold"]: _block("raw_"+metal+"_block", Color(metals[metal]).darkened(0.12), "cobble")
	_block("nether_quartz_ore", Color("ece4d4"), "ore_nether", "Natural Blocks", {"drop":"quartz","hardness":3.0})
	_block("nether_gold_ore", Color("eac13d"), "ore_nether", "Natural Blocks", {"drop":"gold_nugget","hardness":3.0})
	_block("ancient_debris", Color("765b53"), "rings", "Natural Blocks", {"tier":4,"hardness":8.0})
	_block("netherite_block", Color("514a4e"), "resource", "Building Blocks", {"hardness":8.0,"tier":4})
	var woods := {"oak":"a77a43","spruce":"735337","birch":"d9c892","jungle":"aa7551","acacia":"bc623e","dark_oak":"513923","mangrove":"8c4543","cherry":"e3b0b0","pale_oak":"ded8c2","bamboo":"b7a24f","crimson":"814356","warped":"347d76"}
	for wood in woods:
		var c := Color(woods[wood])
		var leaf := Color("55833e")
		if wood == "spruce": leaf = Color("3c624b")
		elif wood == "birch": leaf = Color("77a346")
		elif wood == "cherry": leaf = Color("e898b4")
		elif wood == "pale_oak": leaf = Color("aaad98")
		elif wood == "crimson": leaf = Color("8a344b")
		elif wood == "warped": leaf = Color("32a8a0")
		_block(wood+"_log", c.darkened(0.23), "log", "Natural Blocks", {"tool":"axe","hardness":2.0})
		_block("stripped_"+wood+"_log", c, "log", "Building Blocks", {"tool":"axe","hardness":2.0})
		_block(wood+"_planks", c, "planks", "Building Blocks", {"tool":"axe","hardness":2.0})
		_block(wood+"_leaves", leaf, "leaves", "Natural Blocks", {"tool":"shears","hardness":0.2,"transparent":true})
		_block(wood+"_sapling", leaf, "sapling", "Natural Blocks", {"tool":"","solid":false,"transparent":true,"hardness":0.0})
		for shape in ["stairs","slab","fence","fence_gate","door","trapdoor","button","pressure_plate","shelf"]:
			var category := "Redstone Blocks" if shape in ["button","pressure_plate"] else "Building Blocks"
			_block(wood+"_"+shape,c,"door" if shape in ["door","trapdoor"] else "planks",category,{"tool":"axe","hardness":2.0,"shape":shape})
	var colors := {"white":"ededdf","orange":"e4862f","magenta":"b848ad","light_blue":"53abc9","yellow":"e7c744","lime":"81b836","pink":"e894b0","gray":"4e5459","light_gray":"9da19a","cyan":"258991","purple":"7945a5","blue":"3c4da8","brown":"714c33","green":"586d32","red":"a23e37","black":"27282d"}
	for dye in colors:
		for family in ["wool","concrete","terracotta","stained_glass"]:
			_block(dye+"_"+family,Color(colors[dye]),"glass" if family == "stained_glass" else ("wool" if family == "wool" else "smooth"),"Colored Blocks",{"transparent":family=="stained_glass","hardness":0.8 if family == "wool" else 1.5,"tool":"shears" if family == "wool" else "pickaxe"})
		_item(dye+"_dye","Ingredients",Color(colors[dye]))
	_ids["wool"] = id("white_wool")
	_ids["grass_block"] = id("grass")
	var decorative := {"stone_bricks":"858b87","mossy_stone_bricks":"798363","cracked_stone_bricks":"727973","bricks":"b27460","polished_granite":"ad8171","polished_diorite":"c1c2b8","polished_andesite":"8d9792","sandstone":"deca91","red_sandstone":"bb6e3f","smooth_stone":"999c99","quartz_block":"e5e0d5","prismarine":"529588","prismarine_bricks":"60a99e","dark_prismarine":"386d66","nether_bricks":"4a2932","red_nether_bricks":"753c39","polished_blackstone":"48404c","blackstone_bricks":"45414a","end_stone_bricks":"d2ce92","purpur_pillar":"b98dbb","sulfur_bricks":"c5bc4a","cinnabar_bricks":"a8453c"}
	for key in decorative:
		_block(key, Color(decorative[key]), "brick" if "brick" in key else "panels")
		for shape in ["slab","stairs","wall"]:
			_block(key+"_"+shape,Color(decorative[key]),"brick","Building Blocks",{"shape":shape})
	for oxidation in ["copper","exposed_copper","weathered_copper","oxidized_copper"]:
		var c := Color({"copper":"c58058","exposed_copper":"a07a58","weathered_copper":"659479","oxidized_copper":"4b9c83"}[oxidation])
		for shape in ["cut","grate","door","trapdoor","bulb","bars","chain"]:
			_block(oxidation+"_"+shape,c,"metal_grid" if shape in ["grate","bars","chain"] else "panels","Building Blocks",{"shape":shape,"emission":0.65 if shape == "bulb" else 0.0})
	var functional := {"crafting_table":["a47743","crafting"],"furnace":["808682","machine"],"blast_furnace":["596b73","machine"],"smoker":["77664c","machine"],"chest":["b38641","chest"],"trapped_chest":["ad7040","chest"],"barrel":["92693e","chest"],"copper_chest":["c0855d","chest"],"ender_chest":["274c49","chest"],"shulker_box":["976eab","chest"],"anvil":["53585d","metal"],"enchanting_table":["563147","enchant"],"brewing_stand":["ab8c45","machine"],"smithing_table":["5f5051","crafting"],"stonecutter":["a6aaa0","machine"],"loom":["bca27a","crafting"],"grindstone":["949083","machine"],"composter":["886342","chest"],"lectern":["b18e55","planks"],"bookshelf":["b48d58","bookshelf"],"chiseled_bookshelf":["ac814f","bookshelf"],"bed":["ad403c","bed"],"torch":["f6bc52","torch"],"soul_torch":["5ce5e5","torch"],"copper_torch":["f4b661","torch"],"lantern":["f9b453","lamp"],"copper_lantern":["d99959","lamp"],"campfire":["e69c40","fire"],"ladder":["b89555","ladder"],"scaffolding":["bda666","ladder"],"glass":["b7dcdccc","glass"],"glass_pane":["b7dcdccc","glass"],"tnt":["cc4a3d","tnt"],"jukebox":["986443","machine"],"spawner":["2e4545","spawner"],"beacon":["5eddd3","glass"],"respawn_anchor":["493160","machine"],"iron_bars":["879594","metal_grid"],"iron_door":["bdc7c4","door"]}
	for key in functional:
		var opt := {"hardness":2.0,"interaction":key}
		if key in ["torch","soul_torch","copper_torch","lantern","copper_lantern","campfire","beacon"]: opt["emission"] = 1.5
		if key in ["torch","soul_torch","copper_torch","ladder","scaffolding","brewing_stand"]: opt.merge({"solid":false,"transparent":true})
		if key in ["glass","glass_pane","iron_bars"]: opt["transparent"] = true
		_block(key,Color(functional[key][0]),functional[key][1],"Functional Blocks",opt)
	var redstone := {"redstone_dust":["a31918","wire"],"lever":["8a806e","lever"],"lever_on":["e45137","lever"],"redstone_lamp":["6b4f36","lamp"],"redstone_lamp_on":["efc070","lamp"],"redstone_torch":["ee4635","torch"],"repeater":["a8988e","wire"],"comparator":["b1968a","wire"],"piston":["aaa17e","machine"],"sticky_piston":["7f9b5b","machine"],"observer":["787e7c","machine"],"dispenser":["8b9390","machine"],"dropper":["8c918b","machine"],"hopper":["61686c","machine"],"rail":["958c6b","rail"],"powered_rail":["cc963e","rail"],"target":["e9d9bc","target"]}
	for key in redstone:
		var opt := {"hardness":1.0}
		if key in ["redstone_dust","lever","lever_on","redstone_torch","repeater","comparator","rail","powered_rail"]: opt.merge({"solid":false,"transparent":true})
		if key in ["redstone_lamp_on","redstone_torch"]: opt["emission"] = 1.2
		_block(key,Color(redstone[key][0]),redstone[key][1],"Redstone Blocks",opt)
	_block("farmland", Color("6c4932"), "farmland", "Natural Blocks", {"hardness":0.6,"tool":"shovel","drop":"dirt"})
	var plants := {"wheat":"7eaa3f","wheat_mature":"d8bd55","carrots":"74aa42","potatoes":"7a9f49","sugar_cane":"92bd59","cactus":"517c3e","pumpkin":"c38332","melon":"82a842","nether_wart":"a62e36","chorus_plant":"866481","chorus_flower":"b596b9","poppy":"d65045","dandelion":"edce45","blue_orchid":"65c2d5","short_grass":"719245","fern":"598b4a","dead_bush":"927045","bamboo":"a5b754","sweet_berry_bush":"789344","pink_petals":"e49eaf","red_mushroom":"c94e3f","brown_mushroom":"9a7759","sulfur_spike":"d4cf52","pointed_dripstone":"b6957b","amethyst_cluster":"a87bce"}
	for key in plants:
		var solid: bool = key in ["cactus","pumpkin","melon","chorus_plant"]
		_block(key,Color(plants[key]),"stripes" if solid else "plant","Natural Blocks",{"solid":solid,"transparent":not solid,"tool":"","hardness":0.2,"drop":"wheat_item" if key=="wheat_mature" else key})
	_block("nether_portal",Color("ad46d1aa"),"portal","Functional Blocks",{"solid":false,"transparent":true,"hardness":-1.0,"emission":1.0})
	_block("end_portal",Color("173b43"),"end_portal","Functional Blocks",{"solid":false,"transparent":true,"hardness":-1.0,"emission":0.4})
	_block("end_gateway",Color("48306b"),"end_portal","Functional Blocks",{"solid":false,"transparent":true,"hardness":-1.0,"emission":1.0})
	_block("end_portal_frame",Color("497863"),"frame","Functional Blocks",{"hardness":-1.0})
	_block("end_portal_frame_filled",Color("76ac57"),"frame_filled","Functional Blocks",{"hardness":-1.0})


	_block("dirt_path",Color("af945f"),"farmland","Natural Blocks",{"tool":"shovel","hardness":0.5,"drop":"dirt"})
	_block("nether_wart_block",Color("8e293b"),"leaves","Natural Blocks")
	_block("warped_wart_block",Color("247f80"),"leaves","Natural Blocks")
	_block("terracotta",Color("b37c62"),"smooth")
	_block("seagrass",Color("588749"),"plant","Natural Blocks",{"solid":false,"transparent":true,"hardness":0.0})
	_ids["crimson_stem"] = id("crimson_log")
	_ids["warped_stem"] = id("warped_log")
	_ids["quartz_ore"] = id("nether_quartz_ore")

	_block("wither_skeleton_skull",Color("44434b"),"skull","Functional Blocks",{"hardness":1.0,"shape":"skull","tool":""})
	blocks[id("short_grass")].drop = "wheat_seeds"
	blocks[id("wheat")].drop = "wheat_seeds"
	blocks[id("wheat_mature")].drop = "wheat"
	blocks[id("gravel")].drop = "flint"
	blocks[id("stone")].tier = 1
	blocks[id("cobblestone")].tier = 1

	_block("carrot_crop",Color("67a042"),"plant","Natural Blocks",{"solid":false,"transparent":true,"hardness":0.0,"drop":"carrot","tool":""})
	_block("carrot_mature",Color("dd9939"),"plant","Natural Blocks",{"solid":false,"transparent":true,"hardness":0.0,"drop":"carrot","tool":""})
	_block("potato_crop",Color("78a251"),"plant","Natural Blocks",{"solid":false,"transparent":true,"hardness":0.0,"drop":"potato","tool":""})
	_block("potato_mature",Color("bcaf62"),"plant","Natural Blocks",{"solid":false,"transparent":true,"hardness":0.0,"drop":"potato","tool":""})

func _register_items() -> void:
	var ingredients := {"stick":"9e7647","coal":"34333a","charcoal":"393437","raw_copper":"c48158","raw_iron":"c1a98c","raw_gold":"d9b441","copper_ingot":"d88d66","iron_ingot":"ccd8d8","gold_ingot":"efce50","netherite_ingot":"6a6069","netherite_scrap":"705c52","diamond":"4ae1d1","emerald":"42cd70","redstone":"ca292d","lapis_lazuli":"3d69c9","quartz":"e7ddd0","flint":"656a73","leather":"a8794b","feather":"e4e4d3","bone":"d5d4b7","bone_meal":"eae9d4","rotten_flesh":"93713f","gunpowder":"676976","string":"e1ded3","spider_eye":"973853","ender_pearl":"288d80","blaze_rod":"edb64c","blaze_powder":"e9a33c","ghast_tear":"d4e1d9","gold_nugget":"e9bd4d","iron_nugget":"bac7c5","slime_ball":"8cc55b","magma_cream":"de9c45","wither_skeleton_skull":"3b3e42","nether_star":"dbe9df","shulker_shell":"9c74ad","dragon_breath":"c76ebd","paper":"e0dfca","book":"9d6d4b","sugar":"e5e4db","glass_bottle":"adc9d1","nether_wart_item":"b13742","wheat_item":"d3ba59","wheat_seeds":"84a13e","pumpkin_seeds":"d2c39a","melon_seeds":"7e7451","saddle":"926142","harness":"b67152","sulfur_dust":"d7cb46","amethyst_shard":"bd8cda","echo_shard":"337779","breeze_rod":"a0c1c6","resin_clump":"c87636"}
	for key in ingredients:
		_item(key,"Ingredients",Color(ingredients[key]))
	_item("wool","Colored Blocks",Color("e9e8db"),{"block":id("white_wool")})
	var tiers := {"wooden":[1,59,"aa8150","oak_planks"],"stone":[2,131,"939c99","cobblestone"],"copper":[3,190,"d99365","copper_ingot"],"iron":[4,250,"cbdcdd","iron_ingot"],"golden":[2,32,"f6d45c","gold_ingot"],"diamond":[5,1561,"5ae4d7","diamond"],"netherite":[6,2031,"746772","netherite_ingot"]}
	for tier in tiers:
		var data: Array = tiers[tier]
		for tool in ["pickaxe","axe","shovel","hoe","sword","spear"]:
			var damage := float(data[0])+2.0 if tool in ["axe","sword","spear"] else 2.0
			_item(tier+"_"+tool,"Combat" if tool in ["sword","spear"] else "Tools & Utilities",Color(data[2]),{"stack":1,"tool":tool,"tier":data[0],"durability":data[1],"damage":damage,"ingredient":data[3],"speed":float(data[0])*1.8,"reach":6.5 if tool=="spear" else 4.5})
	for tier in ["leather","copper","golden","iron","diamond","netherite"]:
		var c := Color("a97549") if tier == "leather" else Color(tiers[tier][2])
		var level := 1 if tier == "leather" else int(tiers[tier][0])
		for part in ["helmet","chestplate","leggings","boots"]:
			_item(tier+"_"+part,"Combat",c,{"stack":1,"durability":80+level*50,"armor":level,"armor_slot":["helmet","chestplate","leggings","boots"].find(part),"armor_part":part,"tier":level,"ingredient":"leather" if tier=="leather" else tiers[tier][3]})
	var utilities := {"flint_and_steel":"a1aaa9","bucket":"b7c8cd","water_bucket":"579cdb","lava_bucket":"f49533","milk_bucket":"e2e2ce","bow":"ac844b","crossbow":"a18358","shield":"a08b63","trident":"52b7af","fishing_rod":"af9b78","shears":"bec9cc","compass":"b4534b","clock":"dbb54f","spyglass":"cc9a4f","eye_of_ender":"93bd61","end_crystal":"d588c1","boat":"ae854d","minecart":"9ba8a8","elytra":"b4aebd","firework_rocket":"d56054","lead":"a98a63","brush":"cbb89b","totem_of_undying":"bdae66","name_tag":"d2bf91"}
	for key in utilities:
		var category := "Combat" if key in ["bow","crossbow","shield","trident","totem_of_undying"] else "Tools & Utilities"
		var opt := {"stack":64 if key in ["eye_of_ender","firework_rocket","end_crystal"] else 1,"durability":250 if key in ["flint_and_steel","bow","crossbow","shield","trident","fishing_rod","shears","elytra"] else 0}
		if key in ["bow","crossbow","shield","trident","shears","fishing_rod"]: opt.merge({"tool":key,"damage":8.0 if key=="trident" else 2.0})
		_item(key,category,Color(utilities[key]),opt)
	_item("arrow","Combat",Color("cbc7b3"))
	var food := {"apple":["cf443d",4],"bread":["c2934b",5],"raw_beef":["c86460",3],"cooked_beef":["936145",8],"raw_porkchop":["d79388",3],"cooked_porkchop":["ae8658",8],"raw_chicken":["d8b3a0",2],"cooked_chicken":["bc9864",6],"raw_mutton":["c57b72",2],"cooked_mutton":["976c4f",6],"raw_fish":["a6bbc0",2],"cooked_fish":["aeb297",5],"potato":["cdb276",1],"baked_potato":["bf9b5e",5],"carrot":["e59738",3],"golden_carrot":["ecca45",6],"golden_apple":["eed16d",4],"sweet_berries":["c14d52",2],"melon_slice":["d65d56",2],"cookie":["bb955e",2],"pumpkin_pie":["c99244",8]}
	for key in food:
		_item(key,"Food & Drinks",Color(food[key][0]),{"food":float(food[key][1]),"saturation":float(food[key][1])*0.6})
	for effect in ["healing","regeneration","strength","speed","fire_resistance","water_breathing","poison","night_vision","slow_falling"]:
		var c := Color.from_hsv(float(effect.hash()%255)/255.0,0.5,0.85)
		_item("potion_"+effect,"Food & Drinks",c,{"stack":1,"effect":effect,"duration":90.0,"potion":true})

	_item("water_bottle","Food & Drinks",Color("579fe2"),{"stack":1,"bottle":true})
	_item("glistering_melon_slice","Ingredients",Color("e9c45b"))
	_item("wheat","Ingredients",Color("d3ba59"),{"block":-1})
	items["wither_skeleton_skull"].block = id("wither_skeleton_skull")

func _register_mobs() -> void:
	var roster := {
		"pig":["quadruped","d89491",10,1.5,0,false,{"raw_porkchop":2},1],"cow":["quadruped","72584b",10,1.3,0,false,{"raw_beef":2,"leather":1},1],"sheep":["quadruped","e6e3d4",8,1.4,0,false,{"raw_mutton":2,"white_wool":1},1],"chicken":["bird","dedecd",4,1.6,0,false,{"raw_chicken":1,"feather":2},1],
		"villager":["humanoid","a18a64",20,1.5,0,false,{"emerald":1},1],"horse":["horse","977353",30,3.6,0,false,{"leather":2},2],"wolf":["quadruped","c6c7bc",20,2.7,4,false,{"bone":1},2],"iron_golem":["golem","d1d1b9",100,1.3,12,false,{"iron_ingot":4},10],
		"zombie":["humanoid","69905a",20,1.5,3,true,{"rotten_flesh":2},5],"skeleton":["skeleton","d3d0b9",20,1.8,3,true,{"bone":2,"arrow":2},5],"creeper":["creeper","6ea344",20,1.8,0,true,{"gunpowder":2},5],"spider":["spider","493d36",16,2.7,2,true,{"string":2,"spider_eye":1},5],"enderman":["enderman","24212e",40,3.3,7,false,{"ender_pearl":1},5],"slime":["slime","83bd64",16,1.9,3,true,{"slime_ball":2},4],"witch":["witch","73587c",26,1.5,4,true,{"glass_bottle":1,"redstone":2},5],"drowned":["humanoid","577d76",20,1.4,3,true,{"rotten_flesh":2,"copper_ingot":1},5],
		"ghast":["ghast","e3e4dc",10,2.2,6,true,{"ghast_tear":1,"gunpowder":1},5],"blaze":["blaze","e0b548",20,2.0,5,true,{"blaze_rod":2},10],"piglin":["humanoid","c29475",16,2.0,5,false,{"gold_nugget":3},5],"zombified_piglin":["humanoid","a9a177",20,1.5,5,false,{"rotten_flesh":1,"gold_nugget":2},5],"hoglin":["quadruped","9b7760",40,2.1,6,true,{"raw_porkchop":3,"leather":2},5],"magma_cube":["slime","773631",24,2.1,5,true,{"magma_cream":2},5],"wither_skeleton":["skeleton","47444d",20,2.0,6,true,{"bone":2,"coal":2,"wither_skeleton_skull":1},5],"strider":["strider","a95052",20,2.1,0,false,{"string":2},2],
		"shulker":["shulker","a779b5",30,0.2,4,true,{"shulker_shell":2},5],"ender_dragon":["dragon","312b3a",200,10.0,12,true,{"dragon_breath":8},1200],"wither":["wither","3e3e46",300,3.5,9,true,{"nether_star":1},50],
		"copper_golem":["golem","bc8863",30,1.4,0,false,{"copper_ingot":3},3],"sulfur_cube":["slime","d5ca4d",20,1.3,0,false,{"sulfur_dust":3},5],"warden":["golem","234750",250,2.2,25,true,{"sculk_catalyst":1},20],"creaking":["golem","796f59",40,2.4,6,true,{"resin_clump":3},5],"happy_ghast":["ghast","ebe5dc",40,3.2,0,false,{"leather":1},3],"ghastling":["ghast","dbdcd3",10,2.2,0,false,{"leather":1},1],
		"cat":["quadruped","ae976c",10,2.7,0,false,{"string":1},1],"fox":["quadruped","ca844c",10,2.8,0,false,{"sweet_berries":1},1],"bee":["bee","d1ac49",10,2.8,2,false,{"sugar":1},1],"frog":["frog","b3946c",10,1.8,0,false,{"slime_ball":1},1],"turtle":["turtle","699257",30,0.7,0,false,{"seagrass":1},2],"goat":["quadruped","e7e0ce",10,2.4,2,false,{"raw_mutton":1},2],"panda":["quadruped","e2e0d6",20,1.1,4,false,{"bamboo":1},2],"polar_bear":["quadruped","e9e5d8",30,1.8,6,false,{"raw_fish":2},3],"rabbit":["rabbit","bcb098",3,2.3,0,false,{"leather":1},1],"camel":["horse","d0ae6d",32,3.2,0,false,{"leather":2},2],"donkey":["horse","938a78",25,2.8,0,false,{"leather":1},2],"llama":["horse","c8b289",24,2.0,2,false,{"leather":1},2],"mooshroom":["quadruped","ae4540",10,1.3,0,false,{"raw_beef":2,"red_mushroom":2},2],"snow_golem":["golem","e4e8de",4,1.3,1,false,{"snow":3},1],
		"breeze":["blaze","92b4bb",30,3.4,5,true,{"breeze_rod":2},10],"pillager":["humanoid","928e87",24,1.9,4,true,{"arrow":3},5],"vindicator":["humanoid","817b77",24,2.2,9,true,{"emerald":1},5],"evoker":["witch","666b61",24,1.5,6,true,{"totem_of_undying":1},10],"ravager":["quadruped","79776a",100,2.0,12,true,{"saddle":1},20],"guardian":["fish","6d9d91",30,2.4,6,true,{"prismarine":1,"raw_fish":1},5],"phantom":["bird","677b9c",20,4.0,4,true,{"leather":1},5],
		"allay":["fairy","62bed0",20,3.0,0,false,{"amethyst_shard":1},1],"axolotl":["fish","dfacb2",14,1.6,0,false,{"raw_fish":1},1],"bat":["bird","665246",6,2.4,0,false,{},1],"squid":["squid","485e70",10,1.4,0,false,{"black_dye":2},1],"glow_squid":["squid","59b1b3",10,1.4,0,false,{"cyan_dye":2},1],"cod":["fish","bfa98b",3,2.1,0,false,{"raw_fish":1},1],"salmon":["fish","ac6867",3,2.2,0,false,{"raw_fish":1},1],"tropical_fish":["fish","dd964b",3,2.0,0,false,{"raw_fish":1},1],"pufferfish":["fish","d7ba64",3,1.2,2,false,{"raw_fish":1},1],"nautilus":["fish","c89b79",18,2.4,0,false,{"quartz":1},1],"armadillo":["quadruped","bfa18b",12,1.4,0,false,{"leather":1},1],"sniffer":["quadruped","777a46",40,1.0,0,false,{"wheat_seeds":2},2]}
	for key in roster:
		var d: Array = roster[key]
		mob_defs[key] = {"name":key.capitalize(),"kind":d[0],"color":Color(d[1]),"health":float(d[2]),"speed":float(d[3]),"damage":float(d[4]),"hostile":d[5],"drops":d[6],"xp":int(d[7])}
		_item(key+"_spawn_egg","Spawn Eggs / Mobs",Color(d[1]),{"spawn_mob":key})
		loot_tables[key] = d[6]

func _recipe(output: String, count: int, ingredients: Dictionary, station: String = "crafting_table", pattern: Array = []) -> void:
	var grid: Array = []
	var primary := ""
	for key in ingredients:
		if key != "stick": primary = key; break
	for row in pattern:
		var cells: Array[String] = []
		for character in row:
			cells.append("" if character==" " else ("stick" if character=="S" else primary))
		grid.append(cells)
	recipes.append({"output":output,"count":count,"ingredients":ingredients,"station":station,"shapeless":pattern.is_empty(),"pattern":pattern,"grid":grid})

func _register_recipes() -> void:
	for key in items.keys():
		if key.ends_with("_log") and not key.begins_with("stripped_"):
			var wood: String = key.trim_suffix("_log")
			var planks := wood+"_planks"
			_recipe(planks,4,{key:1},"hand")
			_recipe("stick",4,{planks:2},"hand",["P","P"])
			_recipe("crafting_table",1,{planks:4},"hand",["PP","PP"])
			_recipe("chest",1,{planks:8},"crafting_table",["PPP","P P","PPP"])
			for shape in ["slab","stairs","fence","fence_gate","door","trapdoor","button","pressure_plate","shelf"]:
				_recipe(wood+"_"+shape,6 if shape=="slab" else (3 if shape=="door" else 2),{planks:3 if shape=="slab" else (1 if shape=="button" else 6)})
			_recipe("charcoal",1,{key:1},"furnace")
		if item(key).get("tool","") in ["pickaxe","axe","shovel","hoe","sword","spear"]:
			var d := item(key)
			var tool: String = d.tool
			var ingredient: String = d.get("ingredient","iron_ingot")
			var amount: int = {"pickaxe":3,"axe":3,"shovel":1,"hoe":2,"sword":2,"spear":1}[tool]
			var sticks := 1 if tool=="sword" else 2
			var patterns := {"pickaxe":["MMM"," S "," S "],"axe":["MM ","MS "," S "],"shovel":[" M "," S "," S "],"hoe":["MM "," S "," S "],"sword":[" M "," M "," S "],"spear":["  M"," S ","S  "]}
			if key.begins_with("netherite_"):
				_recipe(key,1,{key.replace("netherite_","diamond_"):1,"netherite_ingot":1},"smithing_table")
			else:
				_recipe(key,1,{ingredient:amount,"stick":sticks},"crafting_table",patterns[tool])
		if item(key).has("armor_slot"):
			var d := item(key)
			var amount: int = {"helmet":5,"chestplate":8,"leggings":7,"boots":4}[d.armor_part]
			if key.begins_with("netherite_"): _recipe(key,1,{key.replace("netherite_","diamond_"):1,"netherite_ingot":1},"smithing_table")
			else: _recipe(key,1,{d.ingredient:amount})
		if key.ends_with("_dye"):
			var prefix: String = key.trim_suffix("_dye")
			for family in ["wool","concrete","terracotta","stained_glass"]:
				_recipe(prefix+"_"+family,8,{"sand" if family=="concrete" else ("clay" if family=="terracotta" else ("glass" if family=="stained_glass" else "white_wool")):8,key:1})
	var simple := [
		["furnace",1,{"cobblestone":8}],["torch",4,{"coal":1,"stick":1},"hand"],["torch",4,{"charcoal":1,"stick":1},"hand"],["bed",1,{"white_wool":3,"oak_planks":3}],["ladder",3,{"stick":7}],["bucket",1,{"iron_ingot":3}],["flint_and_steel",1,{"iron_ingot":1,"flint":1},"hand"],
		["bow",1,{"stick":3,"string":3}],["arrow",4,{"stick":1,"feather":1,"flint":1}],["crossbow",1,{"iron_ingot":1,"stick":3,"string":2}],["shield",1,{"iron_ingot":1,"oak_planks":6}],["shears",1,{"iron_ingot":2},"hand"],["fishing_rod",1,{"stick":3,"string":2}],["compass",1,{"iron_ingot":4,"redstone":1}],["clock",1,{"gold_ingot":4,"redstone":1}],
		["boat",1,{"oak_planks":5}],["minecart",1,{"iron_ingot":5}],["rail",16,{"iron_ingot":6,"stick":1}],["powered_rail",6,{"gold_ingot":6,"stick":1,"redstone":1}],["tnt",1,{"gunpowder":5,"sand":4}],["ender_chest",1,{"obsidian":8,"eye_of_ender":1}],["eye_of_ender",1,{"ender_pearl":1,"blaze_powder":1},"hand"],["blaze_powder",2,{"blaze_rod":1},"hand"],["end_crystal",1,{"glass":7,"eye_of_ender":1,"ghast_tear":1}],["beacon",1,{"glass":5,"obsidian":3,"nether_star":1}],
		["brewing_stand",1,{"cobblestone":3,"blaze_rod":1}],["smithing_table",1,{"iron_ingot":2,"oak_planks":4}],["anvil",1,{"iron_block":3,"iron_ingot":4}],["enchanting_table",1,{"obsidian":4,"diamond":2,"book":1}],["bookshelf",1,{"oak_planks":6,"book":3}],["book",1,{"paper":3,"leather":1},"hand"],["paper",3,{"sugar_cane":3}],["sugar",1,{"sugar_cane":1},"hand"],["bread",1,{"wheat":3}],["bone_meal",3,{"bone":1},"hand"],
		["blast_furnace",1,{"iron_ingot":5,"furnace":1,"smooth_stone":3}],["smoker",1,{"furnace":1,"oak_log":4}],["hopper",1,{"iron_ingot":5,"chest":1}],["piston",1,{"cobblestone":4,"oak_planks":3,"iron_ingot":1,"redstone":1}],["sticky_piston",1,{"piston":1,"slime_ball":1},"hand"],["redstone_torch",1,{"redstone":1,"stick":1},"hand"],["lever",1,{"cobblestone":1,"stick":1},"hand"],["redstone_dust",1,{"redstone":1},"hand"],["redstone_lamp",1,{"redstone":4,"glowstone":1}],["repeater",1,{"stone":3,"redstone_torch":2,"redstone":1}],
		["netherite_ingot",1,{"netherite_scrap":4,"gold_ingot":4}],["golden_apple",1,{"gold_ingot":8,"apple":1}],["golden_carrot",1,{"gold_nugget":8,"carrot":1}],["firework_rocket",3,{"paper":1,"gunpowder":1},"hand"],["glass_bottle",3,{"glass":3}],["copper_chest",1,{"copper_ingot":8}],["copper_torch",4,{"copper_ingot":1,"coal":1,"stick":1}],["lantern",1,{"iron_nugget":8,"torch":1}],["copper_lantern",1,{"copper_ingot":4,"torch":1}],
		["pumpkin_pie",1,{"pumpkin":1,"sugar":1,"wheat":1}],["cookie",8,{"wheat":2,"sweet_berries":1}],["shulker_box",1,{"shulker_shell":2,"chest":1}],["respawn_anchor",1,{"crying_obsidian":6,"glowstone":3}],["campfire",1,{"oak_log":3,"coal":1,"stick":3}]]
	for r in simple:
		_recipe(r[0],r[1],r[2],r[3] if r.size()>3 else "crafting_table")
	for ore in ["iron","copper","gold"]:
		_recipe(ore+"_ingot",1,{"raw_"+ore:1},"furnace")
		_recipe(ore+"_ingot",1,{ore+"_ore":1},"furnace")
	for metal in ["coal","iron","copper","gold","diamond","emerald","redstone","lapis"]:
		var ingredient: String = metal+"_ingot" if metal in ["iron","copper","gold"] else ("lapis_lazuli" if metal=="lapis" else metal)
		_recipe(metal+"_block",1,{ingredient:9})
		_recipe(ingredient,9,{metal+"_block":1},"hand")
	for pair in [["sand","glass"],["cobblestone","stone"],["stone","smooth_stone"],["ancient_debris","netherite_scrap"],["potato","baked_potato"],["raw_beef","cooked_beef"],["raw_porkchop","cooked_porkchop"],["raw_chicken","cooked_chicken"],["raw_mutton","cooked_mutton"],["raw_fish","cooked_fish"],["clay","bricks"]]:
		_recipe(pair[1],1,{pair[0]:1},"furnace")
	for effect in ["healing","regeneration","strength","speed","fire_resistance","water_breathing","poison","night_vision","slow_falling"]:
		var ingredient: String = {"healing":"glistering_melon_slice","regeneration":"ghast_tear","strength":"blaze_powder","speed":"sugar","fire_resistance":"magma_cream","water_breathing":"raw_fish","poison":"spider_eye","night_vision":"golden_carrot","slow_falling":"feather"}[effect]
		var brewing_ingredients := {"water_bottle":1,"nether_wart":1,"blaze_powder":1}
		brewing_ingredients[ingredient] = int(brewing_ingredients.get(ingredient,0))+1
		_recipe("potion_"+effect,1,brewing_ingredients,"brewing_stand")

	_recipe("water_bottle",1,{"glass_bottle":1,"water_bucket":1},"hand")
	_recipe("glistering_melon_slice",1,{"melon_slice":1,"gold_nugget":8})
	_recipe("gold_nugget",9,{"gold_ingot":1},"hand")
	_recipe("gold_ingot",1,{"gold_nugget":9})
	_recipe("iron_nugget",9,{"iron_ingot":1},"hand")
	_recipe("iron_ingot",1,{"iron_nugget":9})
	for definition in blocks:
		var key: String = definition.key
		if definition.get("shape","") in ["stairs","slab","wall"] and not key.contains("_planks"):
			var base: String = key.trim_suffix("_"+definition.shape)
			if items.has(base) and not base in ["oak","spruce","birch","jungle","acacia","dark_oak","mangrove","cherry","pale_oak","bamboo","crimson","warped"]:
				_recipe(key,6 if definition.shape=="slab" else 4,{base:3 if definition.shape=="slab" else 6})

	_recipe("nether_wart",1,{"nether_wart_item":1},"hand")
	_recipe("wheat",1,{"wheat_item":1},"hand")
	_recipe("white_wool",1,{"wool":1},"hand")

func _register_world_data() -> void:
	for key in ["plains","forest","birch_forest","dark_forest","taiga","snowy_taiga","snowy_plains","desert","savanna","jungle","bamboo_jungle","swamp","mangrove_swamp","badlands","meadow","mountains","frozen_peaks","cherry_grove","pale_garden","beach","river","ocean","warm_ocean","frozen_ocean","mushroom_fields","lush_caves","dripstone_caves","deep_dark","sulfur_caves"]:
		biomes[key] = {"name":key.capitalize()}
	dimensions = {"overworld":{"name":"Overworld","scale":1.0},"nether":{"name":"The Nether","scale":8.0},"end":{"name":"The End","scale":1.0}}
	for key in ["village","mineshaft","stronghold","ruined_portal","desert_pyramid","nether_fortress","bastion","end_city"]:
		structures[key] = {"name":key.capitalize()}
	for key in ["healing","regeneration","strength","speed","fire_resistance","water_breathing","poison","night_vision","slow_falling"]:
		effects[key] = {"name":key.capitalize(),"duration":90.0}
	for key in ["efficiency","unbreaking","fortune","silk_touch","sharpness","protection","power","lunge","feather_falling"]:
		enchantments[key] = {"name":key.capitalize(),"max_level":3}

func _build_atlas() -> void:
	var rows := ceili(float(_tiles.size())/COLS)
	atlas_image = Image.create(COLS*TILE,rows*TILE,false,Image.FORMAT_RGBA8)
	for index in _tiles.size():
		var img := _draw_tile(_tiles[index])
		atlas_image.blit_rect(img,Rect2i(0,0,TILE,TILE),Vector2i((index%COLS)*TILE,(index/COLS)*TILE))
	atlas = ImageTexture.create_from_image(atlas_image)

func _noise(x: int, y: int, salt: int) -> float:
	return fposmod(sin(float(x*127+y*311+salt%65536)*0.0717)*43758.5453,1.0)

func _draw_tile(definition: Dictionary) -> Image:
	var img := Image.create(TILE,TILE,false,Image.FORMAT_RGBA8)
	var c: Color = definition.color
	var p: String = definition.pattern
	var key: String = definition.key
	var salt := int(key.hash())
	for y in TILE:
		for x in TILE:
			var n := _noise(x,y,salt)
			var n2 := _noise(x/2,y/2,salt+41)
			var shade := (n-0.5)*0.22+(n2-0.5)*0.10
			var pixel := c.lightened(shade) if shade>0.0 else c.darkened(-shade)
			match p:
				"empty": pixel = Color.TRANSPARENT
				"stone", "nether", "end", "dirt", "gravel", "sand", "bedrock":
					if p == "sand": pixel = c.lightened((n-0.5)*0.10)
					elif p == "bedrock": pixel = c.lightened(n2*0.28).darkened(n*0.25)
					elif p == "gravel": pixel = c.lightened(n2*0.25).darkened(n*0.20)
					elif n2<0.23: pixel = c.darkened(0.16)
				"grass":
					if y>2+int(_noise(x/2,0,salt)*4.0): pixel = Color("79553a").lightened((n-0.5)*0.20)
					elif y==0: pixel = c.lightened(0.08)
				"grass_top":
					pixel = c.lightened((n-0.5)*0.20+(n2-0.5)*0.1)
					if n>0.91: pixel = c.lightened(0.20)
				"log":
					pixel = c.darkened(0.12 if x%4==0 or (x%4==1 and y%7<4) else 0.0).lightened((n-0.5)*0.15)
					if "birch" in key and y%5==0 and x%7<3: pixel = Color("555247")
				"rings":
					var ring := maxi(absi(x-7),absi(y-7))
					pixel = c.darkened(0.20 if ring%3==0 else 0.02).lightened((n-0.5)*0.12)
				"planks":
					if y%4==0: pixel = c.darkened(0.27)
					elif (x+(y/4)%2*8)%16==0: pixel = c.darkened(0.19)
					elif y%4==1: pixel = c.lightened(0.11)
				"brick", "cobble":
					var height := 4 if p=="brick" else 5
					var offset := (y/height)%2*4
					if y%height==0 or (x+offset)%8==0: pixel = c.darkened(0.31)
					elif y%height==1: pixel = c.lightened(0.18)
					else: pixel = pixel.darkened(_noise((x+offset)/8,y/height,salt)*0.12)
				"ore", "ore_deep", "ore_nether":
					var base := Color("858985") if p=="ore" else (Color("44484e") if p=="ore_deep" else Color("793f3d"))
					pixel = base.lightened((n-0.5)*0.18)
					if (x-3)*(x-3)+(y-4)*(y-4)<6 or (x-11)*(x-11)+(y-6)*(y-6)<5 or (x-7)*(x-7)+(y-12)*(y-12)<6:
						pixel = c.lightened(0.18 if x%2==0 else -0.12)
				"resource", "metal", "panels", "smooth":
					pixel = c.lightened((n-0.5)*0.08)
					if p != "smooth":
						if x==0 or y==0: pixel = c.lightened(0.19)
						if x==15 or y==15: pixel = c.darkened(0.24)
						if x==1 or y==1: pixel = c.lightened(0.09)
				"leaves":
					pixel = c.darkened(n2*0.35).lightened(n*0.13)
					if n<0.055: pixel.a = 0.0
				"glass":
					pixel = Color(c.r,c.g,c.b,0.22)
					if x==0 or y==0 or x==15 or y==15: pixel = Color(c.r,c.g,c.b,0.82)
					elif (x+y)%13==0 and x>3: pixel = Color(0.85,0.97,1.0,0.50)
				"water":
					pixel = c.lightened((sin(float(x+y)*0.72)+n)*0.06)
					pixel.a=0.62
				"lava", "magma", "glow", "fire":
					if p=="magma": pixel = Color("4c302b").lightened(n*0.13) if n2<0.55 else Color("ef8e27").lightened(n*0.2)
					else: pixel = c.lightened(n2*0.25).darkened(0.15 if n2<0.25 else 0.0)
				"obsidian":
					pixel = c.lightened(0.1 if n2>0.65 else 0.0).darkened(0.25 if n2<0.2 else 0.0)
					if "crying" in key and (x+3*y)%19==0: pixel = Color("ad68de")
				"soul", "sponge", "sculk":
					if n2<0.2: pixel = c.darkened(0.35)
					if p=="sculk" and n>0.92: pixel = Color("55aaa0")
				"crystal":
					pixel = c.lightened(0.25 if (x+y)%7<2 else 0.0).darkened(0.14 if (x-y+16)%9==0 else 0.0)
				"wool":
					pixel = c.lightened((n-0.5)*0.12).darkened(0.07 if (x+y)%3==0 else 0.0)
				"skull":
					pixel = c.lightened((n-0.5)*0.10)
					if (x>=3 and x<=5 or x>=10 and x<=12) and y>=5 and y<=8: pixel=Color("17151e")
					if x>=7 and x<=8 and y>=8 and y<=10: pixel=Color("211e28")
					if y==12 and x>=4 and x<=11: pixel=Color("1b1923")

				"machine":
					if x==0 or y==0: pixel = c.lightened(0.2)
					elif x==15 or y==15: pixel = c.darkened(0.35)
					elif x>2 and x<13 and ((y>2 and y<6) or (y>8 and y<14)):
						pixel = Color("282d30") if y<11 else Color("594e41")
						if y==12 and "furnace" in key: pixel = Color("cd823a")
				"crafting":
					if x%5==0 or y%5==0: pixel = c.darkened(0.38)
					elif x%5==1 or y%5==1: pixel=c.lightened(0.15)
				"chest":
					if x<2 or x>13 or y<2 or y>13 or y==5: pixel = c.darkened(0.4)
					elif x==2 or y==2: pixel = c.lightened(0.22)
					if x>6 and x<9 and y>4 and y<9: pixel = Color("d7cc88")
				"bookshelf":
					if y%8==0 or y%8==7: pixel = c.darkened(0.14)
					else:
						pixel = Color.from_hsv(float((x/2*37+salt)%255)/255.0,0.46,0.68)
						if x%2==0: pixel = pixel.darkened(0.25)
				"bed":
					if y<4: pixel=Color("e0dfd0")
					elif y>12: pixel=Color("875b37")
				"door":
					if x%8==0 or y%8==0: pixel=c.darkened(0.28)
					elif x>2 and x<6 and y>2 and y<6: pixel=c.lightened(0.24)
					if x==12 and y==9: pixel=Color("d4bd73")
				"lamp":
					if x%7==0 or y%7==0: pixel = Color("574333")
					else: pixel = c.lightened(n2*0.2)
				"tnt":
					if x%5==0: pixel=c.darkened(0.25)
					if y>4 and y<11: pixel=Color("e7dfcd")
					if y>5 and y<10 and (x%5==1 or y==6): pixel=Color("423735")
				"enchant":
					pixel = Color("2a2833").lightened(n*0.10)
					if y<4: pixel=Color("ab4153")
					if (x==3 or x==12) and y>5 and y<12: pixel=Color("5fe6d3")
				"frame", "frame_filled":
					if x<2 or x>13 or y<2 or y>13: pixel=Color("c5c19b")
					elif x>4 and x<11 and y>4 and y<11: pixel=Color("1e3432") if p=="frame" else Color("78bd70")
					if p=="frame_filled" and x==8 and y>5 and y<10: pixel=Color("203e34")
				"portal":
					pixel = c.lightened(sin(float(x*x+y*y)*0.12)*0.17).darkened(n*0.1)
					pixel.a = 0.76
				"end_portal":
					pixel = Color("0a1a22")
					if n>0.96: pixel=Color("92c6bb")
				"farmland", "farmland_top":
					if p=="farmland_top" and x%4<2: pixel=c.darkened(0.3)
				"stripes":
					if x%4==0: pixel=c.darkened(0.22)
					if x%4==1: pixel=c.lightened(0.14)
				"target":
					var ring := maxi(absi(x-7),absi(y-7))
					pixel = Color("b54842") if ring%4<2 else c
				"torch", "ladder", "metal_grid", "spawner", "rail", "wire", "lever", "plant", "sapling":
					pixel = Color.TRANSPARENT
					if p=="torch":
						if x>6 and x<9 and y>5: pixel=Color("a87a40")
						if x>5 and x<10 and y>1 and y<7: pixel=c.lightened(0.25 if y<4 else 0.0)
					elif p=="ladder":
						if x==3 or x==4 or x==11 or x==12 or (y%4==0 and x>3 and x<12): pixel=c
					elif p=="metal_grid" or p=="spawner":
						if x%5==0 or y%5==0: pixel=c.lightened((n-0.5)*0.2)
					elif p=="rail":
						if x==3 or x==12: pixel=Color("bec3b4")
						if y%4==0: pixel=c
					elif p=="wire":
						if x>6 and x<10 or y>6 and y<10: pixel=c.lightened((n-0.5)*0.15)
					elif p=="lever":
						if x>3 and x<12 and y>10: pixel=Color("939186")
						elif x>6 and x<9 and y>2: pixel=c
					else:
						var stem := x==7 or x==8
						var branch := (y>3 and y<12 and absi(x-8)==(14-y)/3) or ((x+2*y)%7==0 and y>5 and y<13 and x>3 and x<13)
						if (stem and y>5) or branch: pixel=Color("648d3a")
						if "wheat" in key:
							if x%4==1 and y>3 and y<15: pixel=c
							if x%4<3 and y>2 and y<7: pixel=c.lightened(0.1)
						elif not key in ["short_grass","fern","seagrass","sugar_cane","bamboo"] and (x-8)*(x-8)+(y-4)*(y-4)<13:
							pixel=c.lightened((n-0.5)*0.2)
			img.set_pixel(x,y,pixel)
	return img

func face_uv(block_id: int, face: int) -> Rect2:
	var tiles: Array = block(block_id).get("tiles",[0,0,0,0,0,0])
	var tile: int = tiles[clampi(face,0,5)]
	var size := Vector2(atlas_image.get_size())
	return Rect2((Vector2((tile%COLS)*TILE,(tile/COLS)*TILE)+Vector2(0.04,0.04))/size,Vector2(15.92,15.92)/size)

func material(transparent: bool = false) -> Material:
	if _materials.has(transparent): return _materials[transparent]
	var rows := ceili(float(_tiles.size())/COLS)
	var effect_image := Image.create(COLS,rows,false,Image.FORMAT_RGBA8)
	for definition in blocks:
		var motion := 0.0
		if definition.key=="water": motion=0.2
		elif definition.key=="lava": motion=0.4
		elif definition.key=="nether_portal": motion=0.6
		elif definition.key in ["end_portal","end_gateway"]: motion=0.8
		for tile in definition.tiles:
			effect_image.set_pixel(tile%COLS,tile/COLS,Color(motion,float(definition.emission)/4.0,0.0,1.0))
	var shader := Shader.new()
	shader.code = """shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_disabled;
uniform sampler2D block_atlas : source_color, filter_nearest, repeat_disable;
uniform sampler2D effects_map : filter_nearest, repeat_disable;
uniform vec2 grid_size = vec2(32.0,19.0);
void fragment() {
	vec2 tile_id = floor(UV*grid_size);
	vec2 local_uv = fract(UV*grid_size);
	vec4 effect = texture(effects_map,(tile_id+vec2(0.5))/grid_size);
	float motion=effect.r;
	if(motion>0.1 && motion<0.3){
		local_uv = fract(local_uv+vec2(TIME*0.032,sin(TIME*0.5+local_uv.x*6.28)*0.04));
	}else if(motion>0.3 && motion<0.5){
		local_uv = fract(local_uv+vec2(sin(TIME*0.34)*0.10,TIME*0.022));
	}else if(motion>0.5 && motion<0.7){
		local_uv = fract(local_uv+vec2(sin(local_uv.y*6.28+TIME)*0.055,TIME*0.045));
	}else if(motion>0.7){
		local_uv=fract(local_uv+vec2(TIME*0.01,-TIME*0.018));
	}
	vec2 coord=(tile_id+clamp(local_uv,vec2(0.004),vec2(0.996)))/grid_size;
	vec4 tex=texture(block_atlas,coord);
	ALBEDO=tex.rgb*COLOR.rgb;
	ROUGHNESS=1.0;
	EMISSION=tex.rgb*effect.g*3.0;
	if (motion>0.5 && motion<0.7) EMISSION*=0.85+sin(TIME*1.7)*0.15;
}
"""
	if transparent:
		shader.code = shader.code.replace("specular_disabled;","specular_disabled, depth_prepass_alpha;")
		shader.code = shader.code.replace("ROUGHNESS=1.0;","ROUGHNESS=1.0;\n\tALPHA=tex.a;\n\tif(tex.a<0.04) discard;")
	var mat := ShaderMaterial.new()
	mat.shader=shader
	mat.set_shader_parameter("block_atlas",atlas)
	mat.set_shader_parameter("effects_map",ImageTexture.create_from_image(effect_image))
	mat.set_shader_parameter("grid_size",Vector2(COLS,rows))
	_materials[transparent] = mat
	return mat


func icon(key: String) -> Texture2D:
	if _icons.has(key): return _icons[key]
	var data := item(key)
	var img: Image
	if int(data.block)>0:
		var def := block(data.block)
		if def.get("pattern","") in ["plant","sapling","torch","ladder","wire","rail","lever"]:
			img = _tile_image(int(def.tiles[0]))
			img.resize(32,32,Image.INTERPOLATE_NEAREST)
		else:
			img = _block_icon(int(data.block))
	else:
		img = _item_image(key).duplicate()
		img.resize(32,32,Image.INTERPOLATE_NEAREST)
	_icons[key] = ImageTexture.create_from_image(img)
	return _icons[key]

func _tile_image(tile: int) -> Image:
	return atlas_image.get_region(Rect2i((tile%COLS)*TILE,(tile/COLS)*TILE,TILE,TILE))

func _block_icon(number: int) -> Image:
	var img := Image.create(32,32,false,Image.FORMAT_RGBA8)
	var d := block(number)
	var top := _tile_image(d.tiles[2])
	var side := _tile_image(d.tiles[0])
	for y in 32:
		for x in 32:
			var px := float(x)+0.5
			var py := float(y)+0.5
			var u := ((px-16.0)/14.0+(py-2.0)/7.0)*0.5
			var v := ((py-2.0)/7.0-(px-16.0)/14.0)*0.5
			if u>=0 and u<1 and v>=0 and v<1:
				img.set_pixel(x,y,top.get_pixel(int(u*16),int(v*16)))
				continue
			u = (px-2.0)/14.0
			v = ((py-9.0)-u*7.0)/15.0
			if u>=0 and u<1 and v>=0 and v<1:
				img.set_pixel(x,y,side.get_pixel(int(u*16),int(v*16)).darkened(0.15))
				continue
			u = (px-16.0)/14.0
			v = ((py-16.0)+u*7.0)/15.0
			if u>=0 and u<1 and v>=0 and v<1:
				img.set_pixel(x,y,side.get_pixel(int(u*16),int(v*16)).darkened(0.33))
	return img

func _rect(img: Image, area: Rect2i, c: Color) -> void:
	for y in range(maxi(area.position.y,0),mini(area.end.y,16)):
		for x in range(maxi(area.position.x,0),mini(area.end.x,16)):
			img.set_pixel(x,y,c.lightened((_noise(x,y,7)-0.5)*0.13))

func _line(img: Image, a: Vector2i, b: Vector2i, c: Color, width: int = 1) -> void:
	var distance := maxi(absi(b.x-a.x),absi(b.y-a.y))
	for step in distance+1:
		var p := Vector2(a).lerp(Vector2(b),float(step)/maxf(distance,1.0))
		_rect(img,Rect2i(Vector2i(p),Vector2i(width,width)),c)

func _item_image(key: String) -> Image:
	if _item_images.has(key): return _item_images[key]
	var img := Image.create(16,16,false,Image.FORMAT_RGBA8)
	var d := item(key)
	var c: Color = d.get("color",Color("b69c76"))
	var wood := Color("9d7343")
	var tool: String = d.get("tool","")
	if tool in ["pickaxe","axe","shovel","hoe","sword","spear"]:
		_line(img,Vector2i(3,13),Vector2i(10,6),wood,2)
		if tool=="pickaxe":
			_line(img,Vector2i(5,2),Vector2i(11,3),c,2)
			_line(img,Vector2i(11,3),Vector2i(13,8),c,2)
		elif tool=="axe":
			_rect(img,Rect2i(8,2,5,5),c)
			_rect(img,Rect2i(11,4,4,4),c)
		elif tool=="shovel":
			_rect(img,Rect2i(10,1,4,5),c)
			_rect(img,Rect2i(9,3,4,4),c)
		elif tool=="hoe":
			_line(img,Vector2i(6,2),Vector2i(12,3),c,2)
			_rect(img,Rect2i(11,3,3,3),c)
		elif tool=="sword":
			_line(img,Vector2i(6,9),Vector2i(13,2),c,2)
			_line(img,Vector2i(4,7),Vector2i(9,12),c.darkened(0.15),2)
			img.set_pixel(14,1,c.lightened(0.3))
		elif tool=="spear":
			_line(img,Vector2i(1,14),Vector2i(12,3),wood,1)
			_line(img,Vector2i(11,4),Vector2i(14,1),c,2)
	elif tool=="bow" or tool=="crossbow":
		_line(img,Vector2i(4,2),Vector2i(10,4),wood,2)
		_line(img,Vector2i(10,4),Vector2i(12,8),wood,2)
		_line(img,Vector2i(12,8),Vector2i(7,13),wood,2)
		_line(img,Vector2i(4,2),Vector2i(7,13),Color("d6d8bd"))
		if tool=="crossbow": _line(img,Vector2i(2,13),Vector2i(11,5),c.darkened(0.2),2)
	elif tool=="shield":
		for y in range(2,14):
			var half := 5 if y<10 else 14-y
			_rect(img,Rect2i(8-half,y,half*2,1),c)
		_line(img,Vector2i(3,2),Vector2i(12,2),Color("bbc3b7"))
		_rect(img,Rect2i(7,3,2,10),c.lightened(0.3))
	elif tool=="trident":
		_line(img,Vector2i(7,14),Vector2i(7,3),c,2)
		_line(img,Vector2i(3,2),Vector2i(3,6),c,2)
		_line(img,Vector2i(11,2),Vector2i(11,6),c,2)
		_line(img,Vector2i(3,6),Vector2i(11,6),c,2)
	elif tool=="fishing_rod":
		_line(img,Vector2i(2,14),Vector2i(11,1),wood,2)
		_line(img,Vector2i(12,1),Vector2i(14,11),Color("dedbcb"))
		_rect(img,Rect2i(12,11,3,2),c)
	elif tool=="shears" or key=="flint_and_steel":
		_line(img,Vector2i(3,12),Vector2i(12,3),c,2)
		_line(img,Vector2i(4,3),Vector2i(11,12),c.darkened(0.3),2)
	elif d.has("armor_part"):
		match d.armor_part:
			"helmet":
				_rect(img,Rect2i(3,3,10,7),c)
				_rect(img,Rect2i(5,7,6,3),Color.TRANSPARENT)
			"chestplate":
				_rect(img,Rect2i(4,3,8,10),c)
				_rect(img,Rect2i(1,3,4,5),c)
				_rect(img,Rect2i(11,3,4,5),c)
				_rect(img,Rect2i(6,2,4,3),Color.TRANSPARENT)
			"leggings":
				_rect(img,Rect2i(4,2,8,5),c)
				_rect(img,Rect2i(4,7,3,7),c)
				_rect(img,Rect2i(9,7,3,7),c)
			"boots":
				_rect(img,Rect2i(3,5,3,8),c)
				_rect(img,Rect2i(2,11,5,3),c)
				_rect(img,Rect2i(10,5,3,8),c)
				_rect(img,Rect2i(9,11,5,3),c)
	elif key in ["wheat","wheat_item"]:
		for stem in [4,8,12]:
			_line(img,Vector2i(stem,13),Vector2i(stem-1,3),Color("a39b43"))
			for row in [3,5,7]:
				_rect(img,Rect2i(stem-2,row,3,2),c)
	elif key in ["carrot","golden_carrot"]:
		_line(img,Vector2i(4,12),Vector2i(9,5),c,3)
		_line(img,Vector2i(9,4),Vector2i(12,1),Color("75a649"),2)
		_line(img,Vector2i(10,4),Vector2i(14,4),Color("699548"),2)

	elif key.ends_with("bucket"):
		_rect(img,Rect2i(3,5,10,8),Color("a5b5b7"))
		_rect(img,Rect2i(4,4,8,3),c if key!="bucket" else Color("475a61"))
		_rect(img,Rect2i(5,13,6,1),Color("80959c"))
	elif key.begins_with("potion_") or key in ["glass_bottle","water_bottle","dragon_breath"]:
		_rect(img,Rect2i(6,1,4,2),Color("aa8961"))
		_rect(img,Rect2i(7,3,2,4),Color("b3d0cd"))
		_rect(img,Rect2i(4,7,8,7),Color("b1ced1"))
		_rect(img,Rect2i(5,9,6,4),c)
	elif key=="arrow" or key in ["stick","bone","blaze_rod","breeze_rod"]:
		_line(img,Vector2i(2,13),Vector2i(12,3),c,2)
		if key=="arrow":
			_rect(img,Rect2i(11,1,3,4),Color("c6d5d6"))
			_rect(img,Rect2i(1,11,4,3),Color("e1e1cc"))
	elif key=="elytra":
		_line(img,Vector2i(6,4),Vector2i(2,13),c,3)
		_line(img,Vector2i(9,4),Vector2i(12,13),c,3)
	elif key=="boat" or key=="minecart":
		_rect(img,Rect2i(2,7,12,6),c)
		_rect(img,Rect2i(4,6,8,4),c.darkened(0.4))
		if key=="boat": _line(img,Vector2i(2,12),Vector2i(13,4),wood,1)
	elif key=="book":
		_rect(img,Rect2i(3,2,10,12),c)
		_rect(img,Rect2i(5,3,7,10),Color("dedac4"))
	elif key=="firework_rocket":
		_rect(img,Rect2i(6,4,4,8),Color("e9dfca"))
		_rect(img,Rect2i(5,3,6,3),c)
		_rect(img,Rect2i(7,1,2,3),c)
		_rect(img,Rect2i(7,12,1,3),wood)
	else:
		var egg := not String(d.get("spawn_mob","")).is_empty()
		for y in range(2,14):
			for x in range(2,14):
				var nx := (float(x)-7.5)/(4.8 if egg else 5.5)
				var ny := (float(y)-8.0)/(6.0 if egg else 5.4)
				var inside := nx*nx+ny*ny<1.0
				if key.ends_with("ingot"): inside = y>5 and y<12 and x>2 and x<13
				if key in ["diamond","emerald","quartz","amethyst_shard"]: inside = absf(nx)+absf(ny)<1.1
				if inside:
					var shade := (float(15-x-y)/50.0)+(_noise(x,y,key.hash())-0.5)*0.1
					var pixel := c.lightened(shade)
					if egg and _noise(x/2,y/2,key.hash())<0.3: pixel=c.darkened(0.4)
					if key=="eye_of_ender" and x>5 and x<10 and y>5 and y<11: pixel=Color("19483b")
					img.set_pixel(x,y,pixel)
		if key in ["apple","golden_apple","carrot"]: _rect(img,Rect2i(7,1,2,3),Color("6b933c"))
	_item_images[key] = img
	return img

func make_item_mesh(key: String) -> Node3D:
	var root := Node3D.new()
	var instance := MeshInstance3D.new()
	instance.name = "TexturedGeometry"
	if not _meshes.has(key):
		var data := item(key)
		if int(data.block)>0 and not block(data.block).get("pattern","") in ["plant","sapling","torch","ladder","wire","rail","lever"]:
			_meshes[key] = _block_mesh(int(data.block))
		else:
			var img := _tile_image(block(data.block).tiles[0]) if int(data.block)>0 else _item_image(key)
			_meshes[key] = _extruded_mesh(img)
	instance.mesh = _meshes[key]
	root.add_child(instance)
	return root

func _quad(st: SurfaceTool, a: Vector3, b: Vector3, c: Vector3, d: Vector3, normal: Vector3, uv: Rect2) -> void:
	var points := [a,b,c,a,c,d]
	var coords := [uv.position,uv.position+Vector2(uv.size.x,0),uv.end,uv.position,uv.end,uv.position+Vector2(0,uv.size.y)]
	for index in 6:
		st.set_normal(normal)
		st.set_uv(coords[index])
		st.add_vertex(points[index])

func _block_mesh(number: int) -> ArrayMesh:
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	st.set_material(material(block(number).transparent))
	var lo := -0.5
	var hi := 0.5
	_quad(st,Vector3(hi,hi,lo),Vector3(hi,hi,hi),Vector3(hi,lo,hi),Vector3(hi,lo,lo),Vector3.RIGHT,face_uv(number,0))
	_quad(st,Vector3(lo,hi,hi),Vector3(lo,hi,lo),Vector3(lo,lo,lo),Vector3(lo,lo,hi),Vector3.LEFT,face_uv(number,1))
	_quad(st,Vector3(lo,hi,lo),Vector3(hi,hi,lo),Vector3(hi,hi,hi),Vector3(lo,hi,hi),Vector3.UP,face_uv(number,2))
	_quad(st,Vector3(lo,lo,hi),Vector3(hi,lo,hi),Vector3(hi,lo,lo),Vector3(lo,lo,lo),Vector3.DOWN,face_uv(number,3))
	_quad(st,Vector3(hi,hi,hi),Vector3(lo,hi,hi),Vector3(lo,lo,hi),Vector3(hi,lo,hi),Vector3.BACK,face_uv(number,4))
	_quad(st,Vector3(lo,hi,lo),Vector3(hi,hi,lo),Vector3(hi,lo,lo),Vector3(lo,lo,lo),Vector3.FORWARD,face_uv(number,5))
	return st.commit()
func _extruded_mesh(img: Image) -> ArrayMesh:
	var mat := StandardMaterial3D.new()
	mat.albedo_texture = ImageTexture.create_from_image(img)
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
	mat.roughness = 0.85
	mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	st.set_material(mat)
	for y in 16:
		for x in 16:
			if img.get_pixel(x,y).a<0.1: continue
			var l := (float(x)-8.0)/16.0
			var r := l+1.0/16.0
			var t := (8.0-float(y))/16.0
			var b := t-1.0/16.0
			var front := 0.045
			var back := -0.045
			var uv := Rect2((Vector2(x,y)+Vector2(0.3,0.3))/16.0,Vector2(0.4,0.4)/16.0)
			_quad(st,Vector3(r,t,front),Vector3(l,t,front),Vector3(l,b,front),Vector3(r,b,front),Vector3.BACK,uv)
			_quad(st,Vector3(l,t,back),Vector3(r,t,back),Vector3(r,b,back),Vector3(l,b,back),Vector3.FORWARD,uv)
			if x==0 or img.get_pixel(x-1,y).a<0.1:
				_quad(st,Vector3(l,t,front),Vector3(l,t,back),Vector3(l,b,back),Vector3(l,b,front),Vector3.LEFT,uv)
			if x==15 or img.get_pixel(x+1,y).a<0.1:
				_quad(st,Vector3(r,t,back),Vector3(r,t,front),Vector3(r,b,front),Vector3(r,b,back),Vector3.RIGHT,uv)
			if y==0 or img.get_pixel(x,y-1).a<0.1:
				_quad(st,Vector3(l,t,back),Vector3(r,t,back),Vector3(r,t,front),Vector3(l,t,front),Vector3.UP,uv)
			if y==15 or img.get_pixel(x,y+1).a<0.1:
				_quad(st,Vector3(l,b,front),Vector3(r,b,front),Vector3(r,b,back),Vector3(l,b,back),Vector3.DOWN,uv)
	return st.commit()
