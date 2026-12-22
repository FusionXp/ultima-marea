extends Node
# Opciones del jugador. Se guardan aparte de la partida.

signal cambio

const TAMANOS = [28, 36, 46]

var ruta = "user://ajustes.cfg"
var general = 0.9
var musica = 0.7
var sensibilidad = 1.0
var calidad = 2
var subtitulos = 1
var pantalla_completa = false


func _ready():
	leer()
	aplicar()


func nombres():
	return ["general", "musica", "sensibilidad", "calidad", "subtitulos", "pantalla_completa"]


func leer():
	var archivo = ConfigFile.new()
	if archivo.load(ruta) != OK:
		return
	for cual in nombres():
		set(cual, archivo.get_value("ajustes", cual, get(cual)))
	calidad = clampi(calidad, 0, 2)
	subtitulos = clampi(subtitulos, 0, 2)


func poner(cual, valor):
	set(cual, valor)
	aplicar()


func guardar():
	var archivo = ConfigFile.new()
	for cual in nombres():
		archivo.set_value("ajustes", cual, get(cual))
	archivo.save(ruta)


func aplicar():
	AudioServer.set_bus_volume_linear(0, general)
	AudioServer.set_bus_volume_linear(AudioServer.get_bus_index("Musica"), musica)
	if Calidad.nivel != calidad:
		Calidad.poner(calidad)
	var modo = DisplayServer.WINDOW_MODE_FULLSCREEN if pantalla_completa else DisplayServer.WINDOW_MODE_WINDOWED
	var completa = DisplayServer.window_get_mode() == DisplayServer.WINDOW_MODE_FULLSCREEN
	if completa != pantalla_completa:
		DisplayServer.window_set_mode(modo)
	cambio.emit()
