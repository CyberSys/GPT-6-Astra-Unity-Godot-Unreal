extends CharacterBody3D

var game
var camera: Camera3D
var hand: Node3D
var held_visual: Node3D
var health := 20.0
var hunger := 20.0
var saturation := 5.0
var oxygen := 20.0
var xp := 0
var flying := false
var gliding := false
var sensitivity := 0.0022
var pitch := 0.0
var fly_tap := -10.0
var bob := 0.0
var swing := 0.0
var damage_timer := 0.0
var survival_timer := 0.0
var fall_start := 0.0
var was_grounded := false
var last_held := "__none__"
var submerged := false
var in_water := false
var effects: Dictionary = {}
var burning := 0.0
var step_timer := 0.0
var mounted: Node3D
var bed_spawn := Vector3.ZERO
var bed_dimension := "overworld"

func setup(owner_game: Node) -> void:
	game = owner_game
	process_mode = Node.PROCESS_MODE_PAUSABLE
	collision_layer = 2
	collision_mask = 1
	var shape := CollisionShape3D.new()
	var body := CapsuleShape3D.new()
	body.radius = 0.30
	body.height = 1.80
	shape.shape = body
	shape.position.y = 0.90
	add_child(shape)
	floor_snap_length = 0.25
	floor_max_angle = deg_to_rad(46.0)
	camera = Camera3D.new()
	camera.position.y = 1.62
	camera.near = 0.04
	camera.far = 500.0
	camera.fov = 75.0
	add_child(camera)
	camera.current = true
	hand = Node3D.new()
	hand.position = Vector3(0.47, -0.36, -0.7)
	hand.rotation = Vector3(-0.12, -0.5, 0.1)
	camera.add_child(hand)

func _unhandled_input(event: InputEvent) -> void:
	if Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
		return
	if event is InputEventMouseMotion:
		rotate_y(-event.relative.x * sensitivity)
		pitch = clampf(pitch - event.relative.y * sensitivity, -1.54, 1.54)
		camera.rotation.x = pitch
	if event.is_action_pressed("jump") and game.creative:
		var now := Time.get_ticks_msec() / 1000.0
		if now - fly_tap < 0.28:
			flying = not flying
			velocity.y = 0
			game.notify("Flight enabled" if flying else "Flight disabled")
		fly_tap = now

func _physics_process(delta: float) -> void:
	if game == null or not game.ready_to_play or health <= 0:
		return
	damage_timer = maxf(0, damage_timer - delta)
	swing = maxf(0, swing - delta * 4.5)
	var head_id: int = game.world.get_block(Vector3i(floori(global_position.x), floori(global_position.y + 1.5), floori(global_position.z)))
	var feet_id: int = game.world.get_block(Vector3i(floori(global_position.x), floori(global_position.y + 0.3), floori(global_position.z)))
	submerged = head_id == game.registry.id("water")
	in_water = feet_id == game.registry.id("water") or submerged
	var in_lava: bool = feet_id == game.registry.id("lava")
	if in_water:
		burning = 0
	if not game.creative:
		flying = false
		_tick_survival(delta, in_lava)
	if is_instance_valid(game.entities.mounted_mob):
		var mount: Node3D = game.entities.mounted_mob
		var offset := 0.25 if str(mount.get("key")) in ["boat", "oak_boat", "minecart"] else (2.1 if str(mount.get("key")) == "happy_ghast" else 1.1)
		global_position = mount.global_position + Vector3(0, offset, 0)
		if Input.is_action_just_pressed("sneak"):
			game.entities.dismount()
		_update_hand(false)
		return
	var input := Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	var direction := (transform.basis * Vector3(input.x, 0, input.y)).normalized()
	var sprinting: bool = Input.is_action_pressed("sprint") and (game.creative or hunger > 6)
	var sneaking := Input.is_action_pressed("sneak") and not flying
	var speed := 5.6 if sprinting else 4.3
	if sneaking:
		speed = 1.5
	if effects.has("speed"):
		speed *= 1.4
	if flying:
		speed = 18.0 if sprinting else 10.0
		velocity.y = (float(Input.is_action_pressed("jump")) - float(Input.is_action_pressed("sneak"))) * speed
	elif in_water or in_lava:
		speed = 2.8 if in_water else 1.5
		velocity.y = lerpf(velocity.y, -1.3, delta * 4)
		if Input.is_action_pressed("jump"):
			velocity.y = 4.0
	elif gliding and not is_on_floor():
		var forward := -camera.global_basis.z
		velocity = velocity.lerp(forward * 18.0 + Vector3.DOWN * 2.0, delta * 1.5)
	else:
		velocity.y -= (5.0 if effects.has("slow_falling") else 26.0) * delta
		if effects.has("slow_falling"):
			velocity.y = maxf(velocity.y, -2.0)
		if is_on_floor():
			gliding = false
			if Input.is_action_just_pressed("jump"):
				velocity.y = 8.3
		elif Input.is_action_just_pressed("jump") and _has_elytra():
			gliding = true
	if not gliding:
		velocity.x = move_toward(velocity.x, direction.x * speed, delta * 38.0)
		velocity.z = move_toward(velocity.z, direction.z * speed, delta * 38.0)
	# Sneaking at an edge is a small local voxel test, without a physics ray allocation.
	if sneaking and is_on_floor():
		var next := global_position + Vector3(velocity.x, 0, velocity.z) * delta * 3.0
		if not game.registry.block(game.world.get_block(Vector3i(floori(next.x), floori(next.y - 0.15), floori(next.z)))).get("solid", false):
			velocity.x = 0
			velocity.z = 0
	if effects.has("levitation") and not game.creative:
		velocity.y = lerpf(velocity.y, 3.0, delta * 3)
	var foot_name: String = game.registry.block(feet_id).get("key", "")
	if foot_name in ["ladder", "scaffolding"]:
		velocity.y = 3.2 if Input.is_action_pressed("move_forward") or Input.is_action_pressed("jump") else -1.2
		if Input.is_action_pressed("sneak"):
			velocity.y = 0
	var before_y := velocity.y
	move_and_slide()
	if is_on_floor() and not was_grounded and before_y < -13 and not game.creative and not in_water and not effects.has("slow_falling"):
		hurt(maxf(0, absf(before_y) * 0.7 - 8.0))
	was_grounded = is_on_floor()
	if global_position.y < -48:
		if game.creative:
			global_position = game.world.ensure_spawn(Vector3(global_position.x, 70, global_position.z))
		else:
			hurt(20)
	var walking := Vector2(velocity.x, velocity.z).length() > 0.5 and is_on_floor()
	if walking:
		bob += delta * (13.0 if sprinting else 9.0)
		step_timer -= delta
		if step_timer <= 0:
			game.sound("step")
			step_timer = 0.30 if sprinting else 0.43
		if not game.creative:
			saturation -= delta * (0.18 if sprinting else 0.035)
	camera.position.y = lerpf(camera.position.y, (1.40 if sneaking else 1.62) + (sin(bob) * 0.035 if walking else 0.0), delta * 15)
	camera.fov = lerpf(camera.fov, 18.0 if game.inventory.held_id() == "spyglass" and Input.is_action_pressed("use") else game.fov + (8.0 if sprinting else 0), delta * 5)
	_update_hand(walking)

func _tick_survival(delta: float, in_lava: bool) -> void:
	for key in effects.keys():
		effects[key] -= delta
		if effects[key] <= 0:
			effects.erase(key)
	if submerged and not effects.has("water_breathing"):
		oxygen = maxf(0, oxygen - delta * 1.35)
	else:
		oxygen = minf(20, oxygen + delta * 6)
	if in_lava:
		burning = 7.0
	burning = maxf(0, burning - delta)
	if saturation <= 0:
		hunger = maxf(0, hunger - 1)
		saturation = 4.0
	survival_timer += delta
	if survival_timer < 1.0:
		return
	survival_timer = 0
	if game.difficulty == 0:
		hunger = 20
		health = minf(20, health + 1)
	if oxygen <= 0:
		hurt(2)
	if burning > 0 and not effects.has("fire_resistance"):
		hurt(4 if in_lava else 1)
	if hunger >= 18 and health < 20:
		health = minf(20, health + 0.5)
		saturation -= 0.7
	if hunger <= 0 and health > (1 if game.difficulty < 3 else 0):
		hurt(1)
	if effects.has("regeneration"):
		health = minf(20, health + 1)
	if effects.has("wither"):
		hurt(1)
	if effects.has("poison") and health > 1:
		hurt(1)

func hurt(amount: float, source: Vector3 = Vector3.ZERO) -> void:
	if game.creative or health <= 0 or damage_timer > 0:
		return
	var defense := 0.0
	for entry in game.inventory.armor:
		if not entry.is_empty():
			defense += float(game.registry.item(entry.id).get("armor", 2))
	if Input.is_action_pressed("use") and (game.inventory.held_id() == "shield" or game.inventory.offhand.get("id", "") == "shield"):
		amount *= 0.20
	if effects.has("resistance"):
		amount *= 0.65
	health = maxf(0, health - maxf(0.5, amount * (1.0 - minf(defense, 20) * 0.035)))
	damage_timer = 0.55
	if source != Vector3.ZERO:
		velocity += (global_position - source).normalized() * 4 + Vector3.UP * 3
	game.sound("hurt")
	if health <= 0:
		if game.inventory.held_id() == "totem_of_undying" or game.inventory.offhand.get("id", "") == "totem_of_undying":
			if game.inventory.held_id() == "totem_of_undying":
				game.inventory.consume_held()
			else:
				game.inventory.offhand = {}
			health = 4
			effects.regeneration = 30.0
			effects.fire_resistance = 30.0
			game.sound("portal")
			game.notify("Totem of undying saved you")
		else:
			game.player_died()

func eat(key: String) -> bool:
	var food := float(game.registry.item(key).get("food", 0))
	if food <= 0 or (hunger >= 20 and not game.creative and key != "golden_apple"):
		return false
	hunger = minf(20, hunger + food)
	saturation = minf(20, saturation + food * 1.2)
	if key == "golden_apple":
		effects.regeneration = 12.0
		effects.resistance = 25.0
	game.sound("eat")
	return true

func _has_elytra() -> bool:
	return game.inventory.armor[1].get("id", "") == "elytra"

func animate_swing() -> void:
	swing = 1.0

func _update_hand(walking: bool) -> void:
	var key: String = game.inventory.held_id()
	if key != last_held:
		last_held = key
		if is_instance_valid(held_visual):
			held_visual.queue_free()
		held_visual = game.registry.make_item_mesh(key if key != "" else "oak_log")
		if held_visual:
			hand.add_child(held_visual)
			held_visual.scale = Vector3.ONE * (0.30 if key != "" else 0.20)
			held_visual.visible = key != ""
	var phase := sin(swing * PI)
	hand.position = Vector3(0.47 - phase * 0.20, -0.34 + (sin(bob) * 0.018 if walking else 0) - phase * 0.08, -0.85 - phase * 0.15)
	hand.rotation = Vector3(-0.12 - phase * 0.8, -0.5 + phase * 0.5, 0.1 - phase * 0.6)

func serialize() -> Dictionary:
	return {"position": [position.x, position.y, position.z], "yaw": rotation.y, "pitch": pitch, "health": health, "hunger": hunger, "saturation": saturation, "oxygen": oxygen, "xp": xp, "effects": effects, "bed_spawn": [bed_spawn.x, bed_spawn.y, bed_spawn.z], "bed_dimension": bed_dimension}

func restore(data: Dictionary) -> void:
	var p: Array = data.get("position", [0, 40, 0])
	position = Vector3(float(p[0]), float(p[1]), float(p[2]))
	rotation.y = float(data.get("yaw", 0))
	pitch = float(data.get("pitch", 0))
	camera.rotation.x = pitch
	health = float(data.get("health", 20))
	hunger = float(data.get("hunger", 20))
	saturation = float(data.get("saturation", 5))
	oxygen = float(data.get("oxygen", 20))
	xp = int(data.get("xp", 0))
	effects = data.get("effects", {})
	var b: Array = data.get("bed_spawn", [0, 0, 0])
	bed_spawn = Vector3(float(b[0]), float(b[1]), float(b[2]))
	bed_dimension = str(data.get("bed_dimension", "overworld"))
