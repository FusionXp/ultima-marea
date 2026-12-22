extends Node3D


func _ready():
	var hud = $Hud
	$Jugador.interaccion.cambio_ayuda.connect(hud.mostrar_ayuda)
