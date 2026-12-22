class_name Dialogo
extends Node
# Dice las lineas una por una, como "Nico|Hola". Si hay varias conversaciones, esperan su turno.

signal linea(quien, texto)
signal callado

var cola = []
var falta = 0.0
var pausa = 0.0

@onready var estatica = $Estatica


func hablando():
	return falta > 0.0 or pausa > 0.0 or not cola.is_empty()


func decir(lineas, por_radio = false):
	for texto in lineas:
		var partes = texto.split("|")
		cola.append([partes[0], partes[1], por_radio and partes[0] == "Lía"])


# Lo urgente corta lo que se estaba diciendo.
func interrumpir(lineas, por_radio = false):
	callar()
	decir(lineas, por_radio)


func callar():
	cola.clear()
	falta = 0.0
	pausa = 0.0
	estatica.stop()
	callado.emit()


func _process(delta):
	if falta > 0.0:
		falta -= delta
		if falta <= 0.0:
			pausa = 0.3
			estatica.stop()
			callado.emit()
	elif pausa > 0.0:
		pausa -= delta
	elif not cola.is_empty():
		var siguiente = cola.pop_front()
		falta = 2.2 + siguiente[1].length() * 0.05
		linea.emit(siguiente[0], siguiente[1])
		if siguiente[2]:
			estatica.play()
