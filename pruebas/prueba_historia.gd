extends "res://pruebas/prueba_supervivencia.gd"
# Juega la historia sola y revisa cada parte.   -- menu | objetivos | radio | diarios | senal | noche | final | cierre | pantallas

var historia = null
var hud = null


func _ready():
	DirAccess.make_dir_recursive_absolute(CARPETA)
	var parte = OS.get_cmdline_user_args()[0]
	Partida.con_menu = parte == "menu"
	Partida.ruta = "user://prueba_historia_%s.dat" % parte
	Ajustes.ruta = "user://prueba_ajustes.cfg"
	if FileAccess.file_exists(Partida.ruta):
		DirAccess.remove_absolute(Partida.ruta)
	Inventario.aviso.connect(func(t): avisos.append(t))
	await get_tree().process_frame
	abrir()
	await esperar(1.5)
	await call("revisar_" + parte)
	print("fallos ", parte, " ", fallos)
	get_tree().quit()


# La isla queda como escena principal, igual que en el juego.
func abrir():
	var nueva = load("res://escenas/isla.tscn").instantiate()
	get_tree().root.add_child(nueva)
	get_tree().current_scene = nueva
	agarrar()
	isla.get_node("Clima").automatico = false


func agarrar():
	isla = get_tree().current_scene
	terreno = isla.get_node("Terreno")
	reloj = isla.get_node("Reloj")
	j = isla.get_node("Jugador")
	historia = isla.historia
	hud = isla.hud


func hasta_que(listo, tope):
	while not listo.call() and tope > 0.0:
		await get_tree().process_frame
		tope -= get_process_delta_time()
	return listo.call()


func ir_a(p, mira = Vector3.ZERO):
	j.teletransportar(Vector3(p.x, max(terreno.altura(p.x, p.z), p.y) + 0.1, p.z))
	if mira:
		mirar_a(mira)
	await esperar(0.4)


# La entrada corta, sin videos. Con videos la revisa prueba_videos.
func revisar_menu():
	isla.cine.videos = "res://no_hay/%s.ogv"
	await esperar(3.0)
	await foto("h_menu")
	comprobar("menu abierto y sin Continuar", hud.menu.visible and not hud.menu.continuar.visible)
	hud.menu.get_node("Botones/Ajustes").pressed.emit()
	await foto("h_ajustes")
	await tocar("pausa")
	comprobar("Esc cierra los ajustes", not hud.get_node("Ajustes").visible and hud.menu.visible)
	hud.menu.get_node("Botones/Nueva").pressed.emit()
	await esperar(4.2)
	await foto("h_intro1")
	comprobar("entrada", isla.estado == "intro" and j.puede_moverse == false)
	await esperar(5.0)
	await foto("h_intro2")
	comprobar("vuelo a la isla", await hasta_que(func(): return hud.titulo.visible and hud.titulo.modulate.a > 0.95, 15))
	await foto("h_intro3")
	await esperar(6.0)
	await foto("h_intro4")
	comprobar("empieza a jugar", await hasta_que(func(): return isla.estado == "jugando", 12))
	await esperar(3.5)
	await foto("h_inicio")
	comprobar("hora 7, hambre 70, sed 55", abs(reloj.hora - 7.0) < 0.2 and Necesidades.hambre > 68 and Necesidades.sed > 53, "%.2f %.1f %.1f" % [reloj.hora, Necesidades.hambre, Necesidades.sed])
	comprobar("camara del jugador y movimiento", j.camara.current and j.puede_moverse and not hud.negro.visible)
	Necesidades.comer(10)
	await esperar(0.5)
	comprobar("cumplir guarda", historia.paso == 1 and Partida.hay())
	await tocar("pausa")
	await esperar(0.6)
	comprobar("pausa detiene la isla", get_tree().paused and hud.pausa.visible)
	await foto("h_pausa")
	hud.pausa.get_node("Papel/Margen/Columna/Botones/Menu").pressed.emit()
	await get_tree().process_frame
	await foto("h_confirmar")
	hud.confirmar.si.pressed.emit()
	await esperar(2.5)
	agarrar()
	comprobar("de vuelta en el menu, con Continuar", isla.estado == "menu" and hud.menu.continuar.visible and not get_tree().paused)
	await foto("h_menu2")
	hud.menu.continuar.pressed.emit()
	await esperar(3.0)
	comprobar("continua en el paso 1", isla.estado == "jugando" and historia.paso == 1 and j.puede_moverse)
	hud.preguntar_nueva()
	await get_tree().process_frame
	comprobar("pide confirmar otra partida", hud.confirmar.visible)
	hud.confirmar.elegir(false)
	# Saltar la entrada.
	isla.nueva_partida()
	await esperar(2.5)
	Input.action_press("saltar")
	comprobar("mantener Espacio salta la entrada", await hasta_que(func(): return isla.estado == "jugando", 5))
	Input.action_release("saltar")
	await esperar(3.0)
	comprobar("tras saltar se ve el juego", not hud.negro.visible and j.camara.current)
	await foto("h_saltado")


func revisar_objetivos():
	historia.empezar()
	comprobar("empieza en 0", historia.paso == 0)
	await esperar(1.5)
	await foto("h_dialogo")
	Necesidades.beber(10)
	await paso_llega(1)
	await ir_a(historia.barco.global_position + Vector3(9, 0, 4), historia.barco.global_position)
	await paso_llega(2)
	await ir_y_usar(isla.get_node("Diarios/Diario0"))
	comprobar("abre la botella", hud.diario.visible and get_tree().paused)
	await foto("h_diario0")
	await tocar("pausa")
	comprobar("cierra y sigue", not get_tree().paused and not hud.pausa.visible and j.puede_moverse)
	await paso_llega(3)
	Inventario.agregar("rama", 3); Inventario.agregar("piedra", 2); Inventario.agregar("fibra", 2)
	Inventario.fabricar("hacha")
	await paso_llega(4)
	Inventario.agregar("pieza_radio", 1)
	await esperar(0.5)
	comprobar("cuenta piezas", "(1/3)" in hud.get_node("Objetivo/Texto").text, hud.get_node("Objetivo/Texto").text)
	await foto("h_piezas")
	Inventario.agregar("pieza_radio", 2)
	await paso_llega(5)


func revisar_radio():
	var marea = isla.marea
	Inventario.herramientas.append("hacha")
	Necesidades.comer(10)
	historia.vio_barco = true
	historia.leidos = [0]
	Inventario.agregar("pieza_radio", 3)
	await paso_llega(5)
	Inventario.agregar("fibra", 1)
	Inventario.fabricar("radio")
	await paso_llega(6)
	await esperar(4.5)
	comprobar("habla Lia por radio", isla.dialogo.estatica.playing)
	await foto("h_radio")
	isla.dialogo.callar()
	Inventario.herramientas.append("refugio")
	await paso_llega(7)
	reloj.saltar_a(3, 18.6)
	comprobar("se retira y avisa Nico", await hasta_que(func(): return "Nico" in hud.subtitulo.texto.text and hud.subtitulo.visible, 20))
	reloj.saltar_a(3, 19.6)
	comprobar("peligro", await hasta_que(func(): return "¡Sobrevive" in historia.mostrado, 20), historia.mostrado)
	await foto("h_marea")
	comprobar("llega la marea", await hasta_que(func(): return marea.etapa == "sube", 60), marea.etapa)
	print("fin  ", historia.paso, " ", historia.mostrado)


func paso_llega(cual):
	comprobar("paso %d" % cual, await hasta_que(func(): return historia.paso >= cual, 3) and historia.paso == cual, historia.mostrado.replace("\n", " "))


func revisar_diarios():
	for i in 6:
		var d = isla.get_node("Diarios/Diario%d" % i)
		await ir_y_usar(d, 1.2 if i != 5 else 0.9)
		comprobar("leer %d" % i, hud.diario.visible and i in historia.leidos)
		await foto("h_hoja%d" % i)
		if hud.diario.visible:
			await tocar("usar")
		await esperar(0.3)
		comprobar("cierra %d" % i, not hud.diario.visible and not get_tree().paused)
		mirar_a(d.global_position)
		await foto("h_sitio%d" % i)
		var barra = hud.diario.texto.get_v_scroll_bar()
		comprobar("cabe %d" % i, not barra.visible, d.global_position)
	historia.leidos = []
	isla.get_node("Agua/Mar").nivel = 3.0
	historia.mojar_diarios()
	comprobar("se mojan los de abajo", 0 in historia.mojados and not 1 in historia.mojados, historia.mojados)
	historia.leer(0)
	await esperar(0.2)
	comprobar("texto borrado", "~~" in hud.diario.texto.text)
	await foto("h_mojado")


func revisar_senal():
	await tocar("senal")
	comprobar("sin radio avisa", "Necesitas reparar la radio primero." in avisos)
	Inventario.herramientas.append("radio")
	await tocar("senal")
	var b = historia.isla.get_node("Lugares/Bunker").global_position
	var fuerzas = []
	for d in [120, 60, 20]:
		await ir_a(b + Vector3(0, 0, d))
		mirar_a(b)
		await esperar(0.3)
		fuerzas.append(isla.get_node("Senal").medir())
	comprobar("mas cerca, mas fuerte", fuerzas[0] < fuerzas[1] and fuerzas[1] < fuerzas[2], fuerzas)
	await foto("h_senal")
	j.giro += PI
	comprobar("de espaldas, mas debil", isla.get_node("Senal").medir() < fuerzas[2] * 0.7)
	await ir_a(b + Vector3(0, 0, 8), b)
	comprobar("llego al bunker", historia.encontro_senal)
	await tocar("senal")
	comprobar("se apaga", not hud.senal.visible)


func revisar_noche():
	reloj.saltar_a(2, 22.0)
	await ir_a(isla.get_node("Lugares/Inicio").global_position)
	var a = isla.get_node("Ahogados")
	a.espera = 0.1
	comprobar("aparece", await hasta_que(func(): return a.get_child_count() > 0, 4))
	var el = a.get_child(0)
	var d = el.global_position.distance_to(j.global_position)
	comprobar("a buena distancia", d > 29 and d < 91, d)
	var hacia = (j.global_position - el.global_position).normalized()
	await ir_a(el.global_position + hacia * 22.0, el.global_position + Vector3.UP)
	comprobar("sigue ahi a 22 m", not el.se_va)
	await esperar(4.0)
	await foto("h_ahogado")
	await ir_a(el.global_position + hacia * 13.0, el.global_position + Vector3.UP)
	await esperar(1.5)
	comprobar("se borra de cerca", not is_instance_valid(el))


# Sin el video, la camara rodea el faro.
func revisar_final():
	isla.cine.videos = "res://no_hay/%s.ogv"
	reloj.saltar_a(4, 11.0)
	Partida.guardar()
	historia.paso = 8
	await ir_a(historia.faro.global_position + Vector3(0, 0, 13))
	comprobar("empieza el final", await hasta_que(func(): return isla.estado == "final", 3))
	await esperar(4.0)
	await foto("h_final1")
	await esperar(6.0)
	comprobar("faro encendido", isla.luz_faro.visible)
	await foto("h_final2")
	await esperar(9.0)
	await foto("h_final3")
	comprobar("panel final", await hasta_que(func(): return hud.final.visible and hud.final.modulate.a > 0.95, 15))
	await foto("h_final4")
	Partida.con_menu = true
	hud.final.get_node("Columna/Volver").pressed.emit()
	await esperar(2.5)
	agarrar()
	comprobar("vuelve al menu", isla.estado == "menu" and hud.menu.visible)


func revisar_pantallas():
	var t = "%d" % get_window().size.x
	Ajustes.subtitulos = 2
	Ajustes.aplicar()
	Inventario.agregar("pieza_radio", 1)
	historia.paso = 4
	isla.dialogo.decir([Textos.RADIO[4]])
	hud.mostrar_senal(0.7)
	Inventario.aviso.emit("La marea alcanzó 3 página(s) que no leíste. Lo que toca el agua, se olvida.")
	await esperar(1.5)
	await foto("h_p_juego_" + t)
	hud.abrir_panel()
	await esperar(0.5)
	await foto("h_p_fabricar_" + t)
	hud.panel.cerrar()
	historia.leer(5)
	await esperar(0.2)
	comprobar("el expediente cabe", not hud.diario.texto.get_v_scroll_bar().visible)
	await foto("h_p_diario_" + t)
	hud.diario.cerrar()
	hud.abrir_pausa()
	await esperar(0.5)
	await foto("h_p_pausa_" + t)
	for n in ["Ajustes", "Controles"]:
		hud.pausa.botones.get_node(n).pressed.emit()
		await foto("h_p_%s_%s" % [n.to_lower(), t])
		await tocar("pausa")
	comprobar("sigue en pausa", hud.pausa.visible)
	hud.pausa.cerrar()
	hud.abrir_final(4)
	await esperar(1.6)
	await foto("h_p_final_" + t)
	hud.final.hide()
	hud.abrir_menu()
	await esperar(0.2)
	await foto("h_p_menu_" + t)
	Ajustes.subtitulos = 1


func revisar_cierre():
	var musica = isla.get_node("Musica")
	comprobar("musica de dia", musica.suena == "dia" and musica.actual.playing)
	reloj.saltar_a(2, 22.0)
	await esperar(0.5)
	comprobar("musica de noche", musica.suena == "noche" and musica.actual.playing)
	musica.actual.seek(28.5)
	await esperar(1.5)
	comprobar("la cancion se repite", musica.actual.playing and musica.actual.get_playback_position() < 5.0)
	Ajustes.poner("musica", 0.0)
	comprobar("volumen de la musica", AudioServer.get_bus_volume_linear(AudioServer.get_bus_index("Musica")) < 0.01)
	Ajustes.poner("musica", 0.7)
	Ajustes.poner("pantalla_completa", true)
	await esperar(1.0)
	comprobar("pantalla completa", DisplayServer.window_get_mode() == DisplayServer.WINDOW_MODE_FULLSCREEN)
	Ajustes.poner("pantalla_completa", false)
	await esperar(1.0)
	comprobar("vuelve a ventana", DisplayServer.window_get_mode() == DisplayServer.WINDOW_MODE_WINDOWED)
	Inventario.herramientas = ["hacha", "radio", "refugio"]
	historia.paso = 7
	historia.leidos = [0, 3]
	isla.marea.etapa = "pasada"
	await paso_llega(8)
	comprobar("Lia llama tras la marea", await hasta_que(func(): return "sigues ahí" in hud.subtitulo.texto.text, 5))
	historia.paso = 2
	historia.leidos = []
	Partida.cargar()
	await esperar(0.5)
	comprobar("carga paso y diarios", historia.paso == 8 and historia.leidos == [0, 3], historia.leidos)
	reloj.saltar_a(1, 10.0)
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	Engine.max_fps = 0
	await esperar(1.0)
	var antes = Engine.get_frames_drawn()
	await esperar(5.0)
	print("fps ", (Engine.get_frames_drawn() - antes) / 5.0, "  ", get_window().size)
