extends Node

var game
var containers: Dictionary = {}
var furnaces: Dictionary = {}
var powered: Dictionary = {}
var tracked: Dictionary = {}
var fluid_queue: Array = []
var active_tnt: Array = []
var portal_cooldown := 0.0
var portal_timer := 0.0
var tick := 0.0
var growth_tick := 0.0
var eyes_inserted: Dictionary = {}
var dragon_defeated := false
var return_positions: Dictionary = {}

func setup(owner_game: Node) -> void:
	game = owner_game
	process_mode = Node.PROCESS_MODE_PAUSABLE

func key(p: Vector3i) -> String:
	return "%s:%d,%d,%d" % [game.world.dimension, p.x, p.y, p.z]

func track(p: Vector3i, block_id: int) -> void:
	var name: String = game.registry.block(block_id).get("key", "")
	tracked[key(p)] = {"p": [p.x, p.y, p.z], "name": name, "dim": game.world.dimension}
	if name in ["water", "lava"]:
		fluid_queue.append({"p": p, "id": block_id, "level": 0})
	if name == "wither_skeleton_skull":
		check_wither(p)

func _process(delta: float) -> void:
	if game == null or not game.ready_to_play:
		return
	portal_cooldown = maxf(0, portal_cooldown - delta)
	for entry in active_tnt.duplicate():
		entry.time -= delta
		var model: Node3D = entry.model
		if is_instance_valid(model):
			model.scale = Vector3.ONE * (0.8 + sin(entry.time * 20) * 0.06)
		if entry.time <= 0:
			if is_instance_valid(model):
				model.queue_free()
			active_tnt.erase(entry)
			game.explode(entry.position, 4.0)
	_check_portals(delta)
	tick += delta
	growth_tick += delta
	if tick >= 0.5:
		tick = 0
		_tick_furnaces()
		_tick_fluids()
		_tick_redstone()
		_tick_hoppers()
	if growth_tick >= 12:
		growth_tick = 0
		_tick_crops()

func interact(p: Vector3i, normal: Vector3i, item_key: String) -> bool:
	var block_name: String = game.registry.block(game.world.get_block(p)).get("key", "")
	if not Input.is_action_pressed("sneak"):
		for tkey in tracked:
			var state: Dictionary = tracked[tkey]
			if state.dim == game.world.dimension and state.get("open", false):
				var door_pos := Vector3i(int(state.p[0]), int(state.p[1]), int(state.p[2]))
				if Vector3(door_pos).distance_to(Vector3(p + normal)) < 1.5:
					var bounds := AABB(Vector3(door_pos), Vector3.ONE)
					if not bounds.intersects(AABB(game.player.position - Vector3(0.3, 0, 0.3), Vector3(0.6, 1.8, 0.6))):
						game.world.set_block(door_pos, game.registry.id(state.name))
						state.open = false
						game.sound("click")
						return true
	if item_key == "glass_bottle" and block_name == "water":
		if not game.creative:
			game.inventory.consume_held()
		game.give_item("water_bottle", 1)
		return true
	if block_name == "respawn_anchor":
		if item_key == "glowstone":
			tracked[key(p)] = {"p": [p.x, p.y, p.z], "name": block_name, "dim": game.world.dimension, "charges": mini(4, int(tracked.get(key(p), {}).get("charges", 0)) + 1)}
			game.consume_selected()
			game.notify("Respawn anchor charged")
		elif game.world.dimension != "nether":
			game.world.set_block(p, 0)
			game.explode(Vector3(p), 5)
		elif int(tracked.get(key(p), {}).get("charges", 0)) > 0:
			game.player.bed_spawn = Vector3(p) + Vector3(1.5, 1, 0.5)
			game.player.bed_dimension = "nether"
			game.notify("Nether respawn point set")
		else:
			game.notify("Charge the anchor with glowstone")
		return true
	if item_key == "flint_and_steel":
		if block_name == "tnt":
			ignite_tnt(p)
			return true
		if activate_nether_portal(p + normal):
			return true
	if item_key == "eye_of_ender" and block_name in ["end_portal_frame", "end_portal_frame_filled"]:
		if block_name == "end_portal_frame":
			game.world.set_block(p, game.registry.id("end_portal_frame_filled"))
			if not game.creative:
				game.inventory.consume_held()
			game.sound("portal")
		activate_end_portal(p)
		return true
	if item_key.ends_with("_hoe") and block_name in ["grass", "dirt", "coarse_dirt"]:
		game.world.set_block(p, game.registry.id("farmland"))
		game.sound("place")
		return true
	if item_key in ["wheat_seeds", "seeds", "carrot", "potato"] and block_name == "farmland":
		var plant := "wheat" if item_key in ["wheat_seeds", "seeds"] else item_key + "_crop"
		if game.registry.id(plant) == 0:
			plant = "wheat"
		game.world.set_block(p + Vector3i.UP, game.registry.id(plant))
		track(p + Vector3i.UP, game.registry.id(plant))
		if not game.creative:
			game.inventory.consume_held()
		return true
	if item_key == "bone_meal":
		if block_name.contains("sapling"):
			_grow_tree(p, block_name)
		elif block_name in ["wheat", "carrot_crop", "potato_crop"]:
			game.world.set_block(p, game.registry.id({"wheat":"wheat_mature","carrot_crop":"carrot_mature","potato_crop":"potato_mature"}.get(block_name,"wheat_mature")))
		else:
			return false
		if not game.creative:
			game.inventory.consume_held()
		return true
	if item_key in ["bucket", "water_bucket", "lava_bucket"]:
		if item_key == "bucket" and block_name in ["water", "lava"]:
			game.world.set_block(p, 0)
			if not game.creative:
				game.inventory.consume_held()
			game.give_item(block_name + "_bucket", 1)
			return true
		if item_key != "bucket":
			if item_key == "water_bucket" and game.world.dimension == "nether":
				game.sound("fuse")
			else:
				var fluid_name := item_key.trim_suffix("_bucket")
				game.world.set_block(p + normal, game.registry.id(fluid_name))
				track(p + normal, game.registry.id(fluid_name))
			if not game.creative:
				game.inventory.consume_held()
				game.give_item("bucket", 1)
			return true
	if Input.is_action_pressed("sneak"):
		return false
	if block_name in ["crafting_table", "furnace", "blast_furnace", "smoker", "smithing_table", "enchanting_table", "brewing_stand", "anvil", "stonecutter"]:
		game.ui.open_inventory(block_name, p)
		return true
	if block_name.contains("chest") or block_name in ["barrel", "shulker_box", "hopper", "dispenser", "dropper"]:
		game.ui.open_inventory("container", p)
		return true
	if block_name == "bed" or block_name.ends_with("_bed"):
		if game.world.dimension != "overworld":
			game.world.set_block(p, 0)
			game.explode(Vector3(p) + Vector3.ONE * 0.5, 5)
		else:
			game.player.bed_spawn = Vector3(p) + Vector3(0.5, 1.1, 1.5)
			game.player.bed_dimension = "overworld"
			game.time_of_day = 0.25
			game.notify("Spawn point set · Good morning")
		return true
	if block_name in ["lever", "lever_on", "stone_button", "oak_button", "button"]:
		game.world.set_block(p, game.registry.id("lever" if block_name == "lever_on" else "lever_on"))
		track(p, game.world.get_block(p))
		game.sound("click")
		return true
	if block_name.ends_with("_door") or block_name.ends_with("_trapdoor") or block_name.ends_with("_fence_gate"):
		# Open state is retained as a tracked block and restored on a nearby right click.
		tracked[key(p)] = {"p": [p.x, p.y, p.z], "name": block_name, "dim": game.world.dimension, "open": true}
		game.world.set_block(p, 0)
		game.notify("Opened · use the threshold to close")
		return true
	if block_name == "beacon":
		game.player.effects.speed = 120.0
		game.player.effects.regeneration = 120.0
		game.notify("Beacon · Speed and regeneration for 2 minutes")
		return true
	return false

func activate_nether_portal(start: Vector3i) -> bool:
	var obsidian: int = game.registry.id("obsidian")
	for axis in [Vector3i.RIGHT, Vector3i.BACK]:
		for dx in range(-3, 2):
			for dy in range(-4, 2):
				var base: Vector3i = start + axis * dx + Vector3i.UP * dy
				var valid := true
				for y in range(5):
					for x in range(4):
						if (x == 0 or x == 3) and (y == 0 or y == 4):
							continue
						if x == 0 or x == 3 or y == 0 or y == 4:
							if game.world.get_block(base + axis * x + Vector3i.UP * y) != obsidian:
								valid = false
				if not valid:
					continue
				for y in range(1, 4):
					for x in range(1, 3):
						game.world.set_block(base + axis * x + Vector3i.UP * y, game.registry.id("nether_portal"))
				game.sound("portal")
				game.notify("Nether portal ignited")
				return true
	return false

func make_portal(at: Vector3) -> Vector3:
	var base := Vector3i(floori(at.x) - 1, floori(at.y) - 1, floori(at.z))
	for x in range(-1, 5):
		for z in range(-2, 3):
			game.world.set_block(base + Vector3i(x, 0, z), game.registry.id("obsidian"))
			for y in range(1, 5):
				game.world.set_block(base + Vector3i(x, y, z), 0)
	for x in 4:
		for y in 5:
			game.world.set_block(base + Vector3i(x, y, 0), game.registry.id("obsidian" if x == 0 or x == 3 or y == 0 or y == 4 else "nether_portal"))
	return Vector3(base) + Vector3(1.5, 1.1, 1.5)

func activate_end_portal(p: Vector3i) -> bool:
	for cx in range(p.x - 3, p.x + 4):
		for cz in range(p.z - 3, p.z + 4):
			var count := 0
			for offset in range(-1, 2):
				for edge in [Vector3i(offset, 0, -2), Vector3i(offset, 0, 2), Vector3i(-2, 0, offset), Vector3i(2, 0, offset)]:
					if game.world.get_block(Vector3i(cx, p.y, cz) + edge) == game.registry.id("end_portal_frame_filled"):
						count += 1
			if count == 12:
				for x in range(-1, 2):
					for z in range(-1, 2):
						game.world.set_block(Vector3i(cx + x, p.y, cz + z), game.registry.id("end_portal"))
				game.notify("The End portal is open")
				return true
	return false

func _check_portals(delta: float) -> void:
	if portal_cooldown > 0:
		return
	var feet := Vector3i(floori(game.player.position.x), floori(game.player.position.y + 0.3), floori(game.player.position.z))
	var name: String = game.registry.block(game.world.get_block(feet)).get("key", "")
	var below: String = game.registry.block(game.world.get_block(feet + Vector3i.DOWN)).get("key", "")
	if name == "nether_portal":
		portal_timer += delta
		if portal_timer > (0.6 if game.creative else 2.0):
			portal_timer = 0
			portal_cooldown = 4.0
			game.travel_dimension("overworld" if game.world.dimension == "nether" else "nether", true)
	elif name == "end_portal" or below == "end_portal":
		portal_cooldown = 4.0
		game.travel_dimension("overworld" if game.world.dimension == "end" else "end", false)
	elif name == "end_gateway" or below == "end_gateway":
		portal_cooldown = 4.0
		game.teleport(game.world.locate_structure("end_city") if absf(game.player.position.x) < 150 else Vector3(47, 28, 0))
	else:
		portal_timer = 0

func ignite_tnt(p: Vector3i) -> void:
	if game.world.get_block(p) != game.registry.id("tnt"):
		return
	game.world.set_block(p, 0)
	var model: Node3D = game.registry.make_item_mesh("tnt")
	add_child(model)
	model.position = Vector3(p) + Vector3.ONE * 0.5
	active_tnt.append({"position": model.position, "time": 3.0, "model": model})
	game.sound("fuse")

func _tick_fluids() -> void:
	var batch: Array = fluid_queue.slice(0, mini(10, fluid_queue.size()))
	fluid_queue = fluid_queue.slice(mini(10, fluid_queue.size()))
	for entry in batch:
		var p: Vector3i = entry.p
		if game.world.get_block(p) != int(entry.id) or int(entry.level) > 3:
			continue
		for d in [Vector3i.DOWN, Vector3i.RIGHT, Vector3i.LEFT, Vector3i.FORWARD, Vector3i.BACK]:
			var n: Vector3i = p + d
			var other: int = game.world.get_block(n)
			if (entry.id == game.registry.id("lava") and other == game.registry.id("water")) or (entry.id == game.registry.id("water") and other == game.registry.id("lava")):
				game.world.set_block(n, game.registry.id("obsidian" if entry.id == game.registry.id("water") else "cobblestone"))
			elif other == 0 and n.y > -30:
				game.world.set_block(n, int(entry.id))
				fluid_queue.append({"p": n, "id": entry.id, "level": int(entry.level) + (0 if d == Vector3i.DOWN else 1)})
				if d == Vector3i.DOWN:
					break
	if fluid_queue.size() > 256:
		fluid_queue.resize(256)

func container(p: Vector3i) -> Array:
	var k := "shared_ender_chest" if game.registry.block(game.world.get_block(p)).get("key", "") == "ender_chest" else key(p)
	if not containers.has(k):
		var content: Array = []
		for i in 27:
			content.append({})
		var loot: Array = game.world.loot_for(p)
		for i in mini(loot.size(), 27):
			content[i] = game.inventory.stack(loot[i].id, loot[i].count)
		containers[k] = content
	return containers[k]

func furnace(p: Vector3i) -> Dictionary:
	var k := key(p)
	if not furnaces.has(k):
		furnaces[k] = {"input": {}, "fuel": {}, "output": {}, "progress": 0.0, "burn": 0.0}
	return furnaces[k]

func _tick_furnaces() -> void:
	for k in furnaces:
		var f: Dictionary = furnaces[k]
		if f.input.is_empty():
			f.progress = 0.0
			continue
		var recipe := {}
		for r in game.registry.recipes:
			if r.get("station", "") in ["furnace", "smoker", "blast_furnace"] and r.get("ingredients", {}).has(f.input.get("id", "")):
				recipe = r
				break
		if recipe.is_empty():
			continue
		if not f.output.is_empty() and (f.output.id != recipe.output or int(f.output.count) >= 64):
			continue
		if f.burn <= 0 and not f.fuel.is_empty():
			var fuel_key: String = f.fuel.id
			if fuel_key in ["coal", "charcoal", "coal_block", "lava_bucket"] or fuel_key.contains("planks") or fuel_key.contains("log"):
				f.burn = 80.0 if fuel_key in ["coal", "charcoal"] else 16.0
				f.fuel.count -= 1
				if f.fuel.count <= 0:
					f.fuel = {}
		if f.burn > 0:
			f.burn -= 0.5
			f.progress += 0.5
			if f.progress >= 8:
				f.progress = 0
				f.input.count -= 1
				if f.input.count <= 0:
					f.input = {}
				if f.output.is_empty():
					f.output = game.inventory.stack(recipe.output, int(recipe.get("count", 1)))
				else:
					f.output.count += int(recipe.get("count", 1))
				game.add_xp(1)

func _tick_redstone() -> void:
	powered.clear()
	var queue: Array = []
	for k in tracked:
		var t: Dictionary = tracked[k]
		if t.dim != game.world.dimension:
			continue
		var p := Vector3i(int(t.p[0]), int(t.p[1]), int(t.p[2]))
		var name: String = game.registry.block(game.world.get_block(p)).get("key", "")
		if name in ["lever_on", "redstone_block", "redstone_torch"]:
			queue.append({"p": p, "power": 15})
		if name.contains("pressure_plate") and game.player.position.distance_to(Vector3(p)) < 1.6:
			queue.append({"p": p, "power": 15})
	var visited := 0
	while not queue.is_empty() and visited < 512:
		var entry: Dictionary = queue.pop_front()
		var p: Vector3i = entry.p
		var power: int = entry.power
		if int(powered.get(p, -1)) >= power:
			continue
		powered[p] = power
		visited += 1
		for d in [Vector3i.RIGHT, Vector3i.LEFT, Vector3i.UP, Vector3i.DOWN, Vector3i.FORWARD, Vector3i.BACK]:
			var n: Vector3i = p + d
			var name: String = game.registry.block(game.world.get_block(n)).get("key", "")
			if name in ["redstone_dust", "repeater", "comparator"] and power > 1:
				queue.append({"p": n, "power": power - 1})
			elif name in ["redstone_lamp", "redstone_lamp_on"]:
				powered[n] = power
				game.world.set_block(n, game.registry.id("redstone_lamp_on"))
				track(n, game.registry.id("redstone_lamp_on"))
			elif name == "tnt":
				ignite_tnt(n)
			elif name in ["piston", "sticky_piston"] and not tracked.get(key(n), {}).get("extended", false):
				var push := n + Vector3i.RIGHT
				var pushed: int = game.world.get_block(push)
				if game.world.get_block(push + Vector3i.RIGHT) == 0 and pushed != game.registry.id("bedrock"):
					game.world.set_block(push + Vector3i.RIGHT, pushed)
					game.world.set_block(push, game.registry.id("oak_planks"))
					tracked[key(n)] = {"p": [n.x, n.y, n.z], "name": name, "dim": game.world.dimension, "extended": true}
	for k in tracked.keys():
		var t: Dictionary = tracked[k]
		if t.dim != game.world.dimension:
			continue
		var p := Vector3i(int(t.p[0]), int(t.p[1]), int(t.p[2]))
		if t.name == "redstone_lamp_on" and not powered.has(p):
			game.world.set_block(p, game.registry.id("redstone_lamp"))

func _tick_crops() -> void:
	for k in tracked.keys():
		var t: Dictionary = tracked[k]
		if t.dim != game.world.dimension or randf() > 0.35:
			continue
		var p := Vector3i(int(t.p[0]), int(t.p[1]), int(t.p[2]))
		var name: String = game.registry.block(game.world.get_block(p)).get("key", "")
		if name in ["wheat", "carrot_crop", "potato_crop"]:
			game.world.set_block(p, game.registry.id({"wheat":"wheat_mature","carrot_crop":"carrot_mature","potato_crop":"potato_mature"}.get(name,"wheat_mature")))
		elif name.ends_with("_sapling"):
			_grow_tree(p, name)

func _grow_tree(p: Vector3i, name: String) -> void:
	var wood := name.trim_suffix("_sapling")
	for y in range(1, 6):
		game.world.set_block(p + Vector3i.UP * y, game.registry.id(wood + "_log"))
	for x in range(-2, 3):
		for z in range(-2, 3):
			for y in range(4, 7):
				if abs(x) + abs(z) < 4 and game.world.get_block(p + Vector3i(x, y, z)) == 0:
					game.world.set_block(p + Vector3i(x, y, z), game.registry.id(wood + "_leaves"))
	game.world.set_block(p, game.registry.id(wood + "_log"))

func check_wither(p: Vector3i) -> void:
	for axis in [Vector3i.RIGHT, Vector3i.BACK]:
		for offset in range(-2, 1):
			var left: Vector3i = p + axis * offset
			var valid := true
			for i in 3:
				if game.world.get_block(left + axis * i) != game.registry.id("wither_skeleton_skull") or game.world.get_block(left + axis * i + Vector3i.DOWN) not in [game.registry.id("soul_sand"), game.registry.id("soul_soil")]:
					valid = false
			if game.world.get_block(left + axis + Vector3i.DOWN * 2) not in [game.registry.id("soul_sand"), game.registry.id("soul_soil")]:
				valid = false
			if valid:
				for i in 3:
					game.world.set_block(left + axis * i, 0)
					game.world.set_block(left + axis * i + Vector3i.DOWN, 0)
				game.world.set_block(left + axis + Vector3i.DOWN * 2, 0)
				game.entities.spawn_mob("wither", Vector3(left + axis) + Vector3.UP * 2)
				game.sound("explosion")
				return

func serialize() -> Dictionary:
	return {"containers": containers, "furnaces": furnaces, "tracked": tracked, "dragon_defeated": dragon_defeated, "return_positions": return_positions}

func restore(data: Dictionary) -> void:
	containers = data.get("containers", {})
	furnaces = data.get("furnaces", {})
	tracked = data.get("tracked", {})
	dragon_defeated = bool(data.get("dragon_defeated", false))
	return_positions = data.get("return_positions", {})

func sort_copper_chest(at: Vector3) -> bool:
	var source: Array = []
	var destination: Array = []
	for tkey in tracked:
		var t: Dictionary = tracked[tkey]
		if t.dim != game.world.dimension:
			continue
		var p := Vector3i(int(t.p[0]), int(t.p[1]), int(t.p[2]))
		if Vector3(p).distance_to(at) > 10:
			continue
		var name: String = game.registry.block(game.world.get_block(p)).get("key", "")
		if name == "copper_chest":
			source = container(p)
		elif name in ["chest", "barrel"]:
			destination = container(p)
	if not source.is_empty() and not destination.is_empty():
		return _transfer_one(source, destination)
	return false

func _transfer_one(source: Array, destination: Array) -> bool:
	for i in source.size():
		if source[i].is_empty():
			continue
		for j in destination.size():
			if destination[j].is_empty() or (destination[j].get("id", "") == source[i].id and not source[i].has("durability") and int(destination[j].count) < int(game.registry.item(source[i].id).get("stack", 64))):
				if destination[j].is_empty():
					destination[j] = source[i].duplicate(true)
					destination[j].count = 1
				else:
					destination[j].count += 1
				source[i].count -= 1
				if source[i].count <= 0:
					source[i] = {}
				return true
	return false

func _tick_hoppers() -> void:
	for tkey in tracked:
		var t: Dictionary = tracked[tkey]
		if t.dim != game.world.dimension or t.name != "hopper":
			continue
		var p := Vector3i(int(t.p[0]), int(t.p[1]), int(t.p[2]))
		if game.world.get_block(p) != game.registry.id("hopper"):
			continue
		var own: Array = container(p)
		for delta in [Vector3i.UP, Vector3i.DOWN]:
			var neighbor: Vector3i = p + delta
			var block_name: String = game.registry.block(game.world.get_block(neighbor)).get("key", "")
			if block_name.contains("chest") or block_name in ["barrel", "hopper"]:
				var other: Array = container(neighbor)
				if delta == Vector3i.UP:
					_transfer_one(other, own)
				else:
					_transfer_one(own, other)
