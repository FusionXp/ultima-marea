class_name Marea
extends Node
# La Gran Marea: el dia 3 el mar se retira, de noche sube y al amanecer baja.

signal cambio(etapa)

const RETIRADA = -1.6
const ALTA = 5.0
const EMPUJE = 2.5
const DOLOR = 5.0

var etapa = "calma"
var espera = 0.0
var espera_aviso = 0.0

@onready var reloj = $"../Reloj"
@onready var mar = $"../Agua/Mar"
@onready var clima = $"../Clima"
@onready var puestos = $"../Puestos"


func _ready():
	add_to_group("marea")


func _process(delta):
	if etapa == "calma" and (reloj.dia > 3 or paso(3, 8.0)):
		retirar()
	elif etapa == "retirada" and (reloj.dia > 3 or paso(3, 18.5)):
		subir()
	elif etapa == "sube" and (reloj.dia > 4 or paso(4, 2.5)):
		bajar()
	elif etapa == "baja" and mar.nivel < 0.6:
		terminar()
	if hay_peligro():
		espera -= delta
		espera_aviso -= delta
		if espera <= 0.0:
			espera = 0.5
			puestos.llevarse_lo_hundido(mar.nivel)


func paso(dia, hora):
	return reloj.dia == dia and reloj.hora >= hora


func hay_peligro():
	return etapa in ["sube", "baja"]


func nerviosa():
	return etapa in ["retirada", "sube", "baja"]


func poner(cual, nivel, velocidad):
	etapa = cual
	mar.nivel_objetivo = nivel
	mar.velocidad = velocidad
	cambio.emit(etapa)


func retirar():
	poner("retirada", RETIRADA, 0.04)
	Inventario.aviso.emit("El mar se está retirando de la orilla...")


func subir():
	poner("sube", ALTA, 0.09)
	clima.automatico = false
	clima.cambiar_a("tormenta")
	clima.caer_rayo()
	Inventario.aviso.emit("¡LLEGA LA GRAN MAREA!")


func bajar():
	poner("baja", 0.0, 0.06)
	Inventario.aviso.emit("El agua empieza a bajar.")


func terminar():
	poner("pasada", 0.0, 0.06)
	clima.automatico = true
	clima.cambiar_a("nublado")
	puestos.traer_restos()
	Inventario.aviso.emit("Sobreviviste a la Gran Marea. El mar dejó cosas en la playa.")


# Al jugador lo arrastra mar adentro si el agua ya le pasa de las rodillas.
func arrastre(jugador, delta):
	var p = jugador.global_position
	if not hay_peligro() or p.y > mar.nivel - 0.4:
		return Vector3.ZERO
	Necesidades.danar(DOLOR * delta)
	if espera_aviso <= 0.0:
		espera_aviso = 6.0
		Inventario.aviso.emit("¡La corriente te arrastra! Sube a un lugar alto.")
	return Vector3(p.x, 0, p.z).normalized() * EMPUJE


func guardar():
	return {"etapa": etapa, "nivel": mar.nivel, "objetivo": mar.nivel_objetivo, "velocidad": mar.velocidad}


func cargar(datos):
	etapa = datos.etapa
	mar.poner_nivel(datos.nivel)
	mar.nivel_objetivo = datos.objetivo
	mar.velocidad = datos.velocidad
	cambio.emit(etapa)
