extends Node

var clips: Dictionary = {}
var volume := 0.55
var random := RandomNumberGenerator.new()

func _ready() -> void:
	random.seed = 84712
	for kind in ["step", "break", "place", "pickup", "click", "hurt", "eat", "bow", "explosion", "portal", "fuse"]:
		clips[kind] = _synthesize(kind)

func play(kind: String) -> void:
	if volume <= 0 or get_child_count() > 20:
		return
	var voice := AudioStreamPlayer.new()
	voice.stream = clips.get(kind, clips.get("click"))
	voice.volume_db = linear_to_db(volume * (0.28 if kind == "step" else 0.65))
	voice.pitch_scale = random.randf_range(0.9, 1.1)
	add_child(voice)
	voice.finished.connect(voice.queue_free)
	voice.play()

func _synthesize(kind: String) -> AudioStreamWAV:
	var length := 0.12
	var frequency := 180.0
	var noise := 0.65
	match kind:
		"pickup":
			frequency = 900
			noise = 0.05
		"click":
			frequency = 480
			noise = 0.1
			length = 0.045
		"explosion":
			frequency = 45
			length = 0.9
			noise = 0.85
		"portal":
			frequency = 110
			length = 0.8
			noise = 0.2
		"fuse":
			frequency = 1100
			length = 0.6
			noise = 0.85
		"bow":
			frequency = 340
			length = 0.2
		"hurt":
			frequency = 95
			length = 0.25
	var bytes := PackedByteArray()
	var size := int(22050 * length)
	bytes.resize(size * 2)
	var lowpass := 0.0
	for i in size:
		var t := float(i) / 22050.0
		var envelope := pow(1.0 - float(i) / size, 2.4)
		lowpass = lerpf(lowpass, random.randf_range(-1, 1), 0.25 if kind == "explosion" else 0.7)
		var sample := (sin(t * TAU * frequency * (1.0 - t * 0.4)) * (1.0 - noise) + lowpass * noise) * envelope
		bytes.encode_s16(i * 2, int(clampf(sample, -1, 1) * 26000))
	var clip := AudioStreamWAV.new()
	clip.format = AudioStreamWAV.FORMAT_16_BITS
	clip.mix_rate = 22050
	clip.data = bytes
	return clip

func _exit_tree() -> void:
	for voice in get_children():
		if voice is AudioStreamPlayer:
			voice.stop()
			voice.stream = null
	clips.clear()
