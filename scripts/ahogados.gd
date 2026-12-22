extends Node3D
# Desde el dia 2, por la noche, a veces hay alguien parado en la orilla.

const AHOGADO = preload("res://escenas/objetos/ahogado.tscn")

var espera = 40.0

@onready var isla = get_parent()
@onready var reloj = $"../Reloj"
@onready var jugador = $"../Jugador"
@onready var terreno = $"../Terreno"
@onready var mar = $"../Agua/Mar"


func _process(delta):
	if isla.estado != "jugando" or reloj.dia < 2 or not reloj.es_de_noche() or get_child_count() > 0:
		return
	espera -= delta
	if espera <= 0.0:
		espera = randf_range(60.0, 130.0)
		aparecer()


func aparecer():
	var donde = atan2(jugador.global_position.z, jugador.global_position.x)
	for i in 20:
		var angulo = donde + randf_range(0.12, 0.5) * [-1, 1].pick_random()
		var p = terreno.punto_de_playa(angulo, mar.nivel + 0.4)
		var lejos = p.distance_to(jugador.global_position)
		if lejos > 30.0 and lejos < 90.0:
			var alguien = AHOGADO.instantiate()
			add_child(alguien)
			alguien.global_position = p
			return
