## Parallax skyline layers + the ground strip, drawn in screen space behind the world.
## Layer i scrolls at (i + 1) * 12% of the camera speed, so nearer layers move more.
extends Node2D

# [world width, world height, centre height above the ground line]
const DEFS := [[400.0, 46.0, 21.0], [360.0, 38.0, 17.0], [320.0, 32.0, 15.0],
		[280.0, 28.0, 13.0], [240.0, 24.0, 10.0], [200.0, 20.0, 8.0]]
const PARALLAX_STEP := 0.12

var textures: Array = []


func _init() -> void:
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	for i in range(DEFS.size()):
		textures.append(load("res://assets/images/%d.png" % (i + 1)))


func _process(_delta: float) -> void:
	queue_redraw()


func _draw() -> void:
	var P := Config.PPU
	var half_view := Config.SCREEN_W / (2.0 * P)
	var cam_x: float = GameState.cam_x

	for i in range(DEFS.size()):
		var lw: float = DEFS[i][0]
		var lh: float = DEFS[i][1]
		var y_off: float = DEFS[i][2]
		var scroll := cam_x * PARALLAX_STEP * (i + 1)
		var k0 := int(floor((scroll - half_view) / lw))
		var k1 := int(floor((scroll + half_view) / lw))
		var centre_y := Config.GROUND_Y + 0.5 + y_off
		var top_px := Config.SCREEN_H / 2.0 - (centre_y + lh / 2.0) * P
		for k in range(k0, k1 + 1):
			var left := Config.SCREEN_W / 2.0 + (k * lw - scroll) * P
			draw_texture_rect(textures[i], Rect2(left, top_px, lw * P, lh * P), false)

	var ground_top := Config.SCREEN_H / 2.0 - (Config.GROUND_Y + 0.5) * P
	draw_rect(Rect2(0.0, ground_top, Config.SCREEN_W, Config.SCREEN_H - ground_top + 2.0),
			GameState.ground_color)
