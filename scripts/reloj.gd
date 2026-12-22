class_name Reloj
extends Node
# Lleva la hora y mueve el sol y la luna. Un dia dura 540 segundos.

signal nuevo_dia(dia)
signal anochecio
signal amanecio

const DURACION = 540.0

@export var hora = 7.0
@export var dia = 1
@export var corre = true
@export var cielo: ShaderMaterial

var era_de_noche = false

@onready var sol = $Sol
@onready var luna = $Luna
@onready var ambiente = $Ambiente.environment
@onready var clima = $"../Clima"


func _ready():
	add_to_group("reloj")
	era_de_noche = es_de_noche()
	aplicar()


func _process(delta):
	if corre:
		avanzar(delta * 24.0 / DURACION)
	aplicar()


func avanzar(horas):
	hora += horas
	if hora >= 24.0:
		hora -= 24.0
		dia += 1
		nuevo_dia.emit(dia)
	if es_de_noche() != era_de_noche:
		era_de_noche = es_de_noche()
		if era_de_noche:
			anochecio.emit()
		else:
			amanecio.emit()


# Al dormir el tiempo da un salto.
func saltar_a(cual_dia, cual_hora):
	var cambia = cual_dia != dia
	dia = cual_dia
	hora = cual_hora
	era_de_noche = es_de_noche()
	if cambia:
		nuevo_dia.emit(dia)
	amanecio.emit()


func guardar():
	return {"dia": dia, "hora": hora}


func cargar(datos):
	dia = datos.dia
	hora = datos.hora
	era_de_noche = es_de_noche()


func es_de_noche():
	return hora < 5.5 or hora >= 19.0


func altura_sol():
	return sin((hora - 6.0) / 12.0 * PI)


func luz():
	return clamp(altura_sol() * 2.5 + 0.25, 0.0, 1.0)


func tarde():
	return clamp(1.0 - abs(altura_sol()) * 4.0, 0.0, 1.0)


func texto():
	return "Día %d   %02d:%02d" % [dia, int(hora), int(fmod(hora, 1.0) * 60.0)]


func aplicar():
	var s = altura_sol()
	var tapado = clima.nublado
	var angulo = hora / 24.0 * 360.0 - 90.0
	sol.rotation_degrees = Vector3(-angulo, -160, 0)
	luna.rotation_degrees = Vector3(-angulo - 180.0, -160, 0)
	sol.visible = s > -0.02
	luna.visible = not sol.visible
	sol.light_color = Color(1, 0.94, 0.84).lerp(Color(1, 0.52, 0.25), tarde())
	sol.light_energy = 1.8 * smoothstep(-0.02, 0.25, s) * lerp(1.0, 0.12, smoothstep(0.45, 0.95, tapado))
	luna.light_energy = 0.34 * smoothstep(-0.02, -0.2, s) * (1.0 - tapado * 0.25)
	pintar_cielo(tapado)
	pintar_niebla(tapado)


func pintar_cielo(tapado):
	cielo.set_shader_parameter("luz", luz())
	cielo.set_shader_parameter("tarde", tarde() * (1.0 - tapado * 0.7))
	cielo.set_shader_parameter("nublado", tapado)
	cielo.set_shader_parameter("relampago", clima.relampago)
	cielo.set_shader_parameter("hacia_sol", sol.global_basis.z)
	cielo.set_shader_parameter("hacia_luna", luna.global_basis.z)


func pintar_niebla(tapado):
	var color = Color(0.012, 0.02, 0.04).lerp(Color(0.62, 0.74, 0.84), luz())
	color = color.lerp(Color(0.75, 0.45, 0.32) * lerp(0.35, 1.0, luz()), tarde() * 0.6 * (1.0 - tapado * 0.7))
	color = color.lerp(Color(0.40, 0.45, 0.50) * lerp(0.13, 1.0, luz()), smoothstep(0.5, 1.0, tapado))
	ambiente.fog_light_color = color
	ambiente.fog_density = lerp(0.0006, 0.0016, tarde()) + clima.niebla
	var noche = lerp(2.6, 6.5, smoothstep(0.7, 1.0, tapado))
	ambiente.ambient_light_energy = lerp(noche, 0.95, luz()) + clima.relampago * 2.0
