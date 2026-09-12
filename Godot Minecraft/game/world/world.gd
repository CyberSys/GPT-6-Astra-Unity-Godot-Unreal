class_name VoxelWorld
extends Node3D
## Packed, deterministic voxel terrain. Mesh building runs on two worker jobs.

signal block_changed(position: Vector3i, old_id: int, new_id: int)
signal chunk_loaded(coordinate: Vector2i)
signal dimension_changed(dimension_name: String)

const CHUNK := 16
const MIN_Y := -32
const MAX_Y := 111
const HEIGHT := MAX_Y - MIN_Y + 1
const SEA_LEVEL := 13
const HALO := 18
const DIRECTIONS := [Vector3i(1,0,0), Vector3i(-1,0,0), Vector3i(0,1,0), Vector3i(0,-1,0), Vector3i(0,0,1), Vector3i(0,0,-1)]
const NORMALS := [Vector3.RIGHT, Vector3.LEFT, Vector3.UP, Vector3.DOWN, Vector3.BACK, Vector3.FORWARD]
const FACE_VERTICES := [
	[Vector3(1,0,1), Vector3(1,0,0), Vector3(1,1,0), Vector3(1,1,1)],
	[Vector3(0,0,0), Vector3(0,0,1), Vector3(0,1,1), Vector3(0,1,0)],
	[Vector3(0,1,1), Vector3(1,1,1), Vector3(1,1,0), Vector3(0,1,0)],
	[Vector3(0,0,0), Vector3(1,0,0), Vector3(1,0,1), Vector3(0,0,1)],
	[Vector3(0,0,1), Vector3(1,0,1), Vector3(1,1,1), Vector3(0,1,1)],
	[Vector3(1,0,0), Vector3(0,0,0), Vector3(0,1,0), Vector3(1,1,0)]
]
const TRIANGLES := [0, 2, 1, 0, 3, 2]
const FACE_SHADE := [0.82, 0.82, 1.0, 0.50, 0.70, 0.70]

var registry
var seed_value: int = 262026
var dimension: String = "overworld"
var render_distance: int = 4
var follow_target: Node3D
var chunks: Dictionary = {}
var edits: Dictionary = {"overworld": {}, "nether": {}, "end": {}}
var structure_positions: Dictionary = {}
var end_crystal_positions: Array[Vector3] = []
var end_center := Vector3(0,29,0)
var dragon_defeated := false
var terrain_noise := FastNoiseLite.new()
var detail_noise := FastNoiseLite.new()
var climate_noise := FastNoiseLite.new()
var humidity_noise := FastNoiseLite.new()
var cave_noise := FastNoiseLite.new()
var ridge_noise := FastNoiseLite.new()
var _ids: Dictionary = {}
var _solid := PackedByteArray()
var _transparent := PackedByteArray()
var _fluid := PackedByteArray()
var _cross := PackedByteArray()
var _uv: Array = []
var _shapes: Array[String] = []
var _structures: Dictionary = {"overworld": {}, "nether": {}, "end": {}}
var _pending: Array[Vector2i] = []
var _dirty: Dictionary = {}
var _jobs: Dictionary = {}
var _generation := 0
var _stream_clock := 0.0
var _last_center := Vector2i(1000000,1000000)
var _last_render_distance := 4
var _stopping := false
var _fluid_queue: Array[Dictionary] = []
var _fluid_clock := 0.0

func setup(block_registry, world_seed: int) -> void:
	# A seed reload must never mutate noise resources while old workers read them.
	_generation += 1
	for job in _jobs.values(): WorkerThreadPool.wait_for_task_completion(int(job))
	_jobs.clear()
	_clear_chunks()
	_pending.clear()
	_dirty.clear()
	_fluid_queue.clear()
	_ids.clear()
	_uv.clear()
	_shapes.clear()
	_structures = {"overworld":{},"nether":{},"end":{}}
	structure_positions.clear()
	_last_center = Vector2i(1000000,1000000)
	_stopping = false
	registry = block_registry
	seed_value = world_seed
	_configure_noise(terrain_noise, world_seed, 0.005, 4)
	_configure_noise(detail_noise, world_seed + 317, 0.026, 3)
	_configure_noise(climate_noise, world_seed + 743, 0.0045, 2)
	_configure_noise(humidity_noise, world_seed + 1663, 0.0055, 3)
	_configure_noise(cave_noise, world_seed + 9127, 0.052, 2)
	_configure_noise(ridge_noise, world_seed + 4113, 0.012, 3)
	_cache_registry()
	_generate_structures()
	set_process(true)

func _configure_noise(noise: FastNoiseLite, world_seed: int, frequency: float, octaves: int) -> void:
	noise.seed = world_seed
	noise.frequency = frequency
	noise.noise_type = FastNoiseLite.TYPE_SIMPLEX_SMOOTH
	noise.fractal_type = FastNoiseLite.FRACTAL_FBM
	noise.fractal_octaves = octaves

func _cache_registry() -> void:
	var count: int = registry.blocks.size()
	_solid.resize(count)
	_transparent.resize(count)
	_fluid.resize(count)
	_cross.resize(count)
	for i in count:
		var definition: Dictionary = registry.block(i)
		var block_name: String = str(definition.get("key", "air"))
		_ids[block_name] = i
		var shape_name: String = str(definition.get("shape", ""))
		if block_name in ["chest","trapped_chest","ender_chest","copper_chest","bed","lantern","nether_portal","end_portal","end_gateway","end_portal_frame","end_portal_frame_filled"]: shape_name = block_name
		_shapes.append(shape_name)
		_solid[i] = int(definition.get("solid", i != 0))
		_transparent[i] = int(definition.get("transparent", false))
		_fluid[i] = int(definition.get("fluid", false))
		_cross[i] = int(block_name in ["short_grass", "tall_grass", "fern", "dandelion", "poppy", "cornflower", "blue_orchid", "pink_petals", "torch", "soul_torch", "wheat", "carrots", "potatoes", "nether_wart", "crimson_fungus", "warped_fungus", "sugar_cane"] or block_name.ends_with("_sapling") or definition.get("pattern","") in ["plant","sapling","torch"])
		var faces: Array[Rect2] = []
		for face in 6:
			faces.append(registry.face_uv(i, face))
		_uv.append(faces)
	_ids["crimson_stem"] = registry.id("crimson_log")
	_ids["warped_stem"] = registry.id("warped_log")
	if not _ids.has("nether_wart_block"): _ids["nether_wart_block"] = registry.id("crimson_leaves")
	if not _ids.has("warped_wart_block"): _ids["warped_wart_block"] = registry.id("warped_leaves")
	if not _ids.has("terracotta"): _ids["terracotta"] = registry.id("orange_terracotta")

func _id(block_name: String, fallback: String = "stone") -> int:
	return int(_ids.get(block_name, _ids.get(fallback, 1)))

func _hash(x: int, z: int, salt: int = 0) -> int:
	var n: int = (x * 374761393 + z * 668265263 + seed_value * 69069 + salt * 1274126177) & 0x7fffffff
	n = ((n ^ (n >> 13)) * 1274126177) & 0x7fffffff
	return (n ^ (n >> 16)) & 0x7fffffff

func chunk_coordinate(p: Vector3i) -> Vector2i:
	return Vector2i(floori(float(p.x) / CHUNK), floori(float(p.z) / CHUNK))

func _index(x: int, y: int, z: int) -> int:
	return x + z * CHUNK + (y - MIN_Y) * CHUNK * CHUNK

func _halo_index(x: int, y: int, z: int) -> int:
	return x + z * HALO + (y - MIN_Y) * HALO * HALO

func surface_height(x: int, z: int) -> int:
	return _height(x, z, dimension)

func _height(x: int, z: int, dim: String) -> int:
	if dim == "nether":
		var floor_h := 12.0 + terrain_noise.get_noise_2d(x * 2.3, z * 2.3) * 22.0 + detail_noise.get_noise_2d(x,z) * 7.0
		if Vector2(x,z).length() < 12.0:
			floor_h = lerpf(23.0, floor_h, smoothstep(6.0,12.0,Vector2(x,z).length()))
		return clampi(roundi(floor_h), 1, 37)
	if dim == "end":
		var radial: float = Vector2(x,z).length()
		if radial < 69.0 + terrain_noise.get_noise_2d(x * 3.0,z * 3.0) * 10.0:
			return roundi(26.0 + detail_noise.get_noise_2d(x,z) * 5.0 - maxf(0.0,radial - 51.0) * 0.25)
		if radial < 155.0:
			return MIN_Y - 1
		var islands: float = terrain_noise.get_noise_2d(x * 3.1,z * 3.1)
		if islands > -0.03 or Vector2(x-230,z).length() < 39:
			return roundi(27.0 + detail_noise.get_noise_2d(x,z) * 10.0)
		return MIN_Y - 1
	var continental := terrain_noise.get_noise_2d(x,z)
	var erosion := detail_noise.get_noise_2d(x,z)
	var mountain := maxf(0.0, ridge_noise.get_noise_2d(x,z) + 0.18)
	var h := 19.0 + continental * 31.0 + erosion * 7.0 + pow(mountain * 1.6, 2.8) * 34.0
	# A gentle, grassy spawn basin opens onto village, lake and wooded hills.
	var spawn_distance: float = Vector2(x,z).length()
	if spawn_distance < 85:
		h = lerpf(20.0 + erosion * 4.0, h, smoothstep(23.0,95.0,spawn_distance))
	var lake: float = Vector2((x+33) * 0.9, (z+35) * 1.25).length()
	if lake < 19:
		h = lerpf(9.0, h, smoothstep(10.0,19.0,lake))
	# Narrow drainage channels meander between large biome regions.
	if spawn_distance > 85:
		var river := absf(terrain_noise.get_noise_2d(x+957,z-1430))
		if river < 0.052: h = lerpf(9.0,h,smoothstep(0.018,0.052,river))
	# Flatten village lots while retaining surrounding natural landforms.
	if x > 10 and x < 44 and z > -46 and z < -7:
		h = lerpf(20.0, h, clampf(minf(minf(x-10,44-x),minf(z+46,-7-z)) / -5.0 + 1.0,0.0,1.0))
	return clampi(roundi(h), -9, 86)

func biome_at_position(p: Vector3i) -> String:
	if dimension=="overworld" and p.y<8:
		var underground := humidity_noise.get_noise_2d(p.x*2,p.z*2)
		if underground>0.33 and p.y< -8: return "Sulfur Caves"
		if underground< -0.33 and p.y< -10: return "Deep Dark"
		if underground>0.10: return "Lush Caves"
		if underground< -0.1: return "Dripstone Caves"
	return biome_at(p.x,p.z)

func biome_at(x: int, z: int) -> String:
	return _biome(x,z,dimension)

func _biome(x: int, z: int, dim: String) -> String:
	if dim == "end":
		return "The End" if Vector2(x,z).length() < 130 else "End Highlands"
	var heat := climate_noise.get_noise_2d(x,z)
	var wet := humidity_noise.get_noise_2d(x,z)
	if dim == "nether":
		var sector := posmod(floori(float(x) / 65.0) + floori(float(z) / 72.0) * 2, 5)
		return ["Nether Wastes", "Crimson Forest", "Warped Forest", "Soul Sand Valley", "Basalt Deltas"][sector]
	var h := _height(x,z,"overworld")
	if Vector2(x,z).length()>85 and absf(terrain_noise.get_noise_2d(x+957,z-1430))<0.035 and h<=SEA_LEVEL:
		return "Frozen River" if heat< -0.24 else "River"
	if h < SEA_LEVEL - 3:
		return "Frozen Ocean" if heat < -0.30 else ("Warm Ocean" if heat > 0.30 else "Ocean")
	if h <= SEA_LEVEL + 1:
		return "Beach"
	if Vector2(x,z).length() < 60:
		return "Forest" if x < -8 and z > -12 else "Plains"
	if h > 57:
		return "Frozen Peaks" if heat < 0 else "Stony Peaks"
	if h > 43:
		return "Cherry Grove" if wet > 0.05 else "Meadow"
	if heat > 0.28:
		if wet < -0.22: return "Badlands"
		if wet < 0.05: return "Desert"
		if wet > 0.30: return "Bamboo Jungle"
		return "Savanna"
	if heat < -0.24:
		return "Snowy Taiga" if wet > -0.1 else "Snowy Plains"
	if heat < -0.12 and wet > 0.1: return "Taiga"
	if wet > 0.33: return "Dark Forest"
	if wet > 0.21: return "Jungle"
	if wet > 0.10: return "Birch Forest"
	if wet > -0.02: return "Forest"
	if wet < -0.31: return "Pale Garden"
	if h < 20 and wet < -0.18: return "Swamp"
	return "Plains"

func _column_materials(x: int, z: int, dim: String, biome: String) -> Array[int]:
	if dim == "end": return [_id("end_stone"), _id("end_stone"), _id("end_stone")]
	if dim == "nether":
		var top := "netherrack"
		if biome == "Crimson Forest": top = "crimson_nylium"
		elif biome == "Warped Forest": top = "warped_nylium"
		elif biome == "Soul Sand Valley": top = "soul_sand"
		elif biome == "Basalt Deltas": top = "basalt"
		return [_id(top,"netherrack"), _id("netherrack"), _id("netherrack")]
	var top_name := "grass"
	var soil_name := "dirt"
	if biome in ["Desert", "Beach", "Warm Ocean", "Ocean", "River", "Frozen River"]:
		top_name = "sand"
		soil_name = "sandstone"
	elif biome == "Badlands":
		top_name = "red_sand"
		soil_name = "terracotta"
	elif biome in ["Snowy Taiga", "Snowy Plains", "Frozen Peaks", "Frozen Ocean"]:
		top_name = "snow_block"
	elif biome == "Stony Peaks":
		top_name = "stone"
	elif biome == "Swamp":
		top_name = "mud"
	elif biome in ["Taiga", "Dark Forest"]:
		top_name = "podzol"
	return [_id(top_name,"grass"), _id(soil_name,"dirt"), _id("stone")]

func _natural_block(x: int, y: int, z: int, dim: String, h: int, biome: String, mats: Array[int]) -> int:
	if y > MAX_Y: return 0
	if dim == "end":
		if h < MIN_Y: return 0
		var thickness := 12 + int(maxf(0, 55 - Vector2(x,z).length()) * 0.20)
		return mats[0] if y <= h and y > h - thickness else 0
	if y <= MIN_Y: return _id("bedrock")
	if dim == "nether":
		if y >= 91: return _id("bedrock") if y == 94 else (_id("netherrack") if y < 94 else 0)
		var ceiling := 67 + roundi(detail_noise.get_noise_2d(x * 1.7,z * 1.7) * 15)
		if y >= ceiling and y < 94:
			if y == ceiling and _hash(x,z,8) % 37 < 5: return _id("glowstone")
			return _id("netherrack")
		var pillar_noise := cave_noise.get_noise_3d(x * 0.65,y * 0.45,z * 0.65)
		if y > h and y < ceiling:
			if pillar_noise > 0.49 and Vector2(x,z).length() > 12: return _id("basalt","netherrack") if biome == "Basalt Deltas" else _id("netherrack")
			return _id("lava") if y <= 8 else 0
		if y == h: return mats[0]
		var ore_hash := _hash(x + y * 113,z,19) % 1500
		if ore_hash < 23: return _id("nether_quartz_ore","quartz_ore")
		if ore_hash < 33: return _id("nether_gold_ore","gold_ore")
		if y < 5 and ore_hash < 37: return _id("ancient_debris","netherrack")
		return mats[2]
	if y > h:
		if y <= SEA_LEVEL:
			return _id("ice","water") if y == SEA_LEVEL and biome in ["Frozen Ocean","Frozen River"] else _id("water")
		return 0
	if y == h: return mats[0]
	if y > h - 4: return mats[1]
	# Two intersecting noise fields make tunnels and chambers, sealed below oceans.
	if y < h - 5:
		var cave := cave_noise.get_noise_3d(x,y,z)
		var tunnel := absf(cave_noise.get_noise_3d(x + 212,y * 1.45,z - 491))
		if cave > 0.42 or (tunnel < 0.038 and cave > 0.04):
			return _id("lava") if y < -23 else 0
	var ore := _hash(x + y * 733,z,7) % 2000
	if y < -14 and ore < 15: return _id("diamond_ore")
	if y < 0 and ore < 22: return _id("redstone_ore")
	if y < 4 and ore < 30: return _id("lapis_ore")
	if y < 10 and ore < 39: return _id("gold_ore")
	if ore < 78: return _id("iron_ore")
	if y > 0 and ore < 105: return _id("copper_ore")
	if ore < 140: return _id("coal_ore")
	if h > 40 and ore == 141: return _id("emerald_ore")
	if y < -12:
		var underground := humidity_noise.get_noise_2d(x * 2,z * 2)
		if underground > 0.33 and posmod(y,7) < 2: return _id("sulfur","deepslate")
		if underground > 0.33 and posmod(y,7) == 3: return _id("cinnabar","deepslate")
		if underground < -0.33 and y == -14: return _id("sculk","deepslate")
		return _id("deepslate","stone")
	return mats[2]

func get_block(p: Vector3i) -> int:
	if p.y < MIN_Y: return _id("bedrock") if dimension != "end" else 0
	if p.y > MAX_Y: return 0
	var key := _serialize(p)
	if edits.get(dimension, {}).has(key): return int(edits[dimension][key])
	var c := chunk_coordinate(p)
	if chunks.has(c):
		var data: PackedInt32Array = chunks[c]["data"]
		return data[_index(posmod(p.x,CHUNK),p.y,posmod(p.z,CHUNK))]
	var template: Dictionary = _structures.get(dimension, {}).get(c,{})
	if template.has(p): return int(template[p])
	var biome := _biome(p.x,p.z,dimension)
	return _natural_block(p.x,p.y,p.z,dimension,_height(p.x,p.z,dimension),biome,_column_materials(p.x,p.z,dimension,biome))

func set_block(p: Vector3i, block_id: int) -> void:
	if p.y < MIN_Y or p.y > MAX_Y or block_id < 0 or block_id >= _solid.size(): return
	var old := get_block(p)
	if old == block_id: return
	if not edits.has(dimension): edits[dimension] = {}
	edits[dimension][_serialize(p)] = block_id
	var c := chunk_coordinate(p)
	if chunks.has(c):
		var data: PackedInt32Array = chunks[c]["data"]
		data[_index(posmod(p.x,CHUNK),p.y,posmod(p.z,CHUNK))] = block_id
		chunks[c]["data"] = data
	_dirty[c] = true
	for d in [Vector3i(1,0,0),Vector3i(-1,0,0),Vector3i(0,0,1),Vector3i(0,0,-1)]:
		var neighbor := chunk_coordinate(p+d)
		if neighbor != c and chunks.has(neighbor): _dirty[neighbor] = true
	if _fluid[block_id] == 1:
		_fluid_queue.append({"p":p,"id":block_id,"depth":0})
	block_changed.emit(p,old,block_id)

func _serialize(p: Vector3i) -> String:
	return "%d,%d,%d" % [p.x,p.y,p.z]

func _deserialize(text: String) -> Vector3i:
	var parts := text.split(",")
	if parts.size() != 3: return Vector3i.ZERO
	return Vector3i(int(parts[0]),int(parts[1]),int(parts[2]))

func export_edits() -> Dictionary:
	return edits.duplicate(true)

func import_edits(data: Dictionary) -> void:
	for dim in ["overworld","nether","end"]:
		edits[dim] = data.get(dim,{}).duplicate(true)
	rebuild_all()

func raycast(origin: Vector3, direction: Vector3, reach: float, include_fluids: bool = false) -> Dictionary:
	var ray := direction.normalized()
	var cell := Vector3i(floori(origin.x),floori(origin.y),floori(origin.z))
	var step := Vector3i(signi(int(signf(ray.x))),signi(int(signf(ray.y))),signi(int(signf(ray.z))))
	var delta := Vector3(INF if absf(ray.x)<0.000001 else absf(1.0/ray.x), INF if absf(ray.y)<0.000001 else absf(1.0/ray.y), INF if absf(ray.z)<0.000001 else absf(1.0/ray.z))
	var boundary := Vector3(cell) + Vector3(1 if step.x>0 else 0,1 if step.y>0 else 0,1 if step.z>0 else 0)
	var next := Vector3(INF if step.x==0 else (boundary.x-origin.x)/ray.x, INF if step.y==0 else (boundary.y-origin.y)/ray.y, INF if step.z==0 else (boundary.z-origin.z)/ray.z)
	var distance := 0.0
	var normal := Vector3i.ZERO
	while distance <= reach:
		var block_id := get_block(cell)
		if block_id != 0 and (include_fluids or _fluid[block_id] == 0):
			return {"hit":true,"pos":cell,"normal":normal,"id":block_id,"distance":distance}
		if next.x <= next.y and next.x <= next.z:
			distance = next.x
			next.x += delta.x
			cell.x += step.x
			normal = Vector3i(-step.x,0,0)
		elif next.y <= next.z:
			distance = next.y
			next.y += delta.y
			cell.y += step.y
			normal = Vector3i(0,-step.y,0)
		else:
			distance = next.z
			next.z += delta.z
			cell.z += step.z
			normal = Vector3i(0,0,-step.z)
	return {"hit":false,"pos":cell,"normal":normal,"id":0,"distance":reach}

func explode(center: Vector3, radius: float) -> void:
	var size := ceili(radius)
	var origin := Vector3i(floori(center.x),floori(center.y),floori(center.z))
	for x in range(-size,size+1):
		for z in range(-size,size+1):
			for y in range(-size,size+1):
				var p := origin + Vector3i(x,y,z)
				if Vector3(p).distance_to(center) > radius * (0.85 + float(_hash(p.x+p.y,p.z,31)%20)/100.0): continue
				var current := get_block(p)
				if current == 0 or current in [_id("bedrock"),_id("obsidian"),_id("end_portal_frame"),_id("end_portal_frame_filled")]: continue
				set_block(p,0)

func change_dimension(name_string: String, at: Vector3) -> void:
	if name_string not in ["overworld","nether","end"]: return
	_generation += 1
	dimension = name_string
	_clear_chunks()
	_pending.clear()
	_dirty.clear()
	_fluid_queue.clear()
	_last_center = Vector2i(1000000,1000000)
	if is_instance_valid(follow_target): follow_target.position = at
	dimension_changed.emit(dimension)

func ensure_spawn(at: Vector3) -> Vector3:
	var x := floori(at.x)
	var z := floori(at.z)
	if dimension == "end" and _height(x,z,dimension) < MIN_Y:
		x = 47
		z = 0
	var requested := Vector3i(x,floori(at.y),z)
	var open_request := at.y > MIN_Y+2 and at.y != 0 and _solid[get_block(requested)]==0 and _solid[get_block(requested+Vector3i.UP)]==0
	var y := at.y if open_request else float(_height(x,z,dimension)+1)
	if dimension == "overworld" and not open_request: y = maxf(y,SEA_LEVEL+2)
	if dimension == "nether": y = clampf(y,17,48)
	var safe := Vector3(x+0.5,y,z+0.5)
	# Clear headroom and supply a small platform when the requested destination is unsafe.
	var base := Vector3i(x,floori(y)-1,z)
	if get_block(base) == 0 or _fluid[get_block(base)] == 1 or dimension == "nether":
		for dx in range(-2,3):
			for dz in range(-2,3):
				set_block(base+Vector3i(dx,0,dz),_id("obsidian") if dimension != "overworld" else _id("grass"))
				for dy in range(1,4): set_block(base+Vector3i(dx,dy,dz),0)
	else:
		for dy in range(1,4):
			if get_block(base+Vector3i(0,dy,0)) != 0: set_block(base+Vector3i(0,dy,0),0)
	var c := chunk_coordinate(Vector3i(x,0,z))
	_update_stream(c)
	for dx in range(-1,2):
		for dz in range(-1,2):
			var coord := c+Vector2i(dx,dz)
			if chunks.has(coord) and not _dirty.has(coord): continue
			var result := _build_chunk(coord,dimension,edits[dimension].duplicate(true),c,render_distance)
			_install_chunk(coord,result)
			_dirty.erase(coord)
	_update_stream(c)
	return safe

func rebuild_all() -> void:
	for c in chunks: _dirty[c] = true

func _clear_chunks() -> void:
	for c in chunks:
		var node: Node3D = chunks[c]["node"]
		remove_child(node)
		node.queue_free()
	chunks.clear()

func _process(delta: float) -> void:
	if registry == null or _stopping: return
	_stream_clock += delta
	_fluid_clock += delta
	if _fluid_clock > 0.24:
		_fluid_clock = 0.0
		_tick_fluids()
	if is_instance_valid(follow_target) and _stream_clock > 0.3:
		_stream_clock = 0.0
		var c := chunk_coordinate(Vector3i(floori(follow_target.position.x),0,floori(follow_target.position.z)))
		if c != _last_center or render_distance != _last_render_distance: _update_stream(c)
	if _jobs.size() >= 2: return
	for c in _dirty.keys():
		if _has_job(c): continue
		_dirty.erase(c)
		_queue_job(c)
		return
	while not _pending.is_empty():
		var c: Vector2i = _pending.pop_front()
		if chunks.has(c) or _has_job(c): continue
		_queue_job(c)
		return

func _update_stream(center: Vector2i) -> void:
	_last_center = center
	_last_render_distance = render_distance
	_pending.clear()
	var radius := clampi(render_distance,2,10)
	for x in range(-radius,radius+1):
		for z in range(-radius,radius+1):
			if x*x+z*z > radius*radius+radius: continue
			var c := center+Vector2i(x,z)
			if not chunks.has(c): _pending.append(c)
	_pending.sort_custom(func(a: Vector2i,b: Vector2i): return a.distance_squared_to(center)<b.distance_squared_to(center))
	for c in chunks.keys():
		if maxi(absi(c.x-center.x),absi(c.y-center.y)) > radius+2:
			var node: Node3D = chunks[c]["node"]
			remove_child(node)
			node.queue_free()
			chunks.erase(c)
		elif _foliage_visibility_changed(chunks[c]):
			_dirty[c] = true

func _inside_coverage(c: Vector2i, center: Vector2i, radius: int) -> bool:
	var offset := c-center
	var distance_limit := clampi(radius,2,10)
	return offset.x*offset.x+offset.y*offset.y <= distance_limit*distance_limit+distance_limit

func _foliage_visibility_changed(chunk_data: Dictionary) -> bool:
	for dependency: Vector2i in chunk_data.get("foliage_dependencies",[]):
		if _inside_coverage(dependency,chunk_data["coverage_center"],chunk_data["coverage_radius"]) != _inside_coverage(dependency,_last_center,render_distance):
			return true
	return false

func _job_key(c: Vector2i) -> String:
	return "%d:%d:%d" % [_generation,c.x,c.y]

func _has_job(c: Vector2i) -> bool:
	return _jobs.has(_job_key(c))

func _queue_job(c: Vector2i) -> void:
	var key := _job_key(c)
	var snapshot: Dictionary = edits[dimension].duplicate(true)
	var job := WorkerThreadPool.add_task(_worker.bind(c,dimension,_generation,key,snapshot,_last_center,render_distance),false,"Voxel chunk")
	_jobs[key] = job

func _worker(c: Vector2i, dim: String, generation: int, key: String, snapshot: Dictionary, view_center: Vector2i, view_radius: int) -> void:
	var result := _build_chunk(c,dim,snapshot,view_center,view_radius)
	_receive_chunk.call_deferred(c,generation,key,result)

func _receive_chunk(c: Vector2i, generation: int, key: String, result: Dictionary) -> void:
	if _jobs.has(key):
		WorkerThreadPool.wait_for_task_completion(int(_jobs[key]))
		_jobs.erase(key)
	if _stopping or generation != _generation: return
	_install_chunk(c,result)
	if _foliage_visibility_changed(result): _dirty[c] = true

func _build_chunk(c: Vector2i, dim: String, snapshot: Dictionary, view_center: Vector2i, view_radius: int) -> Dictionary:
	var halo := PackedInt32Array()
	halo.resize(HALO*HALO*HEIGHT)
	var origin := Vector3i(c.x*CHUNK-1,0,c.y*CHUNK-1)
	for x in HALO:
		for z in HALO:
			var wx := origin.x+x
			var wz := origin.z+z
			var h := _height(wx,wz,dim)
			var biome := _biome(wx,wz,dim)
			var mats := _column_materials(wx,wz,dim,biome)
			var highest := maxi(h,SEA_LEVEL) if dim == "overworld" else (94 if dim == "nether" else h)
			for y in range(MIN_Y,mini(highest,MAX_Y)+1):
				halo[_halo_index(x,y,z)] = _natural_block(wx,y,wz,dim,h,biome,mats)
	var canopy_owners: Dictionary = {}
	_populate_vegetation(halo,origin,dim,canopy_owners)
	if dim=="overworld": _decorate_caves(halo,origin)
	for nx in range(c.x-1,c.x+2):
		for nz in range(c.y-1,c.y+2):
			var template: Dictionary = _structures[dim].get(Vector2i(nx,nz),{})
			for p: Vector3i in template:
				_stamp(halo,origin,p,int(template[p]))
	for key in snapshot:
		var p := _deserialize(str(key))
		if _stamp(halo,origin,p,int(snapshot[key])):
			canopy_owners.erase(_halo_index(p.x-origin.x,p.y,p.z-origin.z))
	var data := PackedInt32Array()
	data.resize(CHUNK*CHUNK*HEIGHT)
	for y in range(MIN_Y,MAX_Y+1):
		for z in CHUNK:
			for x in CHUNK:
				data[_index(x,y,z)] = halo[_halo_index(x+1,y,z+1)]
	return _mesh_data(halo,data,canopy_owners,view_center,view_radius)

func _stamp(halo: PackedInt32Array, origin: Vector3i, p: Vector3i, block_id: int, only_air: bool = false) -> bool:
	var x := p.x-origin.x
	var z := p.z-origin.z
	if x<0 or x>=HALO or z<0 or z>=HALO or p.y<MIN_Y or p.y>MAX_Y: return false
	var i := _halo_index(x,p.y,z)
	if not only_air or halo[i] == 0:
		halo[i] = block_id
		return true
	return false

func _populate_vegetation(halo: PackedInt32Array, origin: Vector3i, dim: String, canopy_owners: Dictionary) -> void:
	# Tree origins are anchored to a global lattice, including adjoining chunks.
	for gx in range(floori(float(origin.x-5)/7),floori(float(origin.x+HALO+5)/7)+1):
		for gz in range(floori(float(origin.z-5)/7),floori(float(origin.z+HALO+5)/7)+1):
			var chance := _hash(gx,gz,102)
			var x := gx*7 + chance%5
			var z := gz*7 + (chance/7)%5
			var h := _height(x,z,dim)
			var biome := _biome(x,z,dim)
			if dim == "end":
				if Vector2(x,z).length()>160 and h>MIN_Y and chance%4==0:
					for y in range(h+1,h+4+chance%3): _stamp(halo,origin,Vector3i(x,y,z),_id("chorus_plant","purpur"))
					_stamp(halo,origin,Vector3i(x+1,h+3,z),_id("chorus_flower","purpur"))
				continue
			if dim == "nether":
				if biome in ["Crimson Forest","Warped Forest"] and h>9 and chance%3!=0:
					var warped := biome == "Warped Forest"
					_tree(halo,origin,x,h+1,z,"warped" if warped else "crimson",4+chance%3,2,canopy_owners)
				continue
			if h<=SEA_LEVEL+1 or h>65: continue
			if x>8 and x<47 and z> -49 and z< -5: continue
			if Vector2(x,z).length()<10: continue
			if biome in ["Desert","Badlands"]:
				if chance%4==0:
					for y in range(h+1,h+3+chance%2): _stamp(halo,origin,Vector3i(x,y,z),_id("cactus","oak_log"))
				continue
			var threshold := 12 if biome in ["Plains","Meadow","Snowy Plains","Savanna"] else 78
			if chance%100>threshold: continue
			var species := "oak"
			if biome in ["Taiga","Snowy Taiga"]: species = "spruce"
			elif biome == "Birch Forest": species = "birch"
			elif biome in ["Jungle","Bamboo Jungle"]: species = "jungle"
			elif biome == "Cherry Grove": species = "cherry"
			elif biome == "Pale Garden": species = "pale_oak"
			elif biome == "Dark Forest": species = "dark_oak"
			elif biome == "Savanna": species = "acacia"
			elif biome == "Swamp": species = "mangrove"
			var tree_height := 4+chance%3
			var canopy_radius := 2
			if species=="jungle":
				tree_height = 8+chance%4
				canopy_radius = 3
			elif species=="dark_oak":
				tree_height = 6+chance%3
				canopy_radius = 3
			_tree(halo,origin,x,h+1,z,species,tree_height,canopy_radius,canopy_owners)
			if biome=="Bamboo Jungle":
				for offset in [Vector2i(2,2),Vector2i(-2,1),Vector2i(1,-2)]:
					var ground := _height(x+offset.x,z+offset.y,dim)
					for by in range(ground+1,ground+7+chance%4):
						_stamp(halo,origin,Vector3i(x+offset.x,by,z+offset.y),_id("bamboo","sugar_cane"),true)
	if dim != "overworld": return
	for x in HALO:
		for z in HALO:
			var wx := origin.x+x
			var wz := origin.z+z
			var h := _height(wx,wz,dim)
			var chance := _hash(wx,wz,222)%100
			if h<=SEA_LEVEL+1 or h>48 or chance>13: continue
			var top: int = halo[_halo_index(x,h,z)]
			if top not in [_id("grass"),_id("podzol")]: continue
			var plant := "short_grass"
			if chance<2: plant = "poppy"
			elif chance<4: plant = "dandelion"
			elif chance==4: plant = "cornflower"
			if _ids.has(plant): _stamp(halo,origin,Vector3i(wx,h+1,wz),_id(plant),true)

func _decorate_caves(halo: PackedInt32Array, origin: Vector3i) -> void:
	for x in HALO:
		for z in HALO:
			var wx := origin.x+x
			var wz := origin.z+z
			var humidity := humidity_noise.get_noise_2d(wx*2,wz*2)
			for y in range(-23,9):
				var here := _halo_index(x,y,z)
				if halo[here]!=0: continue
				var floor_index := _halo_index(x,y-1,z)
				var floor_id: int = halo[floor_index]
				if floor_id==0 or _solid[floor_id]==0: continue
				var chance := _hash(wx+y*71,wz,551)%100
				if humidity>0.33 and y< -8:
					halo[floor_index] = _id("potent_sulfur") if chance<10 else _id("sulfur")
					if chance<8: halo[here] = _id("sulfur_spike","sulfur")
				elif humidity< -0.33 and y< -10:
					halo[floor_index] = _id("sculk","deepslate")
					if chance<3: halo[here] = _id("sculk_catalyst","sculk")
				elif humidity>0.10:
					halo[floor_index] = _id("moss_block","grass")
					if chance<8: halo[here] = _id("red_mushroom","short_grass")
					elif chance<13: halo[here] = _id("short_grass")
				elif humidity< -0.1:
					halo[floor_index] = _id("dripstone_block","stone")
					if chance<15: halo[here] = _id("pointed_dripstone","dripstone_block")

func _tree(halo: PackedInt32Array, origin: Vector3i, x: int, y: int, z: int, species: String, tall: int, radius: int, canopy_owners: Dictionary) -> void:
	var trunk := _id(species+"_log","oak_log")
	var leaves := _id(species+"_leaves","oak_leaves")
	if species in ["crimson","warped"]:
		trunk = _id(species+"_stem","oak_log")
		leaves = _id("warped_wart_block" if species=="warped" else "nether_wart_block","oak_leaves")
	var owner_chunk := chunk_coordinate(Vector3i(x,y,z))
	for level in range(tall): _stamp(halo,origin,Vector3i(x,y+level,z),trunk)
	for level in range(-2,2):
		var r := radius if level<1 else radius-1
		if species=="spruce": r = 3 if level == -2 else (2 if level<=0 else 1)
		for dx in range(-r,r+1):
			for dz in range(-r,r+1):
				if absi(dx)==r and absi(dz)==r and (level==1 or _hash(x+dx,z+dz,level)%3==0): continue
				var leaf := Vector3i(x+dx,y+tall+level,z+dz)
				if _stamp(halo,origin,leaf,leaves,true):
					canopy_owners[_halo_index(leaf.x-origin.x,leaf.y,leaf.z-origin.z)] = Vector3i(owner_chunk.x,leaves,owner_chunk.y)
	if species in ["crimson","warped"]:
		_stamp(halo,origin,Vector3i(x+1,y+tall-1,z),_id("shroomlight","glowstone"))

func _mesh_data(halo: PackedInt32Array, data: PackedInt32Array, canopy_owners: Dictionary, view_center: Vector2i, view_radius: int) -> Dictionary:
	var vertices := [PackedVector3Array(),PackedVector3Array()]
	var normals := [PackedVector3Array(),PackedVector3Array()]
	var uvs := [PackedVector2Array(),PackedVector2Array()]
	var colors := [PackedColorArray(),PackedColorArray()]
	var collision := PackedVector3Array()
	var foliage_dependencies: Dictionary = {}
	var hidden_foliage := 0
	for y in range(MIN_Y,MAX_Y+1):
		for z in CHUNK:
			for x in CHUNK:
				var block_id: int = data[_index(x,y,z)]
				if block_id == 0: continue
				var cell_index := _halo_index(x+1,y,z+1)
				if canopy_owners.has(cell_index):
					var owner: Vector3i = canopy_owners[cell_index]
					if owner.y==block_id:
						var dependency := Vector2i(owner.x,owner.z)
						foliage_dependencies[dependency] = true
						if not _inside_coverage(dependency,view_center,view_radius):
							hidden_foliage += 1
							continue
				var surface: int = 1 if _transparent[block_id]==1 or _fluid[block_id]==1 else 0
				var pos := Vector3(x,y,z)
				if _cross[block_id]==1:
					_add_cross(vertices[surface],normals[surface],uvs[surface],colors[surface],pos,block_id)
					continue
				if not _shapes[block_id].is_empty():
					_add_shaped_block(vertices[surface],normals[surface],uvs[surface],colors[surface],collision,pos,block_id,_shapes[block_id]=="nether_portal" and (halo[_halo_index(x+1,y,z)]==block_id or halo[_halo_index(x+1,y,z+2)]==block_id))
					continue
				for face in 6:
					var d: Vector3i = DIRECTIONS[face]
					var neighbor := 0
					if y+d.y >= MIN_Y and y+d.y<=MAX_Y:
						neighbor = halo[_halo_index(x+1+d.x,y+d.y,z+1+d.z)]
					if neighbor == block_id: continue
					if neighbor!=0 and _transparent[neighbor]==0 and _cross[neighbor]==0 and _shapes[neighbor].is_empty(): continue
					if _fluid[block_id]==1 and _fluid[neighbor]==1: continue
					var rect: Rect2 = _uv[block_id][face]
					var corners := [rect.position+Vector2(0,rect.size.y),rect.end,rect.position+Vector2(rect.size.x,0),rect.position]
					var shade: float = FACE_SHADE[face]
					if y<0: shade *= 0.70
					var col := Color(shade,shade,shade,1)
					for t in TRIANGLES:
						var local: Vector3 = FACE_VERTICES[face][t]
						if _fluid[block_id]==1 and local.y>0 and face!=3:
							var above := halo[_halo_index(x+1,y+1,z+1)] if y<MAX_Y else 0
							if above != block_id: local.y = 0.88
						var vertex := pos+local
						vertices[surface].append(vertex)
						normals[surface].append(NORMALS[face])
						uvs[surface].append(corners[t])
						colors[surface].append(col)
						if _solid[block_id]==1: collision.append(vertex)
	var surfaces: Array = []
	for surface in 2:
		var arrays: Array = []
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX] = vertices[surface]
		arrays[Mesh.ARRAY_NORMAL] = normals[surface]
		arrays[Mesh.ARRAY_TEX_UV] = uvs[surface]
		arrays[Mesh.ARRAY_COLOR] = colors[surface]
		surfaces.append(arrays)
	return {"data":data,"surfaces":surfaces,"collision":collision,"foliage_dependencies":foliage_dependencies.keys(),"coverage_center":view_center,"coverage_radius":view_radius,"hidden_foliage":hidden_foliage}

func _add_cross(vertices: PackedVector3Array, normals: PackedVector3Array, uvs: PackedVector2Array, colors: PackedColorArray, pos: Vector3, block_id: int) -> void:
	var rect: Rect2 = _uv[block_id][2]
	var corners := [rect.position+Vector2(0,rect.size.y),rect.end,rect.position+Vector2(rect.size.x,0),rect.position]
	for quad in [[Vector3(0.12,0,0.12),Vector3(0.88,0,0.88),Vector3(0.88,0.9,0.88),Vector3(0.12,0.9,0.12)],[Vector3(0.88,0,0.12),Vector3(0.12,0,0.88),Vector3(0.12,0.9,0.88),Vector3(0.88,0.9,0.12)]]:
		for t in TRIANGLES:
			vertices.append(pos+quad[t])
			normals.append(Vector3.UP)
			uvs.append(corners[t])
			colors.append(Color.WHITE)

func _add_shaped_block(vertices: PackedVector3Array, normals: PackedVector3Array, uvs: PackedVector2Array, colors: PackedColorArray, collision: PackedVector3Array, pos: Vector3, block_id: int, portal_along_z: bool = false) -> void:
	var shape: String = _shapes[block_id]
	var boxes: Array[AABB] = []
	match shape:
		"slab", "bed":
			boxes.append(AABB(Vector3.ZERO,Vector3(1,0.5,1)))
		"stairs":
			boxes.append(AABB(Vector3.ZERO,Vector3(1,0.5,1)))
			boxes.append(AABB(Vector3(0,0.5,0),Vector3(1,0.5,0.5)))
		"fence", "fence_gate", "wall":
			boxes.append(AABB(Vector3(0.35,0,0.35),Vector3(0.3,1,0.3)))
			boxes.append(AABB(Vector3(0,0.38,0.44),Vector3(1,0.18,0.12)))
			boxes.append(AABB(Vector3(0,0.73,0.44),Vector3(1,0.18,0.12)))
			boxes.append(AABB(Vector3(0.44,0.38,0),Vector3(0.12,0.18,1)))
			boxes.append(AABB(Vector3(0.44,0.73,0),Vector3(0.12,0.18,1)))
		"door", "bars":
			boxes.append(AABB(Vector3.ZERO,Vector3(1,1,0.1875)))
		"trapdoor", "pressure_plate":
			boxes.append(AABB(Vector3.ZERO,Vector3(1,0.12,1)))
		"button":
			boxes.append(AABB(Vector3(0.32,0,0.38),Vector3(0.36,0.14,0.24)))
		"shelf":
			boxes.append(AABB(Vector3.ZERO,Vector3(1,0.12,1)))
			boxes.append(AABB(Vector3(0,0.88,0),Vector3(1,0.12,1)))
			boxes.append(AABB(Vector3.ZERO,Vector3(0.12,1,1)))
			boxes.append(AABB(Vector3(0.88,0,0),Vector3(0.12,1,1)))
		"skull":
			boxes.append(AABB(Vector3(0.25,0,0.25),Vector3(0.5,0.5,0.5)))
		"chain":
			boxes.append(AABB(Vector3(0.44,0,0.44),Vector3(0.12,1,0.12)))
		"chest", "trapped_chest", "ender_chest", "copper_chest":
			boxes.append(AABB(Vector3(0.05,0,0.05),Vector3(0.9,0.88,0.9)))
		"lantern":
			boxes.append(AABB(Vector3(0.27,0.12,0.27),Vector3(0.46,0.6,0.46)))
			boxes.append(AABB(Vector3(0.43,0.72,0.43),Vector3(0.14,0.25,0.14)))
		"nether_portal":
			boxes.append(AABB(Vector3(0.46,0,0),Vector3(0.08,1,1)) if portal_along_z else AABB(Vector3(0,0,0.46),Vector3(1,1,0.08)))
		"end_portal":
			boxes.append(AABB(Vector3(0,0.02,0),Vector3(1,0.10,1)))
		"end_portal_frame", "end_portal_frame_filled":
			boxes.append(AABB(Vector3.ZERO,Vector3(1,0.82,1)))
			if shape.ends_with("filled"):
				boxes.append(AABB(Vector3(0.25,0.82,0.25),Vector3(0.5,0.16,0.5)))
		_:
			boxes.append(AABB(Vector3.ZERO,Vector3.ONE))
	for box in boxes:
		for face in 6:
			var rect: Rect2 = _uv[block_id][face]
			var corners := [rect.position+Vector2(0,rect.size.y),rect.end,rect.position+Vector2(rect.size.x,0),rect.position]
			var shade: float = FACE_SHADE[face]
			for t in TRIANGLES:
				var vertex: Vector3 = pos+box.position+FACE_VERTICES[face][t]*box.size
				vertices.append(vertex)
				normals.append(NORMALS[face])
				uvs.append(corners[t])
				colors.append(Color(shade,shade,shade))
				if _solid[block_id]==1: collision.append(vertex)

func _install_chunk(c: Vector2i, result: Dictionary) -> void:
	if chunks.has(c):
		var old: Node3D = chunks[c]["node"]
		remove_child(old)
		old.queue_free()
	var chunk := Node3D.new()
	chunk.name = "Chunk_%d_%d" % [c.x,c.y]
	chunk.position = Vector3(c.x*CHUNK,0,c.y*CHUNK)
	var mesh := ArrayMesh.new()
	for surface in 2:
		var arrays: Array = result["surfaces"][surface]
		if arrays[Mesh.ARRAY_VERTEX].is_empty(): continue
		mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays)
		mesh.surface_set_material(mesh.get_surface_count()-1,registry.material(surface==1))
	var visual := MeshInstance3D.new()
	visual.mesh = mesh
	visual.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
	chunk.add_child(visual)
	if not result["collision"].is_empty():
		var body := StaticBody3D.new()
		body.collision_layer = 1
		body.collision_mask = 0
		var shape := CollisionShape3D.new()
		var concave := ConcavePolygonShape3D.new()
		concave.set_faces(result["collision"])
		shape.shape = concave
		body.add_child(shape)
		chunk.add_child(body)
	add_child(chunk)
	chunks[c] = {"node":chunk,"data":result["data"],"foliage_dependencies":result["foliage_dependencies"],"coverage_center":result["coverage_center"],"coverage_radius":result["coverage_radius"],"hidden_foliage":result["hidden_foliage"]}
	chunk_loaded.emit(c)

func _tick_fluids() -> void:
	var limit := mini(_fluid_queue.size(),20)
	for i in limit:
		var entry: Dictionary = _fluid_queue.pop_front()
		var p: Vector3i = entry["p"]
		var liquid: int = entry["id"]
		var depth: int = entry["depth"]
		if depth>4 or get_block(p)!=liquid: continue
		if dimension=="nether" and liquid==_id("water"):
			set_block(p,0)
			continue
		var candidates: Array[Vector3i] = [p+Vector3i.DOWN]
		if get_block(p+Vector3i.DOWN)!=0:
			candidates = [p+Vector3i.LEFT,p+Vector3i.RIGHT,p+Vector3i.FORWARD,p+Vector3i.BACK]
		for target in candidates:
			var block_id := get_block(target)
			if (liquid==_id("water") and block_id==_id("lava")) or (liquid==_id("lava") and block_id==_id("water")):
				set_block(target,_id("obsidian") if liquid==_id("water") else _id("cobblestone"))
			elif block_id==0 and target.y>MIN_Y and depth<4:
				# Flow entries retain a bounded distance instead of recursively becoming sources.
				set_block(target,liquid)
				_fluid_queue.pop_back()
				_fluid_queue.append({"p":target,"id":liquid,"depth":depth+1})

func loot_for(p: Vector3i) -> Array[Dictionary]:
	var result: Array[Dictionary] = []
	var supplies: Dictionary = {}
	if dimension == "nether":
		if Vector2(p.x+45,p.z-35).length()<25:
			supplies = {"gold_ingot":12,"ancient_debris":2,"obsidian":8,"diamond":2}
		else:
			supplies = {"gold_ingot":4,"iron_ingot":5,"nether_wart_item":8,"saddle":1}
	elif dimension == "end":
		if p.x>245:
			supplies = {"elytra":1,"diamond":6,"gold_ingot":12,"firework_rocket":16}
		else:
			supplies = {"diamond":4,"gold_ingot":9,"iron_ingot":7,"shulker_shell":2}
	elif p.y<10:
		if p.x>50:
			supplies = {"ender_pearl":2,"iron_ingot":7,"book":5,"apple":3,"gold_ingot":3}
		else:
			supplies = {"iron_ingot":6,"coal":12,"bread":4,"torch":12,"gold_ingot":2}
	elif p.x<0 and p.z<0:
		supplies = {"flint_and_steel":1,"obsidian":6,"gold_nugget":8,"golden_apple":1}
	elif p.x>100:
		supplies = {"diamond":2,"gold_ingot":7,"bone":12,"gunpowder":6,"iron_ingot":8}
	else:
		supplies = {"bread":6,"apple":4,"wheat_seeds":9,"oak_log":6,"emerald":2,"iron_ingot":3}
	for item_key in supplies:
		if registry.items.has(item_key): result.append({"id":item_key,"count":int(supplies[item_key])})
	return result

func locate_structure(structure_name: String) -> Vector3:
	var key := structure_name.to_lower().replace(" ","_")
	return structure_positions.get(key,Vector3.ZERO)

func _put(dim: String, p: Vector3i, block_name: String) -> void:
	var c := chunk_coordinate(p)
	if not _structures[dim].has(c): _structures[dim][c] = {}
	_structures[dim][c][p] = 0 if block_name=="air" else _id(block_name)

func _box(dim: String, from: Vector3i, to: Vector3i, block_name: String, hollow: bool = false) -> void:
	for x in range(from.x,to.x+1):
		for z in range(from.z,to.z+1):
			for y in range(from.y,to.y+1):
				if hollow and x>from.x and x<to.x and z>from.z and z<to.z and y>from.y and y<to.y: continue
				_put(dim,Vector3i(x,y,z),block_name)

func _generate_structures() -> void:
	_generate_village()
	_generate_stronghold()
	_generate_ruined_portal()
	_generate_mineshaft()
	_generate_nether_structures()
	_generate_end_structures()
	_generate_pyramid()

func _generate_village() -> void:
	var y := 20
	structure_positions["village"] = Vector3(27,y+1,-24)
	for x in range(12,44):
		for z in range(-44,-8):
			if absi(x-27)<=1 or absi(z+24)<=1:
				_put("overworld",Vector3i(x,y,z),"dirt_path" if _ids.has("dirt_path") else "coarse_dirt")
	for entry in [[15,-17,0],[31,-17,1],[15,-39,2],[32,-39,3]]:
		_house(Vector3i(entry[0],y,entry[1]),entry[2])
	# Central roofed stone well.
	_box("overworld",Vector3i(25,y,-26),Vector3i(29,y+1,-22),"cobblestone")
	_box("overworld",Vector3i(26,y+1,-25),Vector3i(28,y+1,-23),"water")
	for p in [Vector3i(25,y+2,-26),Vector3i(29,y+2,-26),Vector3i(25,y+2,-22),Vector3i(29,y+2,-22)]:
		_box("overworld",p,p+Vector3i(0,2,0),"oak_log")
	_box("overworld",Vector3i(24,y+5,-27),Vector3i(30,y+5,-21),"oak_planks")
	# Irrigated farm with mature crops and a composter.
	for x in range(32,40):
		for z in range(-29,-21):
			_put("overworld",Vector3i(x,y,z),"water" if x==35 else "farmland")
			if x!=35: _put("overworld",Vector3i(x,y+1,z),"wheat")
	_put("overworld",Vector3i(40,y+1,-25),"composter")
	for z in [-10,-30,-43]:
		_box("overworld",Vector3i(29,y+1,z),Vector3i(29,y+3,z),"oak_log")
		_put("overworld",Vector3i(29,y+4,z),"lantern" if _ids.has("lantern") else "torch")

func _house(p: Vector3i, variant: int) -> void:
	var dim := "overworld"
	_box(dim,p+Vector3i(0,-3,0),p+Vector3i(6,0,7),"cobblestone")
	_box(dim,p+Vector3i(0,1,0),p+Vector3i(6,4,7),"oak_planks",true)
	_box(dim,p+Vector3i(1,1,1),p+Vector3i(5,4,6),"air")
	for x in [0,6]:
		for z in [0,7]: _box(dim,p+Vector3i(x,1,z),p+Vector3i(x,4,z),"oak_log")
	# Gabled layered timber roof with visible eaves.
	for layer in range(4):
		_box(dim,p+Vector3i(layer-1,5+layer,-1),p+Vector3i(7-layer,5+layer,8),"spruce_planks" if variant%2==0 else "oak_planks")
	for x in [1,4]: _box(dim,p+Vector3i(x,2,0),p+Vector3i(x+1,3,0),"glass")
	for z in [2,5]: _put(dim,p+Vector3i(6,2,z),"glass")
	_box(dim,p+Vector3i(3,1,7),p+Vector3i(3,2,7),"air")
	_put(dim,p+Vector3i(3,0,8),"cobblestone")
	_put(dim,p+Vector3i(1,1,2),"bed")
	_put(dim,p+Vector3i(1,1,3),"bed")
	_put(dim,p+Vector3i(5,1,2),"chest")
	_put(dim,p+Vector3i(5,1,4),["crafting_table","furnace","bookshelf","smoker"][variant])
	_put(dim,p+Vector3i(2,3,6),"torch")
	if variant==1:
		_box(dim,p+Vector3i(5,1,0),p+Vector3i(5,10,0),"cobblestone")
		_put(dim,p+Vector3i(5,10,0),"campfire")

func _generate_ruined_portal() -> void:
	var x := -17
	var z := -21
	var y := _height(x,z,"overworld")+1
	structure_positions["ruined_portal"] = Vector3(x+1,y+1,z)
	_box("overworld",Vector3i(x-3,y-1,z-3),Vector3i(x+6,y-1,z+3),"stone_bricks")
	for dx in range(4):
		_put("overworld",Vector3i(x+dx,y,z),"obsidian")
		_put("overworld",Vector3i(x+dx,y+4,z),"obsidian")
	for dy in range(1,4):
		_put("overworld",Vector3i(x,y+dy,z),"obsidian")
		_put("overworld",Vector3i(x+3,y+dy,z),"obsidian")
	_box("overworld",Vector3i(x+1,y+1,z),Vector3i(x+2,y+3,z),"air")
	_put("overworld",Vector3i(x+5,y,z+1),"chest")
	_put("overworld",Vector3i(x-2,y,z),"crying_obsidian")
	_put("overworld",Vector3i(x+4,y,z-2),"gold_block")

func _generate_stronghold() -> void:
	var p := Vector3i(82,-4,-78)
	structure_positions["stronghold"] = Vector3(p+Vector3i(4,0,0))
	structure_positions["end_portal"] = Vector3(p+Vector3i(0,2,0))
	_box("overworld",p+Vector3i(-8,-2,-8),p+Vector3i(8,7,8),"stone_bricks")
	_box("overworld",p+Vector3i(-7,0,-7),p+Vector3i(7,6,7),"air")
	_box("overworld",p+Vector3i(-3,0,-3),p+Vector3i(3,0,3),"stone_bricks")
	_box("overworld",p+Vector3i(-1,0,-1),p+Vector3i(1,0,1),"lava")
	for a in range(-1,2):
		_put("overworld",p+Vector3i(a,1,-2),"end_portal_frame")
		_put("overworld",p+Vector3i(a,1,2),"end_portal_frame")
		_put("overworld",p+Vector3i(-2,1,a),"end_portal_frame")
		_put("overworld",p+Vector3i(2,1,a),"end_portal_frame")
	for dx in [-6,6]:
		for dz in [-6,6]:
			_box("overworld",p+Vector3i(dx,0,dz),p+Vector3i(dx,5,dz),"mossy_stone_bricks")
			_put("overworld",p+Vector3i(dx,4,dz+1),"torch")
	_put("overworld",p+Vector3i(5,0,3),"chest")
	_put("overworld",p+Vector3i(-5,0,3),"spawner")
	# Walkable staircase from daylight to the underground portal room.
	for step in range(35):
		var q := p+Vector3i(0,step-1,8+step)
		_box("overworld",q+Vector3i(-2,-1,0),q+Vector3i(2,-1,1),"stone_bricks")
		_box("overworld",q+Vector3i(-1,0,0),q+Vector3i(1,3,1),"air")
		if step%5==0: _put("overworld",q+Vector3i(-1,2,0),"torch")
	# Library annex with chests.
	_box("overworld",p+Vector3i(9,-1,-5),p+Vector3i(20,6,5),"stone_bricks",true)
	_box("overworld",p+Vector3i(8,0,-1),p+Vector3i(20,4,1),"air")
	for x in [11,15,19]:
		_box("overworld",p+Vector3i(x,0,-4),p+Vector3i(x,3,-2),"bookshelf")
		_box("overworld",p+Vector3i(x,0,2),p+Vector3i(x,3,4),"bookshelf")
	_put("overworld",p+Vector3i(18,0,0),"chest")

func _generate_mineshaft() -> void:
	var p := Vector3i(-42,-8,34)
	structure_positions["mineshaft"] = Vector3(p)
	for x in range(-28,29):
		_box("overworld",p+Vector3i(x,-1,-1),p+Vector3i(x,-1,1),"oak_planks")
		_box("overworld",p+Vector3i(x,0,-1),p+Vector3i(x,3,1),"air")
		if x%6==0:
			_box("overworld",p+Vector3i(x,0,-1),p+Vector3i(x,2,-1),"oak_log")
			_box("overworld",p+Vector3i(x,0,1),p+Vector3i(x,2,1),"oak_log")
			_box("overworld",p+Vector3i(x,3,-1),p+Vector3i(x,3,1),"oak_planks")
			_put("overworld",p+Vector3i(x,2,0),"torch")
	_put("overworld",p+Vector3i(24,0,0),"chest")

func _generate_nether_structures() -> void:
	var p := Vector3i(36,28,-35)
	structure_positions["fortress"] = Vector3(p+Vector3i(0,2,0))
	for x in range(-26,27):
		_box("nether",p+Vector3i(x,-2,-3),p+Vector3i(x,0,3),"nether_bricks")
		_box("nether",p+Vector3i(x,1,-2),p+Vector3i(x,5,2),"air")
		if x%2==0:
			_put("nether",p+Vector3i(x,1,-3),"nether_bricks")
			_put("nether",p+Vector3i(x,1,3),"nether_bricks")
		if x%12==0:
			_box("nether",p+Vector3i(x-1,-22,-2),p+Vector3i(x+1,-3,2),"nether_bricks")
	for x in [-22,0,22]:
		var tower := p+Vector3i(x,0,-12)
		_box("nether",tower+Vector3i(-5,-2,-5),tower+Vector3i(5,7,5),"nether_bricks",true)
		_box("nether",tower+Vector3i(-4,1,-4),tower+Vector3i(4,6,4),"air")
		_box("nether",tower+Vector3i(-1,1,4),tower+Vector3i(1,3,12),"air")
		_box("nether",tower+Vector3i(-2,0,4),tower+Vector3i(2,0,12),"nether_bricks")
		_put("nether",tower+Vector3i(0,1,0),"spawner")
		_put("nether",tower+Vector3i(3,1,3),"chest")
	var b := Vector3i(-45,25,35)
	structure_positions["bastion"] = Vector3(b+Vector3i(0,2,0))
	_box("nether",b+Vector3i(-12,-17,-10),b+Vector3i(12,0,10),"blackstone")
	_box("nether",b+Vector3i(-12,1,-10),b+Vector3i(12,15,10),"blackstone",true)
	_box("nether",b+Vector3i(-10,1,-8),b+Vector3i(10,14,8),"air")
	_box("nether",b+Vector3i(-3,1,9),b+Vector3i(3,7,10),"air")
	for x in [-11,11]:
		for z in [-9,9]: _box("nether",b+Vector3i(x-2,1,z-2),b+Vector3i(x+2,21,z+2),"polished_blackstone" if _ids.has("polished_blackstone") else "blackstone")
	_box("nether",b+Vector3i(-2,1,-2),b+Vector3i(2,2,2),"gold_block")
	_put("nether",b+Vector3i(0,3,0),"chest")
	_put("nether",b+Vector3i(6,1,0),"chest")

func _generate_end_structures() -> void:
	end_crystal_positions.clear()
	for i in 10:
		var angle := float(i)/10.0*TAU
		var x := roundi(cos(angle)*35)
		var z := roundi(sin(angle)*35)
		var top := 42+i%4*5
		var radius := 2 if i%3 else 3
		for dx in range(-radius,radius+1):
			for dz in range(-radius,radius+1):
				if dx*dx+dz*dz>radius*radius+1: continue
				_box("end",Vector3i(x+dx,17,z+dz),Vector3i(x+dx,top,z+dz),"obsidian")
		_put("end",Vector3i(x,top+1,z),"bedrock")
		end_crystal_positions.append(Vector3(x+0.5,top+2.3,z+0.5))
	# Central unlit exit fountain. Parent activates portal blocks after dragon death.
	_box("end",Vector3i(-3,26,-3),Vector3i(3,27,3),"bedrock")
	_box("end",Vector3i(-2,28,-2),Vector3i(2,28,2),"air")
	for x in range(-3,4):
		for z in range(-3,4):
			if absi(x)==3 or absi(z)==3: _put("end",Vector3i(x,28,z),"bedrock")
	_box("end",Vector3i(0,28,0),Vector3i(0,31,0),"bedrock")
	for p in [Vector3i(1,30,0),Vector3i(-1,30,0),Vector3i(0,30,1),Vector3i(0,30,-1)]: _put("end",p,"torch")
	_box("end",Vector3i(44,27,-3),Vector3i(50,27,3),"obsidian")
	_box("end",Vector3i(44,28,-3),Vector3i(50,32,3),"air")
	var p := Vector3i(230,36,0)
	structure_positions["end_city"] = Vector3(p+Vector3i(0,1,3))
	_box("end",p+Vector3i(-6,-15,-6),p+Vector3i(6,-1,6),"end_stone")
	for level in range(4):
		var q := p+Vector3i(0,level*8,0)
		var r := 4+level%2
		_box("end",q+Vector3i(-r,0,-r),q+Vector3i(r,6,r),"purpur",true)
		_box("end",q+Vector3i(-r+1,1,-r+1),q+Vector3i(r-1,5,r-1),"air")
		_box("end",q+Vector3i(-r-1,7,-r-1),q+Vector3i(r+1,7,r+1),"purpur")
		for x in [-r,r]:
			for z in [-r,r]: _box("end",q+Vector3i(x,1,z),q+Vector3i(x,7,z),"end_stone_bricks" if _ids.has("end_stone_bricks") else "end_stone")
		_box("end",q+Vector3i(-1,1,r),q+Vector3i(1,3,r),"air")
		_put("end",q+Vector3i(2,1,2),"chest")
		for stair in range(8): _put("end",q+Vector3i(-3+stair%6,stair,0),"purpur")
	# Suspended bridge and a small curved block-built End ship.
	_box("end",p+Vector3i(5,23,-1),p+Vector3i(22,23,1),"purpur")
	var ship := p+Vector3i(29,24,0)
	structure_positions["end_ship"] = Vector3(ship+Vector3i(-3,1,0))
	for x in range(-8,9):
		var width := 3 if absi(x)<6 else 2
		_box("end",ship+Vector3i(x,-2,-width),ship+Vector3i(x,0,width),"purpur")
		_put("end",ship+Vector3i(x,1,-width),"purpur")
		_put("end",ship+Vector3i(x,1,width),"purpur")
	_box("end",ship+Vector3i(0,1,0),ship+Vector3i(0,11,0),"purpur")
	_box("end",ship+Vector3i(0,4,1),ship+Vector3i(0,10,5),"white_wool")
	_put("end",ship+Vector3i(-4,1,0),"chest")
	_put("end",Vector3i(58,29,0),"end_gateway")
	_box("end",Vector3i(236,35,8),Vector3i(240,35,12),"end_stone")
	_put("end",Vector3i(238,36,10),"end_gateway")
	structure_positions["outer_gateway"] = Vector3(238.5,37,10.5)

func _generate_pyramid() -> void:
	var p := Vector3i(166,_height(166,108,"overworld"),108)
	structure_positions["desert_pyramid"] = Vector3(p+Vector3i(0,2,0))
	for level in range(9):
		var r := 10-level
		_box("overworld",p+Vector3i(-r,level,-r),p+Vector3i(r,level,r),"sandstone")
	_box("overworld",p+Vector3i(-5,1,-5),p+Vector3i(5,5,5),"air")
	_box("overworld",p+Vector3i(-1,1,5),p+Vector3i(1,3,10),"air")
	_put("overworld",p+Vector3i(0,1,0),"chest")

func _exit_tree() -> void:
	_stopping = true
	for job in _jobs.values():
		WorkerThreadPool.wait_for_task_completion(int(job))
	_jobs.clear()
