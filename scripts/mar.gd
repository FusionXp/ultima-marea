class_name Mar
extends MeshInstance3D
# El mar sube o baja poco a poco hasta el nivel pedido. Quien decide cuando es marea.gd.

@export var velocidad = 0.08

var nivel = 0.0
var nivel_objetivo = 0.0

@onready var terreno = get_tree().get_first_node_in_group("terreno")


func _ready():
	add_to_group("mar")
	poner_nivel(0.0)


func _physics_process(delta):
	if nivel != nivel_objetivo:
		poner_nivel(move_toward(nivel, nivel_objetivo, velocidad * delta))


func poner_nivel(cual):
	nivel = cual
	position.y = nivel
	RenderingServer.global_shader_parameter_set("nivel_mar", nivel)
	if terreno:
		terreno.nivel_mar = nivel
