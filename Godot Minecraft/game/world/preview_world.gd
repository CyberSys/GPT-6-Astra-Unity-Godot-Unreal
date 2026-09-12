extends SceneTree
## Reproducible render inspection: --script game/world/preview_world.gd -- overworld|nether|end
const Registry = preload("res://game/data/registry.gd")
const World = preload("res://game/world/world.gd")

func _initialize() -> void:
	preview.call_deferred()

func preview() -> void:
	root.size = Vector2i(1280,720)
	var args := OS.get_cmdline_user_args()
	var dimension_name := args[0] if not args.is_empty() else "overworld"
	var registry = Registry.new()
	registry.setup()
	var stage := Node3D.new()
	root.add_child(stage)
	var world = World.new()
	stage.add_child(world)
	world.setup(registry,262026)
	world.render_distance = 4
	var environment := Environment.new()
	environment.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_material := ProceduralSkyMaterial.new()
	sky_material.sky_top_color = Color("477bb8")
	sky_material.sky_horizon_color = Color("bed8e6")
	sky_material.ground_horizon_color = Color("bed8e6")
	sky_material.ground_bottom_color = Color("768369")
	sky.sky_material = sky_material
	environment.sky = sky
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color("cbdcf0")
	environment.ambient_light_energy = 0.70
	environment.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	environment.fog_enabled = true
	environment.fog_light_color = Color("b5d4e8")
	environment.fog_density = 0.004
	var we := WorldEnvironment.new()
	we.environment = environment
	stage.add_child(we)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-52,-28,0)
	sun.light_energy = 1.5
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 100
	stage.add_child(sun)
	var camera := Camera3D.new()
	camera.fov = 75
	camera.far = 180
	stage.add_child(camera)
	camera.current = true
	if dimension_name=="nether":
		world.change_dimension("nether",Vector3(0,26,0))
		world.ensure_spawn(Vector3(0,26,0))
		camera.position = Vector3(4,34,10)
		camera.look_at(Vector3(30,29,-35))
		environment.background_mode = Environment.BG_COLOR
		environment.background_color = Color("240e1b")
		environment.ambient_light_color = Color("d8907d")
		environment.ambient_light_energy = 0.8
		environment.fog_light_color = Color("753b41")
		environment.fog_density = 0.012
		sun.light_energy = 0.45
	elif dimension_name=="end":
		world.change_dimension("end",Vector3(47,28,0))
		world.ensure_spawn(Vector3(47,28,0))
		camera.position = Vector3(48,39,18)
		camera.look_at(Vector3(0,31,0))
		environment.background_mode = Environment.BG_COLOR
		environment.background_color = Color("0c0917")
		environment.ambient_light_color = Color("b4accd")
		environment.ambient_light_energy = 0.9
		environment.fog_light_color = Color("191020")
		environment.fog_density = 0.003
		sun.light_energy = 0.5
	else:
		world.ensure_spawn(Vector3(0,0,8))
		camera.position = Vector3(-7,28,9)
		camera.look_at(Vector3(16,22,-25))
	world.follow_target = camera
	var begin := Time.get_ticks_msec()
	while Time.get_ticks_msec()-begin<20000:
		await create_timer(0.1).timeout
		if world.chunks.size()>40 and world._jobs.is_empty() and world._pending.is_empty(): break
	await RenderingServer.frame_post_draw
	await RenderingServer.frame_post_draw
	var path := "res://.astra-run/world_%s.png" % dimension_name
	root.get_texture().get_image().save_png(path)
	print("WORLD_PREVIEW_SAVED ",path," chunks=",world.chunks.size())
	world.queue_free()
	await process_frame
	quit()
