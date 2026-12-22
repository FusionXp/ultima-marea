extends Usable
# Botella, cuaderno, pagina o expediente. Brilla un poco hasta que se lee.

@export var numero = 0

@onready var historia = get_tree().get_first_node_in_group("historia")
@onready var luz = $Brillo


func _ready():
	add_to_group("diarios")


func _process(_delta):
	luz.visible = historia != null and not leido()
	luz.light_energy = 0.5 + 0.25 * sin(Time.get_ticks_msec() * 0.0025)


func leido():
	return historia and numero in historia.leidos


func tomar(_mano):
	Efectos.sonar(get_parent(), global_position, "pagina", -2.0)
	historia.leer(numero)
