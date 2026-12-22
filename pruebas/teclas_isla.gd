extends Node
# Aprieta de verdad F3 a F8, clic, E, F y Tab en la isla para ver que nada da error.

var fallos = 0


func _ready():
	Partida.con_menu = false
	Ajustes.ruta = "user://prueba_ajustes.cfg"
	Partida.ruta = "user://prueba.dat"
	var isla = load("res://escenas/isla.tscn").instantiate()
	add_child(isla)
	var reloj = isla.get_node("Reloj")
	var clima = isla.get_node("Clima")
	await esperar(1.0)
	var hora = reloj.hora
	await tecla(KEY_F3)
	comprobar("F3 adelanta una hora", reloj.hora > hora + 0.9)
	for estado in ["nublado", "lluvia", "tormenta", "despejado"]:
		await tecla(KEY_F4)
		comprobar("F4 pone " + estado, clima.estado == estado)
	for nivel in [0, 1, 2]:
		Ajustes.poner("calidad", nivel)
		await esperar(0.5)
		comprobar("los ajustes ponen calidad " + Calidad.NOMBRES[nivel], Calidad.nivel == nivel)
	for t in [KEY_F, KEY_E, KEY_TAB, KEY_TAB, KEY_SPACE]:
		await tecla(t)
	await tecla(KEY_F5)
	comprobar("F5 da materiales", Inventario.cantidad("madera") == 10)
	await tecla(KEY_F7)
	comprobar("F7 guarda", Partida.hay())
	await tecla(KEY_F8)
	comprobar("F8 salta el objetivo", isla.historia.paso == 1)
	await tecla(KEY_R)
	await tecla(KEY_Q)
	await tecla(KEY_F6)
	comprobar("F6 salta a la marea", reloj.dia == 3 and isla.get_node("Marea").nerviosa())
	reloj.saltar_a(1, 9.0)
	clima.caer_rayo()
	await esperar(0.05)
	comprobar("el rayo ilumina", clima.relampago > 0.5)
	await esperar(3.0)
	clima.falta = 0.0
	await esperar(0.2)
	comprobar("el clima cambia solo", clima.falta > 60)
	print("fallos ", fallos)
	get_tree().quit()


func esperar(segundos):
	await get_tree().create_timer(segundos).timeout


func tecla(cual):
	for abajo in [true, false]:
		var e = InputEventKey.new()
		e.physical_keycode = cual
		e.keycode = cual
		e.pressed = abajo
		Input.parse_input_event(e)
		await esperar(0.1)
	await esperar(0.3)


func comprobar(que, bien):
	print("bien   " if bien else "FALLO  ", que)
	if not bien:
		fallos += 1
