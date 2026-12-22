class_name Recogible
extends Usable

@export var tipo = "rama"
@export var cantidad = 1
@export var se_queda = false
# Bayas: lo que quita de hambre al arrancarlo.
@export var alimento = 0.0

@onready var escala_original = scale


func _ready():
	add_to_group("arbustos" if se_queda else "sueltos")


func tomar(mano):
	if agotado:
		return
	Efectos.sonar(get_parent(), global_position, "recoger", -8.0)
	Inventario.agregar(tipo, cantidad)
	if alimento > 0.0:
		Necesidades.comer(alimento)
	resaltar(false)
	if se_queda:
		gastar()
		return
	agotado = true
	Partida.anotar(self)
	var t = create_tween()
	t.tween_property(self, "global_position", mano, 0.1)
	t.tween_callback(queue_free)


func gastar():
	agotado = true
	create_tween().tween_property(self, "scale", escala_original * 0.6, 0.2)


func renacer():
	agotado = false
	scale = escala_original
