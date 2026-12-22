extends Usable

var tiempo = 0.0

@onready var luz = $Luz
@onready var mar = get_tree().get_first_node_in_group("mar")


func _ready():
	add_to_group("fogata")
	tiempo = randf() * 50.0


func _process(delta):
	tiempo += delta
	luz.light_energy = 2.6 + sin(tiempo * 9.0) * 0.25 + sin(tiempo * 23.0) * 0.2
	if mar and mar.nivel > global_position.y + 0.1:
		Inventario.aviso.emit("El agua apagó una fogata.")
		queue_free()


func resaltar(_si):
	pass


func tomar(_mano):
	Necesidades.calor = 100.0
	Necesidades.cambio.emit()
	Inventario.aviso.emit("El calor del fuego te reconforta.")
