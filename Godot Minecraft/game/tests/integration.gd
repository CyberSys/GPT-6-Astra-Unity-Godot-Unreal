extends Node

var checks := 0
var failures: Array[String] = []

func check(condition: bool, description: String) -> void:
	checks += 1
	if condition:
		print("PASS ", description)
	else:
		failures.append(description)
		push_error("FAIL " + description)

func run(g: Node) -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	await get_tree().create_timer(1.5).timeout
	check(g.creative, "default Creative mode")
	check(g.player.is_on_floor(), "player grounded on actual chunk physics")
	check(g.world.chunks.size() >= 9, "chunk meshes loaded")
	check(g.registry.blocks.size() > 200 and g.registry.items.size() > 300, "broad registry loaded")
	check(g.registry.icon("diamond_pickaxe") != null, "generated item icon")
	check(g.registry.id("obsidian") > 0 and g.registry.id("end_portal_frame_filled") > 0, "progression blocks registered")
	for key in ["move_forward", "jump", "attack", "use", "inventory", "game_mode", "pause"]:
		check(InputMap.has_action(key), "input map " + key)
	g.player.set_physics_process(false)
	var initial_pos: Vector3 = g.player.position
	var p := Vector3i(-1, 38, -1)
	g.world.set_block(p, g.registry.id("diamond_block"))
	check(g.world.get_block(p) == g.registry.id("diamond_block"), "negative-coordinate edit")
	var ray: Dictionary = g.world.raycast(Vector3(-0.5, 41, -0.5), Vector3.DOWN, 6)
	check(ray.get("hit", false) and ray.pos == p and ray.normal == Vector3i.UP, "DDA targeting and face normal")
	g.inventory.slots[0] = g.inventory.stack("stone", 8)
	g.inventory.selected = 0
	g.hit = {"hit": true, "pos": p, "normal": Vector3i.UP, "id": g.registry.id("diamond_block"), "distance": 3.0}
	g._use()
	check(g.world.get_block(p + Vector3i.UP) == g.registry.id("stone"), "Creative placement changes voxel")
	check(g.inventory.held().count == 8, "Creative unlimited placement")
	g.hit = {"hit": true, "pos": p + Vector3i.UP, "normal": Vector3i.UP, "id": g.registry.id("stone"), "distance": 3.0}
	g.action_cooldown = 0
	g._mine(0.02)
	check(g.world.get_block(p + Vector3i.UP) == 0, "Creative instant block breaking")
	g.ui.open_inventory()
	await get_tree().process_frame
	check(g.ui.page == "inventory" and g.ui.catalog_grid.get_child_count() > 250, "Creative catalog opens with real slots")
	g.ui.search_text = "diamond pickaxe"
	g.ui._update_catalog()
	await get_tree().process_frame
	check(g.ui.catalog_grid.get_child_count() >= 1 and g.ui.catalog_grid.get_child_count() < 10, "Creative text search filters catalog")
	g.ui.close()
	g.toggle_mode()
	check(not g.creative and not g.player.flying, "Survival removes flight and Creative inventory")
	check(g.inventory.held().is_empty(), "fresh Survival inventory empty")
	g.give_item("oak_log", 2)
	var plank_recipe := {}
	for recipe in g.registry.recipes:
		if recipe.output == "oak_planks" and recipe.ingredients.has("oak_log"):
			plank_recipe = recipe
			break
	check(not plank_recipe.is_empty() and g.inventory.craft(plank_recipe), "logs craft into planks")
	check(g.inventory.count_item("oak_log") == 1 and g.inventory.count_item("oak_planks") == 4, "craft consumes exact resources")
	g.inventory.slots[0] = g.inventory.stack("diamond_pickaxe", 1)
	g.inventory.selected = 0
	var durability: int = g.inventory.held().durability
	g.inventory.damage_tool()
	check(g.inventory.held().durability == durability - 1, "tool durability")
	g.player.hunger = 8
	check(g.player.eat("bread") and g.player.hunger > 8, "food restores hunger")
	g.player.health = 20
	g.player.damage_timer = 0
	g.hurt_player(4)
	check(g.player.health < 20, "Survival health damage")
	g.ui.open_inventory()
	await get_tree().process_frame
	check(g.ui.station == "hand" and g.ui.content.get_child_count() > 1, "Survival backpack and crafting UI opens")
	g.ui.close()
	var furnace: Dictionary = g.mechanics.furnace(Vector3i(3, 31, 3))
	furnace.input = g.inventory.stack("raw_iron", 1)
	furnace.fuel = g.inventory.stack("coal", 1)
	for i in 17:
		g.mechanics._tick_furnaces()
	check(furnace.output.get("id", "") == "iron_ingot", "fuelled furnace smelts iron")
	check(furnace.input.is_empty() and furnace.fuel.is_empty(), "smelting consumes input and fuel")
	var chest: Array = g.mechanics.container(Vector3i(5, 31, 3))
	chest[0] = g.inventory.stack("diamond", 7)
	g.toggle_mode()
	var base := Vector3i(6, 36, 8)
	for x in 4:
		for y in 5:
			g.world.set_block(base + Vector3i(x, y, 0), g.registry.id("obsidian") if x == 0 or x == 3 or y == 0 or y == 4 else 0)
	check(g.mechanics.activate_nether_portal(base + Vector3i(1, 1, 0)), "constructed obsidian frame ignites")
	check(g.world.get_block(base + Vector3i(1, 2, 0)) == g.registry.id("nether_portal"), "portal interior activated")
	var selected_before: String = g.inventory.held_id()
	g.travel_dimension("nether", true)
	check(g.world.dimension == "nether" and g.entities.current_dimension == "nether", "Nether travel updates world and entity dimension")
	check(g.inventory.held_id() == selected_before, "portal preserves inventory")
	g.world.set_block(p, g.registry.id("gold_block"))
	g.travel_dimension("overworld", true)
	check(g.world.get_block(p) == g.registry.id("diamond_block"), "Overworld modifications survive roundtrip")
	g.travel_dimension("nether")
	check(g.world.get_block(p) == g.registry.id("gold_block"), "Nether modifications survive roundtrip")
	g.travel_dimension("overworld")
	var center := Vector3i(14, 37, 14)
	for offset in range(-1, 2):
		for edge in [Vector3i(offset, 0, -2), Vector3i(offset, 0, 2), Vector3i(-2, 0, offset), Vector3i(2, 0, offset)]:
			g.world.set_block(center + edge, g.registry.id("end_portal_frame_filled"))
	check(g.mechanics.activate_end_portal(center + Vector3i(-2, 0, 0)), "12 filled End frames activate portal")
	check(g.world.get_block(center) == g.registry.id("end_portal"), "End portal has active center")
	var lever := Vector3i(20, 38, 20)
	for i in 4:
		var block_key: String = ["lever_on", "redstone_dust", "redstone_dust", "redstone_lamp"][i]
		g.world.set_block(lever + Vector3i.RIGHT * i, g.registry.id(block_key))
		g.mechanics.track(lever + Vector3i.RIGHT * i, g.registry.id(block_key))
	g.mechanics._tick_redstone()
	check(g.world.get_block(lever + Vector3i.RIGHT * 3) == g.registry.id("redstone_lamp_on"), "lever-wire-lamp power propagation")
	g.world.set_block(lever, g.registry.id("lever"))
	g.mechanics._tick_redstone()
	check(g.world.get_block(lever + Vector3i.RIGHT * 3) == g.registry.id("redstone_lamp"), "lamp turns off when signal removed")
	var explosive := Vector3i(23, 40, 23)
	g.world.set_block(explosive, g.registry.id("stone"))
	g.explode(Vector3(explosive) + Vector3.ONE * 0.5, 2.5)
	check(g.world.get_block(explosive) == 0, "explosion destroys voxel terrain")
	check(g.save_game("user://tests/integration.json"), "atomic JSON save")
	g.world.set_block(p, 0)
	check(g.load_game("user://tests/integration.json"), "JSON save loads")
	check(g.world.get_block(p) == g.registry.id("diamond_block"), "saved edited voxel restored")
	check(g.mechanics.container(Vector3i(5, 31, 3))[0].count == 7, "container contents restored")
	g.travel_dimension("end")
	g.entities._initial_spawns()
	g.entities.initialized_dimension = true
	var dragons := 0
	var crystals := 0
	for mob in g.entities.mobs:
		if mob.key == "ender_dragon": dragons += 1
		if mob.key == "end_crystal": crystals += 1
	check(dragons == 1 and crystals == 10, "End main island has one dragon and ten crystals")
	g.boss_defeated("ender_dragon")
	check(g.mechanics.dragon_defeated and g.world.dragon_defeated, "boss completion persists to both systems")
	check(g.world.get_block(Vector3i(0, 29, 0)) == g.registry.id("end_portal"), "dragon victory opens exit")
	g.creative = false
	g.inventory = g.survival_inventory
	g.player.health = 2
	g.player.damage_timer = 0
	g.inventory.offhand = g.inventory.stack("totem_of_undying", 1)
	g.player.hurt(8)
	check(g.player.health > 0 and g.inventory.offhand.is_empty(), "totem prevents fatal damage and is consumed")
	g.inventory.slots[g.inventory.selected] = g.inventory.stack("milk_bucket", 1)
	g.hit = {}
	g._use()
	check(g.player.effects.is_empty() and g.inventory.count_item("bucket") > 0, "milk clears effects and returns bucket")
	g.creative = true
	g.inventory = g.creative_inventory
	g.inventory.slots[g.inventory.selected] = g.inventory.stack("name_tag", 1)
	g.rename_item("Astra sheep")
	check(g.inventory.held().get("custom_name", "") == "Astra sheep", "anvil renames selected item")
	var named: Node3D = g.entities.spawn_mob("sheep", g.player.position + Vector3(2, 1, 0))
	g.name_mob(named, "Astra sheep")
	check(named.has_node("NameTag") and named.get_meta("custom_name", "") == "Astra sheep", "name tag produces persistent visible mob name")
	var name_saved := false
	for entry in g.entities.export_state():
		if entry.get("custom_name", "") == "Astra sheep":
			name_saved = true
	check(name_saved, "named mob included in entity serialization")
	for voice in g.audio.get_children():
		if voice is AudioStreamPlayer:
			voice.stop()
			voice.stream = null
	await get_tree().process_frame
	await get_tree().process_frame
	print("ASTRA_INTEGRATION_RESULT checks=%d failures=%d" % [checks, failures.size()])
	if not failures.is_empty():
		print("Failures: ", failures)
	get_tree().quit(0 if failures.is_empty() else 1)
