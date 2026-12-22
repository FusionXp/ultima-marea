extends Usable


func _ready():
	add_to_group("sueltos")


func tomar(_mano):
	if agotado:
		return
	agotado = true
	Partida.anotar(self)
	Efectos.sonar(get_parent(), global_position, "comer", -4.0)
	Necesidades.comer(25)
	Necesidades.beber(15)
	Inventario.aviso.emit("Comiste un coco.")
	queue_free()
