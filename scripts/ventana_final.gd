extends Control


func _ready():
	$Columna/Volver.pressed.connect($"..".volver_al_menu)


func abrir(dias):
	$Columna/Texto.text = Textos.CIERRE % dias
	show()
	modulate.a = 0.0
	create_tween().tween_property(self, "modulate:a", 1.0, 1.5)
	$Columna/Volver.grab_focus()
