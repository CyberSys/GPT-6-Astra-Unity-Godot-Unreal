extends Node3D
const Mob = preload("res://game/entities/mob.gd")
const Vehicle = preload("res://game/entities/vehicle.gd")
const Model = preload("res://game/entities/mob_model.gd")

var game: Node
var mobs: Array = []
var vehicles: Array = []
var drops: Array[Dictionary] = []
var projectiles: Array[Dictionary] = []
var mounted_mob: Node3D
var spawn_timer: float = 3.0
var dimension_age: float = 0.0
var initialized_dimension: bool = false
var dimension_states: Dictionary = {}
var current_dimension: String = "overworld"

func setup(main: Node) -> void:
	game = main
	current_dimension = game.world.dimension
	process_mode = Node.PROCESS_MODE_PAUSABLE

func spawn_mob(key: String, position_value: Vector3) -> Node3D:
	if mobs.size() >= 112: game.notify("Достигнут лимит существ (112)"); return null
	if key == "dragon": key = "ender_dragon"
	if key == "golem": key = "iron_golem"
	var data: Dictionary = game.registry.mob_defs.get(key, {})
	if data.is_empty() and key != "end_crystal": return null
	var mob := Mob.new()
	mob.setup(self, key, position_value, data)
	mobs.append(mob)
	return mob

func spawn_vehicle(key: String, position_value: Vector3) -> Node3D:
	if vehicles.size() >= 24: return null
	var vehicle := Vehicle.new()
	vehicle.setup(self, key, position_value)
	vehicles.append(vehicle)
	game.notify("Транспорт размещён · ПКМ сесть, Shift спешиться")
	return vehicle

func _ray_vehicle(origin: Vector3, direction: Vector3, reach: float) -> Node3D:
	var result: Node3D
	var distance: float = reach
	for vehicle in vehicles:
		if not is_instance_valid(vehicle): continue
		var bounds := AABB(vehicle.global_position - Vector3(0.85, 0, 1.0), Vector3(1.7, 0.85, 2.0))
		var hit: Variant = bounds.intersects_ray(origin, direction)
		if hit is Vector3 and origin.distance_to(hit) < distance:
			result = vehicle
			distance = origin.distance_to(hit)
	return result

func spawn_drop(key: String, count: int, position_value: Vector3, metadata: Dictionary = {}) -> Node3D:
	metadata = metadata.duplicate(true)
	metadata.erase("id")
	metadata.erase("count")
	if count <= 0 or not game.registry.items.has(key): return null
	for existing in drops:
		if existing.key == key and existing.get("metadata", {}) == metadata and is_instance_valid(existing.node) and existing.node.position.distance_to(position_value) < 1.5 and int(existing.count) + count <= 64:
			existing.count = int(existing.count) + count
			return existing.node
	if drops.size() > 180:
		var oldest: Dictionary = drops.pop_front()
		if is_instance_valid(oldest.node): oldest.node.queue_free()
	var node := Node3D.new()
	node.name = "Drop_" + key
	add_child(node)
	node.position = position_value
	var mesh: Node3D = game.registry.make_item_mesh(key)
	node.add_child(mesh)
	mesh.scale = Vector3.ONE * 0.27
	drops.append({"node": node, "mesh": mesh, "key": key, "count": count, "metadata": metadata, "age": 0.0, "velocity": Vector3(randf_range(-1.6, 1.6), 3.0, randf_range(-1.6, 1.6)), "settled": false})
	return node

func attack_ray(origin: Vector3, direction: Vector3, reach: float, damage: float, knockback: float = 1.0) -> bool:
	var closest: Node3D = _ray_mob(origin, direction, reach)
	if not closest: closest = _ray_vehicle(origin, direction, reach)
	if closest:
		closest.hurt(damage, origin, knockback)
		return true
	# Fireballs can be knocked back toward their shooter.
	for projectile in projectiles:
		if not projectile.hostile or projectile.explosive <= 0: continue
		var offset: Vector3 = projectile.node.global_position - origin
		var along: float = offset.dot(direction)
		if along > 0 and along < reach and (offset - direction * along).length() < 0.85:
			projectile.velocity = direction * 29.0
			projectile.hostile = false
			return true
	return false

func _ray_mob(origin: Vector3, direction: Vector3, reach: float) -> Node3D:
	var closest: Node3D
	var distance: float = reach
	var query := PhysicsRayQueryParameters3D.create(origin, origin + direction * reach, 1)
	var obstruction: Dictionary = get_world_3d().direct_space_state.intersect_ray(query)
	if not obstruction.is_empty(): distance = origin.distance_to(obstruction.position) + 0.03
	for mob in mobs:
		if not is_instance_valid(mob) or mob.death_timer >= 0: continue
		var center: Vector3 = mob.aim_center()
		var box_size: Vector3 = Vector3(mob.body_width(), mob.body_height(), mob.body_width()) * mob.scale
		if mob.key == "ender_dragon": box_size = Vector3(6, 5, 9)
		var bounds := AABB(center - box_size * 0.5, box_size)
		var hit: Variant = bounds.intersects_ray(origin, direction)
		if hit is Vector3:
			var d: float = origin.distance_to(hit)
			if d < distance: distance = d; closest = mob
	return closest

func interact_ray(origin: Vector3, direction: Vector3, reach: float, item_key: String) -> bool:
	var mob: Node3D = _ray_mob(origin, direction, reach)
	if not mob:
		var vehicle: Node3D = _ray_vehicle(origin, direction, reach)
		if vehicle:
			mounted_mob = vehicle
			game.notify("W/S двигаться · A/D поворачивать · Shift спешиться")
			return true
		return false
	if mob.tamed and mob.key in ["wolf", "cat", "ocelot"] and item_key.is_empty():
		mob.sitting = not mob.sitting
		game.notify("Питомец ждёт" if mob.sitting else "Питомец следует за вами")
		return true
	if mob.key == "sulfur_cube":
		if item_key == "shears" and not mob.absorbed.is_empty():
			spawn_drop(mob.absorbed, 1, mob.global_position + Vector3.UP)
			mob.absorbed = ""
			var absorbed_mesh: Node = mob.rig.get_node_or_null("AbsorbedBlock")
			if absorbed_mesh: absorbed_mesh.queue_free()
			game.notify("Блок извлечён из серного куба")
			return true
		if mob.absorbed.is_empty() and game.registry.items.has(item_key) and int(game.registry.items[item_key].get("block", -1)) > 0:
			if _consume(1):
				mob.absorbed = item_key
				var block_mesh: Node3D = game.registry.make_item_mesh(item_key)
				block_mesh.name = "AbsorbedBlock"
				block_mesh.scale = Vector3.ONE * 0.53
				block_mesh.position.y = 0.5
				mob.rig.add_child(block_mesh)
				game.notify("Серный куб поглотил блок")
			return true
	if mob.key == "sheep" and item_key == "shears":
		if not mob.sheared:
			mob.sheared = true
			mob.sheared_timer = 0
			var fleece: Node3D = mob.rig.get_node_or_null("Fleece")
			if fleece: fleece.visible = false
			spawn_drop("white_wool" if game.registry.items.has("white_wool") else "wool", randi_range(1, 3), mob.global_position + Vector3.UP)
			game.sound("break")
		return true
	if mob.key in ["cow", "mooshroom"] and item_key == "bucket":
		if _consume(1): game.give_item("milk_bucket", 1)
		return true
	if (mob.key == "wolf" and item_key == "bone") or (mob.key in ["cat", "ocelot"] and item_key in ["raw_fish", "cod", "salmon", "raw_cod"]):
		if _consume(1):
			mob.tamed = true
			mob.persistent = true
			mob.aggro = 0
			Model.cube(mob.rig, "Collar", Vector3(0.48, 0.085, 0.44), Vector3(0, 0.74, -0.38), Color("bc3e3d"))
			game.particles(mob.aim_center(), Color("f36882"), 10)
			game.notify("Приручено! Теперь следует за вами")
		return true
	if mob.key in ["horse", "donkey", "mule", "camel", "llama", "strider", "happy_ghast"] and item_key in ["saddle", "harness", "", "wheat"]:
		mob.tamed = true
		mob.persistent = true
		mounted_mob = mob
		game.notify("Верхом · WASD · Space вверх · Ctrl вниз · Shift спешиться" if mob.flying else "Верхом · WASD, Space прыжок · Shift спешиться")
		return true
	if mob.key in ["piglin", "zombified_piglin"] and item_key == "gold_ingot":
		if _consume(1):
			var barter: Array = ["ender_pearl", "obsidian", "gravel", "string", "leather"]
			spawn_drop(str(barter.pick_random()), randi_range(2, 4), mob.global_position + Vector3.UP)
			mob.aggro = 0
			game.notify("Обмен с пиглином")
		return true
	if mob.key in ["villager", "wandering_trader"]:
		if item_key == "emerald":
			if _consume(1): game.give_item("bread", 6)
		elif item_key == "wheat":
			if _consume(12): game.give_item("emerald", 1)
		else: game.notify("Фермер: 12 пшеницы → 1 изумруд · 1 изумруд → 6 хлеба")
		return true
	var foods: Dictionary = {"pig": ["carrot", "potato"], "cow": ["wheat"], "sheep": ["wheat"], "chicken": ["wheat_seeds", "seeds"], "horse": ["golden_carrot", "golden_apple"], "wolf": ["raw_beef", "cooked_beef"], "hoglin": ["crimson_fungus"], "rabbit": ["carrot"], "goat": ["wheat"], "turtle": ["seagrass"]}
	if foods.has(mob.key) and item_key in foods[mob.key]:
		if _consume(1):
			mob.love = 30.0
			mob.health = minf(mob.max_health, mob.health + 4)
			game.particles(mob.aim_center(), Color("ee6482"), 10)
			for other in mobs:
				if is_instance_valid(other) and other != mob and other.key == mob.key and other.love > 0 and not other.baby and other.global_position.distance_to(mob.global_position) < 8:
					var child: Node3D = spawn_mob(mob.key, (other.global_position + mob.global_position) * 0.5)
					if child: child.baby = true; child.scale *= 0.52; child.persistent = true
					other.love = 0
					mob.love = 0
					game.add_xp(3)
					break
		return true
	return false

func _consume(count: int) -> bool:
	if game.creative: return true
	if game.has_method("consume_selected"): return game.consume_selected(count)
	return false

func dismount() -> void:
	if is_instance_valid(mounted_mob): game.player.global_position = mounted_mob.global_position + Vector3(1.4, 1.2, 0)
	mounted_mob = null

func shoot(origin: Vector3, direction: Vector3, damage: float, hostile: bool = false, explosive: float = 0, effect: String = "") -> void:
	if projectiles.size() > 90: return
	var node := Node3D.new()
	add_child(node)
	node.position = origin
	var projectile_speed: float = 17.0 if explosive > 0 else (20.0 if hostile else 35.0)
	if explosive > 0:
		Model.cube(node, "Fireball", Vector3.ONE * 0.43, Vector3.ZERO, Color("f59535") if hostile else Color("ffe29c"), "fur_fire", 2.0)
		Model.cube(node, "Core", Vector3.ONE * 0.24, Vector3(0.02, 0.03, -0.1), Color("ffdf72"), "fire", 3.0)
	elif effect in ["levitation", "poison", "snow", "wither"]:
		var tint: Color = {"levitation": Color("#ddd0a2"), "poison": Color("#965ac0"), "snow": Color("#edf4ee"), "wither": Color("#504854")}[effect]
		Model.cube(node, "MagicProjectile", Vector3.ONE * 0.24, Vector3.ZERO, tint, "fur_projectile", 0.4)
	else:
		Model.cube(node, "Shaft", Vector3(0.035, 0.035, 0.74), Vector3.ZERO, Color("97714a"))
		Model.cube(node, "Arrowhead", Vector3(0.10, 0.07, 0.14), Vector3(0, 0, -0.43), Color("bcbcc0"))
		for side in [-1, 1]: Model.cube(node, "Fletching" + str(side), Vector3(0.15, 0.025, 0.18), Vector3(side * 0.04, 0, 0.29), Color("d6d1bb"))
	if absf(direction.y) < 0.999: node.look_at(origin + direction)
	projectiles.append({"node": node, "velocity": direction.normalized() * projectile_speed, "damage": damage, "hostile": hostile, "explosive": explosive, "effect": effect, "age": 0.0})

func damage_radius(center: Vector3, radius: float, damage: float = 15.0) -> void:
	for mob in mobs.duplicate():
		if not is_instance_valid(mob) or mob.death_timer >= 0: continue
		var distance: float = mob.aim_center().distance_to(center)
		if distance < radius + mob.body_width() * 0.5: mob.hurt(damage * maxf(0.15, 1.0 - distance / (radius + 1.0)), center, 2.0)

func _physics_process(delta: float) -> void:
	if not game or not is_instance_valid(game.player): return
	dimension_age += delta
	for mob in mobs.duplicate():
		if is_instance_valid(mob): mob.tick(delta)
		else: mobs.erase(mob)
	for vehicle in vehicles.duplicate():
		if is_instance_valid(vehicle): vehicle.tick(delta)
		else: vehicles.erase(vehicle)
	_tick_drops(delta)
	_tick_projectiles(delta)
	spawn_timer -= delta
	if spawn_timer <= 0:
		spawn_timer = 7.0
		if not initialized_dimension: _initial_spawns(); initialized_dimension = true
		_natural_spawn()

func _tick_drops(delta: float) -> void:
	for index in range(drops.size() - 1, -1, -1):
		var drop: Dictionary = drops[index]
		if not is_instance_valid(drop.node): drops.remove_at(index); continue
		drop.age = float(drop.age) + delta
		if drop.age > 600 or drop.node.position.y < -80: drop.node.queue_free(); drops.remove_at(index); continue
		if not drop.settled:
			drop.velocity.y -= delta * 15
			var start: Vector3 = drop.node.position + Vector3.UP * 0.12
			var finish: Vector3 = drop.node.position + drop.velocity * delta
			var query := PhysicsRayQueryParameters3D.create(start, finish - Vector3.UP * 0.12, 1)
			var collision: Dictionary = get_world_3d().direct_space_state.intersect_ray(query)
			if not collision.is_empty() and drop.velocity.y < 0:
				drop.node.position = collision.position + Vector3.UP * 0.20
				drop.velocity = Vector3.ZERO
				drop.settled = true
			else: drop.node.position = finish
		elif int(drop.age * 2.0) != int((drop.age - delta) * 2.0):
			var below := PhysicsRayQueryParameters3D.create(drop.node.position, drop.node.position - Vector3.UP * 0.6, 1)
			if get_world_3d().direct_space_state.intersect_ray(below).is_empty(): drop.settled = false
		drop.mesh.rotation.y += delta * 1.4
		drop.mesh.position.y = sin(drop.age * 3.0) * 0.055
		var pickup_pos: Vector3 = game.player.global_position + Vector3(0, 0.7, 0)
		if drop.age > 0.85 and drop.node.position.distance_to(pickup_pos) < 1.9:
			var old_count: int = int(drop.count)
			var remaining: int = old_count
			if game.has_method("pickup_stack"):
				remaining = int(game.pickup_stack(str(drop.key), old_count, drop.get("metadata", {})))
			elif game.give_item(str(drop.key), old_count):
				remaining = 0
			if remaining < old_count: game.sound("pickup")
			drop.count = remaining
			if remaining <= 0:
				drop.node.queue_free()
				drops.remove_at(index)

func _tick_projectiles(delta: float) -> void:
	for index in range(projectiles.size() - 1, -1, -1):
		var p: Dictionary = projectiles[index]
		if not is_instance_valid(p.node): projectiles.remove_at(index); continue
		p.age = float(p.age) + delta
		var from: Vector3 = p.node.position
		if p.get("effect", "") == "levitation" and p.hostile and not game.creative:
			var seek: Vector3 = (game.player.global_position + Vector3.UP - from).normalized() * 9.0
			p.velocity = p.velocity.lerp(seek, minf(delta * 2.3, 1))
		if float(p.explosive) <= 0: p.velocity.y -= 4.0 * delta
		var to: Vector3 = from + p.velocity * delta
		var impact: bool = p.age > 8
		var query := PhysicsRayQueryParameters3D.create(from, to, 1)
		var terrain: Dictionary = get_world_3d().direct_space_state.intersect_ray(query)
		if not terrain.is_empty(): to = terrain.position; impact = true
		if not impact and p.hostile:
			if not game.creative and _segment_distance(from, to, game.player.global_position + Vector3(0, 0.9, 0)) < 0.65:
				game.hurt_player(float(p.damage), from)
				_apply_player_effect(str(p.get("effect", "")), 7.0)
				impact = true
		elif not impact:
			var direction: Vector3 = (to - from).normalized()
			var target: Node3D = _ray_mob(from, direction, from.distance_to(to) + 0.1)
			if target: target.hurt(float(p.damage), from, 0.65); impact = true
		p.node.position = to
		if float(p.explosive) > 0 and int(p.age * 8) != int((p.age - delta) * 8): game.particles(to, Color("f7ae49"), 2)
		if impact:
			if float(p.explosive) > 0 and p.age < 8: game.explode(to, float(p.explosive))
			p.node.queue_free()
			projectiles.remove_at(index)

func _apply_player_effect(effect: String, duration: float) -> void:
	if effect.is_empty() or effect == "snow" or game.creative: return
	if effect == "fire":
		if "burning" in game.player: game.player.burning = maxf(game.player.burning, duration)
	elif game.has_method("apply_effect"):
		game.apply_effect(effect, duration)
	elif "effects" in game.player:
		game.player.effects[effect] = duration

func _segment_distance(a: Vector3, b: Vector3, point: Vector3) -> float:
	var segment: Vector3 = b - a
	var t: float = clampf((point - a).dot(segment) / maxf(segment.length_squared(), 0.0001), 0, 1)
	return point.distance_to(a + segment * t)

func _initial_spawns() -> void:
	var player_pos: Vector3 = game.player.global_position
	if current_dimension == "end":
		if not game.world.dragon_defeated:
			for pos in game.world.end_crystal_positions: spawn_mob("end_crystal", pos)
			spawn_mob("ender_dragon", game.world.end_center + Vector3(24, 24, 0))
		for i in range(7): _spawn_ground("enderman", Vector3(cos(i) * 23, 0, sin(i) * 23))
	elif current_dimension == "nether":
		for i in range(6):
			var keys: Array = ["piglin", "hoglin", "strider", "magma_cube", "zombified_piglin", "ghast"]
			_spawn_ground(keys[i], player_pos + Vector3(cos(i) * 17, 0, sin(i) * 17))
		var fortress: Vector3 = game.world.structure_positions.get("fortress", Vector3(44, 20, -36))
		for i in range(3): spawn_mob("blaze", fortress + Vector3(i * 4, 3, 0))
		spawn_mob("wither_skeleton", fortress + Vector3(4, 1, 4))
	else:
		for i in range(8):
			var keys: Array = ["pig", "cow", "sheep", "chicken", "pig", "cow", "sheep", "horse"]
			_spawn_ground(keys[i], player_pos + Vector3(cos(i * 1.73) * (11 + i), 0, sin(i * 1.73) * (11 + i)))
		var village: Vector3 = game.world.structure_positions.get("village", player_pos + Vector3(22, 0, -15))
		for i in range(4): _spawn_ground("villager", village + Vector3(i * 3, 0, 4))
		_spawn_ground("iron_golem", village + Vector3(5, 0, -1))

func _spawn_ground(key: String, desired: Vector3) -> Node3D:
	desired.y = float(game.world.surface_height(int(desired.x), int(desired.z))) + 1.10
	if key in ["ghast", "happy_ghast"]: desired.y += 9.0
	var mob: Node3D = spawn_mob(key, desired)
	if mob: mob.natural = true
	return mob

func _natural_spawn() -> void:
	if mobs.size() >= 38: return
	var angle: float = randf() * TAU
	var distance: float = randf_range(19, 40)
	var pos: Vector3 = game.player.global_position + Vector3(cos(angle) * distance, 0, sin(angle) * distance)
	var keys: Array
	if current_dimension == "nether": keys = ["piglin", "hoglin", "magma_cube", "zombified_piglin", "ghast", "blaze", "wither_skeleton", "strider"]
	elif current_dimension == "end": keys = ["enderman", "enderman", "shulker"]
	elif game.time_of_day < 0.18 or game.time_of_day > 0.73:
		if game.difficulty == 0: return
		keys = ["zombie", "skeleton", "creeper", "spider", "enderman", "witch", "slime"]
	else: keys = ["pig", "cow", "sheep", "chicken", "wolf", "horse"]
	_spawn_ground(str(keys.pick_random()), pos)

func nearest_hostile(position_value: Vector3, radius: float, exclude: Node3D = null) -> Node3D:
	var result: Node3D
	var distance: float = radius
	for mob in mobs:
		if not is_instance_valid(mob) or mob == exclude or not mob.hostile or mob.death_timer >= 0 or mob.key in ["creeper", "enderman"]: continue
		var d: float = position_value.distance_to(mob.global_position)
		if d < distance: result = mob; distance = d
	return result

func nearest_crystal(position_value: Vector3) -> Node3D:
	var result: Node3D
	var distance: float = 90.0
	for mob in mobs:
		if not is_instance_valid(mob) or mob.key != "end_crystal" or mob.health <= 0: continue
		var d: float = position_value.distance_to(mob.global_position)
		if d < distance: result = mob; distance = d
	return result

func boss_status() -> Dictionary:
	for mob in mobs:
		if is_instance_valid(mob) and mob.boss and mob.death_timer < 0:
			return {"name": str(mob.definition.get("name", mob.key)), "health": mob.health, "max_health": mob.max_health}
	return {}

func clear_entities() -> void:
	mounted_mob = null
	for node in get_children(): node.queue_free()
	mobs.clear()
	vehicles.clear()
	drops.clear()
	projectiles.clear()

func change_dimension() -> void:
	dimension_states[current_dimension] = export_state()
	clear_entities()
	current_dimension = game.world.dimension
	dimension_age = 0
	initialized_dimension = false
	spawn_timer = 1.0
	if dimension_states.has(current_dimension):
		import_state(dimension_states[current_dimension])
		initialized_dimension = true

func export_state() -> Array:
	var result: Array = []
	for vehicle in vehicles:
		if is_instance_valid(vehicle) and vehicle.death_timer < 0: result.append(vehicle.save_data())
	for mob in mobs:
		if is_instance_valid(mob) and mob.death_timer < 0:
			var saved_mob: Dictionary = mob.save_data()
			if mob.has_meta("custom_name"):
				saved_mob["custom_name"] = mob.get_meta("custom_name")
			result.append(saved_mob)
	for drop in drops:
		if is_instance_valid(drop.node):
			var pos: Vector3 = drop.node.position
			result.append({"type": "drop", "key": drop.key, "count": drop.count, "pos": [pos.x, pos.y, pos.z], "age": drop.age, "metadata": drop.get("metadata", {})})
	return result

func import_state(state: Array) -> void:
	clear_entities()
	for data in state:
		if not data is Dictionary or not data.has("pos"): continue
		var p: Array = data.pos
		var pos := Vector3(float(p[0]), float(p[1]), float(p[2]))
		if data.get("type", "mob") == "drop":
			spawn_drop(str(data.key), int(data.get("count", 1)), pos, data.get("metadata", {}))
		elif data.get("type", "mob") == "vehicle":
			var vehicle: Node3D = spawn_vehicle(str(data.key), pos)
			if vehicle:
				vehicle.health = float(data.get("health", 8))
				vehicle.rotation.y = float(data.get("rotation", 0))
		else:
			var mob: Node3D = spawn_mob(str(data.key), pos)
			if not mob: continue
			if data.has("custom_name") and game.has_method("name_mob"):
				game.name_mob(mob, str(data.custom_name))
			mob.health = float(data.get("health", mob.max_health))
			mob.tamed = bool(data.get("tamed", false))
			mob.sitting = bool(data.get("sitting", false))
			mob.baby = bool(data.get("baby", false))
			mob.size_tier = int(data.get("size_tier", 2))
			mob.sheared = bool(data.get("sheared", false))
			mob.absorbed = str(data.get("absorbed", ""))
			mob.persistent = bool(data.get("persistent", false))
			mob.natural = bool(data.get("natural", false))
			mob.age = float(data.get("age", 0))
			var saved_scale: Array = data.get("scale", [1, 1, 1])
			mob.scale = Vector3(saved_scale[0], saved_scale[1], saved_scale[2])
			if mob.sheared:
				var fleece: Node3D = mob.rig.get_node_or_null("Fleece")
				if fleece: fleece.visible = false
			if mob.tamed and mob.key in ["wolf", "cat", "ocelot"]:
				Model.cube(mob.rig, "Collar", Vector3(0.48, 0.085, 0.44), Vector3(0, 0.74, -0.38), Color("#bc3e3d"))
			if not mob.absorbed.is_empty() and game.registry.items.has(mob.absorbed):
				var absorbed_mesh: Node3D = game.registry.make_item_mesh(mob.absorbed)
				absorbed_mesh.name = "AbsorbedBlock"
				absorbed_mesh.scale = Vector3.ONE * 0.53
				absorbed_mesh.position.y = 0.5
				mob.rig.add_child(absorbed_mesh)
	initialized_dimension = true
