extends SceneTree
class FakeGame:
	extends RefCounted
	var registry
func _initialize() -> void:
	var registry = preload("res://game/data/registry.gd").new()
	registry.setup()
	var ui = preload("res://game/ui/interface.gd").new()
	var fake := FakeGame.new()
	fake.registry = registry
	ui.game = fake
	ui.craft_cells = [{"id":"oak_planks"},{"id":"oak_planks"},{"id":"oak_planks"},{},{"id":"stick"},{},{},{"id":"stick"},{}]
	assert(ui._matching_recipe(3).get("output","")=="wooden_pickaxe","Shaped pickaxe must match.")
	ui.craft_cells = [{},{"id":"oak_planks"},{"id":"oak_planks"},{},{"id":"stick"},{"id":"oak_planks"},{},{"id":"stick"},{}]
	assert(ui._matching_recipe(3).get("output","")=="wooden_axe","Mirrored axe must match.")
	ui.craft_cells = [{"id":"stick"},{"id":"oak_planks"},{},{},{"id":"oak_planks"},{},{},{},{}]
	assert(ui._matching_recipe(3).is_empty(),"Wrong sword arrangement must fail despite identical ingredients.")
	ui.craft_cells = [{},{"id":"oak_planks"},{},{"id":"oak_planks"},{},{},{},{},{}]
	assert(ui._matching_recipe(2).get("output","")=="stick","Shifted 2x2 sticks must match.")
	ui.craft_cells = [{"id":"ender_pearl"},{},{},{"id":"blaze_powder"},{},{},{},{},{}]
	assert(ui._matching_recipe(2).get("output","")=="eye_of_ender","Shapeless eye recipe must match.")
	assert(registry.item("wooden_pickaxe").tier < registry.block(registry.id("iron_ore")).tier)
	assert(registry.item("stone_pickaxe").tier >= registry.block(registry.id("iron_ore")).tier)
	assert(registry.item("iron_pickaxe").tier < registry.block(registry.id("obsidian")).tier)
	assert(registry.item("diamond_pickaxe").tier >= registry.block(registry.id("obsidian")).tier)
	assert(registry.item("wither_skeleton_skull").block > 0)
	assert(registry.block(registry.id("wheat_mature")).drop=="wheat")
	assert(registry.block(registry.id("carrot_mature")).drop=="carrot")
	assert(registry.block(registry.id("potato_mature")).drop=="potato")
	assert(registry.item("wheat").block==-1)
	assert(registry.items.has("water_bottle") and registry.items.has("glistering_melon_slice"))
	ui.free()
	print("REGISTRY_VALIDATION PASS: shaped, mirrored, shifted, shapeless crafting; mining tiers; progression drops.")
	quit()
