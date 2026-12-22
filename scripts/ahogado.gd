extends MeshInstance3D
# Mira el mar. Se borra si te acercas, si lo alumbras o si amanece.

var vida = 0.0
var alfa = 0.0
var se_va = false

@onready var jugador = get_tree().get_first_node_in_group("jugador")
@onready var reloj = get_tree().get_first_node_in_group("reloj")


func _process(delta):
	vida += delta
	var lejos = global_position.distance_to(jugador.global_position)
	if not se_va and (lejos < 16.0 or alumbrado(lejos) or vida > 45.0 or not reloj.es_de_noche()):
		se_va = true
		if lejos < 30.0:
			Efectos.sonar(get_parent(), global_position + Vector3.UP, "susto", 6.0)
	alfa = move_toward(alfa, 0.0 if se_va else 1.0, delta * (1.2 if se_va else 0.25))
	set_instance_shader_parameter("alfa", alfa)
	if se_va and alfa <= 0.0:
		queue_free()


func alumbrado(lejos):
	return jugador.brazos.herramienta == "antorcha" and lejos < 30.0
