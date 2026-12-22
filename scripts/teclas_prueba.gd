extends Node
# Solo para probar en el editor: el juego exportado no las tiene. F3: una hora mas. F4: clima. F5: materiales. F6: Gran Marea. F7: guardar. F8: objetivo cumplido.

@onready var reloj = $"../Reloj"
@onready var clima = $"../Clima"


func _ready():
	if not OS.is_debug_build():
		queue_free()


func _unhandled_key_input(evento):
	if not evento.pressed or evento.echo or get_parent().estado != "jugando":
		return
	if evento.keycode == KEY_F3:
		reloj.avanzar(1.0)
		Inventario.aviso.emit(reloj.texto())
	elif evento.keycode == KEY_F4:
		var nombres = clima.ESTADOS.keys()
		clima.poner_ya(nombres[(nombres.find(clima.estado) + 1) % nombres.size()])
		Inventario.aviso.emit("Clima: " + clima.estado)
	elif evento.keycode == KEY_F5:
		for cosa in ["rama", "piedra", "fibra", "madera"]:
			Inventario.agregar(cosa, 10)
	elif evento.keycode == KEY_F6:
		reloj.saltar_a(3, 18.4)
		Inventario.aviso.emit(reloj.texto())
	elif evento.keycode == KEY_F7:
		if Partida.guardar():
			Inventario.aviso.emit("Partida guardada.")
	elif evento.keycode == KEY_F8:
		$"../Historia".saltar_objetivo()
