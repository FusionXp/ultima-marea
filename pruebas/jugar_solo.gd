extends Node
# Juega la isleta con teclas y clics de verdad: recoge, fabrica, tala y prende la antorcha.
# Con  -- interfaz  solo saca fotos del panel, para revisar otra resolucion.

const CARPETA = "res://pruebas/capturas/partida/"

var playa = null
var j = null
var cuadros = 0
var lentos = 0
var tiempo = 0.0
var midiendo = false
var fallos = 0


func _ready():
	DirAccess.make_dir_recursive_absolute(CARPETA)
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	playa = load("res://escenas/playa.tscn").instantiate()
	add_child(playa)
	j = playa.get_node("Jugador")
	await esperar(1.0)
	if "interfaz" in OS.get_cmdline_user_args():
		await fotos_interfaz()
	else:
		await partida()
	get_tree().quit()


func _process(delta):
	if midiendo:
		cuadros += 1
		tiempo += delta
		if delta > 1.0 / 60.0:
			lentos += 1


func fotos_interfaz():
	var alto = get_window().size.y
	Inventario.cosas = {"rama": 3, "piedra": 2, "fibra": 1}
	await foto("ayuda_%d" % alto)
	await tecla("fabricar")
	await foto("panel_%d" % alto)


func partida():
	midiendo = true
	await juntar("rama", 3)
	await juntar("piedra", 2)
	await juntar("fibra", 2)
	await fabricar("hacha")
	comprobar("tengo el hacha", Inventario.tiene("hacha") and j.brazos.herramienta == "hacha")
	await a_traves_del_tronco()
	for nombre in ["ArbolGrande", "ArbolChico", "PalmeraAlta", "PalmeraCurva", "PalmeraBaja"]:
		await talar(playa.get_node(nombre))
	await juntar("rama", 2)
	await juntar("fibra", 2)
	await fabricar("antorcha")
	await tecla("antorcha")
	await esperar(0.8)
	comprobar("antorcha en la mano", j.brazos.antorcha.visible)
	await foto("antorcha")
	midiendo = false
	print("cuadros por segundo ", roundi(cuadros / tiempo), "  cuadros mas lentos que 60 fps: ", lentos, " de ", cuadros)
	print("fallos ", fallos, "  inventario ", Inventario.cosas)


func comprobar(que, bien):
	print("  bien  " if bien else "  MAL   ", que)
	if not bien:
		fallos += 1


func esperar(segundos):
	await get_tree().create_timer(segundos).timeout


func apretar(accion, si):
	var e = InputEventAction.new()
	e.action = accion
	e.pressed = si
	Input.parse_input_event(e)


func tecla(accion):
	apretar(accion, true)
	await esperar(0.06)
	apretar(accion, false)
	await esperar(0.15)


func apuntar(punto):
	var hacia = punto - j.camara.global_position
	j.giro = atan2(-hacia.x, -hacia.z)
	j.mirada = atan2(hacia.y, Vector2(hacia.x, hacia.z).length())


func ir_a(punto, cerca):
	var limite = 6.0
	apretar("correr", true)
	apretar("adelante", true)
	while plano(punto).distance_to(plano(j.global_position)) > cerca and limite > 0:
		apuntar(Vector3(punto.x, j.camara.global_position.y - 0.4, punto.z))
		if j.get_slide_collision_count() > 1:
			j.giro += 0.9
		await get_tree().physics_frame
		limite -= 1.0 / 60.0
	apretar("correr", false)
	apretar("adelante", false)
	comprobar("llegar sin atascarse", limite > 0)
	await esperar(0.3)


func plano(p):
	return Vector2(p.x, p.z)


func juntar(tipo, cuantas):
	var meta = Inventario.cantidad(tipo) + cuantas
	var intentos = 0
	while Inventario.cantidad(tipo) < meta and intentos < 5:
		intentos += 1
		var cosa = mas_cerca(tipo)
		if cosa == null:
			break
		await ir_a(cosa.global_position, 1.1)
		apuntar(cosa.centro())
		await esperar(0.15)
		if intentos == 1:
			await foto("recoger_" + tipo)
		apretar("usar", true)
		await esperar(0.34)
		if intentos == 1:
			await foto("mano_" + tipo)
		apretar("usar", false)
		await esperar(0.6)
	comprobar("recoger %s (%d) en %d intentos" % [tipo, Inventario.cantidad(tipo), intentos], Inventario.cantidad(tipo) >= meta)


func mas_cerca(tipo):
	var mejor = null
	var lejos = 999.0
	for c in playa.get_node("Cosas").get_children():
		if c is Recogible and c.tipo == tipo and not c.agotado:
			var d = c.global_position.distance_to(j.global_position)
			if d < lejos:
				lejos = d
				mejor = c
	return mejor


func fabricar(id):
	await tecla("fabricar")
	await foto("panel_" + id)
	for fila in playa.get_node("Hud/Fabricar").lista.get_children():
		if fila.id == id:
			await clic(fila.get_node("Hacer"))
	comprobar("fabricar " + id, Inventario.tiene(id))
	await tecla("fabricar")
	await esperar(0.8)


func clic(boton):
	var lugar = boton.get_global_transform_with_canvas() * (boton.size * 0.5)
	lugar = get_viewport().get_final_transform() * lugar
	for si in [true, false]:
		var e = InputEventMouseButton.new()
		e.button_index = MOUSE_BUTTON_LEFT
		e.pressed = si
		e.position = lugar
		e.global_position = lugar
		Input.parse_input_event(e)
		await esperar(0.08)


func a_traves_del_tronco():
	var arbol = playa.get_node("ArbolGrande")
	var rama = load("res://escenas/objetos/rama.tscn").instantiate()
	playa.add_child(rama)
	rama.global_position = arbol.global_position + Vector3(0, 0.02, -0.75)
	j.global_position = arbol.global_position + Vector3(0, 0.1, 0.95)
	await esperar(0.2)
	apuntar(rama.centro())
	await esperar(0.2)
	comprobar("no se recoge a traves del tronco", j.interaccion.elegido != rama)
	j.global_position = arbol.global_position + Vector3(0.4, 0.1, -2.1)
	await esperar(0.2)
	apuntar(rama.centro())
	await esperar(0.2)
	comprobar("desde el otro lado si se puede", j.interaccion.elegido == rama)
	rama.queue_free()
	j.global_position = arbol.global_position + Vector3(2.5, 0.2, 3.0)
	await esperar(0.2)


func talar(arbol):
	var nombre = String(arbol.name)
	var antes = Inventario.cantidad("madera")
	await ir_a(arbol.global_position, 1.35)
	apuntar(arbol.global_position + Vector3(0, 1.1, 0))
	await esperar(0.1)
	comprobar("el arbol de enfrente es " + nombre, j.interaccion.mirar_arbol(1.9).get("collider") == arbol)
	var golpes = 0
	while is_instance_valid(arbol) and not arbol.cayendo and golpes < 9:
		apuntar(arbol.global_position + Vector3(0, 1.1, 0))
		apretar("golpear", true)
		await esperar(0.40)
		apretar("golpear", false)
		if golpes == 0:
			await foto("golpe_" + nombre)
		await esperar(0.45)
		golpes += 1
	await esperar(0.35)
	await foto("cae_" + nombre)
	comprobar("talar %s con %d golpes, madera +%d" % [nombre, golpes, Inventario.cantidad("madera") - antes], Inventario.cantidad("madera") > antes)


func foto(nombre):
	var estaba = midiendo
	midiendo = false
	await RenderingServer.frame_post_draw
	var imagen = get_viewport().get_texture().get_image()
	imagen.save_jpg(CARPETA + nombre + ".jpg", 0.92)
	await get_tree().process_frame
	await get_tree().process_frame
	midiendo = estaba
