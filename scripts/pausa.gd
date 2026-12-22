extends Control

signal cerrado
signal pide_menu

@onready var botones = $Papel/Margen/Columna/Botones


func _ready():
	botones.get_node("Seguir").pressed.connect(cerrar)
	botones.get_node("Ajustes").pressed.connect(func(): $"../Ajustes".abrir(botones.get_node("Ajustes")))
	botones.get_node("Controles").pressed.connect(func(): $"../Controles".abrir(botones.get_node("Controles")))
	botones.get_node("Menu").pressed.connect(pide_menu.emit)
	botones.get_node("Salir").pressed.connect(salir)


func abrir():
	show()
	botones.get_node("Seguir").grab_focus()


func cerrar():
	hide()
	cerrado.emit()


func salir():
	if await $"../Confirmar".preguntar("Perderás lo que hiciste desde la última vez que se guardó.", "Salir del juego"):
		get_tree().quit()


func _input(evento):
	if visible and evento.is_action_pressed("pausa"):
		cerrar()
		get_viewport().set_input_as_handled()
