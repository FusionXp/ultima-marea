class_name Arbol
extends StaticBody3D

@export var golpes_para_caer = 3
@export var madera = 3
@export var nombre = "palmera"

var golpes = 0
var cayendo = false

@onready var modelo = $Modelo
@onready var choque = $Choque


func _ready():
	if nombre == "palmera":
		add_to_group("palmeras")


func texto_ayuda():
	if Inventario.tiene("hacha"):
		return "[Clic izquierdo]  Talar " + nombre
	return "Necesitas un hacha para talar"


func recibir_golpe(punto, normal, desde):
	if cayendo:
		return
	golpes += 1
	Efectos.astillas(get_parent(), punto, normal)
	Efectos.sonar(get_parent(), punto, "golpe", 2.0)
	if golpes >= golpes_para_caer:
		caer(desde)
	else:
		sacudir(desde)


func eje_de_caida(desde):
	var lejos = global_position - desde
	lejos.y = 0
	return (global_basis.inverse() * Vector3.UP.cross(lejos)).normalized()


func sacudir(desde):
	var eje = eje_de_caida(desde)
	var t = create_tween()
	t.tween_method(girar.bind(eje), 0.0, 0.012, 0.05)
	t.tween_method(girar.bind(eje), 0.012, -0.007, 0.12)
	t.tween_method(girar.bind(eje), -0.007, 0.0, 0.18)


func girar(angulo, eje):
	modelo.basis = Basis(eje, angulo)


func caer(desde):
	cayendo = true
	Partida.anotar(self)
	choque.set_deferred("disabled", true)
	Inventario.agregar("madera", madera)
	Efectos.sonar(get_parent(), global_position, "arbol_cruje", 4.0)
	var eje = eje_de_caida(desde)
	var t = create_tween()
	t.tween_method(girar.bind(eje), 0.0, 1.5, 1.7).set_ease(Tween.EASE_IN).set_trans(Tween.TRANS_CUBIC)
	t.tween_callback(tocar_suelo)
	t.tween_method(girar.bind(eje), 1.5, 1.45, 0.12)
	t.tween_method(girar.bind(eje), 1.45, 1.5, 0.16)
	t.tween_interval(3.0)
	t.tween_method(desvanecer, 0.0, 1.0, 1.5)
	t.tween_callback(queue_free)


func tocar_suelo():
	Efectos.sonar(get_parent(), global_position, "arbol_suelo", 4.0)


func desvanecer(cuanto):
	for malla in modelo.find_children("*", "MeshInstance3D"):
		malla.transparency = cuanto
