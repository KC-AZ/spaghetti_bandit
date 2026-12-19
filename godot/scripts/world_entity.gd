## Base class for everything in the world. Logic uses world units (x right, y up);
## the node's position is kept in sync in pixels (y down) for drawing.
extends Node2D

var x: float = 0.0
var y: float = 0.0
var w: float = 1.0
var h: float = 1.0
var fill: Color = Color(0, 0, 0, 0)   # if alpha > 0, _draw fills the box with this


func setup(px: float, py: float, pw: float, ph: float) -> void:
	x = px
	y = py
	w = pw
	h = ph
	sync_pos()


func sync_pos() -> void:
	position = Vector2(x * Config.PPU, -y * Config.PPU)
	queue_redraw()


func overlaps(cx: float, cy: float, ow: float, oh: float) -> bool:
	return absf(x - cx) < (w + ow) / 2.0 and absf(y - cy) < (h + oh) / 2.0


## Rect of a world-space box (size in units) centred on this node, in pixels.
func box_px(bw: float, bh: float, off_x: float = 0.0, off_y: float = 0.0) -> Rect2:
	var P := Config.PPU
	return Rect2((off_x - bw / 2.0) * P, (-off_y - bh / 2.0) * P, bw * P, bh * P)


func step(_dt: float) -> void:
	pass


func _draw() -> void:
	if fill.a > 0.0:
		draw_rect(box_px(w, h), fill)
