extends Node

func shot(name: String) -> void:
	await RenderingServer.frame_post_draw
	var image := get_viewport().get_texture().get_image()
	var path := "res://.astra-run/" + name + ".png"
	print("VISUAL_FRAME ", name, " fps=", Engine.get_frames_per_second(), " nodes=", Performance.get_monitor(Performance.OBJECT_NODE_COUNT))
	image.save_png(path)
	print("CAPTURE ", path)

func run(g: Node) -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	await get_tree().create_timer(6).timeout
	g.player.set_physics_process(false)
	g.player.rotation.y = -0.25
	g.player.pitch = -0.10
	g.player.camera.rotation.x = -0.10
	g.player._update_hand(false)
	await shot("01_overworld")
	g.ui.open_inventory()
	await get_tree().create_timer(0.8).timeout
	await shot("02_creative_inventory")
	g.ui.close()
	g.toggle_mode()
	g.give_item("oak_log", 8)
	g.give_item("cobblestone", 30)
	g.give_item("iron_ingot", 12)
	g.ui.open_inventory("crafting_table")
	await get_tree().create_timer(0.5).timeout
	await shot("03_survival_crafting")
	g.ui.close()
	g.toggle_mode()
	g.travel_dimension("nether")
	g.player.position = g.world.ensure_spawn(Vector3(12, 0, 14))
	g.player.rotation.y = 0.5
	g.player.camera.rotation.x = -0.05
	await get_tree().create_timer(6).timeout
	await shot("04_nether")
	g.travel_dimension("end")
	g.player.position = g.world.ensure_spawn(Vector3(0, 0, 43))
	g.player.position.y += 7
	g.player.rotation.y = 0
	g.player.camera.rotation.x = 0.08
	await get_tree().create_timer(7).timeout
	await shot("05_end")
	print("ASTRA_VISUAL_CAPTURE_PASS")
	get_tree().quit()
