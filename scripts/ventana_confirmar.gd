extends Control
# Pregunta antes de perder algo. Uso:  if await confirmar.preguntar("...", "Si"):

signal elegido(si)

@onready var si = $Papel/Margen/Columna/Botones/Si
@onready var no = $Papel/Margen/Columna/Botones/No


func _ready():
	si.pressed.connect(elegir.bind(true))
	no.pressed.connect(elegir.bind(false))


func preguntar(texto, boton):
	$Papel/Margen/Columna/Texto.text = texto
	si.text = boton
	show()
	no.grab_focus()
	return await elegido


func elegir(cual):
	hide()
	elegido.emit(cual)


func _input(evento):
	if visible and evento.is_action_pressed("pausa"):
		elegir(false)
		get_viewport().set_input_as_handled()
