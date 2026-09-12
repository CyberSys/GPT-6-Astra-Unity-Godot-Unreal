extends SceneTree

## Run: Godot --headless --path . --script res://game/tools/generate_assets.gd
func _initialize() -> void:
	var registry = preload("res://game/data/registry.gd").new()
	registry.setup()
	for folder in ["textures","materials","meshes"]:
		DirAccess.make_dir_recursive_absolute("res://game/generated/"+folder)
	registry.atlas_image.save_png("res://game/generated/textures/block_atlas.png")
	var keys: Array = registry.items.keys()
	var sheet := Image.create(32*24,32*ceili(float(keys.size())/24.0),false,Image.FORMAT_RGBA8)
	var manifest := {}
	var errors: Array[String] = []
	for index in keys.size():
		var key: String = keys[index]
		var tex: Texture2D = registry.icon(key)
		sheet.blit_rect(tex.get_image(),Rect2i(0,0,32,32),Vector2i((index%24)*32,(index/24)*32))
		manifest[key] = {"name":registry.item(key).name,"category":registry.item(key).category,"icon_rect":[(index%24)*32,(index/24)*32,32,32],"block":registry.item(key).block}
	for recipe in registry.recipes:
		if not registry.items.has(recipe.output): errors.append("Missing recipe output: "+recipe.output)
		for ingredient in recipe.ingredients:
			if not registry.items.has(ingredient): errors.append("Missing ingredient: "+ingredient)
	for mob in registry.mob_defs:
		for drop in registry.mob_defs[mob].drops:
			if not registry.items.has(drop): errors.append("Missing mob drop: "+drop)
	sheet.save_png("res://game/generated/textures/item_icons.png")
	var preview_keys := ["grass","oak_log","birch_log","stone","diamond_ore","cherry_leaves","netherrack","end_stone","diamond_pickaxe","copper_axe","iron_sword","netherite_spear","bow","crossbow","shield","trident","fishing_rod","iron_helmet","diamond_chestplate","water_bucket","potion_healing","eye_of_ender","pig_spawn_egg","ender_dragon_spawn_egg"]
	var preview := Image.create(256,96,false,Image.FORMAT_RGBA8)
	for i in preview_keys.size():
		preview.blit_rect(registry.icon(preview_keys[i]).get_image(),Rect2i(0,0,32,32),Vector2i((i%8)*32,(i/8)*32))
	preview.save_png("res://game/generated/textures/asset_preview.png")
	var file := FileAccess.open("res://game/generated/content_manifest.json",FileAccess.WRITE)
	file.store_string(JSON.stringify({"blocks":registry.blocks.size(),"items":keys.size(),"recipes":registry.recipes.size(),"mobs":registry.mob_defs.size(),"icons":manifest},"\t"))
	file.close()
	for key in ["diamond_pickaxe","iron_sword","copper_axe","netherite_spear","bow","crossbow","shield","trident","fishing_rod"]:
		var node: Node3D = registry.make_item_mesh(key)
		ResourceSaver.save(node.get_child(0).mesh,"res://game/generated/meshes/"+key+".tres")
		node.free()
	ResourceSaver.save(registry.material(false),"res://game/generated/materials/blocks.tres")
	ResourceSaver.save(registry.material(true),"res://game/generated/materials/transparent.tres")
	print("ASSET_GENERATION blocks=",registry.blocks.size()," items=",keys.size()," recipes=",registry.recipes.size()," mobs=",registry.mob_defs.size()," atlas=",registry.atlas_image.get_size())
	for error in errors: push_error(error)
	print("ASSET_VALIDATION ","PASS" if errors.is_empty() else "FAIL")
	quit(0 if errors.is_empty() else 1)
