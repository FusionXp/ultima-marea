extends Node
# Foto de la primera vista del juego, sin textos ni gato. Con ella termina el video Despertar.


func _ready():
	Partida.con_menu = false
	Partida.ruta = "user://prueba_foto.dat"
	var isla = load("res://escenas/isla.tscn").instantiate()
	add_child(isla)
	isla.get_node("Clima").automatico = false
	isla.get_node("Reloj").corre = false
	isla.get_node("Hud").hide()
	isla.get_node("Bigotes").hide()
	await get_tree().create_timer(2.0).timeout
	await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_png("res://herramientas/cine/inicio_juego.png")
	get_tree().quit()
