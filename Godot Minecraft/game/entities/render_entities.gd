extends SceneTree
const Registry = preload("res://game/data/registry.gd")
const Model = preload("res://game/entities/mob_model.gd")

func _initialize() -> void: call_deferred("run")

func run() -> void:
	DisplayServer.window_set_size(Vector2i(1600, 1120))
	root.size = Vector2i(1600, 1120)
	root.content_scale_size = Vector2i(1600, 1120)
	var registry = Registry.new()
	registry.setup()
	var keys: Array = ["pig", "cow", "sheep", "chicken", "villager", "zombie", "skeleton", "creeper", "enderman", "iron_golem", "spider", "blaze", "ghast", "shulker", "wither", "ender_dragon"]
	var background := ColorRect.new()
	background.color = Color("#121b24")
	background.size = Vector2(1600,1120)
	root.add_child(background)
	for index in range(keys.size()):
		var key: String = keys[index]
		var container := SubViewportContainer.new()
		container.position = Vector2(index % 4 * 400, index / 4 * 280)
		container.size = Vector2(396,276)
		root.add_child(container)
		var view := SubViewport.new()
		view.size = Vector2i(396,276)
		view.own_world_3d = true
		view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
		view.msaa_3d = Viewport.MSAA_2X
		container.add_child(view)
		var world := Node3D.new()
		view.add_child(world)
		var env := WorldEnvironment.new()
		var environment := Environment.new()
		environment.background_mode = Environment.BG_COLOR
		environment.background_color = Color("#283b45")
		environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
		environment.ambient_light_color = Color("#e2e7df")
		environment.ambient_light_energy = 0.65
		environment.tonemap_mode = Environment.TONE_MAPPER_FILMIC
		env.environment = environment
		world.add_child(env)
		var sun := DirectionalLight3D.new()
		sun.rotation_degrees = Vector3(-48,-32,0)
		sun.light_energy = 1.6
		world.add_child(sun)
		var rig: Node3D = Model.build(key, registry.mob_defs[key])
		world.add_child(rig)
		Model.animate(rig, 1.0, 0.3, 0.2, 0)
		var camera := Camera3D.new()
		camera.projection = Camera3D.PROJECTION_ORTHOGONAL
		var target := Vector3(0, 1.0, 0)
		camera.size = 2.65
		if key in ["enderman", "iron_golem"]: camera.size = 3.6; target.y = 1.4
		if key == "spider": camera.size = 3.0; target.y = 0.5
		if key == "ghast": camera.size = 6.0; target.y = -0.2
		if key == "wither": camera.size = 3.5; target.y = 0.5
		if key == "ender_dragon": camera.size = 23; target.y = 0.6
		world.add_child(camera)
		camera.position = target + Vector3(3.5,2.1,-5.7) * (5.0 if key == "ender_dragon" else 1.0)
		camera.look_at(target)
		var label := Label.new()
		label.text = key.capitalize()
		label.position = container.position + Vector2(14,244)
		label.add_theme_font_size_override("font_size",18)
		label.add_theme_color_override("font_color",Color("#edf0dc"))
		root.add_child(label)
	for frame in range(12): await process_frame
	await RenderingServer.frame_post_draw
	var image: Image = root.get_texture().get_image()
	DirAccess.make_dir_recursive_absolute("res://.astra-run")
	image.save_png("res://.astra-run/entity_visual_sheet.png")
	print("ENTITY_VISUAL_SHEET: .astra-run/entity_visual_sheet.png")
	quit(0)
