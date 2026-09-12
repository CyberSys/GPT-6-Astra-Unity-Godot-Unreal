extends SceneTree

const Registry = preload("res://game/data/registry.gd")
const World = preload("res://game/world/world.gd")
const Mechanics = preload("res://game/systems/mechanics.gd")
class TestGame extends Node:
	var world
	var registry
	func sound(_key: String) -> void: pass
	func notify(_message: String) -> void: pass
var world

func _initialize() -> void:
	_test.call_deferred()

func _test() -> void:
	var started := Time.get_ticks_msec()
	var registry = Registry.new()
	registry.setup()
	world = World.new()
	root.add_child(world)
	world.setup(registry,262026)
	world.render_distance = 2
	var test_game := TestGame.new()
	test_game.world = world
	test_game.registry = registry
	var mechanics = Mechanics.new()
	mechanics.setup(test_game)
	assert(registry.id("grass") > 0)
	assert(world._id("grass") == registry.id("grass"))
	assert(world.chunk_coordinate(Vector3i(-1,0,-17)) == Vector2i(-1,-2))
	assert(world.get_block(Vector3i(0,-32,0)) == registry.id("bedrock"))
	var height: int = world.surface_height(0,0)
	var spawn: Vector3 = world.ensure_spawn(Vector3(0,height+1,5))
	print("OVERWORLD spawn=",spawn," chunks=",world.chunks.size()," elapsed_ms=",Time.get_ticks_msec()-started)
	assert(world.chunks.size() >= 9)
	var hit: Dictionary = world.raycast(spawn+Vector3(0,8,0),Vector3.DOWN,20)
	assert(hit.hit)
	var water_position := Vector3i(2,35,2)
	world.set_block(water_position,registry.id("water"))
	assert(not world.raycast(Vector3(2.5,38,2.5),Vector3.DOWN,5).hit,"Ordinary mining ray should pass through water")
	var bucket_hit: Dictionary = world.raycast(Vector3(2.5,38,2.5),Vector3.DOWN,5,true)
	assert(bucket_hit.hit and bucket_hit.pos==water_position and bucket_hit.id==registry.id("water"),"Bucket ray must target a fluid source")
	world.set_block(water_position,0)
	var changed := Vector3i(-1,30,-1)
	world.set_block(changed,registry.id("diamond_block"))
	assert(world.get_block(changed)==registry.id("diamond_block"))
	var saved: Dictionary = world.export_edits()
	assert(saved.overworld.has("-1,30,-1"))
	await physics_frame
	await physics_frame
	var query := PhysicsRayQueryParameters3D.create(spawn+Vector3(0,8,0),spawn-Vector3(0,20,0),1)
	var collision: Dictionary = world.get_world_3d().direct_space_state.intersect_ray(query)
	print("PHYSICS collision=",collision)
	assert(not collision.is_empty(),"Chunk top faces must collide from above")
	var stream_started := Time.get_ticks_msec()
	while not world._pending.is_empty() or not world._jobs.is_empty() or not world._dirty.is_empty():
		assert(Time.get_ticks_msec()-stream_started<15000,"Streaming must finish within its bounded test timeout")
		await create_timer(0.02).timeout
	assert(world.chunks.size()>=21,"Configured radius must stream surrounding chunks")
	assert(world.chunks[Vector2i(-1,-1)].data[world._index(15,30,15)]==registry.id("diamond_block"),"Worker rebuild must preserve boundary edits")
	await physics_frame
	var edit_query := PhysicsRayQueryParameters3D.create(Vector3(-0.5,40,-0.5),Vector3(-0.5,25,-0.5),1)
	var edited_collision: Dictionary = world.get_world_3d().direct_space_state.intersect_ray(edit_query)
	assert(not edited_collision.is_empty(),"Worker-built edited block must collide")
	assert(absf(edited_collision.position.y-31.0)<0.02)
	print("STREAMING chunks=",world.chunks.size()," edit_collision_y=",edited_collision.position.y," elapsed_ms=",Time.get_ticks_msec()-stream_started)
	var target := Node3D.new()
	root.add_child(target)
	target.position = spawn
	world.follow_target = target
	world.render_distance = 3
	await create_timer(0.5).timeout
	assert(world._last_render_distance==3,"Render distance slider must update without player movement")
	world.follow_target = null
	target.queue_free()
	world.render_distance = 2
	var stronghold: Vector3 = world.locate_structure("stronghold")
	var stronghold_feet := Vector3i(stronghold)
	assert(not registry.block(world.get_block(stronghold_feet)).solid)
	assert(registry.block(world.get_block(stronghold_feet+Vector3i.DOWN)).solid)
	var frame_positions: Array[Vector3i] = []
	for template: Dictionary in world._structures.overworld.values():
		for p: Vector3i in template:
			if template[p]==registry.id("end_portal_frame"): frame_positions.append(p)
	assert(frame_positions.size()==12,"Generated stronghold needs exactly twelve End portal frames")
	for p in frame_positions: world.set_block(p,registry.id("end_portal_frame_filled"))
	assert(mechanics.activate_end_portal(frame_positions[0]),"Real mechanics must activate the generated stronghold ring")
	var active_portal_cells := 0
	for x in range(81,84):
		for z in range(-79,-76):
			if world.get_block(Vector3i(x,-3,z))==registry.id("end_portal"): active_portal_cells+=1
	assert(active_portal_cells==9)
	assert(mechanics.activate_nether_portal(Vector3i(world.locate_structure("ruined_portal"))),"Generated ruined portal must ignite")
	_validate_loot(registry)
	print("STRONGHOLD frames=",frame_positions.size()," active_cells=",active_portal_cells," locator=",stronghold)
	world.change_dimension("nether",Vector3(0,26,0))
	var nether_spawn: Vector3 = world.ensure_spawn(Vector3(0,26,0))
	print("NETHER spawn=",nether_spawn," chunks=",world.chunks.size()," elapsed_ms=",Time.get_ticks_msec()-started)
	assert(world.get_block(Vector3i(0,94,0)) == registry.id("bedrock"))
	var portal_arrival: Vector3 = mechanics.make_portal(nether_spawn)
	var arrival_cell := Vector3i(portal_arrival)
	assert(not registry.block(world.get_block(arrival_cell)).solid)
	assert(registry.block(world.get_block(arrival_cell+Vector3i.DOWN)).solid)
	_validate_loot(registry)
	world.change_dimension("end",Vector3(47,28,0))
	var end_spawn: Vector3 = world.ensure_spawn(Vector3(47,28,0))
	assert(world.get_block(Vector3i(100,-32,0)) == 0)
	assert(world.end_crystal_positions.size()==10)
	for structure in ["end_city","end_ship"]:
		var feet := Vector3i(world.locate_structure(structure))
		assert(not registry.block(world.get_block(feet)).solid,"Structure locator must have free feet")
		assert(not registry.block(world.get_block(feet+Vector3i.UP)).solid,"Structure locator must have headroom")
		assert(registry.block(world.get_block(feet+Vector3i.DOWN)).solid,"Structure locator must have a floor")
	assert(world.get_block(Vector3i(238,36,10))==registry.id("end_gateway"))
	_validate_loot(registry)
	print("END spawn=",end_spawn," crystals=",world.end_crystal_positions.size()," elapsed_ms=",Time.get_ticks_msec()-started)
	world.change_dimension("overworld",Vector3.ZERO)
	assert(world.get_block(changed)==registry.id("diamond_block"))
	var old_noise: float = world.terrain_noise.get_noise_2d(76,31)
	world.setup(registry,262027)
	assert(world._uv.size()==registry.blocks.size())
	assert(world._shapes.size()==registry.blocks.size())
	assert(world.terrain_noise.get_noise_2d(76,31)!=old_noise)
	world.setup(registry,262026)
	assert(world._uv.size()==registry.blocks.size())
	assert(world.terrain_noise.get_noise_2d(76,31)==old_noise,"Reloading a seed must reconstruct identical terrain noise")
	_validate_loot(registry)
	print("REINITIALIZATION caches=",world._uv.size()," deterministic_seed=true")
	print("WORLD_TESTS_PASS total_ms=",Time.get_ticks_msec()-started)
	mechanics.free()
	test_game.free()
	world.queue_free()
	await process_frame
	quit(0)

func _validate_loot(registry) -> void:
	var count := 0
	for template: Dictionary in world._structures[world.dimension].values():
		for p: Vector3i in template:
			if template[p]!=registry.id("chest"): continue
			var loot: Array = world.loot_for(p)
			assert(not loot.is_empty())
			for stack: Dictionary in loot:
				assert(registry.items.has(stack.id))
				assert(stack.count>0)
			count+=1
	print("STRUCTURE_LOOT dimension=",world.dimension," chests=",count)