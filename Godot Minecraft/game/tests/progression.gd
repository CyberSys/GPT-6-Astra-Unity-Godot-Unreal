extends Node
## End-to-end progression regression suite. Invoked by main -- --progression-test.
var checks := 0
var failures: Array[String] = []

func check(condition: bool, description: String) -> void:
	checks += 1
	if condition:
		print("PASS ",description)
	else:
		failures.append(description)
		push_error("FAIL "+description)

func clear_inventory(g: Node) -> void:
	for i in g.inventory.slots.size(): g.inventory.slots[i] = {}
	for i in 4: g.inventory.armor[i] = {}
	g.inventory.offhand = {}
	g.inventory.selected = 0

func equip(g: Node, key: String, count: int = 1) -> void:
	g.inventory.slots[0] = g.inventory.stack(key,count)
	g.inventory.selected = 0

func aim(g: Node, p: Vector3i) -> void:
	g.player.position = Vector3(p)+Vector3(0.5,-1.12,3.5)
	g.player.rotation = Vector3.ZERO
	g.player.camera.position.y = 1.62
	g.player.camera.rotation = Vector3.ZERO
	g.player.pitch = 0.0
	for z in range(p.z+1,p.z+5):
		g.world.set_block(Vector3i(p.x,p.y,z),0)
	g.action_cooldown = 0.0

func use_input(g: Node) -> void:
	g.action_cooldown = 0.0
	Input.action_press("use")
	g._process(0.016)
	Input.action_release("use")

func use_target(g: Node, p: Vector3i, normal: Vector3i = Vector3i.UP) -> void:
	g.hit = {"hit":true,"pos":p,"normal":normal,"id":g.world.get_block(p),"distance":3.0}
	g.action_cooldown = 0.0
	g._use()

func recipe(g: Node, output: String, ingredient: String = "") -> Dictionary:
	for value in g.registry.recipes:
		if value.output==output and (ingredient=="" or value.ingredients.has(ingredient)):
			return value
	return {}

func sum_items(array: Array, key: String) -> int:
	var total := 0
	for entry in array:
		if entry.get("id","")==key: total+=int(entry.count)
	return total

func count_mobs(g: Node, key: String) -> int:
	var total := 0
	for mob in g.entities.mobs:
		if is_instance_valid(mob) and mob.key==key: total+=1
	return total

func find_result_button(root: Node, name_string: String, count_string: String) -> Button:
	if root is Button and root.tooltip_text==name_string:
		for child in root.get_children():
			if child is Label and child.text==count_string: return root
	for child in root.get_children():
		var result := find_result_button(child,name_string,count_string)
		if result: return result
	return null

func run(g: Node) -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	await get_tree().create_timer(1.0).timeout
	g.set_process(false)
	g.player.set_physics_process(false)
	g.mechanics.set_process(false)
	g.entities.set_process(false)
	g.entities.clear_entities()
	await get_tree().process_frame
	var spawn_position: Vector3 = g.player.position
	check(g.test_mode,"progression suite cannot overwrite player save")
	# Real player input: two jump presses toggle Creative flight, mode switch clears it.
	var jump_event := InputEventKey.new()
	jump_event.physical_keycode = KEY_SPACE
	jump_event.pressed = true
	g.player.fly_tap = -10.0
	if DisplayServer.get_name()=="headless":
		print("SKIP Creative double-Space: the headless display cannot capture mouse; verify in graphical run.")
	else:
		Input.mouse_mode=Input.MOUSE_MODE_CAPTURED
		g.player._unhandled_input(jump_event)
		g.player._unhandled_input(jump_event)
		check(g.player.flying,"double Space enables Creative flight")
	if g.creative: g.toggle_mode()
	check(not g.creative and not g.player.flying,"Survival immediately removes flight")
	clear_inventory(g)
	# Natural fluid collection is tested through the same main raycast and input path as play.
	for fluid in ["water","lava"]:
		var source := Vector3i(0 if fluid=="water" else 4,62,1)
		g.world.set_block(source,g.registry.id(fluid))
		g.world.set_block(source+Vector3i.DOWN,g.registry.id("stone"))
		clear_inventory(g)
		equip(g,"bucket")
		aim(g,source)
		g._process(0.0)
		check(g.hit.get("hit",false) and g.hit.pos==source and g.hit.id==g.registry.id(fluid),fluid+" is targetable while holding empty bucket")
		use_input(g)
		check(g.world.get_block(source)==0,fluid+" bucket removes source voxel")
		check(g.inventory.count_item(fluid+"_bucket")==1 and g.inventory.count_item("bucket")==0,fluid+" collection conserves exactly one bucket")
	var water_source := Vector3i(8,62,1)
	g.world.set_block(water_source,g.registry.id("water"))
	clear_inventory(g)
	equip(g,"glass_bottle",2)
	aim(g,water_source)
	use_input(g)
	check(g.inventory.count_item("water_bottle")==1 and g.inventory.count_item("glass_bottle")==1,"water bottle filling consumes exactly one glass bottle")
	check(g.world.get_block(water_source)==g.registry.id("water"),"filling bottle preserves water source")
	# Craft and use a Survival ignition tool.
	clear_inventory(g)
	g.give_item("iron_ingot",1)
	g.give_item("flint",1)
	check(g.inventory.craft(recipe(g,"flint_and_steel")),"Survival crafts flint and steel")
	check(g.inventory.count_item("iron_ingot")==0 and g.inventory.count_item("flint")==0,"flint and steel consumes exact ingredients")
	for i in g.inventory.slots.size():
		if g.inventory.slots[i].get("id","")=="flint_and_steel": g.inventory.selected=i
	var portal_base := Vector3i(-8,61,12)
	for x in 4:
		for y in 5:
			g.world.set_block(portal_base+Vector3i(x,y,0),g.registry.id("obsidian") if x==0 or x==3 or y==0 or y==4 else 0)
	use_target(g,portal_base+Vector3i.RIGHT)
	check(g.world.get_block(portal_base+Vector3i(1,2,0))==g.registry.id("nether_portal"),"crafted flint and steel ignites complete Survival portal")
	check(g.inventory.count_item("flint_and_steel")==1,"ignition retains reusable flint and steel")
	# Eyes are crafted from mob-loot ingredients and consumed by each of twelve frame uses.
	clear_inventory(g)
	g.give_item("ender_pearl",12)
	g.give_item("blaze_powder",12)
	var eye_recipe := recipe(g,"eye_of_ender")
	for i in 12: check(g.inventory.craft(eye_recipe),"craft Eye of Ender "+str(i+1))
	check(g.inventory.count_item("ender_pearl")==0 and g.inventory.count_item("blaze_powder")==0 and g.inventory.count_item("eye_of_ender")==12,"twelve eyes consume twelve pearls and powder")
	for i in g.inventory.slots.size():
		if g.inventory.slots[i].get("id","")=="eye_of_ender": g.inventory.selected=i
	var center := Vector3i(18,62,18)
	var frames: Array[Vector3i] = []
	for offset in range(-1,2):
		for edge in [Vector3i(offset,0,-2),Vector3i(offset,0,2),Vector3i(-2,0,offset),Vector3i(2,0,offset)]:
			frames.append(center+edge)
	for p in frames: g.world.set_block(p,g.registry.id("end_portal_frame"))
	for x in range(-1,2):
		for z in range(-1,2): g.world.set_block(center+Vector3i(x,0,z),0)
	for i in frames.size():
		use_target(g,frames[i])
		check(g.world.get_block(frames[i])==g.registry.id("end_portal_frame_filled") and g.inventory.count_item("eye_of_ender")==11-i,"frame "+str(i+1)+" inserts and consumes one eye")
	var portal_cells := 0
	for x in range(-1,2):
		for z in range(-1,2):
			if g.world.get_block(center+Vector3i(x,0,z))==g.registry.id("end_portal"): portal_cells+=1
	check(portal_cells==9,"twelfth Survival eye opens all nine portal cells")
	# End Crystal and Wither construction connect craftable/loot items to actual entities.
	clear_inventory(g)
	equip(g,"end_crystal",2)
	var crystal_base := Vector3i(12,62,6)
	g.world.set_block(crystal_base,g.registry.id("obsidian"))
	g.world.set_block(crystal_base+Vector3i.UP,0)
	use_target(g,crystal_base)
	check(count_mobs(g,"end_crystal")==1 and g.inventory.count_item("end_crystal")==1,"End Crystal placement spawns entity and consumes one item")
	g.world.set_block(crystal_base+Vector3i.RIGHT*3,g.registry.id("stone"))
	use_target(g,crystal_base+Vector3i.RIGHT*3)
	check(count_mobs(g,"end_crystal")==1 and g.inventory.count_item("end_crystal")==1,"invalid crystal base does not consume item")
	g.entities.clear_entities()
	await get_tree().process_frame
	clear_inventory(g)
	equip(g,"wither_skeleton_skull",3)
	var soul_left := Vector3i(28,62,8)
	for i in 3:
		g.world.set_block(soul_left+Vector3i.RIGHT*i,g.registry.id("soul_sand"))
		g.world.set_block(soul_left+Vector3i.RIGHT*i+Vector3i.UP,0)
	g.world.set_block(soul_left+Vector3i.RIGHT+Vector3i.DOWN,g.registry.id("soul_sand"))
	for i in 3: use_target(g,soul_left+Vector3i.RIGHT*i)
	check(count_mobs(g,"wither")==1,"placing three skulls on soul-sand T summons one Wither")
	check(g.inventory.count_item("wither_skeleton_skull")==0,"Wither construction consumes three placed skull items")
	var remaining_structure := 0
	for i in 3:
		remaining_structure+=int(g.world.get_block(soul_left+Vector3i.RIGHT*i)!=0)
		remaining_structure+=int(g.world.get_block(soul_left+Vector3i.RIGHT*i+Vector3i.UP)!=0)
	remaining_structure+=int(g.world.get_block(soul_left+Vector3i.RIGHT+Vector3i.DOWN)!=0)
	check(remaining_structure==0,"Wither construction consumes all seven structure blocks")
	g.entities.clear_entities()
	await get_tree().process_frame
	# A full inventory must never turn partial insertion into duplication or ingredient loss.
	clear_inventory(g)
	for i in 36: g.inventory.slots[i]=g.inventory.stack("stone",64)
	g.inventory.slots[0]=g.inventory.stack("oak_planks",63)
	var before: Array = g.inventory.slots.duplicate(true)
	check(not g.give_item("oak_planks",4),"full inventory rejects partial multi-item gift")
	check(g.inventory.slots==before,"failed give rolls back partial insertion")
	g.inventory.slots[1]=g.inventory.stack("oak_log",2)
	before=g.inventory.slots.duplicate(true)
	check(not g.inventory.craft(recipe(g,"oak_planks","oak_log")),"full inventory rejects recipe with insufficient output space")
	check(g.inventory.slots==before,"failed recipe restores both ingredients and partial output")
	g.ui.craft_cells[0]=g.inventory.stack("oak_log",1)
	g.ui.open_inventory("crafting_table")
	await get_tree().process_frame
	var result_button := find_result_button(g.ui.modal,"Oak Planks","4")
	check(result_button!=null,"actual crafting result slot is present")
	if result_button:
		var click := InputEventMouseButton.new()
		click.button_index=MOUSE_BUTTON_LEFT
		click.pressed=true
		result_button.gui_input.emit(click)
		check(g.inventory.slots==before and g.ui.craft_cells[0].get("count",0)==1,"full-inventory result click neither duplicates output nor consumes grid input")
	g.ui.close()
	g.entities.clear_entities()
	await get_tree().process_frame
	# Real mechanics transfer calls conserve every item and equipment metadata.
	g.mechanics.tracked.clear()
	var copper := Vector3i(-20,62,-20)
	var ordinary := copper+Vector3i.RIGHT*3
	for pair in [[copper,"copper_chest"],[ordinary,"chest"]]:
		g.world.set_block(pair[0],g.registry.id(pair[1]))
		g.mechanics.track(pair[0],g.registry.id(pair[1]))
	var copper_items: Array=g.mechanics.container(copper)
	var chest_items: Array=g.mechanics.container(ordinary)
	for i in 27: copper_items[i]={}; chest_items[i]={}
	copper_items[0]=g.inventory.stack("diamond",3)
	check(g.mechanics.sort_copper_chest(Vector3(copper)),"copper sorting moves an item to a nearby ordinary chest")
	check(sum_items(copper_items,"diamond")==2 and sum_items(chest_items,"diamond")==1,"copper sorting conserves all three diamonds")
	var hopper := Vector3i(-27,62,-20)
	for pair in [[hopper,"hopper"],[hopper+Vector3i.UP,"chest"],[hopper+Vector3i.DOWN,"barrel"]]:
		g.world.set_block(pair[0],g.registry.id(pair[1]))
		g.mechanics.track(pair[0],g.registry.id(pair[1]))
	var above: Array=g.mechanics.container(hopper+Vector3i.UP)
	var middle: Array=g.mechanics.container(hopper)
	var below: Array=g.mechanics.container(hopper+Vector3i.DOWN)
	for i in 27: above[i]={}; middle[i]={}; below[i]={}
	above[0]={"id":"iron_pickaxe","count":1,"durability":23,"enchants":{"efficiency":2}}
	g.mechanics._tick_hoppers()
	check(above[0].is_empty() and middle[0].is_empty() and below[0].get("id","")=="iron_pickaxe","hopper pulls from above and pushes into lower container")
	check(below[0].get("durability",0)==23 and below[0].get("enchants",{}).get("efficiency",0)==2,"hopper transfer preserves tool metadata")
	# Main melee targeting must respect the first terrain hit even before chunk remesh.
	var wall := Vector3i(40,63,5)
	g.world.set_block(wall,g.registry.id("stone"))
	aim(g,wall)
	var zombie: Node3D=g.entities.spawn_mob("zombie",Vector3(40.5,62,3.7))
	clear_inventory(g)
	equip(g,"diamond_sword")
	var zombie_health: float=zombie.health
	Input.action_press("attack")
	g._process(0.016)
	Input.action_release("attack")
	check(zombie.health==zombie_health,"solid terrain occludes Survival melee")
	g.entities.clear_entities()
	await get_tree().process_frame
	# Death, offhand/armor, recovery and respawn preserve finite equipment.
	clear_inventory(g)
	g.inventory.slots[0]={"id":"diamond_pickaxe","count":1,"durability":17,"enchants":{"fortune":3}}
	g.inventory.armor[0]={"id":"iron_helmet","count":1,"durability":8}
	g.inventory.offhand={"id":"shield","count":1,"durability":11}
	g.player.health=0
	g.player.bed_spawn=spawn_position
	g.player.bed_dimension="overworld"
	g.player_died()
	await get_tree().process_frame
	check(g.ui.page=="death","Survival death opens respawn UI")
	check(g.inventory.count_item("diamond_pickaxe")==0 and g.inventory.armor[0].is_empty() and g.inventory.offhand.is_empty(),"death removes backpack, armor and offhand items")
	var tool_drop := {}
	var shield_drop := {}
	for drop in g.entities.drops:
		if drop.key=="diamond_pickaxe": tool_drop=drop
		if drop.key=="shield": shield_drop=drop
	check(not tool_drop.is_empty() and tool_drop.get("metadata",{}).get("durability",0)==17 and tool_drop.get("metadata",{}).get("enchants",{}).get("fortune",0)==3,"death drop retains exact tool wear and enchantment")
	check(not shield_drop.is_empty() and shield_drop.get("metadata",{}).get("durability",0)==11,"death drop retains offhand shield wear")
	g.ui.close()
	g.respawn()
	check(g.player.health==20 and g.player.hunger==20 and g.player.oxygen==20 and g.player.position.distance_to(spawn_position)<3,"respawn restores vitals at stored spawn")
	for drop in g.entities.drops:
		drop.node.position=g.player.position+Vector3(0,0.7,0)
		drop.age=1.0
		drop.velocity=Vector3.ZERO
	g.entities._tick_drops(0.0)
	var recovered := {}
	for entry in g.inventory.slots:
		if entry.get("id","")=="diamond_pickaxe": recovered=entry
	check(recovered.get("durability",0)==17 and recovered.get("enchants",{}).get("fortune",0)==3,"post-respawn pickup conserves exact equipment metadata")
	await get_tree().process_frame
	await get_tree().process_frame
	for voice in g.audio.get_children():
		if voice is AudioStreamPlayer:
			voice.stop()
			voice.stream=null
	g.audio.clips.clear()
	await get_tree().process_frame
	await get_tree().process_frame

	print("ASTRA_PROGRESSION_RESULT checks=%d failures=%d" % [checks,failures.size()])
	if not failures.is_empty(): print("Failures: ",failures)
	get_tree().quit(0 if failures.is_empty() else 1)
