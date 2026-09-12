extends Node3D

const Registry = preload("res://game/data/registry.gd")
const World = preload("res://game/world/world.gd")
const Player = preload("res://game/player/player.gd")
const Inventory = preload("res://game/systems/inventory.gd")
const Interface = preload("res://game/ui/interface.gd")
const Mechanics = preload("res://game/systems/mechanics.gd")
const Entities = preload("res://game/entities/entity_manager.gd")
const Audio = preload("res://game/systems/audio.gd")
const Atmosphere = preload("res://game/systems/atmosphere.gd")

var registry
var world
var player
var inventory
var creative_inventory
var survival_inventory
var ui
var mechanics
var entities
var audio
var creative := true
var difficulty := 2
var seed_value := 2620926
var time_of_day := 0.28
var fov := 75.0
var weather := "clear"
var ready_to_play := false
var mining_progress := 0.0
var mining_pos := Vector3i(99999, 0, 0)
var action_cooldown := 0.0
var hit: Dictionary = {}
var outline: MeshInstance3D
var environment: Environment
var sun: DirectionalLight3D
var moon: MeshInstance3D
var sun_disc: MeshInstance3D
var clouds: Node3D
var autosave := 0.0
var dimension_entities: Dictionary = {}
var save_slot := "benchmark"
var test_mode := false
var capture_mode := ""
var settings: Dictionary = {}

func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	get_tree().auto_accept_quit = false
	_input_map()
	registry = Registry.new()
	registry.setup()
	creative_inventory = Inventory.new(registry)
	survival_inventory = Inventory.new(registry)
	inventory = creative_inventory
	for i in range(9):
		var starter := ["grass", "stone", "oak_planks", "glass", "torch", "diamond_pickaxe", "pig_spawn_egg", "tnt", "flint_and_steel"]
		creative_inventory.slots[i] = creative_inventory.stack(starter[i], 1 if i >= 5 else 64)
	audio = Audio.new()
	add_child(audio)
	world = World.new()
	world.process_mode = Node.PROCESS_MODE_PAUSABLE
	add_child(world)
	world.setup(registry, seed_value)
	player = Player.new()
	add_child(player)
	player.setup(self)
	world.follow_target = player
	entities = Entities.new()
	entities.process_mode = Node.PROCESS_MODE_PAUSABLE
	add_child(entities)
	entities.setup(self)
	mechanics = Mechanics.new()
	add_child(mechanics)
	mechanics.setup(self)
	_environment()
	var atmosphere := Atmosphere.new()
	add_child(atmosphere)
	atmosphere.setup(self)
	_outline()
	ui = Interface.new()
	add_child(ui)
	ui.setup(self)
	var arguments := OS.get_cmdline_user_args()
	if FileAccess.file_exists("user://active_world.txt"):
		save_slot = FileAccess.get_file_as_string("user://active_world.txt").strip_edges()
	test_mode = "--progression-test" in arguments or "--self-test" in arguments or "--smoke-test" in arguments or "--visual-test" in arguments
	if not test_mode and load_game():
		notify("Welcome back · Your world is ready")
	else:
		player.position = world.ensure_spawn(Vector3(0.5, 0, 8.5))
		player.rotation.y = -0.30
		player.pitch = -0.05
		player.camera.rotation.x = player.pitch
		notify("Welcome to Astra · E inventory · double-tap Space to fly · F6 worlds")
	ready_to_play = true
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	print("ASTRA_READY mode=%s seed=%d dimension=%s blocks=%d items=%d recipes=%d" % ["creative" if creative else "survival", seed_value, world.dimension, registry.blocks.size(), registry.items.size(), registry.recipes.size()])
	if "--progression-test" in arguments:
		_run_progression_test.call_deferred()
	elif "--self-test" in arguments:
		_run_self_test.call_deferred()
	elif "--visual-test" in arguments:
		_run_visual_test.call_deferred()
	elif "--smoke-test" in arguments:
		get_tree().create_timer(12).timeout.connect(func(): print("ASTRA_SMOKE_PASS"); get_tree().quit())

func _input_map() -> void:
	var actions := {"move_forward": KEY_W, "move_back": KEY_S, "move_left": KEY_A, "move_right": KEY_D, "jump": KEY_SPACE, "sprint": KEY_CTRL, "sneak": KEY_SHIFT, "inventory": KEY_E, "drop_item": KEY_Q, "swap_hand": KEY_F, "pause": KEY_ESCAPE, "debug_overlay": KEY_F3, "game_mode": KEY_F4, "world_controls": KEY_F6, "command": KEY_SLASH}
	for action in actions:
		if not InputMap.has_action(action):
			InputMap.add_action(action)
		var event := InputEventKey.new()
		event.physical_keycode = actions[action]
		InputMap.action_add_event(action, event)
	for action in {"attack": MOUSE_BUTTON_LEFT, "use": MOUSE_BUTTON_RIGHT, "pick_block": MOUSE_BUTTON_MIDDLE}:
		if not InputMap.has_action(action):
			InputMap.add_action(action)
		var event := InputEventMouseButton.new()
		event.button_index = {"attack": MOUSE_BUTTON_LEFT, "use": MOUSE_BUTTON_RIGHT, "pick_block": MOUSE_BUTTON_MIDDLE}[action]
		InputMap.action_add_event(action, event)

func _unhandled_input(event: InputEvent) -> void:
	if not ready_to_play:
		return
	if event.is_action_pressed("pause"):
		if ui.is_open():
			if ui.page != "death":
				ui.close()
		else:
			ui.open_pause()
		get_viewport().set_input_as_handled()
		return
	if event.is_action_pressed("inventory"):
		if ui.is_open():
			if ui.page != "death":
				ui.close()
		else:
			ui.open_inventory()
		get_viewport().set_input_as_handled()
		return
	if event.is_action_pressed("debug_overlay"):
		ui.debug_visible = not ui.debug_visible
	if event.is_action_pressed("game_mode"):
		if ui.is_open():
			ui.close()
		toggle_mode()
	if event.is_action_pressed("world_controls"):
		if ui.is_open():
			ui.close()
		else:
			ui.open_debug()
	if event.is_action_pressed("command") and not ui.is_open():
		ui.open_console()
		get_viewport().set_input_as_handled()
	if event is InputEventKey and event.pressed and not event.echo:
		if event.physical_keycode >= KEY_1 and event.physical_keycode <= KEY_9:
			inventory.selected = event.physical_keycode - KEY_1
			if ui.page == "inventory":
				ui._refresh_inventory()
	if ui.is_open():
		return
	if event is InputEventMouseButton and event.pressed:
		if event.button_index == MOUSE_BUTTON_WHEEL_UP:
			inventory.selected = posmod(inventory.selected - 1, 9)
		elif event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			inventory.selected = posmod(inventory.selected + 1, 9)
	if event.is_action_pressed("pick_block") and creative and hit.get("hit", false):
		var block_name: String = registry.block(hit.id).get("key", "")
		inventory.slots[inventory.selected] = inventory.stack(block_name, 64)
	if event.is_action_pressed("drop_item"):
		if not inventory.held().is_empty():
			entities.spawn_drop(inventory.held_id(), 1, player.camera.global_position - player.camera.global_basis.z * 1.3, inventory.held())
			inventory.consume_held()
	if event.is_action_pressed("swap_hand"):
		var old: Dictionary = inventory.offhand
		inventory.offhand = inventory.held()
		inventory.slots[inventory.selected] = old

func _process(delta: float) -> void:
	if not ready_to_play:
		return
	if get_tree().paused:
		return
	time_of_day = fposmod(time_of_day + delta / 1200.0, 1.0)
	autosave += delta
	if autosave >= 60:
		autosave = 0
		if not test_mode:
			save_game()
	_update_environment(delta)
	action_cooldown = maxf(0, action_cooldown - delta)
	hit = world.raycast(player.camera.global_position, -player.camera.global_basis.z, 6.0 if creative else 4.8, inventory.held_id() in ["bucket", "glass_bottle"])
	outline.visible = hit.get("hit", false)
	if outline.visible:
		outline.position = Vector3(hit.pos) + Vector3.ONE * 0.5
	if Input.is_action_pressed("attack"):
		_mine(delta)
	else:
		mining_progress = 0
		mining_pos = Vector3i(99999, 0, 0)
	if Input.is_action_pressed("use") and action_cooldown <= 0:
		_use()

func _mine(delta: float) -> void:
	if action_cooldown > 0:
		return
	var tool: Dictionary = registry.item(inventory.held_id())
	var reach := 6.0 if inventory.held_id().ends_with("_spear") else 4.5
	var damage: float = float(tool.get("damage", 1))
	damage += float(inventory.held().get("enchants", {}).get("sharpness", 0))
	if player.effects.has("strength"):
		damage += 3
	if inventory.held_id().ends_with("_spear"):
		damage += Vector2(player.velocity.x, player.velocity.z).length() * 0.4
	# Terrain must occlude entity attacks.
	var visible_reach: float = minf(reach, float(hit.get("distance", reach)) + 0.05) if hit.get("hit", false) else reach
	if entities.attack_ray(player.camera.global_position, -player.camera.global_basis.z, visible_reach, damage, 1.0):
		player.animate_swing()
		action_cooldown = 0.45
		if not creative:
			inventory.damage_tool()
		return
	if not hit.get("hit", false):
		player.animate_swing()
		action_cooldown = 0.3
		return
	var block: Dictionary = registry.block(hit.id)
	if not creative and (block.get("key", "") == "bedrock" or float(block.get("hardness", 1)) < 0):
		return
	if hit.pos != mining_pos:
		mining_pos = hit.pos
		mining_progress = 0
	player.animate_swing()
	var hardness := maxf(0.1, float(block.get("hardness", 1)))
	var speed := 1.0
	var correct_tool: bool = str(tool.get("tool", "")) != "" and str(tool.get("tool", "")) == str(block.get("tool", ""))
	if correct_tool:
		speed = 2.0 + float(tool.get("tier", 0)) * 2.1
		speed += float(inventory.held().get("enchants", {}).get("efficiency", 0)) * 2.0
	mining_progress += delta * speed / (hardness * (1.5 if correct_tool else 3.0))
	if creative:
		mining_progress = 1
	if mining_progress >= 1:
		var p: Vector3i = hit.pos
		world.set_block(p, 0)
		particles(Vector3(p) + Vector3.ONE * 0.5, block.get("color", Color.GRAY), 14)
		sound("break")
		if not creative:
			var tier: int = int(block.get("tier", 0))
			if tier <= 0 or (correct_tool and int(tool.get("tier", 0)) >= tier):
				var drop_key: String = str(block.get("drop", block.get("key", "stone")))
				if inventory.held().get("enchants", {}).has("silk_touch"):
					drop_key = block.get("key", "stone")
				if not drop_key.is_empty() and registry.items.has(drop_key):
					var quantity := 1 + (randi_range(0, 2) if inventory.held().get("enchants", {}).has("fortune") and str(block.get("key", "")).contains("ore") else 0)
					entities.spawn_drop(drop_key, quantity, Vector3(p) + Vector3.ONE * 0.5)
				if str(block.get("key", "")).contains("ore"):
					add_xp(2)
			inventory.damage_tool()
			player.saturation -= 0.05
		mining_progress = 0
		action_cooldown = 0.13 if creative else 0.1

func _use() -> void:
	action_cooldown = 0.24
	var key: String = inventory.held_id()
	var item: Dictionary = registry.item(key)
	if key in ["name_tag", "lead"]:
		var target: Node3D = entities._ray_mob(player.camera.global_position, -player.camera.global_basis.z, 5.0)
		if target:
			if key == "name_tag":
				name_mob(target, str(inventory.held().get("custom_name", "Friend")))
			else:
				target.tamed = true
				target.persistent = true
				notify("Lead attached · this creature follows you")
			consume_selected()
			return
	if key == "spyglass":
		return
	if key == "brush" and hit.get("hit", false):
		var block_key: String = registry.block(hit.id).get("key", "")
		var mark: String = mechanics.key(hit.pos)
		if block_key in ["sand", "red_sand", "gravel"] and not mechanics.tracked.get(mark, {}).get("brushed", false):
			mechanics.track(hit.pos, hit.id)
			mechanics.tracked[mark].brushed = true
			entities.spawn_drop(["flint", "bone", "gold_nugget"].pick_random(), 1, Vector3(hit.pos) + Vector3(0.5, 1.1, 0.5))
			player.animate_swing()
			sound("break")
			action_cooldown = 1.5
		return
	if entities.interact_ray(player.camera.global_position, -player.camera.global_basis.z, minf(5.0, float(hit.get("distance", 5.0))), key):
		player.animate_swing()
		return
	if hit.get("hit", false) and mechanics.interact(hit.pos, hit.normal, key):
		player.animate_swing()
		return
	if item.has("spawn_mob") and not str(item.get("spawn_mob", "")).is_empty():
		if creative:
			var at: Vector3 = Vector3(hit.pos + hit.normal) + Vector3(0.5, 0.1, 0.5) if hit.get("hit", false) else player.position - player.camera.global_basis.z * 5
			entities.spawn_mob(str(item.spawn_mob), at)
			player.animate_swing()
		return
	if player.eat(key):
		consume_selected()
		action_cooldown = 0.8
		player.animate_swing()
		return
	if key in ["bow", "crossbow", "trident"]:
		if creative or inventory.count_item("arrow") > 0 or key == "trident":
			entities.shoot(player.camera.global_position - player.camera.global_basis.z * 0.65, -player.camera.global_basis.z, 9 if key != "crossbow" else 12)
			if not creative:
				if key != "trident" and not inventory.held().get("enchants", {}).has("infinity"):
					inventory.remove("arrow", 1)
				inventory.damage_tool()
			sound("bow")
			player.animate_swing()
			action_cooldown = 0.8
		return
	if key == "eye_of_ender":
		var stronghold: Vector3 = world.locate_structure("stronghold")
		particles(player.camera.global_position - player.camera.global_basis.z * 3, Color("8df5c6"), 18)
		notify("Eye of Ender · Stronghold at X %d, Z %d · distance %dm" % [stronghold.x, stronghold.z, Vector2(player.position.x - stronghold.x, player.position.z - stronghold.z).length()])
		if not creative and randf() < 0.2:
			consume_selected()
		return
	if key == "ender_pearl":
		var destination: Dictionary = world.raycast(player.camera.global_position, -player.camera.global_basis.z, 48)
		if destination.get("hit", false):
			teleport(Vector3(destination.pos + destination.normal) + Vector3(0.5, 0.3, 0.5))
			consume_selected()
			player.hurt(5)
		return
	if key in ["firework_rocket", "firework"] and player.gliding:
		player.velocity += -player.camera.global_basis.z * 18
		consume_selected()
		sound("bow")
		return
	if key == "milk_bucket":
		player.effects.clear()
		player.burning = 0
		consume_selected()
		if not creative:
			give_item("bucket", 1)
		sound("eat")
		return
	if key == "end_crystal" and hit.get("hit", false):
		var base_key: String = registry.block(hit.id).get("key", "")
		if base_key in ["obsidian", "bedrock"] and world.get_block(hit.pos + Vector3i.UP) == 0:
			entities.spawn_mob("end_crystal", Vector3(hit.pos) + Vector3(0.5, 1.2, 0.5))
			consume_selected()
			player.animate_swing()
		else:
			notify("End crystals require obsidian or bedrock with clear space above")
		return
	if key == "compass":
		notify("World spawn · X 0 / Z 8 · you are %.0fm away" % Vector2(player.position.x, player.position.z - 8).length())
		return
	if key == "clock":
		notify("World time · %02d:%02d" % [int(fposmod(time_of_day * 24 + 6, 24)), int(fposmod(time_of_day * 1440, 60))])
		return
	if key == "fishing_rod":
		var water_hit: Dictionary = world.raycast(player.camera.global_position, -player.camera.global_basis.z, 18, true)
		if water_hit.get("hit", false) and water_hit.id == registry.id("water"):
			notify("Fishing… wait for a bite")
			action_cooldown = 5.0
			get_tree().create_timer(4.0).timeout.connect(func():
				if inventory.held_id() == "fishing_rod":
					give_item("raw_fish", 1)
					if not creative: inventory.damage_tool()
					sound("pickup")
					notify("Caught a fish!"))
		else:
			notify("Cast into water")
		return
	if key.contains("potion"):
		var effect := key.trim_prefix("potion_").trim_suffix("_potion")
		if effect == "healing":
			player.health = minf(20, player.health + 8)
		else:
			player.effects[effect] = 90.0
		consume_selected()
		sound("eat")
		return
	if item.has("armor_slot") or key == "elytra":
		var slot: int = int(item.get("armor_slot", 1))
		if slot >= 0 and slot < 4:
			var old: Dictionary = inventory.armor[slot]
			inventory.armor[slot] = inventory.held().duplicate(true)
			inventory.armor[slot].count = 1
			consume_selected()
			if not old.is_empty():
				inventory.add(old.id, old.count, old)
			notify("Equipped " + str(item.get("name", key)))
		return
	if key in ["boat", "oak_boat", "minecart"]:
		if entities.has_method("spawn_vehicle"):
			entities.spawn_vehicle(key, player.position - player.camera.global_basis.z * 3)
			consume_selected()
		return
	if not hit.get("hit", false):
		return
	var block_id := int(item.get("block", -1))
	if block_id <= 0:
		return
	var p: Vector3i = hit.pos + hit.normal
	var bounds := AABB(Vector3(p), Vector3.ONE)
	var body_bounds := AABB(player.position + Vector3(-0.31, 0.02, -0.31), Vector3(0.62, 1.78, 0.62))
	if registry.block(block_id).get("solid", true) and bounds.intersects(body_bounds):
		return
	world.set_block(p, block_id)
	mechanics.track(p, block_id)
	consume_selected()
	player.animate_swing()
	sound("place")
	if key in ["torch", "lantern", "glowstone", "soul_torch", "copper_torch"]:
		_temporary_light(Vector3(p) + Vector3(0.5, 0.75, 0.5), Color("ffc978"), 5, 120)

func selected_key() -> String:
	return inventory.held_id()

func consume_selected(count: int = 1) -> bool:
	if creative:
		return true
	if inventory.held().is_empty() or int(inventory.held().get("count", 0)) < count:
		return false
	inventory.consume_held(count)
	return true

func give_item(key: String, count: int = 1) -> bool:
	var before: Array = inventory.slots.duplicate(true)
	if inventory.add(key, count) > 0:
		inventory.slots = before
		return false
	return true

func pickup_stack(key: String, count: int, metadata: Dictionary = {}) -> int:
	return inventory.add(key, count, metadata)

func wears_gold() -> bool:
	for entry in inventory.armor:
		if str(entry.get("id", "")).begins_with("gold_") or str(entry.get("id", "")).begins_with("golden_"):
			return true
	return false

func apply_effect(effect: String, duration: float) -> void:
	if not creative:
		if effect == "fire":
			player.burning = maxf(player.burning, duration)
			return
		player.effects[effect] = maxf(float(player.effects.get(effect, 0)), duration)

func add_xp(amount: int) -> void:
	player.xp += amount

func hurt_player(amount: float, source: Vector3 = Vector3.ZERO) -> void:
	player.hurt(amount, source)

func notify(message: String) -> void:
	if ui:
		ui.notify(message)

func sound(kind: String) -> void:
	if audio:
		audio.play(kind)

func explode(center: Vector3, radius: float) -> void:
	# Ignite nearby TNT before destroying the surrounding terrain.
	var low := Vector3i(center - Vector3.ONE * radius)
	var high := Vector3i(center + Vector3.ONE * radius)
	for x in range(low.x, high.x + 1):
		for y in range(low.y, high.y + 1):
			for z in range(low.z, high.z + 1):
				var p := Vector3i(x, y, z)
				if Vector3(p).distance_to(center) <= radius and world.get_block(p) == registry.id("tnt"):
					mechanics.ignite_tnt(p)
	world.explode(center, radius)
	if entities.has_method("damage_radius"):
		entities.damage_radius(center, radius * 2.0, radius * 4.0)
	var distance: float = player.position.distance_to(center)
	if distance < radius * 2:
		player.hurt((1.0 - distance / (radius * 2)) * radius * 5, center)
	particles(center, Color("f1bd71"), 52)
	_temporary_light(center, Color("ffb657"), radius * 4, 0.25)
	sound("explosion")

func particles(at: Vector3, color: Color, count: int = 12) -> void:
	if DisplayServer.get_name() == "headless":
		return
	var effect := CPUParticles3D.new()
	effect.position = at
	effect.amount = count
	effect.lifetime = 0.65
	effect.one_shot = true
	effect.explosiveness = 1.0
	effect.direction = Vector3.UP
	effect.spread = 180
	effect.initial_velocity_min = 1.0
	effect.initial_velocity_max = 4.8
	effect.gravity = Vector3(0, -8, 0)
	effect.scale_amount_min = 0.04
	effect.scale_amount_max = 0.12
	var cube := BoxMesh.new()
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	cube.material = material
	effect.mesh = cube
	add_child(effect)
	effect.emitting = true
	get_tree().create_timer(1.0).timeout.connect(effect.queue_free)

func _temporary_light(at: Vector3, color: Color, radius: float, duration: float) -> void:
	var light := OmniLight3D.new()
	light.position = at
	light.light_color = color
	light.light_energy = 1.6
	light.omni_range = radius
	add_child(light)
	get_tree().create_timer(duration).timeout.connect(light.queue_free)

func _outline() -> void:
	outline = MeshInstance3D.new()
	var mesh := ImmediateMesh.new()
	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.albedo_color = Color(0.06, 0.08, 0.06, 0.85)
	mesh.surface_begin(Mesh.PRIMITIVE_LINES, mat)
	for axis in 3:
		for a in [-0.502, 0.502]:
			for b in [-0.502, 0.502]:
				var v := Vector3(-0.502, a, b) if axis == 0 else (Vector3(a, -0.502, b) if axis == 1 else Vector3(a, b, -0.502))
				mesh.surface_add_vertex(v)
				v[axis] = 0.502
				mesh.surface_add_vertex(v)
	mesh.surface_end()
	outline.mesh = mesh
	outline.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(outline)

func _environment() -> void:
	var node := WorldEnvironment.new()
	environment = Environment.new()
	environment.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_material := ProceduralSkyMaterial.new()
	sky_material.sky_top_color = Color("4b8aca")
	sky_material.sky_horizon_color = Color("bbdcec")
	sky_material.ground_bottom_color = Color("686f7a")
	sky_material.ground_horizon_color = Color("bbdcec")
	sky_material.sun_angle_max = 0
	sky.sky_material = sky_material
	environment.sky = sky
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color("cadbe5")
	environment.ambient_light_energy = 0.6
	environment.tonemap_mode = Environment.TONE_MAPPER_LINEAR
	environment.fog_enabled = true
	environment.fog_light_color = Color("a9cfdf")
	environment.fog_density = 0.004
	environment.ssao_enabled = true
	environment.ssao_radius = 0.6
	environment.ssao_intensity = 1.15
	node.environment = environment
	add_child(node)
	sun = DirectionalLight3D.new()
	sun.light_color = Color("fff0ca")
	sun.light_energy = 1.2
	sun.rotation_degrees = Vector3(-48, -30, 0)
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 90
	add_child(sun)
	sun_disc = _celestial(Color("fff5cb"), 12)
	moon = _celestial(Color("d8e8f3"), 8)
	clouds = Node3D.new()
	add_child(clouds)
	var rng := RandomNumberGenerator.new()
	rng.seed = 62891
	var cloud_material := StandardMaterial3D.new()
	cloud_material.albedo_color = Color("f6f4e9")
	cloud_material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	for i in 32:
		var cloud := MeshInstance3D.new()
		var mesh := BoxMesh.new()
		mesh.size = Vector3(rng.randf_range(10, 30), 1.0, rng.randf_range(5, 13))
		mesh.material = cloud_material
		cloud.mesh = mesh
		cloud.position = Vector3(rng.randf_range(-150, 150), rng.randf_range(76, 84), rng.randf_range(-150, 150))
		cloud.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		clouds.add_child(cloud)

func _celestial(color: Color, size: float) -> MeshInstance3D:
	var disc := MeshInstance3D.new()
	var mesh := QuadMesh.new()
	mesh.size = Vector2.ONE * size
	var material := StandardMaterial3D.new()
	material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	material.albedo_color = color
	material.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	mesh.material = material
	disc.mesh = mesh
	disc.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(disc)
	return disc

func _update_environment(delta: float) -> void:
	var daylight := clampf(sin(time_of_day * TAU) * 1.5, 0.05, 1.0)
	var overworld: bool = world.dimension == "overworld"
	clouds.visible = overworld
	sun_disc.visible = overworld
	moon.visible = overworld
	if overworld:
		environment.background_mode = Environment.BG_SKY
		sun.light_energy = 0.12 + daylight * 0.88
		sun.rotation_degrees.x = -time_of_day * 360
		environment.ambient_light_energy = 0.14 + daylight * 0.38
		environment.ambient_light_color = Color("c9d7e2")
		environment.fog_light_color = Color("a4cddd").lerp(Color("151e38"), 1 - daylight)
		environment.fog_density = 0.0022 if weather == "clear" else 0.016
		var material: ProceduralSkyMaterial = environment.sky.sky_material
		material.sky_top_color = Color("4d8bcc").lerp(Color("0c1229"), 1 - daylight)
		material.sky_horizon_color = Color("bddbea").lerp(Color("253047"), 1 - daylight)
		material.ground_horizon_color = material.sky_horizon_color
		sun_disc.position = player.position + Vector3(cos(time_of_day * TAU) * 130, sin(time_of_day * TAU) * 130, -110)
		moon.position = player.position - Vector3(cos(time_of_day * TAU) * 130, sin(time_of_day * TAU) * 130, -110)
		clouds.position.x = player.position.x + fposmod(Time.get_ticks_msec() / 5000.0, 50)
		clouds.position.z = player.position.z
	else:
		environment.background_mode = Environment.BG_COLOR
		environment.background_color = Color("421d1b") if world.dimension == "nether" else Color("151021")
		environment.fog_light_color = environment.background_color
		environment.fog_density = 0.018 if world.dimension == "nether" else 0.007
		environment.ambient_light_color = Color("ffc29c") if world.dimension == "nether" else Color("c5b5d3")
		environment.ambient_light_energy = 0.65
		sun.light_energy = 0.4
	if player.effects.has("night_vision"):
		environment.ambient_light_energy = 1.0

func toggle_mode() -> void:
	if ui.is_open():
		ui.close()
	creative = not creative
	inventory = creative_inventory if creative else survival_inventory
	player.flying = false
	player.gliding = false
	player.last_held = "__refresh__"
	player.health = 20
	player.hunger = 20
	notify("CREATIVE · Flight, unlimited blocks and catalog" if creative else "SURVIVAL · Normal difficulty · Your survival inventory")

func travel_dimension(name: String, through_portal: bool = false) -> void:
	if name not in ["overworld", "nether", "end"] or name == world.dimension:
		return
	ready_to_play = false
	var old_dimension: String = world.dimension
	var old_position: Vector3 = player.position
	dimension_entities[old_dimension] = entities.export_state()
	mechanics.portal_cooldown = 5
	mechanics.fluid_queue.clear()
	var destination := Vector3(0.5, 0, 8.5)
	if through_portal:
		destination = Vector3(old_position.x / 8.0, 0, old_position.z / 8.0) if name == "nether" else Vector3(old_position.x * 8.0, 0, old_position.z * 8.0)
		mechanics.return_positions[old_dimension] = [old_position.x, old_position.y, old_position.z]
		if mechanics.return_positions.has(name):
			var saved: Array = mechanics.return_positions[name]
			destination = Vector3(float(saved[0]), float(saved[1]), float(saved[2]))
	elif name == "end":
		destination = Vector3(47, 28, 0)
	world.change_dimension(name, destination)
	world.dragon_defeated = mechanics.dragon_defeated
	entities.change_dimension()
	player.position = world.ensure_spawn(destination)
	if through_portal:
		player.position = mechanics.make_portal(player.position)
	player.velocity = Vector3.ZERO
	player.flying = false
	player.gliding = false
	ready_to_play = true
	notify("THE NETHER · Beneath the world" if name == "nether" else ("THE END · Break the crystals. Face the dragon." if name == "end" else "OVERWORLD · Welcome home"))
	sound("portal")
	if not test_mode:
		save_game()

func teleport(destination: Vector3) -> void:
	player.position = world.ensure_spawn(destination)
	player.velocity = Vector3.ZERO
	notify("Teleported to %.0f / %.0f / %.0f" % [player.position.x, player.position.y, player.position.z])

func goto_structure(name: String) -> void:
	if name in ["fortress", "bastion"] and world.dimension != "nether":
		travel_dimension("nether")
	elif name in ["end_city", "end_ship"] and world.dimension != "end":
		travel_dimension("end")
	elif name in ["village", "stronghold", "ruined_portal", "mineshaft", "desert_pyramid"] and world.dimension != "overworld":
		travel_dimension("overworld")
	var target: Vector3 = world.locate_structure(name)
	teleport(target)
	notify("Located " + name.replace("_", " "))

func boss_defeated(key: String) -> void:
	if key == "ender_dragon":
		mechanics.dragon_defeated = true
		world.dragon_defeated = true
		for x in range(-1, 2):
			for z in range(-1, 2):
				world.set_block(Vector3i(x, 29, z), registry.id("end_portal"))
		world.set_block(Vector3i(7, 30, 0), registry.id("end_gateway"))
		notify("DRAGON DEFEATED · Return portal and outer-island gateway opened")
	elif key == "wither":
		notify("WITHER DEFEATED · Collect the Nether Star")

func player_died() -> void:
	for i in inventory.slots.size():
		if not inventory.slots[i].is_empty():
			entities.spawn_drop(inventory.slots[i].id, inventory.slots[i].count, player.position + Vector3(randf_range(-0.5, 0.5), 1, randf_range(-0.5, 0.5)), inventory.slots[i])
			inventory.slots[i] = {}
	for i in 4:
		if not inventory.armor[i].is_empty():
			entities.spawn_drop(inventory.armor[i].id, 1, player.position + Vector3.UP, inventory.armor[i])
			inventory.armor[i] = {}
	if not inventory.offhand.is_empty():
		entities.spawn_drop(inventory.offhand.id, inventory.offhand.count, player.position + Vector3.UP, inventory.offhand)
		inventory.offhand = {}
	ui.death_screen.call_deferred()

func respawn() -> void:
	player.health = 20
	player.hunger = 20
	player.oxygen = 20
	player.burning = 0
	player.effects.clear()
	player.xp = maxi(0, player.xp / 2)
	if player.bed_spawn != Vector3.ZERO:
		if world.dimension != player.bed_dimension:
			travel_dimension(player.bed_dimension)
		teleport(player.bed_spawn)
	else:
		if world.dimension != "overworld":
			travel_dimension("overworld")
		teleport(Vector3(0.5, 0, 8.5))

func enchant_item(enchantment: String) -> void:
	if inventory.held().is_empty():
		notify("Select a tool or weapon in the hotbar first")
		return
	if not creative and (inventory.count_item("lapis_lazuli") < 3 or player.xp < 60):
		notify("Need 3 lapis lazuli and 3 levels")
		return
	if not creative:
		inventory.remove("lapis_lazuli", 3)
		player.xp -= 60
	if not inventory.held().has("enchants"):
		inventory.slots[inventory.selected].enchants = {}
	inventory.slots[inventory.selected].enchants[enchantment] = randi_range(1, 3)
	sound("portal")
	notify("Enchanted · " + enchantment.capitalize())

func repair_item() -> void:
	if not inventory.held().has("durability"):
		notify("Select damaged equipment first")
		return
	if not creative and (player.xp < 20 or not inventory.remove("iron_ingot", 2)):
		notify("Need 2 iron ingots and 1 level")
		return
	if not creative:
		player.xp -= 20
	inventory.slots[inventory.selected].durability = registry.item(inventory.held_id()).get("durability", 100)
	notify("Equipment repaired")

func brew(effect: String) -> void:
	var ingredient: String = {"healing": "glistering_melon_slice", "regeneration": "ghast_tear", "speed": "sugar", "strength": "blaze_powder", "fire_resistance": "magma_cream", "night_vision": "golden_carrot"}.get(effect, "sugar")
	var ingredients := {"water_bottle": 1, "nether_wart": 1, "blaze_powder": 1}
	ingredients[ingredient] = int(ingredients.get(ingredient, 0)) + 1
	var potion := effect + "_potion"
	if not registry.items.has(potion):
		potion = "potion_" + effect
	var recipe := {"ingredients": ingredients, "output": potion, "count": 1}
	if creative:
		give_item(potion, 1)
	elif not inventory.craft(recipe):
		notify("Need water bottle, nether wart, blaze powder and " + ingredient.replace("_", " "))
		return
	notify("Brewed " + effect.replace("_", " "))
	sound("portal")

func command(raw: String) -> void:
	var args := raw.trim_prefix("/").strip_edges().split(" ", false)
	if args.is_empty():
		return
	match args[0].to_lower():
		"gamemode":
			if args.size() > 1:
				var requested: bool = args[1] in ["creative", "c", "1"]
				if requested != creative:
					toggle_mode()
		"give":
			if args.size() > 1 and registry.items.has(args[1]):
				give_item(args[1], clampi(int(args[2]) if args.size() > 2 else 64, 1, 2304))
				notify("Given " + args[1])
			else:
				notify("Unknown item · use E to search the catalog")
		"summon":
			if args.size() > 1 and registry.mob_defs.has(args[1]):
				entities.spawn_mob(args[1], player.position - player.camera.global_basis.z * 5 + Vector3.UP)
			else:
				notify("Unknown mob · use Creative / Mobs")
		"time":
			time_of_day = 0.75 if args.has("night") else 0.25
		"weather":
			weather = args[1] if args.size() > 1 else "clear"
			notify("Weather: " + weather)
		"tp":
			if args.size() >= 4:
				teleport(Vector3(float(args[1]), float(args[2]), float(args[3])))
			else:
				notify("Usage: /tp x y z")
		"locate":
			if args.size() >= 2:
				goto_structure(args[args.size() - 1])
		"dimension":
			if args.size() > 1:
				travel_dimension(args[1])
		"difficulty":
			if args.size() > 1:
				difficulty = maxi(0, ["peaceful", "easy", "normal", "hard"].find(args[1]))
				notify("Difficulty: " + ["Peaceful", "Easy", "Normal", "Hard"][difficulty])
		"kill":
			if creative:
				teleport(Vector3(0, 65, 8))
			else:
				player.health = 0
				player_died()
		"seed": notify("Seed: %d" % seed_value)
		"save": save_game(); notify("World saved")
		"clear":
			for i in inventory.slots.size():
				inventory.slots[i] = {}
			notify("Inventory cleared")
		_: notify("Unknown command · F6 lists available commands")

func save_game(path: String = "") -> bool:
	if test_mode and path.is_empty():
		return false
	if path.is_empty():
		path = "user://worlds/" + save_slot + ".json"
	DirAccess.make_dir_recursive_absolute(path.get_base_dir())
	if not entities.initialized_dimension:
		entities._initial_spawns()
		entities.initialized_dimension = true
	dimension_entities[world.dimension] = entities.export_state()
	var data := {"version": 1, "seed": seed_value, "dimension": world.dimension, "creative": creative, "difficulty": difficulty, "time": time_of_day, "player": player.serialize(), "creative_inventory": creative_inventory.serialize(), "survival_inventory": survival_inventory.serialize(), "edits": world.export_edits(), "mechanics": mechanics.serialize(), "entities": dimension_entities, "settings": {"fov": fov, "render_distance": world.render_distance, "sensitivity": player.sensitivity, "volume": audio.volume}}
	var file := FileAccess.open(path + ".tmp", FileAccess.WRITE)
	if file == null:
		push_error("Save failed: " + str(FileAccess.get_open_error()))
		return false
	file.store_string(JSON.stringify(data))
	file.flush()
	file.close()
	if FileAccess.file_exists(path):
		DirAccess.copy_absolute(path, path + ".bak")
	var error := DirAccess.rename_absolute(path + ".tmp", path)
	if error != OK:
		push_error("Save replace failed: " + error_string(error))
	return error == OK

func load_game(path: String = "") -> bool:
	if path.is_empty():
		path = "user://worlds/" + save_slot + ".json"
	if not FileAccess.file_exists(path):
		return false
	var data = JSON.parse_string(FileAccess.get_file_as_string(path))
	if not data is Dictionary:
		if FileAccess.file_exists(path + ".bak"):
			data = JSON.parse_string(FileAccess.get_file_as_string(path + ".bak"))
		if not data is Dictionary:
			return false
	seed_value = int(data.get("seed", 2620926))
	world.seed_value = seed_value
	world.setup(registry, seed_value)
	world.import_edits(data.get("edits", {}))
	creative = bool(data.get("creative", true))
	difficulty = int(data.get("difficulty", 2))
	time_of_day = float(data.get("time", 0.25))
	creative_inventory.restore(data.get("creative_inventory", {}))
	survival_inventory.restore(data.get("survival_inventory", {}))
	inventory = creative_inventory if creative else survival_inventory
	mechanics.restore(data.get("mechanics", {}))
	player.restore(data.get("player", {}))
	var position_saved: Vector3 = player.position
	world.change_dimension(str(data.get("dimension", "overworld")), position_saved)
	world.ensure_spawn(position_saved)
	player.position = position_saved
	player.velocity = Vector3.ZERO
	settings = data.get("settings", {})
	fov = float(settings.get("fov", 75))
	world.render_distance = int(settings.get("render_distance", 4))
	player.sensitivity = float(settings.get("sensitivity", 0.0022))
	audio.volume = float(settings.get("volume", 0.55))
	dimension_entities = data.get("entities", {})
	entities.clear_entities()
	entities.current_dimension = world.dimension
	entities.mounted_mob = null
	for charge in mechanics.active_tnt:
		if is_instance_valid(charge.model):
			charge.model.queue_free()
	mechanics.active_tnt.clear()
	mechanics.fluid_queue.clear()
	entities.dimension_states = dimension_entities.duplicate(true)
	entities.import_state(dimension_entities.get(world.dimension, []))
	entities.initialized_dimension = dimension_entities.has(world.dimension)
	world.dragon_defeated = mechanics.dragon_defeated
	return true

func new_world(as_creative: bool) -> void:
	save_game()
	save_slot = "world_" + str(int(Time.get_unix_time_from_system()))
	seed_value = int(Time.get_unix_time_from_system()) % 10000000
	entities.clear_entities()
	entities.dimension_states.clear()
	entities.initialized_dimension = false
	entities.current_dimension = "overworld"
	dimension_entities.clear()
	world.import_edits({})
	world.setup(registry, seed_value)
	world.dragon_defeated = false
	world.change_dimension("overworld", Vector3.ZERO)
	mechanics.restore({})
	for charge in mechanics.active_tnt:
		if is_instance_valid(charge.model):
			charge.model.queue_free()
	mechanics.active_tnt.clear()
	mechanics.fluid_queue.clear()
	mechanics.portal_cooldown = 0
	mechanics.portal_timer = 0
	survival_inventory = Inventory.new(registry)
	creative = as_creative
	inventory = creative_inventory if creative else survival_inventory
	player.health = 20
	player.hunger = 20
	player.xp = 0
	player.bed_spawn = Vector3.ZERO
	player.bed_dimension = "overworld"
	player.effects.clear()
	player.oxygen = 20
	player.saturation = 5
	player.burning = 0
	player.gliding = false
	player.flying = false
	player.velocity = Vector3.ZERO
	time_of_day = 0.25
	player.position = world.ensure_spawn(Vector3(0.5, 0, 8.5))
	notify("New %s world · seed %d" % ["Creative" if creative else "Survival", seed_value])
	# Remember the active world without overwriting the previous save slot.
	var active := FileAccess.open("user://active_world.txt", FileAccess.WRITE)
	if active:
		active.store_string(save_slot)
	save_game()

func _notification(what: int) -> void:
	if what == NOTIFICATION_WM_CLOSE_REQUEST:
		if ready_to_play:
			if ui.is_open():
				ui.close()
			save_game()
		get_tree().quit()

func _run_self_test() -> void:
	var test = load("res://game/tests/integration.gd").new()
	add_child(test)
	await test.run(self)

func _run_visual_test() -> void:
	var test = load("res://game/tests/visual.gd").new()
	add_child(test)
	await test.run(self)




func _run_progression_test() -> void:
	var test = load("res://game/tests/progression.gd").new()
	add_child(test)
	await test.run(self)

func name_mob(mob: Node3D, custom_name: String) -> void:
	custom_name = custom_name.strip_edges().left(32)
	if custom_name.is_empty():
		custom_name = "Friend"
	mob.persistent = true
	mob.set_meta("custom_name", custom_name)
	var old := mob.get_node_or_null("NameTag")
	if old:
		old.queue_free()
	var label := Label3D.new()
	label.name = "NameTag"
	label.text = custom_name
	label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	label.font_size = 32
	label.pixel_size = 0.008
	label.position.y = mob.body_height() + 0.35
	mob.add_child(label)
	notify("Named " + custom_name)

func rename_item(custom_name: String) -> void:
	if inventory.held().is_empty() or custom_name.strip_edges().is_empty():
		return
	if not creative and player.xp < 20:
		notify("Renaming costs one level")
		return
	if not creative:
		player.xp -= 20
	inventory.held()["custom_name"] = custom_name.strip_edges().left(32)
	notify("Item renamed")
