class_name Cangrejo
extends Node3D
# Camina de lado por la playa y huye del jugador.

const HUYE = 4.0
const ALTO_MAXIMO = 3.0

var casa = Vector3.ZERO
var meta = Vector3.ZERO
var espera = 0.0
var rapidez = 0.0
var fase = 0.0
var patas = []

@onready var terreno = get_tree().get_first_node_in_group("terreno")
@onready var jugador = get_tree().get_first_node_in_group("jugador")
@onready var gato = get_tree().get_first_node_in_group("gato")


func _ready():
	add_to_group("cangrejos")
	casa = global_position
	meta = casa
	fase = randf() * TAU
	for i in 8:
		patas.append(get_node("Pata%d" % i))


func _process(delta):
	if jugador == null or global_position.distance_to(jugador.global_position) > 45.0:
		return
	var quiere = elegir_paso(delta)
	rapidez = lerp(rapidez, quiere, 1.0 - exp(-6.0 * delta))
	if rapidez > 0.05:
		caminar(delta)
	mover_patas(delta)


func elegir_paso(delta):
	var lejos = global_position - jugador.global_position
	lejos.y = 0
	if lejos.length() < HUYE:
		return huir(lejos, 2.2)
	if gato and global_position.distance_to(gato.global_position) < 1.6:
		return huir(global_position - gato.global_position, 3.4)
	espera -= delta
	if espera > 0.0:
		return 0.0
	if Vector2(meta.x - global_position.x, meta.z - global_position.z).length() < 0.2:
		nueva_meta()
		return 0.0
	return 0.6


func huir(hacia, cuanto):
	hacia.y = 0
	meta = global_position + hacia.normalized() * 3.0
	espera = 0.0
	return cuanto


func nueva_meta():
	var lado = Vector2.from_angle(randf() * TAU) * randf() * 5.0
	meta = casa + Vector3(lado.x, 0, lado.y)
	espera = randf_range(1.0, 4.0)


func caminar(delta):
	var hacia = meta - global_position
	hacia.y = 0
	if hacia.length() < 0.01:
		return
	hacia = hacia.normalized()
	var p = global_position + hacia * rapidez * delta
	p.y = terreno.altura(p.x, p.z)
	if p.y > ALTO_MAXIMO:
		nueva_meta()
		return
	p.y = max(p.y, terreno.nivel_mar - 0.3)
	global_position = p
	var arriba = terreno.normal(p.x, p.z)
	var quiere = Basis.looking_at(hacia.cross(Vector3.UP), arriba)
	basis = basis.orthonormalized().slerp(quiere, 1.0 - exp(-8.0 * delta)).scaled(scale)


func mover_patas(delta):
	fase += delta * (2.0 + rapidez * 18.0)
	var fuerza = clamp(rapidez * 2.0, 0.0, 1.0)
	for i in 8:
		var a = sin(fase + i * 1.3) * 0.43 * fuerza
		patas[i].rotation = Vector3(a, 0, a * 0.5)
	var pinza = sin(fase * 0.5) * 0.17
	$PinzaI.rotation.x = pinza
	$PinzaD.rotation.x = -pinza
