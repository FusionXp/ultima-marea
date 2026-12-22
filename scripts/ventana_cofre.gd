extends Control

signal cerrado

var cofre = null

@onready var icono = $Papel/Margen/Columna/Fila/Icono
@onready var que = $Papel/Margen/Columna/Fila/Que
@onready var boton_tomar = $Papel/Margen/Columna/Botones/Tomar


func _ready():
	boton_tomar.pressed.connect(tomar)
	$Papel/Margen/Columna/Botones/Dejar.pressed.connect(cerrar)


func abrir(cual):
	cofre = cual
	$Papel/Margen/Columna/Titulo.text = cofre.titulo()
	var hay = cofre.cantidad > 0
	icono.visible = hay
	boton_tomar.visible = hay
	que.text = "Está vacío."
	if hay:
		icono.texture = load("res://interfaz/icono_%s.png" % cofre.contenido)
		que.text = "%s  x%d" % [Inventario.NOMBRES[cofre.contenido], cofre.cantidad]
	show()


func tomar():
	cofre.vaciar()
	cerrar()


func cerrar():
	hide()
	if is_instance_valid(cofre):
		cofre.cerrar()
	cofre = null
	cerrado.emit()


func _input(evento):
	if not visible:
		return
	if evento.is_action_pressed("usar"):
		tomar()
	elif evento.is_action_pressed("pausa") or evento.is_action_pressed("fabricar"):
		cerrar()
	else:
		return
	get_viewport().set_input_as_handled()
