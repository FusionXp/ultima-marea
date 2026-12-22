extends Node
# Juega la supervivencia sola y revisa cada parte.   -- comida | construir | morir | marea | guardar | continuar

const CARPETA = "res://pruebas/capturas/fase4/"

var isla = null
var terreno = null
var reloj = null
var j = null
var fallos = 0
var avisos = []


func _ready():
	DirAccess.make_dir_recursive_absolute(CARPETA)
	var parte = OS.get_cmdline_user_args()[0]
	Partida.con_menu = parte == "continuar"
	Partida.ruta = "user://prueba_%s.dat" % ("guardar" if parte == "continuar" else parte)
	Inventario.aviso.connect(func(t): avisos.append(t))
	abrir()
	await esperar(1.0)
	await call("revisar_" + parte)
	print("fallos ", parte, " ", fallos)
	get_tree().quit()


func abrir():
	isla = load("res://escenas/isla.tscn").instantiate()
	add_child(isla)
	terreno = isla.get_node("Terreno")
	reloj = isla.get_node("Reloj")
	j = isla.get_node("Jugador")
	isla.get_node("Clima").automatico = false


func esperar(s):
	await get_tree().create_timer(s).timeout


func comprobar(que, bien, detalle = ""):
	print("bien   " if bien else "FALLO  ", que, "  ", detalle)
	if not bien:
		fallos += 1


func foto(nombre):
	await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_jpg(CARPETA + nombre + ".jpg", 0.9)


func tocar(accion):
	for si in [true, false]:
		var e = InputEventAction.new()
		e.action = accion
		e.pressed = si
		Input.parse_input_event(e)
		await get_tree().physics_frame
		await get_tree().process_frame


func mirar_a(punto):
	var h = punto - (j.global_position + Vector3.UP * (j.ALTURA_OJOS - j.agachado))
	j.giro = atan2(-h.x, -h.z)
	j.mirada = atan2(h.y, Vector2(h.x, h.z).length())


# Se para cerca de la cosa, la mira y pulsa la E.
func ir_y_usar(cosa, lejos = 1.4):
	var c = cosa.centro()
	for i in 12:
		var lado = Vector2.from_angle(TAU * i / 12.0) * lejos
		j.teletransportar(Vector3(c.x + lado.x, max(terreno.altura(c.x + lado.x, c.z + lado.y), c.y - 0.6) + 0.1, c.z + lado.y))
		await esperar(0.15)
		mirar_a(c)
		await esperar(0.2)
		if j.interaccion.elegido == cosa:
			break
	var bien = j.interaccion.elegido == cosa
	await tocar("usar")
	return bien


func dijo(texto):
	return avisos.any(func(a): return texto in a)


func revisar_comida():
	var coco = isla.get_node("Cocos/Coco")
	Necesidades.hambre = 50.0
	Necesidades.sed = 50.0
	comprobar("encuentra el coco", await ir_y_usar(coco), isla.get_node("Hud/Ayuda").text)
	await esperar(1.2)
	await foto("comer")
	await esperar(1.8)
	comprobar("comer coco", Necesidades.hambre > 74.0 and Necesidades.sed > 64.0 and not is_instance_valid(coco), "%.1f %.1f" % [Necesidades.hambre, Necesidades.sed])
	var mata = get_tree().get_first_node_in_group("arbustos")
	Necesidades.hambre = 50.0
	await ir_y_usar(mata)
	await esperar(0.9)
	comprobar("bayas y fibra", Necesidades.hambre > 57.5 and Inventario.cantidad("fibra") > 0 and mata.agotado, "%.1f" % Necesidades.hambre)
	await beber()
	await frio()


func beber():
	var lago = isla.get_node("Lugares/Lago").global_position
	Necesidades.sed = 30.0
	for i in 60:
		var p = lago + Vector3(4.0 + i * 0.15, 0, 0)
		if terreno.nivel_agua(p.x, p.z) - terreno.altura(p.x, p.z) < 0.25:
			j.teletransportar(Vector3(p.x, terreno.altura(p.x, p.z) + 0.1, p.z))
			break
	await esperar(0.4)
	mirar_a(Vector3(lago.x, terreno.nivel_agua(lago.x, lago.z), lago.z))
	j.mirada = -0.9
	await esperar(0.4)
	print("   ayuda ", isla.get_node("Hud/Ayuda").text)
	await tocar("usar")
	await esperar(1.15)
	await foto("beber")
	await esperar(1.2)
	comprobar("beber del lago", Necesidades.sed > 73.0, "%.1f" % Necesidades.sed)
	var mar = Vector3(-7, 0, 226)
	while terreno.altura(mar.x, mar.z) > -0.1:
		mar.z += 0.5
	j.teletransportar(mar)
	j.giro = PI
	j.mirada = -0.9
	await esperar(0.4)
	comprobar("el mar no se bebe", j.interaccion.elegido == null)


func frio():
	j.teletransportar(Vector3(-7.45, 2.2, 213.4))
	reloj.saltar_a(1, 23.0)
	Necesidades.calor = 50.0
	await esperar(4.0)
	comprobar("de noche baja el calor", Necesidades.calor < 48.5, "%.1f" % Necesidades.calor)
	Necesidades.calor = 20.0
	Necesidades.vida = 35.0
	Necesidades.espera_aviso = 0.0
	await esperar(1.5)
	await foto("hud_estado")
	var fuego = isla.get_node("Puestos").poner_en_suelo("fogata", j.global_position.x + 1.5, j.global_position.z - 3.0)
	mirar_a(fuego.global_position + Vector3.UP * 0.6)
	await esperar(2.0)
	await foto("fogata_noche")
	comprobar("la fogata calienta", Necesidades.calor > 28.0, "%.1f" % Necesidades.calor)
	comprobar("aviso de frio", dijo("Tienes frío"))


func buscar_llano():
	for i in 4000:
		var p = Vector2.from_angle(randf() * TAU) * randf_range(60, 200)
		var h = terreno.altura(p.x, p.y)
		if h < 1.8 or h > 12.0 or terreno.nivel_agua(p.x, p.y) > h - 1:
			continue
		j.teletransportar(Vector3(p.x, h + 0.05, p.y))
		for g in 8:
			j.giro = TAU * g / 8.0
			isla.get_node("Constructor")._physics_process(0.0)
			if isla.get_node("Constructor").motivo == "":
				return true
	return false


func revisar_construir():
	var c = isla.get_node("Constructor")
	Inventario.cosas = {"rama": 30, "piedra": 12, "fibra": 20, "madera": 10, "pieza_radio": 3}
	await tocar("fabricar")
	await esperar(0.4)
	await foto("panel_fabricar")
	isla.get_node("Hud").panel.cerrar()
	for cual in ["hacha", "antorcha", "radio"]:
		Inventario.fabricar(cual)
	comprobar("hacha, antorcha y radio", Inventario.herramientas.size() == 3 and Inventario.cantidad("pieza_radio") == 0, str(Inventario.herramientas))
	await esperar(1.0)
	Inventario.fabricar("fogata")
	await esperar(0.3)
	comprobar("aparece la muestra", c.muestra != null, c.motivo)
	await foto("muestra_fogata")
	await tocar("pausa")
	comprobar("Escape cancela", c.muestra == null and Inventario.cantidad("rama") >= 26)
	Inventario.fabricar("fogata")
	await esperar(0.2)
	await tocar("golpear")
	comprobar("fogata puesta", get_tree().get_nodes_in_group("fogata").size() == 1, c.motivo)
	Inventario.fabricar("refugio")
	await get_tree().physics_frame
	comprobar("hay sitio para el refugio", buscar_llano())
	await esperar(0.6)
	await foto("muestra_refugio")
	await tocar("golpear")
	await esperar(0.5)
	var refugio = get_tree().get_first_node_in_group("refugio")
	comprobar("refugio puesto", refugio != null and Inventario.cantidad("madera") == 2, c.motivo)
	if refugio:
		await foto("refugio_puesto")
		await subir(refugio)


func subir(refugio):
	var pie = refugio.pie_de_rampa()
	pie.y = terreno.altura(pie.x, pie.z) + 0.1
	j.teletransportar(pie)
	await esperar(0.3)
	var arriba = refugio.to_global(Vector3(0, 5.5, -0.6))
	mirar_a(arriba)
	j.mirada = 0.2
	Input.action_press("adelante")
	var t = 0.0
	while t < 6.0 and refugio.to_local(j.global_position).z > 0.2:
		mirar_a(arriba + Vector3.UP * 1.6)
		await get_tree().physics_frame
		t += 1.0 / 60.0
	Input.action_release("adelante")
	await esperar(0.4)
	comprobar("sube por la rampa", Necesidades.en_refugio, "%.1f s, alto %.2f" % [t, refugio.to_local(j.global_position).y])
	reloj.saltar_a(1, 12.0)
	mirar_a(refugio.get_node("Cama/Choque").global_position)
	await esperar(0.4)
	print("   ayuda ", isla.get_node("Hud/Ayuda").text)
	await tocar("usar")
	comprobar("de dia no duerme", dijo("Todavía es de día"))
	reloj.saltar_a(1, 20.0)
	await esperar(0.5)
	await foto("refugio_noche")
	await tocar("usar")
	await esperar(2.5)
	await foto("durmiendo")
	await esperar(3.6)
	comprobar("duerme hasta el amanecer", reloj.dia == 2 and reloj.hora < 6.5 and dijo("Amanece el día 2"), "%d %.1f" % [reloj.dia, reloj.hora])
	comprobar("guarda al dormir", Partida.hay() and j.puede_moverse)


func revisar_morir():
	j.teletransportar(Vector3(24, terreno.altura(24, -40) + 0.2, -40))
	Necesidades.vida = 0.4
	Necesidades.hambre = 0.0
	await esperar(2.6)
	await foto("morir")
	await esperar(5.5)
	var inicio = isla.get_node("Lugares/Inicio").global_position
	comprobar("reaparece en el inicio", j.global_position.distance_to(inicio) < 2.0, str(j.global_position))
	comprobar("con vida", Necesidades.vida > 55.0 and Necesidades.hambre > 45.0 and Necesidades.activo and j.puede_moverse)


func revisar_marea():
	var mar = isla.get_node("Agua/Mar")
	var marea = isla.get_node("Marea")
	reloj.corre = false
	reloj.saltar_a(3, 8.1)
	j.teletransportar(Vector3(-7.45, 2.2, 213.4))
	j.giro = PI
	j.mirada = -0.15
	await foto("marea_0")
	Engine.time_scale = 6.0
	await hasta(func(): return mar.nivel < -1.55, 60)
	comprobar("el mar se retira", marea.etapa == "retirada" and mar.nivel < -1.55, "%.2f" % mar.nivel)
	Engine.time_scale = 1.0
	await foto("marea_1_retirada")
	comprobar("esa noche no deja dormir", marea.nerviosa())
	var sueltos = get_tree().get_nodes_in_group("sueltos").size()
	reloj.saltar_a(3, 18.6)
	Engine.time_scale = 4.0
	await hasta(func(): return j.global_position.y < mar.nivel - 0.5, 100)
	Engine.time_scale = 1.0
	var vida = Necesidades.vida
	var antes = j.global_position
	await foto("marea_2_llega")
	await esperar(2.0)
	comprobar("arrastra y lastima", Necesidades.vida < vida - 5.0 and j.global_position.length() > antes.length() + 1.0, "%.1f m" % (j.global_position.length() - antes.length()))
	j.teletransportar(Vector3(24, terreno.altura(24, -40) + 0.2, -40))
	Necesidades.vida = 100.0
	Engine.time_scale = 6.0
	await hasta(func(): return mar.nivel > 4.95, 100)
	comprobar("sube a 5 m", mar.nivel > 4.95 and marea.etapa == "sube", "%.2f" % mar.nivel)
	Engine.time_scale = 1.0
	await get_tree().process_frame
	var quedan = get_tree().get_nodes_in_group("sueltos").size()
	comprobar("se lleva lo suelto", quedan < sueltos - 50, "%d a %d" % [sueltos, quedan])
	j.teletransportar(Vector3(-7, terreno.altura(-7, 150) + 0.2, 150))
	j.giro = PI
	await esperar(0.5)
	await foto("marea_3_alta")
	reloj.saltar_a(4, 2.6)
	Engine.time_scale = 6.0
	await hasta(func(): return marea.etapa == "pasada", 150)
	Engine.time_scale = 1.0
	var restos = isla.get_node("Puestos").get_children().filter(func(o): return o is Cofre)
	comprobar("baja y deja restos", marea.etapa == "pasada" and restos.size() == 2, "%.2f" % mar.nivel)
	reloj.saltar_a(4, 8.0)
	await ir_y_usar(restos[0])
	await esperar(0.9)
	await foto("cofre_abierto")
	comprobar("abre el cofre", isla.get_node("Hud").ventana_cofre.visible)
	isla.get_node("Hud").ventana_cofre.cerrar()
	await esperar(0.8)
	print("   ", avisos)


func hasta(listo, tope):
	var t = 0.0
	while not listo.call() and t < tope:
		await get_tree().physics_frame
		t += get_physics_process_delta_time()


func revisar_guardar():
	Inventario.cosas = {"rama": 7, "madera": 3}
	Inventario.herramientas = ["hacha"]
	var cofre = isla.get_node("Hallazgos/CofreGaviota")
	comprobar("alcanza el cofre", await ir_y_usar(cofre))
	await esperar(0.8)
	await foto("cofre")
	isla.get_node("Hud").ventana_cofre.cerrar()
	cofre.vaciar()
	var rama = isla.get_node("Sueltos").get_children().filter(func(o): return o is Recogible and o.tipo == "rama")[5]
	await ir_y_usar(rama)
	await esperar(0.8)
	var arbol = isla.get_node("Palmeras").get_child(7)
	for i in 12:
		if not arbol.cayendo:
			arbol.recibir_golpe(arbol.global_position + Vector3.UP, Vector3.RIGHT, arbol.global_position + Vector3.RIGHT)
	isla.get_node("Puestos").poner_en_suelo("fogata", 30.0, -30.0)
	Necesidades.hambre = 61.0
	isla.get_node("Clima").poner_ya("nublado")
	reloj.saltar_a(2, 15.5)
	j.teletransportar(Vector3(24, terreno.altura(24, -40) + 0.2, -40))
	j.giro = 1.0
	j.brazos.cambiar_a("hacha")
	await esperar(1.0)
	comprobar("guarda", Partida.guardar(), str(Partida.quitados))


# Se corre despues de "guardar", en otro proceso: es como cerrar el juego y volver.
func revisar_continuar():
	var hud = isla.get_node("Hud")
	comprobar("el menu ofrece continuar", hud.menu.continuar.visible)
	hud.menu.continuar.pressed.emit()
	await esperar(2.2)
	comprobar("mochila", Inventario.cantidad("rama") == 8 and Inventario.cantidad("madera") == 4 and Inventario.cantidad("pieza_radio") == 1 and Inventario.tiene("hacha"), str(Inventario.cosas))
	comprobar("hambre", abs(Necesidades.hambre - 61.0) < 1.0)
	comprobar("hora", reloj.dia == 2 and abs(reloj.hora - 15.5) < 0.3, "%d %.2f" % [reloj.dia, reloj.hora])
	comprobar("clima", isla.get_node("Clima").estado == "nublado")
	comprobar("lugar", Vector2(j.global_position.x - 24, j.global_position.z + 40).length() < 0.5 and j.brazos.herramienta == "hacha", str(j.global_position))
	comprobar("fogata", get_tree().get_nodes_in_group("fogata").size() == 1)
	comprobar("cofre vacio", isla.get_node("Hallazgos/CofreGaviota").cantidad == 0)
	comprobar("la rama y la palmera ya no estan", Partida.quitados.size() == 2 and Partida.quitados.all(func(r): return not isla.has_node(r)), str(Partida.quitados))
	await foto("continuado")


func revisar_luz():
	reloj.corre = false
	reloj.saltar_a(1, 22.0)
	j.teletransportar(Vector3(-7.45, 2.2, 213.4))
	isla.get_node("Puestos").poner_en_suelo("fogata", -7.45, 209.8)
	mirar_a(Vector3(-7.45, 2.4, 209.8))
	await esperar(3.0)
	await foto("fuego_a")
	await esperar(0.4)
	await foto("fuego_b")
	isla.get_node("Clima").poner_ya("tormenta")
	isla.get_node("Clima").falta_rayo = 99.0
	j.teletransportar(Vector3(-20, 2.6, 205))
	j.giro = 0.4
	j.mirada = 0.0
	await esperar(1.0)
	await foto("tormenta_noche")
	isla.get_node("Clima").caer_rayo()
	await esperar(0.05)
	await foto("tormenta_rayo")


# Todas las ventanas, sin nada cortado. Se corre con --windowed --resolution 1280x720 y con 1920x1080.
func revisar_ventanas():
	var hud = isla.get_node("Hud")
	for cosa in ["rama", "piedra", "fibra", "madera"]:
		Inventario.agregar(cosa, 6)
	Partida.guardar()
	var cofre = get_tree().get_first_node_in_group("cofres")
	var alto = get_window().size.y
	for ventana in ["juego", "fabricar", "cofre"]:
		if ventana == "fabricar":
			hud.abrir_panel()
		elif ventana == "cofre":
			hud.abrir_cofre(cofre)
		else:
			Necesidades.cambio.emit()
			hud.mostrar_ayuda("E   Recoger rama")
			hud.avisar("Bigotes se sienta y maúlla. Encontró algo.")
		await esperar(0.7)
		await foto("v_%s_%d" % [ventana, alto])
		comprobar("%s cabe" % ventana, cortados(hud).is_empty(), str(cortados(hud), " ", get_viewport().get_texture().get_size()))
		hud.cerrar_todo()
		await esperar(0.4)


func cortados(nodo):
	var lista = []
	var pantalla = Rect2(Vector2.ZERO, get_viewport().get_visible_rect().size).grow(1.0)
	for c in nodo.find_children("*", "Control", true, false):
		if c.is_visible_in_tree() and (c is Label or c is Button or c is ProgressBar) and not pantalla.encloses(c.get_global_rect()):
			lista.append(String(c.name))
	return lista


# Un archivo roto se ignora y se empieza de cero.
func revisar_danada():
	Partida.guardar()
	comprobar("la buena se lee", Partida.hay())
	var bien = FileAccess.get_file_as_bytes(Partida.ruta)
	var letras = "esto no es una partida".to_utf8_buffer()
	for caso in [["vacia", PackedByteArray()], ["con letras", letras], ["a la mitad", bien.slice(0, bien.size() / 2)]]:
		var archivo = FileAccess.open(Partida.ruta, FileAccess.WRITE)
		archivo.store_buffer(caso[1])
		archivo.close()
		comprobar("partida " + caso[0] + " se ignora", not Partida.hay())


func revisar_calidades():
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	j.teletransportar(Vector3(-8, terreno.altura(-8, 214) + 0.1, 214))
	j.giro = 0.0
	for nivel in [2, 1, 0]:
		Calidad.poner(nivel)
		await esperar(1.5)
		var tiempos = []
		for i in 500:
			var antes = Time.get_ticks_usec()
			await get_tree().process_frame
			tiempos.append((Time.get_ticks_usec() - antes) / 1000.0)
		tiempos.sort()
		print("   ", Calidad.NOMBRES[nivel], "  fps ", snappedf(1000.0 / tiempos[250], 1), "   cuadro lento ", snappedf(tiempos[494], 0.1), " ms   pantalla ", get_window().size)
	Calidad.poner(2)
