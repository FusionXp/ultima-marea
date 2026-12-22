extends Control

signal cerrado

@onready var texto = $Papel/Margen/Columna/Texto


func abrir(titulo, contenido):
	$Papel/Margen/Columna/Titulo.text = titulo
	texto.text = contenido
	texto.scroll_to_line(0)
	show()


func cerrar():
	hide()
	cerrado.emit()


func _input(evento):
	if visible and (evento.is_action_pressed("usar") or evento.is_action_pressed("pausa")):
		cerrar()
		get_viewport().set_input_as_handled()
