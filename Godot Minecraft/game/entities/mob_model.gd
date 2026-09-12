extends RefCounted
## Original pixel-textured articulated creature models. +Y up; faces look -Z.

static var material_cache: Dictionary = {}

static func material(color: Color, salt: String = "skin", glow: float = 0.0) -> StandardMaterial3D:
	var key: String = color.to_html() + salt + str(glow)
	if material_cache.has(key):
		return material_cache[key]
	var img: Image = Image.create(16, 16, false, Image.FORMAT_RGBA8)
	var rng := RandomNumberGenerator.new()
	rng.seed = abs(key.hash())
	for y in range(16):
		for x in range(16):
			var shade: float = rng.randf_range(0.81, 1.14)
			if salt.contains("fur") and (x + y * 3) % 7 < 2:
				shade *= 0.77
			if salt.contains("bone") and y % 5 == 0:
				shade *= 0.80
			img.set_pixel(x, y, Color(color.r * shade, color.g * shade, color.b * shade, color.a))
	var mat := StandardMaterial3D.new()
	mat.albedo_texture = ImageTexture.create_from_image(img)
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
	mat.roughness = 0.92
	if color.a < 0.99:
		mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	if glow > 0.0:
		mat.emission_enabled = true
		mat.emission = color
		mat.emission_energy_multiplier = glow
	material_cache[key] = mat
	return mat

static func cube(parent: Node3D, label: String, size: Vector3, position: Vector3, color: Color, salt: String = "skin", glow: float = 0.0) -> MeshInstance3D:
	var node := MeshInstance3D.new()
	node.name = label
	var mesh := BoxMesh.new()
	mesh.size = size
	node.mesh = mesh
	node.material_override = material(color, salt, glow)
	node.position = position
	parent.add_child(node)
	return node

static func joint(parent: Node3D, label: String, position: Vector3) -> Node3D:
	var node := Node3D.new()
	node.name = label
	node.position = position
	parent.add_child(node)
	return node

static func limb(parent: Node3D, label: String, position: Vector3, size: Vector3, color: Color, salt: String = "skin") -> Node3D:
	var node: Node3D = joint(parent, label, position)
	cube(node, "Mesh", size, Vector3(0, -size.y * 0.5, 0), color, salt)
	return node

static func eyes(head: Node3D, width: float, z: float, y: float = 0.04, eye_color: Color = Color(0.12, 0.08, 0.07), glow: float = 0.0, scale_value: float = 1.0) -> void:
	for side in [-1, 1]:
		cube(head, "EyeWhite" + str(side), Vector3(0.11, 0.1, 0.018) * scale_value, Vector3(width * side, y, z), Color(0.91, 0.90, 0.80))
		cube(head, "Pupil" + str(side), Vector3(0.052, 0.064, 0.027) * scale_value, Vector3(width * side, y - 0.015, z - 0.012), eye_color, "eye", glow)

static func build(key: String, definition: Dictionary = {}) -> Node3D:
	var root := Node3D.new()
	root.name = "Rig"
	root.set_meta("key", key)
	var col: Color = definition.get("color", Color(0.65, 0.46, 0.30))
	var kind: String = str(definition.get("kind", key))
	if key == "ender_dragon":
		_dragon(root)
	elif key == "wither":
		_wither(root)
	elif key == "end_crystal":
		_crystal(root)
	elif key in ["ghast", "happy_ghast", "ghastling"]:
		_ghast(root, key)
	elif key in ["slime", "magma_cube", "sulfur_cube"]:
		_slime(root, key)
	elif key in ["blaze", "breeze"]:
		_blaze(root, key)
	elif key == "shulker":
		_shulker(root)
	elif key in ["spider", "cave_spider", "silverfish", "endermite"]:
		_spider(root, key)
	elif key in ["squid", "glow_squid", "nautilus", "zombie_nautilus"]:
		_squid(root, key)
	elif key in ["cod", "salmon", "tropical_fish", "pufferfish", "dolphin", "tadpole", "guardian", "elder_guardian"]:
		_fish(root, key, col)
	elif key in ["chicken", "parrot", "bee", "bat", "phantom", "allay", "vex"]:
		_bird(root, key, col)
	elif key in ["zombie", "drowned", "husk", "zombie_villager", "skeleton", "stray", "bogged", "parched", "wither_skeleton", "enderman", "villager", "wandering_trader", "witch", "piglin", "piglin_brute", "zombified_piglin", "iron_golem", "copper_golem", "warden", "creaking", "pillager", "vindicator", "evoker"] or kind == "humanoid":
		_humanoid(root, key, col)
	elif key == "snow_golem":
		_snow_golem(root)
	elif key == "creeper":
		_creeper(root)
	elif key == "strider":
		_strider(root)
	else:
		_quadruped(root, key, col)
	return root

static func _quadruped(root: Node3D, key: String, col: Color) -> void:
	var body_size := Vector3(0.78, 0.66, 1.12)
	var leg_height: float = 0.55
	var head_size := Vector3(0.54, 0.54, 0.55)
	var head_y: float = 1.07
	var skin: String = "fur_" + key
	if key == "pig": col = Color("df9291")
	if key in ["cow", "mooshroom"]: col = Color("725346") if key == "cow" else Color("b5312d")
	if key == "sheep": col = Color("e4e0d3")
	if key in ["wolf", "cat", "fox", "ocelot"]:
		body_size = Vector3(0.44, 0.43, 0.9)
		leg_height = 0.39
		head_size = Vector3(0.42, 0.4, 0.44)
		head_y = 0.8
		col = Color("a8aaa3") if key == "wolf" else (Color("c8752c") if key == "fox" else col)
	if key in ["horse", "donkey", "mule", "skeleton_horse", "zombie_horse", "camel", "camel_husk", "llama", "trader_llama"]:
		body_size = Vector3(0.88, 0.87, 1.53)
		leg_height = 1.0
		head_y = 1.93
		head_size = Vector3(0.47, 0.7, 0.67)
		limb(root, "Neck", Vector3(0, 1.65, -0.58), Vector3(0.49, 0.81, 0.52), col, skin).rotation.x = -0.3
	if key in ["hoglin", "zoglin", "ravager", "polar_bear", "panda", "sniffer"]:
		body_size = Vector3(1.13, 0.91, 1.65)
		leg_height = 0.65
		head_size = Vector3(0.84, 0.77, 0.85)
		head_y = 1.2
		if key == "panda": col = Color("d5d4cb")
		if key == "polar_bear": col = Color("e5e5da")
	if key in ["rabbit", "frog", "turtle", "armadillo", "axolotl"]:
		body_size = Vector3(0.57, 0.36, 0.68)
		leg_height = 0.18
		head_size = Vector3(0.45, 0.33, 0.4)
		head_y = 0.45
		if key == "turtle": col = Color("4d8762")
		if key == "frog": col = Color("af874d")
	cube(root, "Body", body_size, Vector3(0, leg_height + body_size.y * 0.5, 0), col, skin)
	var legs_color: Color = col.darkened(0.18)
	if key == "panda": legs_color = Color("292827")
	for i in range(4):
		var sx: float = -1.0 if i % 2 == 0 else 1.0
		var sz: float = -1.0 if i < 2 else 1.0
		limb(root, "Leg" + str(i), Vector3(sx * body_size.x * 0.32, leg_height, sz * body_size.z * 0.31), Vector3(body_size.x * 0.24, leg_height, body_size.x * 0.25), legs_color, skin)
	var head: Node3D = joint(root, "Head", Vector3(0, head_y, -body_size.z * 0.48))
	cube(head, "Skull", head_size, Vector3(0, 0, -head_size.z * 0.18), col, skin)
	var front: float = -head_size.z * 0.68 - 0.01
	eyes(head, head_size.x * 0.32, front, head_size.y * 0.1)
	if key == "pig" or key in ["hoglin", "zoglin"]:
		cube(head, "Snout", Vector3(head_size.x * 0.57, head_size.y * 0.36, 0.14), Vector3(0, -head_size.y * 0.17, front - 0.06), col.lightened(0.17))
		for sx in [-1, 1]: cube(head, "Nostril" + str(sx), Vector3(0.045, 0.045, 0.012), Vector3(sx * 0.071, -0.09, front - 0.135), Color("683b3a"))
	else:
		cube(head, "Muzzle", Vector3(head_size.x * 0.69, head_size.y * 0.33, 0.20), Vector3(0, -head_size.y * 0.24, front - 0.03), col.darkened(0.24))
	for side in [-1, 1]:
		var ear_h: float = 0.43 if key in ["rabbit", "donkey", "mule"] else 0.18
		cube(head, "Ear" + str(side), Vector3(0.13, ear_h, 0.10), Vector3(side * head_size.x * 0.37, head_size.y * 0.46 + ear_h * 0.3, -0.02), col.darkened(0.1))
	if key in ["cow", "mooshroom", "goat", "hoglin", "zoglin", "ravager"]:
		for side in [-1, 1]: cube(head, "Horn" + str(side), Vector3(0.12, 0.25, 0.13), Vector3(side * (head_size.x * 0.51), head_size.y * 0.4, -0.11), Color("ded4b1"))
	if key in ["cow", "mooshroom", "panda"]:
		for i in range(8):
			var side: int = -1 if i % 2 == 0 else 1
			cube(root, "Patch" + str(i), Vector3(0.015, body_size.y * 0.34, body_size.z * 0.24), Vector3(side * (body_size.x * 0.5 + 0.009), leg_height + body_size.y * (0.28 + float(i % 3) * 0.20), (float(i / 2) - 1.5) * body_size.z * 0.19), Color("ddd6c4") if key != "panda" else Color("292827"))
	if key == "sheep":
		cube(root, "Fleece", body_size + Vector3(0.14, 0.13, 0.10), Vector3(0, leg_height + body_size.y * 0.52, 0), Color("eee9dc"), "fur_wool")
	if key in ["camel", "camel_husk"]:
		cube(root, "Hump", Vector3(0.57, 0.47, 0.55), Vector3(0, 2.0, 0.28), col)
	if key == "turtle" or key == "armadillo":
		cube(root, "Shell", body_size + Vector3(0.10, 0.16, 0.10), Vector3(0, 0.50, 0.08), col.darkened(0.23), "bone_shell")
	if key == "mooshroom":
		for z in [-0.28, 0.32]:
			cube(root, "MushroomStem" + str(z), Vector3(0.08, 0.20, 0.08), Vector3(0, 1.67, z), Color("eadabe"))
			cube(root, "MushroomCap" + str(z), Vector3(0.32, 0.12, 0.32), Vector3(0, 1.82, z), Color("d7352d"), "fur_spots")
	var tail: Node3D = joint(root, "Tail", Vector3(0, leg_height + body_size.y * 0.64, body_size.z * 0.50))
	cube(tail, "TailMesh", Vector3(0.12, 0.12, 0.41 if key != "pig" else 0.16), Vector3(0, -0.08, 0.15), legs_color)

static func _humanoid(root: Node3D, key: String, col: Color) -> void:
	var height: float = 1.8
	var thin: bool = key in ["skeleton", "stray", "bogged", "parched", "wither_skeleton"]
	var villager: bool = key in ["villager", "wandering_trader", "witch", "pillager", "vindicator", "evoker", "zombie_villager"]
	var golem: bool = key in ["iron_golem", "copper_golem", "warden", "creaking"]
	var torso := Vector3(0.53, 0.68, 0.29)
	var legs := Vector3(0.22, 0.71, 0.24)
	var arms := Vector3(0.19, 0.72, 0.22)
	var skin: Color = col
	var shirt := Color("327f86")
	var pants := Color("4b4166")
	if thin:
		skin = Color("c3c1b0") if key != "wither_skeleton" else Color("373738")
		torso = Vector3(0.47, 0.55, 0.22)
		legs.x = 0.10
		arms.x = 0.10
		arms.z = 0.12
		shirt = skin
		pants = skin
	if key in ["zombie", "drowned", "husk", "zombie_villager"]: skin = Color("628147") if key != "drowned" else Color("4e8c83")
	if villager:
		skin = Color("b58666")
		shirt = Color("865e42") if key == "villager" else Color("553b67")
		pants = shirt.darkened(0.2)
		torso.y = 0.87
	if key.contains("piglin"):
		skin = Color("ca9e80") if key != "zombified_piglin" else Color("90a66e")
		shirt = Color("684b31")
		pants = Color("5c4232")
	if key == "enderman":
		height = 2.9
		torso = Vector3(0.41, 0.84, 0.27)
		legs = Vector3(0.13, 1.59, 0.14)
		arms = Vector3(0.12, 1.63, 0.13)
		skin = Color("18131d")
		shirt = skin
		pants = skin
	if golem:
		height = 2.65 if key != "copper_golem" else 1.3
		torso = Vector3(0.94, 1.0, 0.57)
		legs = Vector3(0.31, 0.83, 0.35)
		arms = Vector3(0.28, 1.33, 0.35)
		skin = Color("d3d0bb") if key == "iron_golem" else Color("b57849")
		if key == "warden": skin = Color("183e43")
		if key == "creaking": skin = Color("716a54")
		shirt = skin
		pants = skin.darkened(0.12)
	var body_y: float = legs.y + torso.y * 0.5
	cube(root, "Body", torso, Vector3(0, body_y, 0), shirt, "fur_" + key)
	if thin:
		for i in range(3): cube(root, "Rib" + str(i), Vector3(0.58, 0.07, 0.25), Vector3(0, legs.y + 0.11 + i * 0.17, 0), skin.lightened(0.1), "bone")
	for i in range(2):
		var side: int = -1 if i == 0 else 1
		limb(root, "Leg" + str(i), Vector3(side * torso.x * 0.25, legs.y, 0), legs, pants, "bone" if thin else "cloth")
		var arm: Node3D = limb(root, "Arm" + str(i), Vector3(side * (torso.x * 0.5 + arms.x * 0.5), legs.y + torso.y - 0.02, 0), arms, shirt if villager else skin, "bone" if thin else "skin")
		if key in ["zombie", "drowned", "husk"]: arm.rotation.x = -1.25
		if villager:
			arm.rotation.x = -0.78
			arm.rotation.z = -side * 0.72
	var head: Node3D = joint(root, "Head", Vector3(0, legs.y + torso.y + 0.25, 0))
	var hs := Vector3(0.48, 0.49, 0.47)
	if golem: hs = Vector3(0.51, 0.58, 0.51)
	cube(head, "Skull", hs, Vector3.ZERO, skin, "bone" if thin else "skin")
	eyes(head, hs.x * 0.25, -hs.z * 0.5 - 0.015, 0.015, Color("d26bf0") if key == "enderman" else Color("28221e"), 2.0 if key == "enderman" else 0.0)
	if villager or golem or key.contains("piglin"):
		cube(head, "Nose", Vector3(0.13 if not key.contains("piglin") else 0.25, 0.24, 0.18), Vector3(0, -0.1, -hs.z * 0.5 - 0.07), skin.darkened(0.1))
	if thin:
		cube(head, "Mouth", Vector3(0.23, 0.065, 0.025), Vector3(0, -0.145, -0.245), Color("4a4941"))
		var bow: Node3D = joint(root.get_node("Arm1"), "Bow", Vector3(0, -0.50, -0.27))
		for i in range(5): cube(bow, "BowPiece" + str(i), Vector3(0.07, 0.18, 0.07), Vector3(0, (i - 2) * 0.14, -0.16 * sin(float(i) * PI / 4.0)), Color("785230"))
		cube(bow, "String", Vector3(0.02, 0.65, 0.02), Vector3.ZERO, Color("cfcab0"))
	if key == "witch":
		cube(head, "HatBrim", Vector3(0.81, 0.10, 0.78), Vector3(0, 0.30, 0), Color("26202c"))
		for i in range(3): cube(head, "Hat" + str(i), Vector3(0.48 - i * 0.11, 0.22, 0.48 - i * 0.11), Vector3(i * 0.035, 0.45 + i * 0.19, 0), Color("2c2236"))
	if key == "iron_golem":
		for i in range(4): cube(root, "Vine" + str(i), Vector3(0.12, 0.28, 0.022), Vector3(-0.22 + i * 0.035, 1.06 + i * 0.22, -0.30), Color("617945"), "fur_vine")
	if key == "copper_golem":
		cube(head, "Rod", Vector3(0.08, 0.34, 0.08), Vector3(0, 0.46, 0), skin)
		root.scale = Vector3.ONE * 0.54
	if key == "warden":
		for side in [-1, 1]:
			cube(head, "Antenna" + str(side), Vector3(0.24, 0.13, 0.12), Vector3(side * 0.35, 0.17, 0), Color("61aeb0"), "bone", 1.0)
		cube(root, "Heart", Vector3(0.45, 0.44, 0.025), Vector3(0, 1.37, -0.30), Color("79bdba"), "bone", 1.0)
	if key == "creaking":
		cube(head, "GlowingEyes", Vector3(0.36, 0.07, 0.026), Vector3(0, 0.06, -0.25), Color("f9b331"), "eye", 3.0)
		root.scale.y = 1.13
	if key == "wither_skeleton": root.scale *= 1.18
	root.set_meta("height", height)

static func _snow_golem(root: Node3D) -> void:
	var snow := Color("#e6e9e2")
	cube(root, "Body", Vector3(0.79, 0.76, 0.72), Vector3(0,0.38,0), snow, "fur_snow")
	cube(root, "UpperBody", Vector3(0.58, 0.60, 0.54), Vector3(0,1.04,0), snow, "fur_snow")
	var head: Node3D = joint(root, "Head", Vector3(0,1.65,0))
	cube(head, "Pumpkin", Vector3(0.59,0.59,0.59), Vector3.ZERO, Color("#ca7d29"), "fur_pumpkin")
	cube(head, "Stem", Vector3(0.11,0.13,0.11), Vector3(0,0.35,0), Color("#71522e"))
	for side in [-1,1]:
		cube(head,"Eye"+str(side),Vector3(0.14,0.11,0.019),Vector3(side*0.15,0.08,-0.304),Color("#332417"))
		var arm: Node3D = joint(root,"Arm"+str(0 if side < 0 else 1),Vector3(side*0.28,1.11,0))
		var stick: MeshInstance3D = cube(arm,"Stick",Vector3(0.64,0.07,0.07),Vector3(side*0.32,0.02,0),Color("#6e5232"))
		stick.rotation.z = side*0.18
	cube(head,"Mouth",Vector3(0.31,0.07,0.018),Vector3(0,-0.14,-0.304),Color("#332417"))
	for y in [0.73,1.04]: cube(root,"Button"+str(y),Vector3(0.08,0.08,0.024),Vector3(0,y,-0.283),Color("#343435"))

static func _creeper(root: Node3D) -> void:
	var c := Color("65a643")
	cube(root, "Body", Vector3(0.47, 0.91, 0.34), Vector3(0, 0.97, 0), c, "fur_creeper")
	var head: Node3D = joint(root, "Head", Vector3(0, 1.6, 0))
	cube(head, "Skull", Vector3(0.62, 0.61, 0.61), Vector3.ZERO, c, "fur_creeper")
	for side in [-1, 1]: cube(head, "Eye" + str(side), Vector3(0.14, 0.15, 0.018), Vector3(side * 0.15, 0.075, -0.314), Color("192318"))
	cube(head, "Mouth", Vector3(0.15, 0.19, 0.018), Vector3(0, -0.10, -0.314), Color("192318"))
	for side in [-1, 1]: cube(head, "MouthCorner" + str(side), Vector3(0.08, 0.19, 0.018), Vector3(side * 0.11, -0.18, -0.314), Color("192318"))
	for i in range(4): limb(root, "Leg" + str(i), Vector3((-1 if i % 2 == 0 else 1) * 0.22, 0.45, (-1 if i < 2 else 1) * 0.23), Vector3(0.28, 0.45, 0.29), c.darkened(0.1), "fur_creeper")

static func _spider(root: Node3D, key: String) -> void:
	var c := Color("392b29") if key != "cave_spider" else Color("254c51")
	cube(root, "Abdomen", Vector3(0.82, 0.57, 0.85), Vector3(0, 0.47, 0.36), c, "fur_spider")
	cube(root, "Body", Vector3(0.52, 0.38, 0.57), Vector3(0, 0.43, -0.14), c)
	var head: Node3D = joint(root, "Head", Vector3(0, 0.44, -0.62))
	cube(head, "Skull", Vector3(0.59, 0.40, 0.40), Vector3.ZERO, c)
	for i in range(4): cube(head, "Eye" + str(i), Vector3(0.09, 0.09, 0.024), Vector3((i - 1.5) * 0.13, 0.04 + (0.06 if i in [0, 3] else 0.0), -0.211), Color("ed332b"), "eye", 1.0)
	for side in [-1, 1]:
		for i in range(4):
			var leg: Node3D = joint(root, "SpiderLeg" + str(side) + str(i), Vector3(side * 0.27, 0.45, (i - 1.5) * 0.21))
			leg.rotation.y = (i - 1.5) * 0.26 * side
			var upper: MeshInstance3D = cube(leg, "Upper", Vector3(0.74, 0.095, 0.095), Vector3(side * 0.32, 0.04, 0), c)
			upper.rotation.z = side * 0.20
			var lower: MeshInstance3D = cube(leg, "Lower", Vector3(0.53, 0.085, 0.085), Vector3(side * 0.87, -0.18, 0), c)
			lower.rotation.z = -side * 0.65
	if key in ["silverfish", "endermite"]: root.scale *= 0.38
	if key == "cave_spider": root.scale *= 0.72

static func _slime(root: Node3D, key: String) -> void:
	var c := Color("7abc59")
	if key == "magma_cube": c = Color("4c2319")
	if key == "sulfur_cube": c = Color("c9bf47")
	cube(root, "Body", Vector3(1, 1, 1), Vector3(0, 0.55, 0), Color(c.r, c.g, c.b, 0.75) if key != "magma_cube" else c, "fur_cube")
	cube(root, "Core", Vector3(0.69, 0.65, 0.67), Vector3(0, 0.53, 0), c.darkened(0.25), "skin", 0.5 if key == "magma_cube" else 0.0)
	var head: Node3D = joint(root, "Head", Vector3(0, 0.68, -0.507))
	for side in [-1, 1]: cube(head, "Eye" + str(side), Vector3(0.19, 0.19, 0.028), Vector3(side * 0.25, 0, 0), Color("fbbd32") if key == "magma_cube" else c.darkened(0.65), "eye", 1.5 if key == "magma_cube" else 0.0)
	cube(head, "Mouth", Vector3(0.25, 0.10, 0.028), Vector3(0, -0.27, 0), c.darkened(0.65))
	if key == "magma_cube":
		for i in range(4): cube(root, "HotSeam" + str(i), Vector3(1.01, 0.035, 1.01), Vector3(0, 0.23 + i * 0.20, 0), Color("e3631b"), "fire", 1.4)

static func _ghast(root: Node3D, key: String) -> void:
	var c := Color("ddd8cf")
	cube(root, "Body", Vector3(3.4, 3.1, 3.4), Vector3(0, 0.4, 0), c, "fur_ghast")
	var head: Node3D = joint(root, "Head", Vector3(0, 0.6, -1.71))
	for side in [-1, 1]:
		cube(head, "Eye" + str(side), Vector3(0.54, 0.23, 0.025), Vector3(side * 0.78, 0.17, 0), Color("655c63"))
		cube(head, "Tear" + str(side), Vector3(0.14, 0.7, 0.028), Vector3(side * 0.69, -0.31, 0), Color("a5a0a2"))
	cube(head, "Mouth", Vector3(0.58, 0.30 if key == "happy_ghast" else 0.62, 0.027), Vector3(0, -0.67, 0), Color("6b5861"))
	for i in range(9):
		var tentacle: Node3D = limb(root, "Tentacle" + str(i), Vector3((i % 3 - 1) * 1.03, -1.13, (i / 3 - 1) * 1.03), Vector3(0.31, 1.45 + sin(i * 2.7) * 0.25, 0.32), c, "fur_ghast")
		tentacle.rotation.x = sin(i) * 0.2
	if key == "happy_ghast": cube(root, "Harness", Vector3(3.45, 0.22, 3.45), Vector3(0, 0.7, 0), Color("945b32"))
	if key == "ghastling": root.scale *= 0.33

static func _blaze(root: Node3D, key: String) -> void:
	var c := Color("e9ab24") if key == "blaze" else Color("9eabbe")
	var head: Node3D = joint(root, "Head", Vector3(0, 1.45, 0))
	cube(head, "Skull", Vector3(0.58, 0.58, 0.58), Vector3.ZERO, c, "fur_blaze", 0.45)
	eyes(head, 0.17, -0.30, 0.02, Color("432114"))
	for i in range(12):
		var pivot: Node3D = joint(root, "RodPivot" + str(i), Vector3(0, 0.5 + (i / 4) * 0.40, 0))
		pivot.rotation.y = i * TAU / 4.0
		cube(pivot, "Rod", Vector3(0.13, 0.57, 0.13), Vector3(0.57 + (i / 4) * 0.09, 0, 0), c, "bone", 0.6)

static func _shulker(root: Node3D) -> void:
	cube(root, "ShellBase", Vector3(1, 0.5, 1), Vector3(0, 0.25, 0), Color("755581"), "fur_shell")
	var lid: Node3D = joint(root, "Lid", Vector3(0, 0.8, 0))
	cube(lid, "Shell", Vector3(1.03, 0.48, 1.03), Vector3.ZERO, Color("8d6596"), "fur_shell")
	var head: Node3D = joint(root, "Head", Vector3(0, 0.65, 0))
	cube(head, "Skull", Vector3(0.48, 0.45, 0.48), Vector3.ZERO, Color("dddc93"))
	eyes(head, 0.14, -0.25)

static func _strider(root: Node3D) -> void:
	cube(root, "Body", Vector3(1, 0.84, 0.9), Vector3(0, 1.16, 0), Color("9d4850"), "fur_strider")
	for side in [-1, 1]:
		limb(root, "Leg" + str(0 if side < 0 else 1), Vector3(side * 0.26, 0.73, 0), Vector3(0.14, 0.73, 0.15), Color("764551"))
		for i in range(3): cube(root, "Bristle" + str(side) + str(i), Vector3(0.43, 0.028, 0.028), Vector3(side * 0.70, 1.10 + i * 0.12, -0.05), Color("bbad95"))
	var head: Node3D = joint(root, "Head", Vector3(0, 1.2, -0.46))
	eyes(head, 0.30, 0, 0.06)
	cube(head, "Mouth", Vector3(0.26, 0.055, 0.022), Vector3(0, -0.17, 0), Color("431e2c"))

static func _bird(root: Node3D, key: String, col: Color) -> void:
	var c: Color = Color("e1ded3") if key == "chicken" else col
	var flying: bool = key != "chicken"
	cube(root, "Body", Vector3(0.40, 0.47, 0.53), Vector3(0, 0.48, 0), c, "fur_feathers")
	var head: Node3D = joint(root, "Head", Vector3(0, 0.87, -0.20))
	cube(head, "Skull", Vector3(0.32, 0.39, 0.33), Vector3.ZERO, c)
	eyes(head, 0.105, -0.175, 0.025, Color("221f21"), 0, 0.65)
	cube(head, "Beak", Vector3(0.19, 0.10, 0.20), Vector3(0, -0.05, -0.22), Color("d8a13b"))
	if key == "chicken": cube(head, "Wattle", Vector3(0.10, 0.17, 0.09), Vector3(0, -0.19, -0.17), Color("b3372e"))
	for side in [-1, 1]:
		var wing: Node3D = joint(root, "Wing" + str(side), Vector3(side * 0.22, 0.65, 0))
		cube(wing, "Feathers", Vector3(0.59 if flying else 0.11, 0.08 if flying else 0.32, 0.43), Vector3(side * (0.27 if flying else 0.03), -0.04, 0), c.darkened(0.12))
		limb(root, "Leg" + str(0 if side < 0 else 1), Vector3(side * 0.11, 0.27, 0), Vector3(0.055, 0.24, 0.07), Color("c08d32"))
	if key == "bee":
		root.scale = Vector3(1.4, 0.9, 1.25)
		for i in range(3): cube(root, "Stripe" + str(i), Vector3(0.415, 0.49, 0.06), Vector3(0, 0.48, -0.17 + i * 0.16), Color("4e3820"))
	if key == "phantom": root.scale = Vector3(3.7, 0.8, 2.5)
	if key in ["allay", "vex"]:
		for side in [-1, 1]: limb(root, "Arm" + str(0 if side < 0 else 1), Vector3(side * 0.27, 0.61, -0.05), Vector3(0.10, 0.32, 0.10), c)

static func _squid(root: Node3D, key: String) -> void:
	var c := Color("304c61") if key != "glow_squid" else Color("369eab")
	cube(root, "Body", Vector3(0.85, 0.90, 0.85), Vector3(0, 0.8, 0), c, "fur_squid", 0.6 if key == "glow_squid" else 0.0)
	var head: Node3D = joint(root, "Head", Vector3(0, 0.7, -0.44))
	eyes(head, 0.26, 0)
	for i in range(8):
		var angle: float = i * TAU / 8.0
		var t: Node3D = limb(root, "Tentacle" + str(i), Vector3(cos(angle) * 0.36, 0.4, sin(angle) * 0.36), Vector3(0.14, 0.84, 0.14), c)
		t.rotation.z = cos(angle) * 0.35
	if key.contains("nautilus"):
		cube(root, "Shell", Vector3(1.18, 1.1, 0.94), Vector3(0, 1, 0.3), Color("bf9f73"), "bone_shell")

static func _fish(root: Node3D, key: String, col: Color) -> void:
	var c: Color = col
	var body: Vector3 = Vector3(0.27, 0.39, 0.88)
	if key.contains("guardian"): body = Vector3(1.0, 0.9, 1.0)
	if key == "pufferfish": body = Vector3(0.60, 0.58, 0.60)
	cube(root, "Body", body, Vector3(0, 0.5, 0), c, "fur_scales")
	var head: Node3D = joint(root, "Head", Vector3(0, 0.5, -body.z * 0.5 - 0.01))
	eyes(head, body.x * 0.35, 0, 0.08, Color("2b2821"), 0, 0.6)
	var tail: Node3D = joint(root, "Tail", Vector3(0, 0.5, body.z * 0.5))
	cube(tail, "Fin", Vector3(0.07, 0.46, 0.30), Vector3(0, 0, 0.10), c.darkened(0.23))
	for side in [-1, 1]: cube(root, "Fin" + str(side), Vector3(0.26, 0.05, 0.25), Vector3(side * body.x * 0.56, 0.47, 0.02), c.lightened(0.18))
	if key.contains("guardian"):
		for i in range(8): cube(root, "Spike" + str(i), Vector3(0.14, 0.38, 0.14), Vector3(cos(i * TAU / 8) * 0.56, 0.8, sin(i * TAU / 8) * 0.56), Color("cc8b43"))
	if key == "elder_guardian": root.scale *= 2.0

static func _wither(root: Node3D) -> void:
	var c := Color("35363b")
	cube(root, "Body", Vector3(0.51, 1.33, 0.46), Vector3(0, 0.45, 0), c, "bone")
	cube(root, "Shoulders", Vector3(2.25, 0.25, 0.35), Vector3(0, 1.04, 0), c, "bone")
	for i in range(3):
		var head: Node3D = joint(root, "Head" if i == 1 else "SideHead" + str(i), Vector3((i - 1) * 1.06, 1.49 if i == 1 else 1.20, 0))
		cube(head, "Skull", Vector3.ONE * (0.73 if i == 1 else 0.60), Vector3.ZERO, c, "bone")
		eyes(head, 0.18 if i == 1 else 0.14, -0.375 if i == 1 else -0.31, 0.04, Color("c9e2dd"), 1.2)
		cube(head, "Mouth", Vector3(0.30, 0.08, 0.022), Vector3(0, -0.19, -0.38 if i == 1 else -0.315), Color("b9c3bd"))
	for i in range(3): cube(root, "Rib" + str(i), Vector3(0.95 - i * 0.18, 0.11, 0.44), Vector3(0, 0.78 - i * 0.29, 0), c.lightened(0.06), "bone")
	var tail: Node3D = joint(root, "Tail", Vector3(0, -0.20, 0))
	for i in range(3): cube(tail, "Segment" + str(i), Vector3(0.23 - i * 0.045, 0.32, 0.24 - i * 0.035), Vector3(0, -0.19 - i * 0.24, i * 0.08), c, "bone")

static func _dragon(root: Node3D) -> void:
	var c := Color("201c26")
	var edge := Color("635c68")
	cube(root, "Body", Vector3(2.4, 2.1, 5.3), Vector3(0, 0.5, 0.7), c, "fur_dragon")
	for i in range(5): cube(root, "BackSpine" + str(i), Vector3(0.19, 0.55, 0.40), Vector3(0, 1.79, -1.25 + i * 0.93), edge)
	var neck_parent: Node3D = root
	for i in range(5):
		var neck: Node3D = joint(neck_parent, "Neck" + str(i), Vector3(0, 0.35, -2.5) if i == 0 else Vector3(0, 0, -0.89))
		cube(neck, "Segment", Vector3(0.94 - i * 0.04, 0.90 - i * 0.04, 1.12), Vector3(0, 0, -0.38), c, "fur_dragon")
		cube(neck, "Spine", Vector3(0.17, 0.41, 0.31), Vector3(0, 0.59, -0.34), edge)
		neck_parent = neck
	var head: Node3D = joint(neck_parent, "Head", Vector3(0, 0, -1.02))
	cube(head, "Skull", Vector3(1.40, 1.05, 1.55), Vector3(0, 0.10, -0.26), c, "fur_dragon")
	cube(head, "Snout", Vector3(1.08, 0.55, 1.5), Vector3(0, -0.17, -1.30), c)
	for side in [-1, 1]:
		cube(head, "Eye" + str(side), Vector3(0.25, 0.20, 0.05), Vector3(side * 0.49, 0.27, -1.055), Color("d782ff"), "eye", 3.0)
		cube(head, "Horn" + str(side), Vector3(0.22, 0.65, 0.27), Vector3(side * 0.48, 0.79, 0.08), edge)
		cube(head, "Nostril" + str(side), Vector3(0.13, 0.10, 0.036), Vector3(side * 0.34, -0.07, -2.065), Color("050507"))
	var jaw: Node3D = joint(head, "Jaw", Vector3(0, -0.37, -0.18))
	cube(jaw, "LowerJaw", Vector3(1.0, 0.23, 1.82), Vector3(0, -0.1, -0.98), c.lightened(0.08))
	for side in [-1, 1]:
		var wing: Node3D = joint(root, "Wing" + str(side), Vector3(side * 1.03, 1.05, -0.42))
		var bone: MeshInstance3D = cube(wing, "WingArm", Vector3(5.15, 0.30, 0.32), Vector3(side * 2.5, 0, 0), edge)
		bone.rotation.y = side * 0.16
		var tip: Node3D = joint(wing, "Tip", Vector3(side * 4.95, 0, -0.80))
		cube(tip, "WingFinger", Vector3(4.7, 0.15, 0.18), Vector3(side * 2.3, 0, 0), edge)
		# Triangulated membranes form recognizable swept wings, not solid slabs.
		var surface := SurfaceTool.new()
		surface.begin(Mesh.PRIMITIVE_TRIANGLES)
		var verts: Array[Vector3] = [Vector3.ZERO, Vector3(side * 5, 0, -0.8), Vector3(side * 9.5, 0, -0.8), Vector3(side * 5.8, 0, 3.25), Vector3(side * 2.7, 0, 3.5), Vector3(0, 0, 2.1)]
		for tri in [[0, 1, 4], [1, 3, 4], [1, 2, 3], [0, 4, 5]]:
			for idx in tri:
				surface.set_uv(Vector2(verts[idx].x / 10.0, verts[idx].z / 4.0))
				surface.add_vertex(verts[idx])
		surface.generate_normals()
		var membrane := MeshInstance3D.new()
		membrane.name = "Membrane"
		membrane.mesh = surface.commit()
		var mat: StandardMaterial3D = material(Color("443848"), "fur_wing").duplicate()
		mat.cull_mode = BaseMaterial3D.CULL_DISABLED
		membrane.material_override = mat
		wing.add_child(membrane)
		for j in range(3):
			var strut: MeshInstance3D = cube(wing, "Strut" + str(j), Vector3(0.11, 0.11, 3.8), Vector3(side * (2.0 + j * 1.8), -0.005, 1.25), edge)
			strut.rotation.y = -side * (0.35 + j * 0.24)
	for i in range(4):
		var side: int = -1 if i % 2 == 0 else 1
		var leg: Node3D = limb(root, "Leg" + str(i), Vector3(side * 1.10, 0.06, -0.9 if i < 2 else 2.38), Vector3(0.53, 1.2, 0.63), c)
		leg.rotation.x = 0.52 if i < 2 else -0.48
		cube(leg, "Foot", Vector3(0.67, 0.35, 1.05), Vector3(0, -1.24, -0.2), c)
		for j in range(3): cube(leg, "Claw" + str(j), Vector3(0.12, 0.18, 0.35), Vector3((j - 1) * 0.23, -1.30, -0.81), edge)
	var tail_parent: Node3D = root
	for i in range(9):
		var tail: Node3D = joint(tail_parent, "Tail" + str(i), Vector3(0, 0.4, 3.04) if i == 0 else Vector3(0, 0, 0.96))
		cube(tail, "Segment", Vector3(1.07 - i * 0.095, 0.93 - i * 0.078, 1.20), Vector3(0, 0, 0.43), c, "fur_dragon")
		cube(tail, "Spine", Vector3(0.14, 0.41 - i * 0.02, 0.28), Vector3(0, 0.64 - i * 0.046, 0.42), edge)
		tail_parent = tail

static func _crystal(root: Node3D) -> void:
	cube(root, "Base", Vector3(1.5, 0.25, 1.5), Vector3(0, 0.13, 0), Color("373a40"), "bone")
	var spin: Node3D = joint(root, "CrystalSpin", Vector3(0, 1.1, 0))
	var core: MeshInstance3D = cube(spin, "Core", Vector3.ONE * 0.65, Vector3.ZERO, Color("ef73d7"), "eye", 2.5)
	core.rotation = Vector3(0.7, 0.5, 0.7)
	for i in range(2):
		var cage: Node3D = joint(spin, "Cage" + str(i), Vector3.ZERO)
		cage.rotation = Vector3(0.65 + i * 0.8, 0.45 + i, 0.55)
		for side in [-1, 1]:
			for side2 in [-1, 1]:
				cube(cage, "X" + str(side) + str(side2), Vector3(1.2, 0.055, 0.055), Vector3(0, side * 0.6, side2 * 0.6), Color("efe4f2"), "eye", 0.5)
				cube(cage, "Y" + str(side) + str(side2), Vector3(0.055, 1.2, 0.055), Vector3(side * 0.6, 0, side2 * 0.6), Color("efe4f2"), "eye", 0.5)
				cube(cage, "Z" + str(side) + str(side2), Vector3(0.055, 0.055, 1.2), Vector3(side * 0.6, side2 * 0.6, 0), Color("efe4f2"), "eye", 0.5)

static func animate(root: Node3D, t: float, speed: float, attacking: float = 0.0, hurt: float = 0.0) -> void:
	var key: String = str(root.get_meta("key", "pig"))
	var walk: float = minf(speed / 2.0, 1.4)
	var phase: float = t * (7.0 if key != "ender_dragon" else 2.5)
	for part in root.get_children():
		if not part is Node3D: continue
		var label: String = str(part.name)
		if label.begins_with("Leg"):
			var idx: int = label.trim_prefix("Leg").to_int()
			part.rotation.x = sin(phase + (PI if idx in [1, 2] else 0.0)) * 0.70 * walk
		elif label.begins_with("Arm"):
			var idx: int = label.trim_prefix("Arm").to_int()
			var base: float = -1.25 if key in ["zombie", "drowned", "husk"] else 0.0
			if key in ["villager", "witch", "wandering_trader", "pillager", "vindicator", "evoker"]: base = -0.78
			part.rotation.x = base + sin(phase + (PI if idx == 0 else 0.0)) * 0.5 * walk - attacking * 1.2
		elif label.begins_with("Wing"):
			var side: int = -1 if label.ends_with("-1") else 1
			part.rotation.z = side * (sin(t * (3.2 if key == "ender_dragon" else 11.0)) * (0.52 if key == "ender_dragon" else 0.85) + 0.16)
		elif label.begins_with("Tentacle"):
			part.rotation.x = sin(t * 2.1 + label.to_int()) * 0.33
		elif label.begins_with("RodPivot"):
			var idx: int = label.trim_prefix("RodPivot").to_int()
			part.rotation.y = t * (1.3 if idx < 4 else -0.95) + idx * TAU / 4.0
		elif label.begins_with("SpiderLeg"):
			part.rotation.z = sin(phase + label.to_int()) * 0.17 * walk
		elif label == "Tail":
			part.rotation.y = sin(t * 4.0) * 0.35
		elif label == "Lid":
			part.position.y = 0.78 + (sin(t * 1.6) + 1.0) * 0.19 + attacking * 0.2
		elif label == "CrystalSpin":
			part.rotation.y = t * 0.72
			part.position.y = 1.14 + sin(t * 2.0) * 0.13
	if key in ["slime", "magma_cube", "sulfur_cube"]:
		root.scale.y = 1.0 + sin(t * 5.5) * 0.12 * maxf(0.3, walk)
	if key == "ender_dragon":
		var node: Node3D = root.get_node_or_null("Neck0")
		for i in range(5):
			if node == null: break
			node.rotation.y = sin(t * 1.7 - i * 0.42) * 0.075
			node.rotation.x = sin(t * 2.0 - i * 0.25) * 0.055
			if i == 4:
				var jaw: Node3D = node.get_node_or_null("Head/Jaw")
				if jaw: jaw.rotation.x = 0.13 + maxf(0.0, sin(t * 1.7)) * 0.18 + attacking * 0.45
			node = node.get_node_or_null("Neck" + str(i + 1))
		node = root.get_node_or_null("Tail0")
		for i in range(9):
			if node == null: break
			node.rotation.y = sin(t * 1.8 - i * 0.35) * 0.1
			node.rotation.x = sin(t * 1.6 - i * 0.25) * 0.035
			node = node.get_node_or_null("Tail" + str(i + 1))
	root.rotation.z = sin(hurt * 25.0) * hurt * 0.3
