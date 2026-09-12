extends Node3D

var game
var stars: MultiMeshInstance3D
var rain: CPUParticles3D

func setup(owner_game: Node) -> void:
	game = owner_game
	process_mode = Node.PROCESS_MODE_PAUSABLE
	stars = MultiMeshInstance3D.new()
	var multimesh := MultiMesh.new()
	multimesh.transform_format = MultiMesh.TRANSFORM_3D
	var cube := BoxMesh.new()
	cube.size = Vector3.ONE * 0.35
	var glow := StandardMaterial3D.new()
	glow.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	glow.albedo_color = Color("d7e1f5")
	cube.material = glow
	multimesh.mesh = cube
	multimesh.instance_count = 180
	var random := RandomNumberGenerator.new()
	random.seed = 23776
	for i in multimesh.instance_count:
		var direction := Vector3(random.randf_range(-1, 1), random.randf_range(0.08, 1), random.randf_range(-1, 1)).normalized()
		multimesh.set_instance_transform(i, Transform3D(Basis.IDENTITY, direction * 220))
	stars.multimesh = multimesh
	stars.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(stars)
	rain = CPUParticles3D.new()
	rain.amount = 520
	rain.lifetime = 1.3
	rain.emission_shape = CPUParticles3D.EMISSION_SHAPE_BOX
	rain.emission_box_extents = Vector3(13, 1, 13)
	rain.direction = Vector3(0.1, -1, 0)
	rain.spread = 5
	rain.initial_velocity_min = 13
	rain.initial_velocity_max = 17
	rain.gravity = Vector3(0, -9, 0)
	var streak := BoxMesh.new()
	streak.size = Vector3(0.02, 0.6, 0.02)
	var water := StandardMaterial3D.new()
	water.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	water.albedo_color = Color("739dcb")
	streak.material = water
	rain.mesh = streak
	rain.emitting = false
	add_child(rain)

func _process(_delta: float) -> void:
	if game == null or not game.ready_to_play:
		return
	stars.position = game.player.position
	stars.visible = game.world.dimension == "overworld" and game.time_of_day > 0.53 and game.time_of_day < 0.97
	rain.position = game.player.position + Vector3.UP * 12
	var exposed: bool = game.player.position.y >= game.world.surface_height(floori(game.player.position.x), floori(game.player.position.z))
	rain.emitting = game.world.dimension == "overworld" and game.weather != "clear" and exposed
