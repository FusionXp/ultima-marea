extends Node3D
# La luz del faro. Nadie la prendio.

const VUELTA = 0.42

@onready var haces = $Haces


func _ready():
	visible = false
	set_process(false)


func encender():
	visible = true
	set_process(true)


func _process(delta):
	haces.rotate_y(VUELTA * delta)
