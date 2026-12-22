extends Control
# Lista de teclas. Al cerrar, el foco vuelve al boton que la abrio.

var boton = null


func _ready():
	$Papel/Margen/Columna/Volver.pressed.connect(cerrar)


func abrir(desde):
	boton = desde
	show()
	$Papel/Margen/Columna/Volver.grab_focus()


func cerrar():
	hide()
	boton.grab_focus()


func _input(evento):
	if visible and evento.is_action_pressed("pausa"):
		cerrar()
		get_viewport().set_input_as_handled()
