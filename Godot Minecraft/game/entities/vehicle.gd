extends CharacterBody3D
const Model = preload("res://game/entities/mob_model.gd")
var manager: Node3D
var game: Node
var key: String = "boat"
var rig: Node3D
var age: float = 0.0
var health: float = 8.0
var death_timer: float = -1.0
var paddle_left: Node3D
var paddle_right: Node3D

func setup(owner_manager: Node3D, vehicle_key: String, pos: Vector3) -> void:
	manager = owner_manager
	game = manager.game
	key = vehicle_key
	position = pos
	name = key.capitalize()
	manager.add_child(self)
	rig = Node3D.new()
	add_child(rig)
	var cart: bool = key.contains("minecart")
	if cart:
		var iron := Color("#93979b")
		Model.cube(rig,"Floor",Vector3(1.08,0.16,1.25),Vector3(0,0.20,0),iron)
		for side in [-1,1]:
			Model.cube(rig,"Side"+str(side),Vector3(0.11,0.53,1.28),Vector3(side*0.53,0.47,0),iron,"bone_iron")
			Model.cube(rig,"End"+str(side),Vector3(1.16,0.53,0.12),Vector3(0,0.47,side*0.63),iron,"bone_iron")
			Model.cube(rig,"Wheel"+str(side),Vector3(1.12,0.18,0.16),Vector3(0,0.10,side*0.37),Color("#36383c"))
	else:
		var wood := Color("#99733f")
		Model.cube(rig,"HullFloor",Vector3(1.36,0.15,1.85),Vector3(0,0.17,0),wood,"fur_planks")
		for side in [-1,1]:
			Model.cube(rig,"Gunwale"+str(side),Vector3(0.13,0.38,1.88),Vector3(side*0.71,0.39,0),wood,"fur_planks")
			Model.cube(rig,"End"+str(side),Vector3(1.45,0.38,0.13),Vector3(0,0.39,side*0.96),wood,"fur_planks")
			Model.cube(rig,"Seat"+str(side),Vector3(1.32,0.12,0.28),Vector3(0,0.37,side*0.48),wood.lightened(0.1))
			var paddle: Node3D = Model.joint(rig,"Paddle"+str(side),Vector3(side*0.76,0.48,0.05))
			Model.cube(paddle,"Shaft",Vector3(0.055,0.055,1.31),Vector3(side*0.10,0,0.39),wood.darkened(0.2))
			Model.cube(paddle,"Blade",Vector3(0.24,0.075,0.48),Vector3(side*0.10,0,1.01),wood.lightened(0.13))
			paddle.rotation.y = side*0.47
			if side < 0: paddle_left = paddle
			else: paddle_right = paddle
	var collider := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(1.12 if cart else 1.35,0.55,1.25 if cart else 1.8)
	collider.shape = shape
	collider.position.y = 0.31
	add_child(collider)
	collision_layer = 4
	collision_mask = 1
	floor_snap_length = 0.4
	set_physics_process(false)

func tick(delta: float) -> void:
	age += delta
	var axis := Vector2.ZERO
	if manager.mounted_mob == self:
		axis = Input.get_vector("move_left","move_right","move_forward","move_back")
		rotation.y -= axis.x * delta * 1.85
		var forward: Vector3 = -global_transform.basis.z
		var thrust: float = -axis.y
		var target_velocity: Vector3 = forward * thrust * (8.0 if key.contains("minecart") else 5.5)
		velocity.x = move_toward(velocity.x,target_velocity.x,delta*6)
		velocity.z = move_toward(velocity.z,target_velocity.z,delta*6)
	else:
		velocity.x = move_toward(velocity.x,0,delta*2)
		velocity.z = move_toward(velocity.z,0,delta*2)
	var sample := Vector3i(floor(global_position.x),floor(global_position.y+0.10),floor(global_position.z))
	var in_water: bool = game.world.get_block(sample) == game.registry.id("water")
	if not key.contains("minecart") and in_water:
		velocity.y = move_toward(velocity.y,1.2,delta*8)
		var above: int = game.world.get_block(sample+Vector3i.UP)
		if above != game.registry.id("water"): velocity.y = sin(age*1.8)*0.18
	else:
		velocity.y -= 18*delta
		if is_on_floor(): velocity.y = -0.3
	if key.contains("minecart"):
		var beneath: int = game.world.get_block(sample+Vector3i.DOWN)
		if beneath == game.registry.id("powered_rail") and axis.y < 0: velocity *= 1.015
	move_and_slide()
	if not key.contains("minecart"):
		rig.rotation.z = sin(age*1.7)*0.012
		var paddle_motion: float = sin(age*5.0) * absf(axis.y)
		paddle_left.rotation.x = paddle_motion*0.5
		paddle_right.rotation.x = paddle_motion*0.5
	if global_position.y < -75: hurt(100,global_position)

func aim_center() -> Vector3: return global_position+Vector3.UP*0.4
func body_height() -> float: return 0.85
func body_width() -> float: return 1.65
func hurt(amount: float, _source: Vector3, _knockback: float = 1.0) -> void:
	health -= amount
	if health <= 0:
		if manager.mounted_mob == self: manager.dismount()
		manager.spawn_drop(key,1,global_position+Vector3.UP)
		death_timer = 0.0
		queue_free()
func save_data() -> Dictionary:
	return {"type":"vehicle","key":key,"health":health,"rotation":rotation.y,"pos":[position.x,position.y,position.z]}
