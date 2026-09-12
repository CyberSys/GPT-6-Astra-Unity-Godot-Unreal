extends RefCounted

const SIZE := 36
var registry
var slots: Array = []
var selected := 0
var armor: Array = [{}, {}, {}, {}]
var offhand: Dictionary = {}

func _init(data = null) -> void:
	registry = data
	for i in SIZE:
		slots.append({})

func stack(key: String, count: int = 1) -> Dictionary:
	var definition: Dictionary = registry.item(key)
	if definition.is_empty():
		return {}
	var result := {"id": key, "count": count}
	if int(definition.get("durability", 0)) > 0:
		result["durability"] = int(definition.durability)
	return result

func held() -> Dictionary:
	return slots[selected]

func held_id() -> String:
	return str(held().get("id", ""))

func add(key: String, count: int = 1, metadata: Dictionary = {}) -> int:
	if not registry.items.has(key):
		return count
	var limit: int = int(registry.item(key).get("stack", 64))
	for entry in slots:
		if entry.get("id", "") == key and not entry.has("durability") and not metadata.has("enchants"):
			var amount: int = mini(count, limit - int(entry.count))
			entry.count += amount
			count -= amount
			if count <= 0:
				return 0
	for i in SIZE:
		if slots[i].is_empty():
			var amount: int = mini(count, limit)
			slots[i] = stack(key, amount)
			for k in metadata:
				if k != "count" and k != "id":
					slots[i][k] = metadata[k]
			count -= amount
			if count <= 0:
				return 0
	return count

func count_item(key: String) -> int:
	var total := 0
	for entry in slots:
		if entry.get("id", "") == key:
			total += int(entry.count)
	return total

func remove(key: String, count: int = 1) -> bool:
	if count_item(key) < count:
		return false
	for i in SIZE:
		if slots[i].get("id", "") == key:
			var amount: int = mini(count, int(slots[i].count))
			slots[i].count -= amount
			count -= amount
			if int(slots[i].count) <= 0:
				slots[i] = {}
			if count <= 0:
				break
	return true

func consume_held(amount: int = 1) -> void:
	if held().is_empty():
		return
	slots[selected].count -= amount
	if int(slots[selected].count) <= 0:
		slots[selected] = {}

func damage_tool(amount: int = 1) -> bool:
	if not held().has("durability"):
		return false
	var unbreaking: int = int(held().get("enchants", {}).get("unbreaking", 0))
	if unbreaking > 0 and randf() < float(unbreaking) / float(unbreaking + 1):
		return false
	slots[selected].durability -= amount
	if int(slots[selected].durability) <= 0:
		slots[selected] = {}
		return true
	return false

func can_craft(recipe: Dictionary) -> bool:
	for key in recipe.get("ingredients", {}):
		if count_item(key) < int(recipe.ingredients[key]):
			return false
	return true

func craft(recipe: Dictionary) -> bool:
	if not can_craft(recipe):
		return false
	# Transactional: a full inventory must never destroy ingredients.
	var original := slots.duplicate(true)
	for key in recipe.ingredients:
		remove(key, int(recipe.ingredients[key]))
	if add(str(recipe.output), int(recipe.get("count", 1))) > 0:
		slots = original
		return false
	return true

func serialize() -> Dictionary:
	return {"slots": slots.duplicate(true), "selected": selected, "armor": armor.duplicate(true), "offhand": offhand.duplicate(true)}

func restore(data: Dictionary) -> void:
	var saved: Array = data.get("slots", [])
	for i in SIZE:
		slots[i] = _validate(saved[i] if i < saved.size() else {})
	selected = clampi(int(data.get("selected", 0)), 0, 8)
	var saved_armor: Array = data.get("armor", [])
	for i in 4:
		armor[i] = _validate(saved_armor[i] if i < saved_armor.size() else {})
	offhand = _validate(data.get("offhand", {}))

func _validate(entry: Dictionary) -> Dictionary:
	if not registry.items.has(str(entry.get("id", ""))) or int(entry.get("count", 0)) < 1:
		return {}
	var result := entry.duplicate(true)
	result.count = mini(int(result.count), int(registry.item(str(result.id)).get("stack", 64)))
	return result
