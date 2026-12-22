extends Control

signal pide_nueva

@onready var botones = $Botones
@onready var continuar = $Botones/Continuar


func _ready():
	continuar.pressed.connect(func(): $"..".isla.continuar())
	$Botones/Nueva.pressed.connect(pide_nueva.emit)
	$Botones/Ajustes.pressed.connect(func(): $"../Ajustes".abrir($Botones/Ajustes))
	$Botones/Controles.pressed.connect(func(): $"../Controles".abrir($Botones/Controles))
	$Botones/Salir.pressed.connect(func(): get_tree().quit())


func abrir():
	show()
	var datos = Partida.leer()
	continuar.visible = not datos.is_empty()
	$Guardada.visible = continuar.visible
	if continuar.visible:
		$Guardada.text = "Partida guardada: día %d, %02d:%02d" % [datos.Reloj.dia, int(datos.Reloj.hora), int(fmod(datos.Reloj.hora, 1.0) * 60.0)]
		continuar.grab_focus()
	else:
		$Botones/Nueva.grab_focus()
