extends CharacterBody3D
## One data-driven character controller; anatomy and individual behavior are separate.
const Model = preload("res://game/entities/mob_model.gd")

var manager: Node3D
var game: Node
var key: String = "pig"
var definition: Dictionary = {}
var rig: Node3D
var health: float = 10.0
var max_health: float = 10.0
var hostile: bool = false
var speed: float = 2.0
var damage: float = 3.0
var age: float = 0.0
var attack_timer: float = 1.0
var hit_timer: float = 0.0
var think_timer: float = 0.0
var roam := Vector3.ZERO
var spawn_position := Vector3.ZERO
var aggro: float = 0.0
var fuse: float = 0.0
var death_timer: float = -1.0
var boss: bool = false
var flying: bool = false
var aquatic: bool = false
var tamed: bool = false
var love: float = 0.0
var baby: bool = false
var size_tier: int = 2
var sheared: bool = false
var sheared_timer: float = 0.0
var sitting: bool = false
var absorbed: String = ""
var persistent: bool = false
var natural: bool = false
var target_mob: Node3D
var yaw_goal: float = 0.0
var jump_timer: float = 0.0
var orbit_angle: float = 0.0
var sunlight_timer: float = 0.0
var burning: float = 0.0
var burn_tick: float = 0.0
var healing_beam: MeshInstance3D

func setup(owner_manager: Node3D, mob_key: String, pos: Vector3, data: Dictionary) -> void:
	manager = owner_manager
	game = manager.game
	key = mob_key
	definition = data.duplicate(true)
	max_health = float(data.get("health", 10.0))
	health = max_health
	speed = float(data.get("speed", 2.0))
	damage = float(data.get("damage", 3.0))
	hostile = bool(data.get("hostile", false))
	boss = key in ["ender_dragon", "wither"]
	flying = key in ["ender_dragon", "wither", "ghast", "happy_ghast", "ghastling", "blaze", "breeze", "bee", "allay", "vex", "bat", "phantom", "parrot"]
	aquatic = key in ["squid", "glow_squid", "nautilus", "zombie_nautilus", "cod", "salmon", "tropical_fish", "pufferfish", "dolphin", "guardian", "elder_guardian", "tadpole"]
	if key == "end_crystal":
		max_health = 6
		health = 6
		hostile = false
		persistent = true
	if key == "ender_dragon": max_health = 200; health = max_health
	if key == "wither": max_health = 300; health = max_health
	name = key.capitalize().replace(" ", "")
	position = pos
	spawn_position = pos
	manager.add_child(self)
	rig = Model.build(key, data)
	add_child(rig)
	var shape := CollisionShape3D.new()
	var box := BoxShape3D.new()
	var height: float = body_height()
	var width: float = body_width()
	box.size = Vector3(width, height, width)
	shape.shape = box
	shape.position.y = height * 0.5 if not flying else 0.3
	add_child(shape)
	collision_layer = 4
	collision_mask = 1
	if boss or key == "end_crystal": collision_mask = 0
	floor_snap_length = 0.45
	floor_max_angle = deg_to_rad(50)
	think_timer = randf_range(0.2, 1.0)
	orbit_angle = randf() * TAU
	if key == "ender_dragon":
		healing_beam = MeshInstance3D.new()
		healing_beam.name = "CrystalHealingBeam"
		var beam_mesh := CylinderMesh.new()
		beam_mesh.top_radius = 0.065
		beam_mesh.bottom_radius = 0.065
		healing_beam.mesh = beam_mesh
		healing_beam.material_override = Model.material(Color("e697fa"), "beam", 2.2)
		manager.add_child(healing_beam)
		healing_beam.visible = false
	set_physics_process(false)

func body_height() -> float:
	if key == "ender_dragon": return 3.8
	if key in ["ghast", "happy_ghast"]: return 3.2
	if key in ["enderman", "iron_golem", "warden", "creaking", "wither"]: return 2.7
	if key in ["pig", "wolf", "cat", "fox", "sheep", "cow", "slime", "magma_cube", "sulfur_cube", "shulker"]: return 1.1
	if key in ["chicken", "rabbit", "frog", "turtle", "spider", "cave_spider", "axolotl"]: return 0.65
	if key == "end_crystal": return 2.2
	return 1.8

func body_width() -> float:
	if key == "ender_dragon": return 4.0
	if key in ["ghast", "happy_ghast"]: return 3.0
	if key in ["slime", "magma_cube", "sulfur_cube", "hoglin", "ravager", "polar_bear", "panda"]: return 0.95
	return 0.62

func aim_center() -> Vector3:
	return global_position + Vector3(0, body_height() * (0.2 if flying else 0.5) * scale.y, 0)

func tick(delta: float) -> void:
	if not is_instance_valid(game.player): return
	age += delta
	hit_timer = maxf(0.0, hit_timer - delta)
	attack_timer -= delta
	jump_timer -= delta
	aggro = maxf(0.0, aggro - delta)
	love = maxf(0.0, love - delta)
	if baby and age > 1200:
		baby = false
		scale /= 0.52
	if sheared:
		sheared_timer += delta
		if sheared_timer > 60 and is_on_floor():
			var ground := Vector3i(floori(global_position.x), floori(global_position.y)-1, floori(global_position.z))
			if game.world.get_block(ground) == game.registry.id("grass_block"):
				sheared = false
				sheared_timer = 0
				var fleece: Node3D = rig.get_node_or_null("Fleece")
				if fleece: fleece.visible = true
	if death_timer >= 0:
		death_timer += delta
		rig.rotation.z = minf(PI * 0.5, death_timer * 3.5)
		if boss:
			rig.position.y += delta * 1.8
			if int(age * 12.0) != int((age - delta) * 12.0): game.particles(aim_center() + Vector3(randf_range(-3, 3), randf_range(-1, 2), randf_range(-3, 3)), Color("e8d3ff"), 10)
		if death_timer > (3.5 if boss else 0.65):
			if is_instance_valid(healing_beam): healing_beam.queue_free()
			queue_free()
		return
	var player_pos: Vector3 = game.player.global_position
	var distance: float = global_position.distance_to(player_pos)
	if distance > 115 and natural and not persistent and not boss:
		queue_free()
		return
	if distance > 90 and not boss:
		return
	if key == "end_crystal":
		Model.animate(rig, age, 0)
		return
	if key == "ender_dragon":
		_dragon_tick(delta, player_pos)
		Model.animate(rig, age, 0.3, maxf(0, 1.0 - attack_timer), hit_timer)
		return
	if manager.mounted_mob == self:
		_mount_tick(delta)
		Model.animate(rig, age, Vector2(velocity.x, velocity.z).length(), 0, hit_timer)
		return
	var can_attack: bool = not game.creative and game.difficulty > 0
	var aggressive: bool = hostile and can_attack
	if key in ["enderman", "wolf", "bee", "zombified_piglin", "polar_bear", "iron_golem", "llama"]: aggressive = aggro > 0 and can_attack
	if key == "enderman" and can_attack and distance < 25:
		var look: Vector3 = -game.player.camera.global_transform.basis.z
		var toward: Vector3 = (aim_center() - game.player.camera.global_position).normalized()
		if look.dot(toward) > 0.993 and _can_see_player(): aggro = 30.0; aggressive = true
	if key == "spider" and game.time_of_day > 0.2 and game.time_of_day < 0.72 and aggro <= 0: aggressive = false
	if key in ["piglin", "piglin_brute"]:
		aggressive = can_attack and (aggro > 0 or key == "piglin_brute" or not (game.has_method("wears_gold") and game.wears_gold()))
	if key == "creaking" and aggressive and distance < 28:
		var facing: float = (-game.player.camera.global_transform.basis.z).dot((aim_center() - game.player.camera.global_position).normalized())
		if facing > 0.55: aggressive = false; roam = Vector3.ZERO
	if tamed and distance > 4.0 and distance < 40 and not sitting:
		roam = (player_pos - global_position).normalized()
	elif tamed and distance <= 4.0: roam = Vector3.ZERO
	if not hostile and distance < 13 and game.has_method("selected_key"):
		var held: String = game.selected_key()
		var tempted: bool = (key in ["cow", "sheep", "goat"] and held in ["wheat", "wheat_item"]) or (key in ["pig", "rabbit"] and held in ["carrot", "potato"]) or (key == "chicken" and held in ["wheat_seeds", "pumpkin_seeds", "melon_seeds"])
		if tempted: roam = (player_pos - global_position).normalized() * 1.5 if distance > 2.7 else Vector3.ZERO
	var desired := Vector3.ZERO
	think_timer -= delta
	if think_timer <= 0:
		think_timer = randf_range(1.3, 3.6)
		if not tamed:
			roam = Vector3(randf_range(-1, 1), 0, randf_range(-1, 1)).normalized() if randf() > 0.32 else Vector3.ZERO
		if key in ["iron_golem", "snow_golem", "wolf"] and (tamed or key in ["iron_golem", "snow_golem"]):
			target_mob = manager.nearest_hostile(global_position, 16.0, self)
		if key == "copper_golem" and "mechanics" in game and game.mechanics and game.mechanics.has_method("sort_copper_chest"):
			think_timer = 3.0
			if game.mechanics.sort_copper_chest(global_position):
				attack_timer = 1.25
				roam = Vector3.ZERO
				game.particles(aim_center(), Color("#cb9a5c"), 5)
	if aggressive and distance < (55.0 if flying else 25.0):
		desired = (player_pos - global_position).normalized()
		if key in ["skeleton", "stray", "bogged", "parched", "pillager", "witch", "shulker", "blaze", "ghast", "warden", "wither", "breeze", "guardian", "elder_guardian"]:
			var preferred: float = 17.0 if key in ["ghast", "wither"] else 9.0
			if distance < preferred: desired = -desired * 0.5
			if distance < preferred + 6.0 and attack_timer <= 0 and _can_see_player(): _ranged_attack(player_pos)
		elif key == "creeper":
			if distance < 3.2:
				desired = Vector3.ZERO
				if fuse == 0: game.sound("fuse")
				fuse += delta
				rig.scale = Vector3.ONE * (1.0 + sin(fuse * 30.0) * 0.05 + fuse * 0.07)
				if fuse > 1.55:
					game.explode(aim_center(), 3.6)
					health = 0
					queue_free()
					return
			else: fuse = maxf(0.0, fuse - delta * 2.0); rig.scale = Vector3.ONE
		elif distance < 1.7 + body_width() * 0.35 and attack_timer <= 0:
			game.hurt_player(damage * _difficulty_scale(), global_position)
			attack_timer = 1.1
			if key in ["wither_skeleton", "cave_spider"]: manager._apply_player_effect("wither" if key == "wither_skeleton" else "poison", 6.0)
		if key == "enderman" and ((distance > 11 and randf() < delta * 0.3) or global_position.y < -40): _teleport_near(player_pos)
	else:
		desired = roam * 0.42
		fuse = 0.0
		if key == "creeper": rig.scale = Vector3.ONE
		if aggro > 0 and not hostile and not tamed and can_attack: desired = (global_position - player_pos).normalized() * 1.4
	if is_instance_valid(target_mob) and target_mob.death_timer < 0 and target_mob.global_position.distance_to(global_position) < 20:
		desired = (target_mob.global_position - global_position).normalized()
		if key == "snow_golem":
			desired = Vector3.ZERO
			if attack_timer <= 0:
				var origin: Vector3 = aim_center() - global_transform.basis.z * 0.7
				manager.shoot(origin, (target_mob.aim_center() - origin).normalized(), 3.0 if target_mob.key == "blaze" else 1.0, false, 0, "snow")
				attack_timer = 1.1
		elif global_position.distance_to(target_mob.global_position) < 2.5 and attack_timer <= 0:
			target_mob.hurt(10 if key == "iron_golem" else 4, global_position, 2)
			attack_timer = 1.2
	if key == "shulker" or sitting or (key == "sulfur_cube" and not absorbed.is_empty()): desired = Vector3.ZERO
	if sitting: rig.position.y = -0.16
	else: rig.position.y = 0.0
	if not flying and not aquatic: desired.y = 0
	if desired.length_squared() > 0.01:
		yaw_goal = atan2(-desired.x, -desired.z)
		rotation.y = lerp_angle(rotation.y, yaw_goal, minf(delta * 6, 1))
	var current_speed: float = speed
	if current_speed > 7: current_speed *= 0.28
	velocity.x = move_toward(velocity.x, desired.x * current_speed, delta * 9)
	velocity.z = move_toward(velocity.z, desired.z * current_speed, delta * 9)
	if flying:
		var target_y: float = spawn_position.y + sin(age * 0.4) * 1.8
		if aggressive: target_y = player_pos.y + (8.0 if key in ["ghast", "wither"] else 3.0)
		velocity.y = clampf((target_y - global_position.y) * 1.4, -3.5, 3.5)
	elif aquatic:
		velocity.y = sin(age) * 0.35
	else:
		velocity.y -= 22.0 * delta
		if is_on_floor():
			velocity.y = -0.6
			if key in ["slime", "magma_cube", "sulfur_cube", "rabbit", "frog"] and jump_timer <= 0 and absorbed.is_empty():
				velocity.y = 6.0 if key != "rabbit" else 4.5
				jump_timer = randf_range(0.9, 1.9)
			elif is_on_wall() and desired.length_squared() > 0.1: velocity.y = 7.0
		if key in ["spider", "cave_spider"] and is_on_wall(): velocity.y = 3.0
		# Keep animals above water and striders above lava, using actual edited blocks.
		var feet: Vector3i = Vector3i(floor(global_position.x), floor(global_position.y + 0.25), floor(global_position.z))
		var block_id: int = game.world.get_block(feet)
		if block_id == game.registry.id("water") or (key == "strider" and block_id == game.registry.id("lava")):
			velocity.y = 3.2
		if block_id == game.registry.id("lava") and key not in ["blaze", "ghast", "magma_cube", "wither_skeleton", "zombified_piglin", "strider", "wither"]:
			burning = 8.0
		if block_id == game.registry.id("water"):
			burning = 0.0
			if key == "enderman":
				hurt(1, global_position, 0)
				_teleport_near(global_position)
			if key == "snow_golem": hurt(1, global_position, 0)
	if burning > 0:
		burning -= delta
		burn_tick -= delta
		if burn_tick <= 0:
			burn_tick = 0.8
			hurt(2, global_position, 0)
			game.particles(aim_center(), Color("#f7a236"), 6)
	move_and_slide()
	if global_position.y < -75: hurt(1000, global_position)
	_sunlight(delta)
	Model.animate(rig, age, Vector2(velocity.x, velocity.z).length(), maxf(0.0, attack_timer - 0.75), hit_timer)
	if love > 0 and int(age * 2) != int((age - delta) * 2): game.particles(aim_center() + Vector3.UP * 0.5, Color("ee5e7a"), 2)

func _difficulty_scale() -> float:
	return [0.0, 0.65, 1.0, 1.5][clampi(game.difficulty, 0, 3)]

func _can_see_player() -> bool:
	var query := PhysicsRayQueryParameters3D.create(aim_center(), game.player.global_position + Vector3(0, 1.3, 0), 1)
	return get_world_3d().direct_space_state.intersect_ray(query).is_empty()

func _ranged_attack(player_pos: Vector3) -> void:
	var origin: Vector3 = aim_center() - global_transform.basis.z * 0.6
	var direction: Vector3 = (player_pos + Vector3(0, 1.0, 0) - origin).normalized()
	var power: float = 4.0
	var explosive: float = 0.0
	if key in ["ghast", "wither"]: explosive = 2.6 if key == "ghast" else 1.7; power = 7
	if key == "warden": power = 10
	if key == "witch": power = 3
	var effect: String = {"shulker": "levitation", "witch": "poison", "blaze": "fire", "wither": "wither"}.get(key, "")
	manager.shoot(origin, direction, power * _difficulty_scale(), true, explosive, effect)
	attack_timer = 2.7 if key != "blaze" else 1.15
	if key == "wither": attack_timer = 1.6; game.particles(origin, Color("55505f"), 6)
	game.sound("bow")

func _sunlight(delta: float) -> void:
	if game.creative or game.world.dimension != "overworld" or key not in ["zombie", "skeleton", "drowned", "stray", "phantom"]: return
	if game.time_of_day > 0.22 and game.time_of_day < 0.70:
		sunlight_timer += delta
		if sunlight_timer > 2.0:
			sunlight_timer = 0
			var ray := PhysicsRayQueryParameters3D.create(aim_center() + Vector3.UP, aim_center() + Vector3.UP * 80, 1)
			if get_world_3d().direct_space_state.intersect_ray(ray).is_empty():
				hurt(1, global_position, 0)
				game.particles(aim_center(), Color("f5a73b"), 4)

func _teleport_near(pos: Vector3) -> void:
	game.particles(aim_center(), Color("9b53bd"), 14)
	var dst: Vector3 = pos + Vector3(randf_range(-8, 8), 0, randf_range(-8, 8))
	dst.y = float(game.world.surface_height(int(dst.x), int(dst.z))) + 1.2
	global_position = dst
	game.particles(aim_center(), Color("9b53bd"), 14)

func _dragon_tick(delta: float, player_pos: Vector3) -> void:
	var center: Vector3 = game.world.end_center if game.world.dimension == "end" else spawn_position - Vector3.UP * 15
	var cycle: float = fmod(age, 48.0)
	var target: Vector3
	if cycle > 34.0 and cycle < 44.0:
		target = center + Vector3(0, 4.4, 0)
	else:
		orbit_angle += delta * 0.20
		target = center + Vector3(cos(orbit_angle) * 40.0, 19.0 + sin(age * 0.29) * 7, sin(orbit_angle) * 40.0)
	var direction: Vector3 = target - global_position
	var flight_speed: float = minf(direction.length() * 0.9, 17.0)
	velocity = velocity.lerp(direction.normalized() * flight_speed, minf(delta * 1.8, 1))
	global_position += velocity * delta
	if velocity.length() > 0.5:
		rotation.y = lerp_angle(rotation.y, atan2(-velocity.x, -velocity.z), delta * 2.0)
		rotation.x = lerp_angle(rotation.x, atan2(velocity.y, Vector2(velocity.x, velocity.z).length()) * 0.40, delta)
	var crystal: Node3D = manager.nearest_crystal(global_position)
	if is_instance_valid(crystal):
		health = minf(max_health, health + delta * 0.9)
		var from: Vector3 = crystal.global_position + Vector3(0, 1.3, 0)
		var to: Vector3 = global_position + Vector3(0, 0.6, 0)
		healing_beam.visible = true
		healing_beam.global_position = (from + to) * 0.5
		healing_beam.scale = Vector3(1, from.distance_to(to) * 0.5, 1)
		var beam_up: Vector3 = (to - from).normalized()
		var beam_right: Vector3 = beam_up.cross(Vector3.FORWARD).normalized()
		if beam_right.length_squared() < 0.01: beam_right = Vector3.RIGHT
		healing_beam.global_basis = Basis(beam_right, beam_up, beam_right.cross(beam_up)).scaled(Vector3(1, from.distance_to(to) * 0.5, 1))
	else: healing_beam.visible = false
	if not game.creative and game.difficulty > 0:
		if attack_timer <= 0 and global_position.distance_to(player_pos) < 85:
			var origin: Vector3 = global_position - global_transform.basis.z * 7
			manager.shoot(origin, (player_pos + Vector3.UP - origin).normalized(), 8.0, true, 2.6)
			attack_timer = 3.5 if cycle > 34 else 5.5
			game.particles(origin, Color("ca64e2"), 14)
		if global_position.distance_to(player_pos) < 5.2 and attack_timer < 2.0:
			game.hurt_player(8.0, global_position)
			attack_timer = 2.0

func _mount_tick(delta: float) -> void:
	var axis := Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	var basis: Basis = game.player.global_basis
	var desired: Vector3 = (basis.x * axis.x + basis.z * axis.y).normalized()
	if desired.length() > 0.01: rotation.y = lerp_angle(rotation.y, atan2(-desired.x, -desired.z), delta * 7)
	velocity.x = desired.x * 8.0
	velocity.z = desired.z * 8.0
	if flying:
		velocity.y = (float(Input.is_action_pressed("jump")) - float(Input.is_action_pressed("sprint"))) * 5.0
	else:
		velocity.y -= 22 * delta
		if is_on_floor() and Input.is_action_just_pressed("jump"): velocity.y = 8.5
	move_and_slide()

func hurt(amount: float, source: Vector3, knockback: float = 1.0) -> void:
	if death_timer >= 0 or hit_timer > 0.20: return
	if key == "enderman" and randf() < 0.18: _teleport_near(global_position); return
	if key == "wither" and health < max_health * 0.5: amount *= 0.65
	health -= amount
	hit_timer = 0.38
	aggro = 30
	var away: Vector3 = (global_position - source).normalized()
	velocity += Vector3(away.x * 4.5, 3.0, away.z * 4.5) * knockback
	game.particles(aim_center(), Color("c85445"), 8)
	game.sound("hurt")
	if key == "end_crystal":
		health = 0
		for mob in manager.mobs:
			if is_instance_valid(mob) and mob.key == "ender_dragon" and mob.global_position.distance_to(global_position) < 65: mob.hurt(10, global_position, 0)
		game.explode(global_position + Vector3.UP, 3.0)
	if health <= 0: die()

func die() -> void:
	if death_timer >= 0: return
	death_timer = 0.0
	collision_layer = 0
	if manager.mounted_mob == self: manager.dismount()
	if key == "end_crystal":
		queue_free()
		return
	var drops: Dictionary = definition.get("drops", {})
	for item_key in drops:
		var drop_count: int = int(drops[item_key])
		if item_key == "wither_skeleton_skull" and randf() > 0.12: continue
		if drop_count > 0: manager.spawn_drop(str(item_key), drop_count, global_position + Vector3(0, 0.55, 0))
	if key in ["slime", "magma_cube", "sulfur_cube"] and size_tier > 1 and absorbed.is_empty():
		for i in range(2):
			var child: Node3D = manager.spawn_mob(key, global_position + Vector3((i * 2 - 1) * 0.7, 0.2, 0))
			if child:
				child.size_tier = size_tier - 1
				child.scale *= 0.55
				child.health = max_health * 0.28
				child.max_health = child.health
	if not absorbed.is_empty(): manager.spawn_drop(absorbed, 1, global_position + Vector3.UP)
	game.add_xp(int(definition.get("xp", 5)) if not boss else (1200 if key == "ender_dragon" else 100))
	if boss:
		if is_instance_valid(healing_beam): healing_beam.visible = false
		game.notify("Победа! " + str(definition.get("name", key)))
		if game.has_method("boss_defeated"): game.boss_defeated(key)
	game.particles(aim_center(), Color("eee3d5"), 18)

func save_data() -> Dictionary:
	return {"type": "mob", "key": key, "pos": [position.x, position.y, position.z], "health": health, "tamed": tamed, "sitting": sitting, "baby": baby, "size_tier": size_tier, "scale": [scale.x, scale.y, scale.z], "sheared": sheared, "absorbed": absorbed, "persistent": persistent, "natural": natural, "age": age}
