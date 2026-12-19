extends "res://scripts/world_entity.gd"

const DEFS := [
	[1.8, 0.9, Color8(140, 140, 220)],   # small
	[2.8, 1.2, Color8(100, 190, 100)],   # medium
	[3.8, 1.5, Color8(210, 150, 70)],    # large
	[5.2, 2.3, Color8(210, 70, 70)],     # truck
]
var colour: Color = Color.WHITE


func init_car(px: float) -> void:
	var d: Array = DEFS[randi() % DEFS.size()]
	colour = d[2]
	setup(px, Config.GROUND_Y + 0.5 + float(d[1]) / 2.0, d[0], d[1])


func _draw() -> void:
	draw_rect(box_px(w, h), colour)
	for wx in [-0.28, 0.28]:
		draw_rect(box_px(0.14 * w, 0.2 * h, wx * w, -0.42 * h), Color8(64, 64, 64))
