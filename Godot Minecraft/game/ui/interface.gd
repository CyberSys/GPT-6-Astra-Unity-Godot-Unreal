extends CanvasLayer

var game
var root: Control
var modal: PanelContainer
var content: VBoxContainer
var toast_label: Label
var debug_label: Label
var hud: Control
var toast_time := 0.0
var debug_visible := false
var page := ""
var station := "hand"
var station_pos := Vector3i.ZERO
var category := "All"
var search_text := ""
var catalog_grid: GridContainer
var craft_cells: Array = [{}, {}, {}, {}, {}, {}, {}, {}, {}]
var cursor_stack: Dictionary = {}
var cursor_icon: TextureRect
var cursor_count: Label
var creative_tabs := ["All", "Building", "Natural", "Colored", "Functional", "Redstone", "Tools", "Combat", "Food", "Ingredients", "Mobs"]
var recipe_filter := ""

func setup(owner_game: Node) -> void:
	game = owner_game
	process_mode = Node.PROCESS_MODE_ALWAYS
	layer = 10
	root = Control.new()
	root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.theme = _theme()
	add_child(root)
	hud = Control.new()
	hud.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	hud.mouse_filter = Control.MOUSE_FILTER_IGNORE
	hud.draw.connect(_draw_hud)
	root.add_child(hud)
	toast_label = Label.new()
	toast_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	toast_label.set_anchors_and_offsets_preset(Control.PRESET_CENTER_TOP)
	toast_label.position = Vector2(-500, 76)
	toast_label.size = Vector2(1000, 35)
	toast_label.add_theme_font_size_override("font_size", 18)
	toast_label.add_theme_color_override("font_shadow_color", Color(0, 0, 0, 0.9))
	toast_label.add_theme_constant_override("shadow_offset_x", 2)
	toast_label.add_theme_constant_override("shadow_offset_y", 2)
	root.add_child(toast_label)
	debug_label = Label.new()
	debug_label.position = Vector2(18, 52)
	debug_label.add_theme_font_size_override("font_size", 15)
	debug_label.add_theme_color_override("font_shadow_color", Color.BLACK)
	debug_label.add_theme_constant_override("shadow_offset_x", 2)
	debug_label.add_theme_constant_override("shadow_offset_y", 2)
	root.add_child(debug_label)
	cursor_icon = TextureRect.new()
	cursor_icon.custom_minimum_size = Vector2(40, 40)
	cursor_icon.size = Vector2(40, 40)
	cursor_icon.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	cursor_icon.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(cursor_icon)
	cursor_count = Label.new()
	cursor_count.position = Vector2(23, 22)
	cursor_count.mouse_filter = Control.MOUSE_FILTER_IGNORE
	cursor_icon.add_child(cursor_count)

func _theme() -> Theme:
	var theme := Theme.new()
	theme.default_font_size = 16
	for state in ["normal", "hover", "pressed", "disabled", "focus"]:
		var color := Color("394148")
		if state == "hover":
			color = Color("546258")
		elif state == "pressed":
			color = Color("70845b")
		elif state == "disabled":
			color = Color("252b2f")
		var box := _box(color, Color("84917a") if state in ["hover", "focus"] else Color("171c20"), 2)
		theme.set_stylebox(state, "Button", box)
	theme.set_stylebox("panel", "PanelContainer", _box(Color("20292bef"), Color("6d7c66"), 3))
	theme.set_stylebox("normal", "LineEdit", _box(Color("12191c"), Color("63735a"), 2))
	theme.set_stylebox("focus", "LineEdit", _box(Color("172125"), Color("aac980"), 2))
	theme.set_stylebox("panel", "TooltipPanel", _box(Color("11121a"), Color("8d74b1"), 2))
	theme.set_color("font_color", "Label", Color("e9ecde"))
	theme.set_color("font_color", "Button", Color("f3f0dc"))
	theme.set_color("font_color", "LineEdit", Color("f3f0dc"))
	theme.set_color("font_color", "TooltipLabel", Color("f8efda"))
	theme.set_constant("separation", "VBoxContainer", 8)
	theme.set_constant("separation", "HBoxContainer", 8)
	return theme

func _box(color: Color, border: Color, width: int) -> StyleBoxFlat:
	var box := StyleBoxFlat.new()
	box.bg_color = color
	box.border_color = border
	box.set_border_width_all(width)
	box.content_margin_left = 10
	box.content_margin_right = 10
	box.content_margin_top = 7
	box.content_margin_bottom = 7
	box.shadow_color = Color(0, 0, 0, 0.35)
	box.shadow_size = 4
	return box

func _process(delta: float) -> void:
	if game == null or game.player == null:
		return
	toast_time = maxf(0, toast_time - delta)
	toast_label.visible = toast_time > 0 and page.is_empty()
	debug_label.visible = debug_visible
	if debug_visible:
		var p: Vector3 = game.player.position
		debug_label.text = "ASTRA / GODOT %s · Forward+\n%d FPS · %d chunks · %d entities\nXYZ  %.1f / %.1f / %.1f\nChunk %d / %d  ·  Seed %d\n%s / %s\n%s · %s" % [Engine.get_version_info().string, Engine.get_frames_per_second(), game.world.chunks.size(), game.entities.get_child_count(), p.x, p.y, p.z, floori(p.x / 16), floori(p.z / 16), game.seed_value, game.world.dimension, game.world.biome_at(floori(p.x), floori(p.z)), "CREATIVE" if game.creative else "SURVIVAL", "Flying" if game.player.flying else "Ground movement"]
	cursor_icon.visible = not cursor_stack.is_empty() and not page.is_empty()
	if cursor_icon.visible:
		cursor_icon.texture = game.registry.icon(cursor_stack.id)
		cursor_icon.position = root.get_local_mouse_position() + Vector2(8, 8)
		cursor_count.text = str(cursor_stack.count) if cursor_stack.count > 1 else ""
		root.move_child(cursor_icon, -1)
	hud.queue_redraw()

func notify(message: String) -> void:
	toast_label.text = message
	toast_time = 4.5

func is_open() -> bool:
	return not page.is_empty()

func close() -> void:
	if not cursor_stack.is_empty():
		var remainder: int = game.inventory.add(str(cursor_stack.id), int(cursor_stack.count), cursor_stack)
		if remainder > 0:
			game.entities.spawn_drop(str(cursor_stack.id), remainder, game.player.position + Vector3.UP, cursor_stack)
		cursor_stack = {}
	for i in craft_cells.size():
		if not craft_cells[i].is_empty():
			var remaining: int = game.inventory.add(craft_cells[i].id, craft_cells[i].count, craft_cells[i])
			if remaining > 0:
				game.entities.spawn_drop(craft_cells[i].id, remaining, game.player.position + Vector3.UP, craft_cells[i])
			craft_cells[i] = {}
	page = ""
	if is_instance_valid(modal):
		modal.queue_free()
	get_tree().paused = false
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	game.player.last_held = "__refresh__"

func _window(title: String, width: float = 1010, height: float = 620) -> void:
	if is_instance_valid(modal):
		modal.queue_free()
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	get_tree().paused = true
	modal = PanelContainer.new()
	modal.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	modal.position = Vector2(-width / 2, -height / 2)
	modal.size = Vector2(width, height)
	root.add_child(modal)
	content = VBoxContainer.new()
	content.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	modal.add_child(content)
	var header := HBoxContainer.new()
	content.add_child(header)
	var title_label := _label(title, 25)
	title_label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	header.add_child(title_label)
	_button(header, "×", close, Vector2(40, 36))

func _label(text: String, font_size: int = 16) -> Label:
	var label := Label.new()
	label.text = text
	label.add_theme_font_size_override("font_size", font_size)
	return label

func _button(parent: Node, text: String, action: Callable, minimum: Vector2 = Vector2(0, 34)) -> Button:
	var button := Button.new()
	button.text = text
	button.custom_minimum_size = minimum
	button.pressed.connect(func():
		game.sound("click")
		action.call())
	parent.add_child(button)
	return button

func _slot(parent: Node, entry: Dictionary, action: Callable, number: String = "") -> Button:
	var button := Button.new()
	button.custom_minimum_size = Vector2(47, 47)
	button.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	button.icon_alignment = HORIZONTAL_ALIGNMENT_CENTER
	button.expand_icon = true
	button.add_theme_constant_override("icon_max_width", 34)
	button.add_theme_stylebox_override("normal", _box(Color("182024"), Color("596356"), 2))
	if not entry.is_empty():
		button.icon = game.registry.icon(str(entry.id))
		button.tooltip_text = str(entry.get("custom_name", game.registry.item(entry.id).get("name", entry.id)))
		if entry.has("durability"):
			button.tooltip_text += "\nDurability: %d" % int(entry.durability)
		if entry.has("enchants"):
			button.tooltip_text += "\n" + str(entry.enchants)
		var count := _label(str(entry.count) if entry.count > 1 else number, 13)
		count.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_RIGHT)
		count.position = Vector2(-19, -20)
		count.mouse_filter = Control.MOUSE_FILTER_IGNORE
		button.add_child(count)
	elif not number.is_empty():
		button.text = number
	button.gui_input.connect(func(event: InputEvent):
		if event is InputEventMouseButton and event.pressed and event.button_index in [MOUSE_BUTTON_LEFT, MOUSE_BUTTON_RIGHT]:
			action.call(event.button_index == MOUSE_BUTTON_RIGHT, event.shift_pressed)
			button.accept_event())
	parent.add_child(button)
	return button

func open_inventory(at_station: String = "hand", p: Vector3i = Vector3i.ZERO) -> void:
	page = "inventory"
	station = at_station
	station_pos = p
	_refresh_inventory()

func _refresh_inventory() -> void:
	if page != "inventory":
		return
	if game.creative and station == "hand":
		_creative_inventory()
	else:
		_survival_inventory()

func _creative_inventory() -> void:
	_window("CREATIVE  /  THE BLOCK ATELIER")
	var info := _label("Every implemented block, item and creature · click to equip in selected hotbar slot", 14)
	info.modulate = Color("b4c5a2")
	content.add_child(info)
	var tabs := HBoxContainer.new()
	content.add_child(tabs)
	for tab in creative_tabs:
		var b := _button(tabs, tab, func():
			category = tab
			_update_catalog(), Vector2(0, 29))
		b.add_theme_font_size_override("font_size", 13)
	var search := LineEdit.new()
	search.placeholder_text = "Search blocks, tools, food or spawn eggs…"
	search.text = search_text
	search.custom_minimum_size.y = 35
	search.text_changed.connect(func(value: String):
		search_text = value
		_update_catalog())
	content.add_child(search)
	var scroll := ScrollContainer.new()
	scroll.custom_minimum_size = Vector2(960, 330)
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	content.add_child(scroll)
	catalog_grid = GridContainer.new()
	catalog_grid.columns = 17
	catalog_grid.add_theme_constant_override("h_separation", 8)
	catalog_grid.add_theme_constant_override("v_separation", 8)
	scroll.add_child(catalog_grid)
	_update_catalog()
	content.add_child(_label("HOTBAR  ·  1–9 select a destination slot", 13))
	_inventory_hotbar(content)
	var actions := HBoxContainer.new()
	content.add_child(actions)
	_button(actions, "Clear slot", func():
		game.inventory.slots[game.inventory.selected] = {}
		_refresh_inventory())
	_button(actions, "Survival backpack", func():
		station = "backpack"
		_refresh_inventory())
	_button(actions, "World controls", open_debug)
	_button(actions, "Done  [E]", close)

func _update_catalog() -> void:
	if not is_instance_valid(catalog_grid):
		return
	for child in catalog_grid.get_children():
		child.queue_free()
	for item_key in game.registry.items:
		var item: Dictionary = game.registry.item(item_key)
		var name: String = item.get("name", item_key)
		var cat: String = str(item.get("category", "Building"))
		if not search_text.is_empty() and not (name + " " + item_key).to_lower().contains(search_text.to_lower()):
			continue
		if category != "All":
			var fits := cat.to_lower().contains(category.to_lower())
			if category == "Mobs":
				fits = not str(item.get("spawn_mob", "")).is_empty() or item_key.ends_with("_spawn_egg")
			if category == "Tools":
				fits = fits or not str(item.get("tool", "")).is_empty() or cat.to_lower().contains("utilit")
			if category == "Combat":
				fits = fits or item.has("armor_slot") or item_key.contains("sword") or item_key.contains("spear")
			if not fits:
				continue
		_slot(catalog_grid, {"id": item_key, "count": 1}, func(right: bool, _shift: bool):
			var amount: int = 1 if right else int(item.get("stack", 64))
			game.inventory.slots[game.inventory.selected] = game.inventory.stack(item_key, amount)
			game.player.last_held = "__refresh__"
			game.sound("pickup")
			notify("%s → slot %d" % [name, game.inventory.selected + 1])
			_refresh_inventory())

func _inventory_hotbar(parent: Node) -> void:
	var row := HBoxContainer.new()
	parent.add_child(row)
	for i in 9:
		var b := _slot(row, game.inventory.slots[i], func(right: bool, shift: bool):
			if game.creative and station == "hand":
				game.inventory.selected = i
			else:
				_slot_click(game.inventory.slots, i, right, shift)
			_refresh_inventory(), str(i + 1))
		if i == game.inventory.selected:
			b.add_theme_stylebox_override("normal", _box(Color("46553a"), Color("c5dda0"), 3))

func _survival_inventory() -> void:
	_window("%s  /  INVENTORY" % ("SURVIVAL" if station in ["hand", "backpack"] else station.replace("_", " ").to_upper()), 1000, 610)
	var layout := HBoxContainer.new()
	layout.size_flags_vertical = Control.SIZE_EXPAND_FILL
	content.add_child(layout)
	var left := VBoxContainer.new()
	left.custom_minimum_size.x = 520
	layout.add_child(left)
	if station == "container":
		left.add_child(_label("STORAGE", 13))
		var store_grid := GridContainer.new()
		store_grid.columns = 9
		left.add_child(store_grid)
		var storage: Array = game.mechanics.container(station_pos)
		for i in storage.size():
			_slot(store_grid, storage[i], func(right: bool, shift: bool):
				_slot_click(storage, i, right, shift)
				_refresh_inventory())
	elif station in ["furnace", "blast_furnace", "smoker"]:
		left.add_child(_label("SMELTING  ·  one item every 8 seconds", 14))
		var f: Dictionary = game.mechanics.furnace(station_pos)
		var furnace_row := HBoxContainer.new()
		left.add_child(furnace_row)
		for k in ["input", "fuel", "output"]:
			var column := VBoxContainer.new()
			furnace_row.add_child(column)
			column.add_child(_label(k.to_upper(), 13))
			_slot(column, f[k], func(right: bool, _shift: bool):
				var one: Array = [f[k]]
				if k != "output" or cursor_stack.is_empty():
					_slot_click(one, 0, right, false)
					f[k] = one[0]
				_refresh_inventory())
		left.add_child(_label("Burn %.0fs · Progress %.0f%%\nClose inventory to let the furnace work." % [f.burn, float(f.progress) / 8 * 100], 14))
	elif station == "enchanting_table":
		left.add_child(_label("Enchant your selected tool · 3 lapis + 3 levels", 14))
		for enchant in ["sharpness", "efficiency", "unbreaking", "fortune"]:
			_button(left, enchant.capitalize(), func():
				game.enchant_item(enchant)
				_refresh_inventory())
	elif station == "anvil":
		left.add_child(_label("Repair selected equipment · 2 iron ingots + 1 level", 14))
		_button(left, "Repair held item", func():
			game.repair_item()
			_refresh_inventory())
		var rename := LineEdit.new()
		rename.placeholder_text = "New item / name tag name"
		left.add_child(rename)
		_button(left, "Rename selected item · 1 level", func():
			game.rename_item(rename.text)
			_refresh_inventory())
	elif station == "brewing_stand":
		left.add_child(_label("Brew · water bottle + nether wart + blaze powder\nEach recipe consumes its effect ingredient too.", 14))
		for effect in ["healing", "regeneration", "speed", "strength", "fire_resistance", "night_vision"]:
			_button(left, "Brew " + effect.replace("_", " "), func():
				game.brew(effect)
				_refresh_inventory())
	else:
		var craft_row := HBoxContainer.new()
		left.add_child(craft_row)
		var dim := 3 if station in ["crafting_table", "smithing_table", "stonecutter"] else 2
		var craft_column := VBoxContainer.new()
		craft_row.add_child(craft_column)
		craft_column.add_child(_label("CRAFTING  %d×%d" % [dim, dim], 13))
		var craft_grid := GridContainer.new()
		craft_grid.columns = dim
		craft_column.add_child(craft_grid)
		for i in dim * dim:
			_slot(craft_grid, craft_cells[i], func(right: bool, shift: bool):
				_slot_click(craft_cells, i, right, shift)
				_refresh_inventory())
		craft_row.add_child(_label("   →   ", 24))
		var result := _matching_recipe(dim)
		_slot(craft_row, {} if result.is_empty() else {"id": result.output, "count": result.get("count", 1)}, func(_right: bool, _shift: bool):
			if not result.is_empty():
				if game.give_item(result.output, int(result.get("count", 1))):
					for i in dim * dim:
						if not craft_cells[i].is_empty():
							craft_cells[i].count -= 1
							if craft_cells[i].count <= 0:
								craft_cells[i] = {}
					game.sound("pickup")
				_refresh_inventory())
	left.add_child(_label("BACKPACK  ·  right click splits · shift click transfers", 13))
	var backpack := GridContainer.new()
	backpack.columns = 9
	left.add_child(backpack)
	for i in range(9, 36):
		_slot(backpack, game.inventory.slots[i], func(right: bool, shift: bool):
			_slot_click(game.inventory.slots, i, right, shift)
			_refresh_inventory())
	_inventory_hotbar(left)
	var equipment := HBoxContainer.new()
	left.add_child(equipment)
	for i in 4:
		var labels := ["Head", "Body", "Legs", "Feet"]
		var b := _slot(equipment, game.inventory.armor[i], func(right: bool, shift: bool):
			if cursor_stack.is_empty() or int(game.registry.item(cursor_stack.id).get("armor_slot", -1)) == i or (i == 1 and cursor_stack.id == "elytra"):
				_slot_click(game.inventory.armor, i, right, shift)
			_refresh_inventory(), labels[i])
		b.tooltip_text = "Armor · " + labels[i]
	_slot(equipment, game.inventory.offhand, func(right: bool, _shift: bool):
		var one: Array = [game.inventory.offhand]
		_slot_click(one, 0, right, false)
		game.inventory.offhand = one[0]
		_refresh_inventory(), "Off")
	var recipe_side := VBoxContainer.new()
	recipe_side.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	layout.add_child(recipe_side)
	recipe_side.add_child(_label("RECIPE BOOK", 17))
	var search := LineEdit.new()
	search.text = recipe_filter
	search.placeholder_text = "Find a recipe…"
	recipe_side.add_child(search)
	var scroll := ScrollContainer.new()
	scroll.custom_minimum_size = Vector2(360, 370)
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	recipe_side.add_child(scroll)
	var recipes_list := VBoxContainer.new()
	recipes_list.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.add_child(recipes_list)
	search.text_changed.connect(func(value: String):
		recipe_filter = value
		_fill_recipes(recipes_list))
	_fill_recipes(recipes_list)
	content.add_child(_label("Crafting recipes consume ingredients. Table recipes require a placed crafting table.  [E / Esc] close", 13))

func _fill_recipes(list: VBoxContainer) -> void:
	for child in list.get_children():
		child.queue_free()
	var added := 0
	for recipe in game.registry.recipes:
		var output: String = str(recipe.get("output", ""))
		var name: String = str(game.registry.item(output).get("name", output))
		if not recipe_filter.is_empty() and not name.to_lower().contains(recipe_filter.to_lower()):
			continue
		var required: String = str(recipe.get("station", "hand"))
		var allowed := required == "hand" or required == station or (station == "crafting_table" and required == "crafting_table")
		var available: bool = game.inventory.can_craft(recipe)
		var b := _button(list, "%s ×%d%s" % [name, int(recipe.get("count", 1)), "  ✓" if available and allowed else ""], func():
			if allowed and required not in ["furnace", "blast_furnace", "smoker", "brewing_stand"]:
				if game.inventory.craft(recipe):
					game.sound("pickup")
					_refresh_inventory()
				else:
					notify("Missing ingredients or no inventory space")
			else:
				notify("Requires " + required.replace("_", " ")), Vector2(330, 36))
		b.add_theme_font_size_override("font_size", 14)
		b.icon = game.registry.icon(output)
		b.add_theme_constant_override("icon_max_width", 24)
		b.expand_icon = true
		b.alignment = HORIZONTAL_ALIGNMENT_LEFT
		var ingredients := ""
		for item_key in recipe.get("ingredients", {}):
			ingredients += "%s ×%d\n" % [game.registry.item(item_key).get("name", item_key), int(recipe.ingredients[item_key])]
		b.tooltip_text = ingredients + "Station: " + required.replace("_", " ")
		added += 1
		if added >= 160:
			break

func _matching_recipe(dim: int) -> Dictionary:
	var ingredients := {}
	var min_x := dim
	var min_y := dim
	var max_x := -1
	var max_y := -1
	for i in dim * dim:
		if not craft_cells[i].is_empty():
			var item_key: String = craft_cells[i].id
			ingredients[item_key] = int(ingredients.get(item_key, 0)) + 1
			min_x = mini(min_x,i%dim)
			max_x = maxi(max_x,i%dim)
			min_y = mini(min_y,i/dim)
			max_y = maxi(max_y,i/dim)
	if ingredients.is_empty():
		return {}
	for recipe in game.registry.recipes:
		if recipe.get("station", "hand") not in ["hand", "crafting_table"]:
			continue
		if recipe.get("station", "hand") == "crafting_table" and dim < 3:
			continue
		if recipe.get("ingredients", {}) != ingredients:
			continue
		if recipe.get("shapeless",true):
			return recipe
		var pattern: Array = recipe.get("grid",[])
		if pattern.is_empty():
			continue
		var p_min_x := 3
		var p_min_y := 3
		var p_max_x := -1
		var p_max_y := -1
		for py in pattern.size():
			for px in pattern[py].size():
				if str(pattern[py][px]) != "":
					p_min_x = mini(p_min_x,px)
					p_max_x = maxi(p_max_x,px)
					p_min_y = mini(p_min_y,py)
					p_max_y = maxi(p_max_y,py)
		if max_x-min_x != p_max_x-p_min_x or max_y-min_y != p_max_y-p_min_y:
			continue
		for mirrored in [false,true]:
			var matches := true
			for gy in range(max_y-min_y+1):
				for gx in range(max_x-min_x+1):
					var source: Dictionary = craft_cells[(min_y+gy)*dim+min_x+gx]
					var actual: String = str(source.get("id",""))
					var px: int = p_max_x-gx if mirrored else p_min_x+gx
					var py: int = p_min_y+gy
					var expected: String = str(pattern[py][px]) if px<pattern[py].size() else ""
					if actual != expected:
						matches = false
			if matches:
				return recipe
	return {}


func _slot_click(array: Array, index: int, right: bool, shift: bool) -> void:
	var entry: Dictionary = array[index]
	if shift and not entry.is_empty():
		if array != game.inventory.slots:
			var remaining: int = game.inventory.add(entry.id, int(entry.count), entry)
			if remaining == 0:
				array[index] = {}
			else:
				array[index].count = remaining
		elif station == "container":
			var storage: Array = game.mechanics.container(station_pos)
			for i in storage.size():
				if storage[i].is_empty():
					storage[i] = entry
					array[index] = {}
					break
		else:
			var start := 9 if index < 9 else 0
			var end := 36 if index < 9 else 9
			for i in range(start, end):
				if array[i].is_empty():
					array[i] = entry
					array[index] = {}
					break
		return
	if cursor_stack.is_empty():
		if entry.is_empty():
			return
		cursor_stack = entry.duplicate(true)
		if right:
			cursor_stack.count = ceili(float(entry.count) / 2)
			array[index].count -= cursor_stack.count
			if array[index].count <= 0:
				array[index] = {}
		else:
			array[index] = {}
	elif entry.is_empty() or (entry.get("id", "") == cursor_stack.id and not entry.has("durability")):
		var limit: int = game.registry.item(cursor_stack.id).get("stack", 64)
		var amount: int = mini(1 if right else int(cursor_stack.count), limit - int(entry.get("count", 0)))
		if entry.is_empty():
			array[index] = cursor_stack.duplicate(true)
			array[index].count = amount
		else:
			array[index].count += amount
		cursor_stack.count -= amount
		if cursor_stack.count <= 0:
			cursor_stack = {}
	else:
		array[index] = cursor_stack
		cursor_stack = entry
	game.sound("click")

func open_pause() -> void:
	page = "pause"
	_window("GAME PAUSED", 530, 530)
	content.add_child(_label("ASTRA  /  A world of your own", 17))
	_button(content, "Back to game", close, Vector2(0, 46))
	_button(content, "Save world", func(): game.save_game(); notify("World saved"))
	_button(content, "Saved worlds", open_worlds)
	_button(content, "Settings", open_settings)
	_button(content, "World controls & commands", open_debug)
	_button(content, "New Creative world", func(): close(); game.new_world(true))
	_button(content, "New Survival world", func(): close(); game.new_world(false))
	_button(content, "Save and quit", func(): game.save_game(); get_tree().quit())
	content.add_child(_label("WASD move · Ctrl sprint · Shift sneak\nSpace jump / double-tap to fly · E inventory\nLMB mine / attack · RMB use / place · F4 mode\nF3 debug · / command · F6 world controls", 14))

func open_worlds() -> void:
	page = "worlds"
	_window("SAVED WORLDS", 700, 510)
	var directory := DirAccess.open("user://worlds")
	if directory:
		for filename in directory.get_files():
			if not filename.ends_with(".json"):
				continue
			var data = JSON.parse_string(FileAccess.get_file_as_string("user://worlds/" + filename))
			if not data is Dictionary:
				continue
			var label := "%s · seed %d · %s" % [filename.trim_suffix(".json"), int(data.get("seed", 0)), "Creative" if data.get("creative", true) else "Survival"]
			_button(content, label, func():
				close()
				game.save_game()
				game.save_slot = filename.trim_suffix(".json")
				game.load_game()
				var active := FileAccess.open("user://active_world.txt", FileAccess.WRITE)
				if active:
					active.store_string(game.save_slot)
				game.notify("World loaded"))
	_button(content, "Back", open_pause)

func open_settings() -> void:
	page = "settings"
	_window("SETTINGS", 560, 440)
	for entry in [{"name": "Render distance", "value": game.world.render_distance, "min": 2, "max": 8, "step": 1, "key": "distance"}, {"name": "Field of view", "value": game.fov, "min": 60, "max": 105, "step": 1, "key": "fov"}, {"name": "Mouse sensitivity", "value": game.player.sensitivity * 1000, "min": 0.5, "max": 5, "step": 0.1, "key": "mouse"}, {"name": "Sound volume", "value": game.audio.volume, "min": 0, "max": 1, "step": 0.05, "key": "volume"}]:
		var label := _label("%s: %.1f" % [entry.name, entry.value])
		content.add_child(label)
		var slider := HSlider.new()
		slider.min_value = entry.min
		slider.max_value = entry.max
		slider.step = entry.step
		slider.value = entry.value
		content.add_child(slider)
		slider.value_changed.connect(func(value: float):
			label.text = "%s: %.1f" % [entry.name, value]
			match entry.key:
				"distance": game.world.render_distance = int(value)
				"fov": game.fov = value
				"mouse": game.player.sensitivity = value / 1000
				"volume": game.audio.volume = value
		)
	_button(content, "Back", open_pause)

func open_debug() -> void:
	page = "debug"
	_window("WORLD CONTROLS", 740, 560)
	content.add_child(_label("Seed %d · %s · %s" % [game.seed_value, game.world.dimension, "Creative" if game.creative else "Survival"], 16))
	var dimensions := HBoxContainer.new()
	content.add_child(dimensions)
	for name in ["overworld", "nether", "end"]:
		_button(dimensions, name.capitalize(), func(): close(); game.travel_dimension(name, false))
	var time_row := HBoxContainer.new()
	content.add_child(time_row)
	_button(time_row, "Day", func(): game.time_of_day = 0.25; close())
	_button(time_row, "Sunset", func(): game.time_of_day = 0.48; close())
	_button(time_row, "Night", func(): game.time_of_day = 0.75; close())
	_button(time_row, "Switch game mode [F4]", func(): close(); game.toggle_mode())
	var structures := HBoxContainer.new()
	content.add_child(structures)
	for name in ["village", "stronghold", "fortress", "end_city"]:
		_button(structures, name.capitalize().replace("_", " "), func():
			close()
			game.goto_structure(name))
	var bosses := HBoxContainer.new()
	content.add_child(bosses)
	for name in ["ender_dragon", "wither"]:
		_button(bosses, "Summon " + name.replace("_", " "), func():
			close()
			game.entities.spawn_mob(name, game.player.position - game.player.camera.global_basis.z * 12 + Vector3.UP * 8))
	_button(content, "Clear entities", func(): game.entities.clear_entities(); notify("Entities cleared"))
	_button(content, "Open command console  [/ ]", open_console)
	content.add_child(_label("Commands: /give diamond_pickaxe · /summon pig\n/gamemode survival · /time set day · /weather rain\n/tp 30 45 30 · /locate stronghold · /dimension end\n/difficulty peaceful · /seed · /save", 15))

func open_console() -> void:
	page = "console"
	_window("COMMAND", 860, 240)
	content.add_child(_label("/give <item> [count]   /summon <mob>   /tp x y z   /locate <structure>", 14))
	var line := LineEdit.new()
	line.text = "/"
	line.custom_minimum_size.y = 45
	content.add_child(line)
	line.text_submitted.connect(func(command: String):
		close()
		game.command(command))
	_button(content, "Run command", func():
		var command := line.text
		close()
		game.command(command))
	line.grab_focus()
	line.caret_column = 1

func death_screen() -> void:
	page = "death"
	_window("YOU DIED", 560, 320)
	content.add_child(_label("Your items are waiting where you fell.\nReturn to recover your inventory.", 18))
	_button(content, "Respawn", func(): close(); game.respawn(), Vector2(0, 48))

func _draw_hud() -> void:
	if game == null or not game.ready_to_play:
		return
	var size: Vector2 = hud.size
	var center := size / 2
	var font := ThemeDB.fallback_font
	# Pixel crosshair with a one-pixel dark keyline.
	if page.is_empty():
		hud.draw_rect(Rect2(center - Vector2(8, 2), Vector2(16, 4)), Color(0, 0, 0, 0.6))
		hud.draw_rect(Rect2(center - Vector2(2, 8), Vector2(4, 16)), Color(0, 0, 0, 0.6))
		hud.draw_rect(Rect2(center - Vector2(7, 1), Vector2(14, 2)), Color("f4f1de"))
		hud.draw_rect(Rect2(center - Vector2(1, 7), Vector2(2, 14)), Color("f4f1de"))
	var slot_size := 48.0
	var origin := Vector2(center.x - slot_size * 4.5, size.y - 62)
	hud.draw_rect(Rect2(origin - Vector2(6, 6), Vector2(slot_size * 9 + 12, 60)), Color("101716da"))
	for i in 9:
		var p := origin + Vector2(slot_size * i, 0)
		hud.draw_rect(Rect2(p, Vector2(46, 46)), Color("383d36e8"))
		hud.draw_rect(Rect2(p + Vector2(2, 2), Vector2(42, 42)), Color("19221cda"))
		if i == game.inventory.selected:
			hud.draw_rect(Rect2(p - Vector2(2, 2), Vector2(50, 50)), Color("e1e7bd"), false, 3)
		var entry: Dictionary = game.inventory.slots[i]
		if not entry.is_empty():
			var icon: Texture2D = game.registry.icon(entry.id)
			if icon:
				hud.draw_texture_rect(icon, Rect2(p + Vector2(5, 5), Vector2(36, 36)), false)
			if int(entry.count) > 1 and not game.creative:
				hud.draw_string(font, p + Vector2(25, 41), str(entry.count), HORIZONTAL_ALIGNMENT_LEFT, -1, 14, Color.WHITE)
			if entry.has("durability"):
				var maximum := float(game.registry.item(entry.id).get("durability", 1))
				hud.draw_rect(Rect2(p + Vector2(5, 41), Vector2(35, 3)), Color.BLACK)
				hud.draw_rect(Rect2(p + Vector2(5, 41), Vector2(35 * float(entry.durability) / maximum, 3)), Color("91ca4a"))
	var selected_name: String = game.registry.item(game.inventory.held_id()).get("name", "")
	hud.draw_string(font, Vector2(center.x - 210, origin.y - (46 if not game.creative else 15)), selected_name, HORIZONTAL_ALIGNMENT_CENTER, 420, 17, Color("f4f4dd"))
	if not game.creative:
		for i in 10:
			_draw_heart(Vector2(origin.x + i * 20, origin.y - 32), Color("dc4b47") if game.player.health > i * 2 else Color("482c2d"))
			var food_p := Vector2(origin.x + 248 + i * 18, origin.y - 30)
			hud.draw_rect(Rect2(food_p, Vector2(12, 13)), Color("bd824b") if game.player.hunger > i * 2 else Color("48392c"))
			hud.draw_rect(Rect2(food_p + Vector2(4, -3), Vector2(5, 5)), Color("e6d7b8"))
		if game.player.submerged:
			for i in 10:
				hud.draw_circle(Vector2(origin.x + 255 + i * 18, origin.y - 48), 5, Color("72c5ec") if game.player.oxygen > i * 2 else Color("344f62"), false, 2)
		var armor_count := 0
		for entry in game.inventory.armor:
			if not entry.is_empty():
				armor_count += 1
		if armor_count > 0:
			hud.draw_string(font, origin + Vector2(0, -45), "ARMOR  " + "◆".repeat(armor_count), HORIZONTAL_ALIGNMENT_LEFT, -1, 13, Color("bdc8db"))
		hud.draw_rect(Rect2(origin + Vector2(0, -11), Vector2(430, 5)), Color("172410"))
		hud.draw_rect(Rect2(origin + Vector2(0, -11), Vector2(430 * float(game.player.xp % 20) / 20, 5)), Color("84c847"))
		hud.draw_string(font, origin + Vector2(203, -17), str(game.player.xp / 20), HORIZONTAL_ALIGNMENT_CENTER, 25, 18, Color("b4e95d"))
	var boss: Dictionary = game.entities.boss_status()
	if not boss.is_empty():
		var bar := Vector2(center.x - 180, 33)
		hud.draw_rect(Rect2(bar, Vector2(360, 12)), Color("281d32"))
		hud.draw_rect(Rect2(bar + Vector2(2, 2), Vector2(356 * float(boss.health) / maxf(float(boss.max_health), 1), 8)), Color("b866bd"))
		hud.draw_string(font, bar + Vector2(0, -7), str(boss.name), HORIZONTAL_ALIGNMENT_CENTER, 360, 17, Color("f5d8fc"))
	if game.mining_progress > 0:
		var p := center + Vector2(-32, 19)
		hud.draw_rect(Rect2(p, Vector2(64, 5)), Color("152021"))
		hud.draw_rect(Rect2(p, Vector2(64 * game.mining_progress, 5)), Color("e9dfb3"))
	if game.player.submerged:
		hud.draw_rect(Rect2(Vector2.ZERO, size), Color(0.05, 0.3, 0.55, 0.25))
	if game.player.damage_timer > 0:
		hud.draw_rect(Rect2(Vector2.ZERO, size), Color(0.6, 0.02, 0.01, game.player.damage_timer * 0.2))
	if game.player.burning > 0 and not game.creative:
		hud.draw_rect(Rect2(Vector2(0, size.y - 50), Vector2(size.x, 50)), Color(1, 0.28, 0.03, 0.25))
	if not debug_visible:
		hud.draw_rect(Rect2(Vector2(10, 9), Vector2(330, 47)), Color("15201bc0"))
		hud.draw_string(font, Vector2(18, 27), "ASTRA  /  " + ("CREATIVE" if game.creative else "SURVIVAL"), HORIZONTAL_ALIGNMENT_LEFT, -1, 14, Color("eef1d9"))
		hud.draw_string(font, Vector2(18, 47), "E inventory   F4 mode   F6 worlds   Esc pause", HORIZONTAL_ALIGNMENT_LEFT, -1, 12, Color("ccddc2"))

func _draw_heart(p: Vector2, color: Color) -> void:
	var pixels := ["0110110", "1111111", "1111111", "0111110", "0011100", "0001000"]
	for y in pixels.size():
		for x in pixels[y].length():
			if pixels[y][x] == "1":
				hud.draw_rect(Rect2(p + Vector2(x * 2, y * 2), Vector2(2, 2)), color)
