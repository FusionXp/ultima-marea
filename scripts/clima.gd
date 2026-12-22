class_name Clima
extends Node3D
# Cambia el tiempo solo: despejado, nublado, lluvia o tormenta. Todo pasa poco a poco.

signal cambio(estado)

const ESTADOS = {
	"despejado": {"nublado": 0.30, "lluvia": 0.0, "viento": 1.0, "niebla": 0.0, "siguen": ["nublado", "despejado", "nublado"]},
	"nublado": {"nublado": 0.72, "lluvia": 0.0, "viento": 1.5, "niebla": 0.0008, "siguen": ["despejado", "lluvia", "despejado"]},
	"lluvia": {"nublado": 0.95, "lluvia": 0.55, "viento": 2.0, "niebla": 0.004, "siguen": ["nublado", "tormenta", "nublado"]},
	"tormenta": {"nublado": 1.0, "lluvia": 1.0, "viento": 3.6, "niebla": 0.007, "siguen": ["lluvia", "nublado"]},
}
const TRUENOS = [preload("res://sonidos/trueno_cerca.mp3"), preload("res://sonidos/trueno_lejos.mp3"), preload("res://sonidos/trueno_profundo.mp3")]
const TARDA = 14.0

@export var automatico = true

var estado = "despejado"
var falta = 100.0
var nublado = 0.30
var lluvia = 0.0
var viento = 1.0
var niebla = 0.0
var mojado = 0.0
var relampago = 0.0
var falta_rayo = 8.0

@onready var gotas = $Gotas
@onready var techo = $Techo
@onready var trueno = $Trueno


func _ready():
	add_to_group("clima")


func _process(delta):
	falta -= delta
	if automatico and falta <= 0.0:
		cambiar_a(ESTADOS[estado].siguen.pick_random())
	acercar(delta / TARDA)
	relampago = move_toward(relampago, 0.0, delta * 3.5)
	if estado == "tormenta" and lluvia > 0.8:
		contar_rayo(delta)
	mostrar()


func cambiar_a(cual):
	estado = cual
	falta = randf_range(70.0, 150.0)
	cambio.emit(estado)


func poner_ya(cual):
	cambiar_a(cual)
	acercar(1.0)
	mojado = lluvia


func guardar():
	return {"estado": estado, "automatico": automatico}


func cargar(datos):
	automatico = datos.automatico
	poner_ya(datos.estado)


func acercar(paso):
	var meta = ESTADOS[estado]
	nublado = move_toward(nublado, meta.nublado, paso * 0.7)
	lluvia = move_toward(lluvia, meta.lluvia if nublado > 0.8 else 0.0, paso)
	viento = move_toward(viento, meta.viento, paso * 2.6)
	niebla = move_toward(niebla, meta.niebla, paso * 0.007)
	mojado = move_toward(mojado, 1.0 if lluvia > 0.1 else 0.0, paso * (1.5 if lluvia > 0.1 else 0.3))


func contar_rayo(delta):
	falta_rayo -= delta
	if falta_rayo <= 0.0:
		falta_rayo = randf_range(6.0, 16.0)
		caer_rayo()


func caer_rayo():
	relampago = 1.0
	var t = create_tween()
	t.tween_interval(0.12)
	t.tween_callback(func(): relampago = 0.8)
	t.tween_interval(randf_range(0.4, 2.5))
	t.tween_callback(tronar)


func tronar():
	trueno.stream = TRUENOS.pick_random()
	trueno.pitch_scale = randf_range(0.9, 1.05)
	trueno.play()


func mostrar():
	var camara = get_viewport().get_camera_3d()
	if camara:
		gotas.global_position = camara.global_position + Vector3.UP * 11.0
		techo.global_position = camara.global_position
	gotas.emitting = lluvia > 0.02
	gotas.amount_ratio = clamp(lluvia, 0.02, 1.0)
	techo.visible = gotas.emitting
	RenderingServer.global_shader_parameter_set("lluvia_mojado", mojado)
	RenderingServer.global_shader_parameter_set("fuerza_viento", viento)
	RenderingServer.global_shader_parameter_set("bravo_mar", clamp((viento - 1.0) / 2.6, 0.0, 1.0))
