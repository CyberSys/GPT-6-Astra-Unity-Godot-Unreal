extends SceneTree
const Registry = preload("res://game/data/registry.gd")
const World = preload("res://game/world/world.gd")
func _initialize() -> void:
	test.call_deferred()
func test() -> void:
	var registry = Registry.new()
	registry.setup()
	var world = World.new()
	root.add_child(world)
	world.setup(registry,2620926)
	var hidden_at_four := 0
	var hidden_at_five := 0
	for c in [Vector2i(1,-4),Vector2i(2,-4),Vector2i(-2,-4)]:
		var near: Dictionary = world._build_chunk(c,"overworld",{},Vector2i.ZERO,4)
		var extended: Dictionary = world._build_chunk(c,"overworld",{},Vector2i.ZERO,5)
		assert(near.data==extended.data,"Render coverage cannot change deterministic tree block data")
		hidden_at_four+=near.hidden_foliage
		hidden_at_five+=extended.hidden_foliage
		print("CANOPY_BOUNDARY chunk=",c," hidden_radius4=",near.hidden_foliage," hidden_radius5=",extended.hidden_foliage," owners=",near.foliage_dependencies)
	assert(hidden_at_four>hidden_at_five,"Extending coverage should restore canopies once their trunks are included")
	print("FOLIAGE_TEST_PASS hidden_radius4=",hidden_at_four," hidden_radius5=",hidden_at_five)
	world.queue_free()
	await process_frame
	quit()
