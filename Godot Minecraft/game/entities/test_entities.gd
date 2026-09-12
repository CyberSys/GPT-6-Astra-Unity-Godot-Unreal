extends SceneTree
const Registry = preload("res://game/data/registry.gd")
const Model = preload("res://game/entities/mob_model.gd")
const Manager = preload("res://game/entities/entity_manager.gd")

class MockWorld extends Node3D:
	var dimension: String = "overworld"
	var dragon_defeated: bool = false
	var end_center := Vector3(0, 10, 0)
	var end_crystal_positions: Array = [Vector3(5, 15, 0), Vector3(-5, 15, 0)]
	var structure_positions: Dictionary = {}
	func get_block(pos: Vector3i) -> int: return 0 if pos.y > 0 else 1
	func surface_height(_x: int, _z: int) -> int: return 0

class MockPlayer extends CharacterBody3D:
	var camera := Camera3D.new()
	var effects: Dictionary = {}
	var burning: float = 0.0
	func _init() -> void: add_child(camera); camera.position.y = 1.6

class MockGame extends Node3D:
	var registry
	var world: MockWorld
	var player: MockPlayer
	var manager
	var creative: bool = true
	var difficulty: int = 2
	var time_of_day: float = 0.5
	var damage_received: float = 0
	var xp_received: int = 0
	var boss_events: Array = []
	var gifts: Dictionary = {}
	var pickup_capacity: int = -1
	var picked_metadata: Dictionary = {}
	func hurt_player(amount: float, _source: Vector3) -> void: damage_received += amount
	func give_item(key: String, count: int) -> bool: gifts[key] = int(gifts.get(key, 0)) + count; return true
	func pickup_stack(key: String, count: int, metadata: Dictionary = {}) -> int:
		var accepted: int = count if pickup_capacity < 0 else mini(count, pickup_capacity)
		if pickup_capacity >= 0: pickup_capacity -= accepted
		gifts[key] = int(gifts.get(key, 0)) + accepted
		picked_metadata = metadata.duplicate(true)
		return count - accepted
	func add_xp(amount: int) -> void: xp_received += amount
	func explode(center: Vector3, radius: float) -> void: manager.damage_radius(center, radius, 15)
	func notify(_message: String) -> void: pass
	func sound(_kind: String) -> void: pass
	func particles(_pos: Vector3, _color: Color, _count: int) -> void: pass
	func boss_defeated(key: String) -> void: boss_events.append(key)
	func consume_selected(_count: int = 1) -> bool: return true
	func wears_gold() -> bool: return false

func _initialize() -> void:
	call_deferred("run")

func run() -> void:
	for action in ["move_left","move_right","move_forward","move_back","jump","sprint","sneak"]:
		if not InputMap.has_action(action): InputMap.add_action(action)
	var game := MockGame.new()
	root.add_child(game)
	game.registry = Registry.new()
	game.registry.setup()
	game.world = MockWorld.new()
	game.add_child(game.world)
	game.player = MockPlayer.new()
	game.add_child(game.player)
	game.player.position = Vector3(0, 1, 0)
	game.manager = Manager.new()
	game.add_child(game.manager)
	game.manager.setup(game)
	game.manager.set_physics_process(false)
	var floor_body := StaticBody3D.new()
	var collision := CollisionShape3D.new()
	var floor_shape := BoxShape3D.new()
	floor_shape.size = Vector3(500, 2, 500)
	collision.shape = floor_shape
	floor_body.add_child(collision)
	game.add_child(floor_body)
	await physics_frame
	var idx: int = 0
	for key in game.registry.mob_defs:
		var mob: Node3D = game.manager.spawn_mob(str(key), Vector3((idx % 12 - 6) * 5, 2, -10 - (idx / 12) * 6))
		assert(mob != null, "Mob creation failed: " + str(key))
		assert(mob.rig.get_child_count() >= 3, "Missing articulated parts: " + str(key))
		idx += 1
	for frame in range(15):
		for mob in game.manager.mobs: mob.tick(1.0 / 60.0)
		await physics_frame
	assert(game.damage_received == 0, "Creative was attacked")
	print("ENTITY RIGS: ", idx, " created and animated without errors; Creative damage = 0")
	game.manager.clear_entities()
	await process_frame
	game.creative = false
	var zombie: Node3D = game.manager.spawn_mob("zombie", Vector3(0, 1, -1.3))
	zombie.attack_timer = 0
	zombie.tick(0.02)
	assert(game.damage_received > 0, "Survival zombie did not attack")
	print("SURVIVAL: zombie melee damage = ", game.damage_received)
	game.creative = true
	var crystal: Node3D = game.manager.spawn_mob("end_crystal", Vector3(5, 15, 0))
	var dragon: Node3D = game.manager.spawn_mob("ender_dragon", Vector3(0, 18, 0))
	dragon.health = 100
	dragon.tick(1.0)
	assert(dragon.health > 100, "Crystal did not heal dragon")
	crystal.hurt(20, Vector3.ZERO)
	assert(dragon.health < 100, "Crystal destruction did not hurt dragon")
	dragon.hit_timer = 0
	dragon.hurt(1000, Vector3.ZERO)
	assert("ender_dragon" in game.boss_events, "Dragon defeat callback missing")
	print("BOSS: crystal healing, crystal destruction damage and dragon victory callback passed")
	var wither: Node3D = game.manager.spawn_mob("wither", Vector3(12, 5, 0))
	wither.hurt(1000, Vector3.ZERO)
	assert("wither" in game.boss_events)
	var found_star: bool = false
	for drop in game.manager.drops:
		if drop.key == "nether_star": found_star = true
	assert(found_star, "Wither nether star drop missing")
	zombie.position.x = 10
	var sheep: Node3D = game.manager.spawn_mob("sheep", Vector3(0, 1, -4))
	assert(game.manager.interact_ray(Vector3(0, 1.5, 0), Vector3.FORWARD, 6, "shears"))
	assert(sheep.sheared)
	var boat: Node3D = game.manager.spawn_vehicle("boat", Vector3(25, 1, -4))
	var cart: Node3D = game.manager.spawn_vehicle("minecart", Vector3(30, 1, -4))
	boat.tick(0.02)
	cart.tick(0.02)
	assert(game.manager.interact_ray(Vector3(25,1.4,0), Vector3.FORWARD, 6, ""))
	assert(game.manager.mounted_mob == boat)
	game.manager.dismount()
	var flying_mount: Node3D = game.manager.spawn_mob("happy_ghast", Vector3(30, 12, -4))
	game.manager.mounted_mob = flying_mount
	Input.action_press("sprint")
	flying_mount.tick(0.02)
	assert(flying_mount.velocity.y < 0, "Ctrl did not descend flying mount")
	Input.action_release("sprint")
	game.manager.dismount()
	game.creative = false
	game.manager._apply_player_effect("levitation", 7)
	assert(game.player.effects.get("levitation", 0) == 7)
	game.manager._apply_player_effect("fire", 4)
	assert(game.player.burning == 4)
	game.creative = true
	game.manager._apply_player_effect("poison", 4)
	assert(not game.player.effects.has("poison"))
	var dropped_tool: Node3D = game.manager.spawn_drop("iron_sword", 1, game.player.global_position+Vector3(0,0.7,0), {"durability":17,"enchants":{"sharpness":2}})
	for drop in game.manager.drops:
		if drop.node == dropped_tool: drop.age = 1.0; drop.settled = true
	game.manager._tick_drops(0.02)
	assert(game.picked_metadata.get("durability", 0) == 17)
	assert(game.picked_metadata.get("enchants", {}).get("sharpness", 0) == 2)
	game.pickup_capacity = 3
	var partial: Node3D = game.manager.spawn_drop("diamond", 8, game.player.global_position+Vector3(0,0.7,0))
	for drop in game.manager.drops:
		if drop.node == partial: drop.age = 1.0; drop.settled = true
	game.manager._tick_drops(0.02)
	game.manager._tick_drops(0.02)
	assert(game.gifts.get("diamond",0) == 3, "Partial pickup duplicated items")
	for drop in game.manager.drops:
		if drop.node == partial: assert(drop.count == 5)
	print("EFFECTS / PICKUPS: levitation/fire hooks, Creative immunity, metadata and partial-pickup conservation passed")
	var sulfur: Node3D = game.manager.spawn_mob("sulfur_cube", Vector3(45, 1, -4))
	assert(not game.manager.interact_ray(Vector3(45,1.5,0),Vector3.FORWARD,6,"iron_sword"), "Sulfur cube absorbed a non-block item")
	assert(game.manager.interact_ray(Vector3(45,1.5,0),Vector3.FORWARD,6,"stone"))
	assert(sulfur.absorbed == "stone")
	var cat: Node3D = game.manager.spawn_mob("cat", Vector3(50, 1, -4))
	assert(game.manager.interact_ray(Vector3(50,1.5,0),Vector3.FORWARD,6,"raw_fish"))
	assert(cat.tamed)
	print("ANIMAL / MODERN: cat tamed with actual fish item; sulfur cube accepts blocks only")
	var saved: Array = game.manager.export_state()
	game.manager.import_state(saved)
	assert(game.manager.export_state().size() == saved.size(), "Entity save round trip failed")
	print("LOOT / INTERACTION / SAVE: nether star, shearing, boat mount/dismount and entity/vehicle round trip passed")
	game.queue_free()
	await process_frame
	print("ENTITY VALIDATION PASSED")
	quit(0)
