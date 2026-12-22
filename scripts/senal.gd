class_name Senal
extends Node
# La radio rastrea el canal 7: mas fuerte cuanto mas cerca estas y mejor apuntas.

signal cambio(fuerza)

const ALCANCE = 380.0
const LLEGO = 12.0

var encendida = false
var espera = 0.0

@onready var jugador = $"../Jugador"
@onready var historia = $"../Historia"
@onready var bunker = $"../Lugares/Bunker"
@onready var pitido = $Pitido


func _ready():
	add_to_group("senal")


func alternar():
	if not Inventario.tiene("radio"):
		Inventario.aviso.emit("Necesitas reparar la radio primero.")
		return
	encendida = not encendida
	Inventario.aviso.emit("Radio: buscando la señal del canal 7...  (R para apagar)" if encendida else "Radio apagada.")
	if not encendida:
		cambio.emit(-1.0)


func _process(delta):
	if not encendida:
		return
	var fuerza = medir()
	cambio.emit(fuerza)
	espera -= delta
	if espera <= 0.0:
		espera = lerp(1.8, 0.12, fuerza)
		pitido.pitch_scale = 0.8 + fuerza * 0.6
		pitido.play()


func medir():
	var hacia = bunker.global_position - jugador.global_position
	hacia.y = 0
	if hacia.length() < LLEGO:
		historia.encontrar_senal()
	var frente = Basis(Vector3.UP, jugador.giro) * Vector3.FORWARD
	var apunta = frente.dot(hacia.normalized()) * 0.5 + 0.5
	return clamp(1.0 - hacia.length() / ALCANCE, 0.0, 1.0) * (0.55 + 0.45 * apunta)
