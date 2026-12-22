extends Node
# Mezcla olas, selva, rio, viento y lluvia segun donde esta el jugador, la hora y el clima.

@onready var reloj = $"../Reloj"
@onready var clima = $"../Clima"
@onready var terreno = $"../Terreno"
@onready var jugador = $"../Jugador"

var rio = 0.0
var espera = 0.0


func _process(delta):
	espera -= delta
	if espera <= 0.0:
		espera = 0.4
		rio = cerca_del_rio(jugador.global_position)
	var p = jugador.global_position
	var costa = clamp(1.0 - terreno.altura(p.x, p.z) / 9.0, 0.12, 1.0)
	var dentro = 1.0 - costa
	var noche = 1.0 - reloj.luz()
	var calma = 1.0 - clima.lluvia * 0.8
	subir($Olas, costa * 0.30, delta)
	subir($Aves, dentro * (1.0 - noche) * calma * 1.1, delta)
	subir($Grillos, noche * calma * (0.15 + dentro * 0.25), delta)
	subir($Ranas, noche * calma * rio * 1.4, delta)
	subir($Rio, rio * 3.2, delta)
	subir($Viento, 0.05 + clamp(p.y / 35.0, 0.0, 1.0) * 0.25 + (clima.viento - 1.0) * 0.05, delta)
	subir($VientoFuerte, clamp((clima.viento - 2.0) / 1.6, 0.0, 1.0) * 0.28, delta)
	subir($Lluvia, clima.lluvia * 0.8, delta)


func subir(voz, fuerza, delta):
	var ahora = lerp(db_to_linear(voz.volume_db), fuerza, 1.0 - exp(-delta * 1.5))
	voz.volume_db = linear_to_db(max(ahora, 0.0001))


func cerca_del_rio(p):
	for r in [3.0, 8.0, 15.0, 24.0]:
		for k in 8:
			var a = TAU * k / 8.0
			if terreno.es_agua_dulce(p.x + cos(a) * r, p.z + sin(a) * r):
				return 1.0 - r / 32.0
	return 0.0
