extends "res://pruebas/prueba_historia.gd"
# Juega la historia entera sin regalarse nada: junta, tala, fabrica, duerme y espera la marea.
# De un lugar a otro se teletransporta, y la espera va acelerada. Primero  -- inicio  y despues  -- cierre  (sigue la partida guardada).

var muertes = 0


func _ready():
	DirAccess.make_dir_recursive_absolute(CARPETA)
	var parte = OS.get_cmdline_user_args()[0]
	Partida.con_menu = true
	Partida.ruta = "user://prueba_completa.dat"
	Ajustes.ruta = "user://prueba_ajustes.cfg"
	if parte == "inicio" and FileAccess.file_exists(Partida.ruta):
		DirAccess.remove_absolute(Partida.ruta)
	Inventario.aviso.connect(func(t): avisos.append(t))
	await get_tree().process_frame
	abrir()
	isla.get_node("Clima").automatico = true
	await esperar(1.5)
	await call("revisar_" + parte)
	comprobar("nunca murio", not dijo("cuerpo adolorido"))
	print("fallos ", parte, " ", fallos, "  segundos ", Time.get_ticks_msec() / 1000)
	get_tree().quit()


func revisar_inicio():
	hud.menu.get_node("Botones/Nueva").pressed.emit()
	await esperar(2.0)
	Input.action_press("saltar")
	comprobar("salta la entrada", await hasta_que(func(): return isla.estado == "jugando", 6))
	Input.action_release("saltar")
	await esperar(1.5)
	await comer_y_beber()
	await paso_llega(1)
	await ir_a(historia.barco.global_position + Vector3(9, 0, 4), historia.barco.global_position)
	await paso_llega(2)
	await ir_y_usar(isla.get_node("Diarios/Diario0"))
	await cerrar_hoja()
	await paso_llega(3)
	await juntar("rama", 3)
	await juntar("piedra", 2)
	await juntar("fibra", 2)
	await fabricar("hacha")
	await paso_llega(4)
	for cofre in get_tree().get_nodes_in_group("cofres"):
		if cofre.contenido == "pieza_radio" and cofre.cantidad > 0:
			await ir_y_usar(cofre)
			await esperar(0.8)
			await tocar("usar")
			await esperar(0.5)
	for cosa in get_tree().get_nodes_in_group("sueltos") + isla.get_node("Hallazgos").get_children():
		if cosa is Recogible and cosa.tipo == "pieza_radio":
			await ir_y_usar(cosa)
			await esperar(0.9)
	await paso_llega(5)
	await juntar("fibra", 1)
	await fabricar("radio")
	await paso_llega(6)
	await juntar("rama", 4)
	await juntar("fibra", 6)
	await talar(8)
	await fabricar("refugio")
	await get_tree().physics_frame
	comprobar("hay sitio para el refugio", buscar_llano())
	await esperar(0.3)
	await tocar("golpear")
	await paso_llega(7)
	print("   dia ", reloj.dia, " hora ", snappedf(reloj.hora, 0.1))
	await dormir(2)


func revisar_cierre():
	comprobar("ofrece continuar", hud.menu.continuar.visible)
	hud.menu.continuar.pressed.emit()
	comprobar("continua", await hasta_que(func(): return isla.estado == "jugando", 6))
	await esperar(1.0)
	comprobar("sigue en el paso 7, dia 2", historia.paso == 7 and reloj.dia == 2, "%d %d" % [historia.paso, reloj.dia])
	await comer_y_beber()
	await dormir(3)
	await comer_y_beber()
	await subir_al_refugio()
	Engine.time_scale = 10.0
	comprobar("se ve el video de la marea", await hasta_que(func(): return hud.cine.visible, 700))
	Engine.time_scale = 1.0
	await esperar(0.5)
	Input.action_press("saltar")
	comprobar("vuelve al refugio", await hasta_que(func(): return j.puede_moverse and not hud.cine.visible, 5))
	Input.action_release("saltar")
	await esperar(1.0)
	Engine.time_scale = 10.0
	await hasta_que(func(): return isla.get_node("Agua/Mar").nivel > 4.9, 200)
	await foto("c_marea")
	comprobar("el refugio aguanta", Necesidades.en_refugio and Necesidades.vida > 50.0, "%.0f" % Necesidades.vida)
	await hasta_que(func(): return isla.marea.etapa == "pasada", 700)
	Engine.time_scale = 1.0
	await paso_llega(8)
	print("   dia ", reloj.dia, " hora ", snappedf(reloj.hora, 0.1), " hambre ", int(Necesidades.hambre), " sed ", int(Necesidades.sed), " calor ", int(Necesidades.calor))
	await ir_a(historia.faro.global_position + Vector3(0, 0, 40), historia.faro.global_position)
	Input.action_press("adelante")
	comprobar("llega al faro caminando", await hasta_que(func():
		mirar_a(historia.faro.global_position)
		return isla.estado == "final", 25))
	Input.action_release("adelante")
	comprobar("video final", await hasta_que(func(): return hud.cine.visible, 5))
	Input.action_press("saltar")
	comprobar("fin del acto 1", await hasta_que(func(): return hud.final.visible and hud.final.modulate.a > 0.95, 10))
	Input.action_release("saltar")
	await foto("c_fin")


func cerrar_hoja():
	await esperar(0.3)
	if hud.diario.visible:
		await tocar("usar")
	await esperar(0.3)


func fabricar(id):
	await tocar("fabricar")
	await esperar(0.4)
	Inventario.fabricar(id)
	await esperar(0.4)
	if hud.panel.visible:
		await tocar("fabricar")
	await esperar(0.8)


func comer_y_beber():
	for i in 3:
		var cocos = isla.get_node("Cocos").get_children().filter(func(c): return not c.is_queued_for_deletion())
		if Necesidades.hambre < 75.0 and not cocos.is_empty():
			await ir_y_usar(cocos[0])
			await esperar(3.0)
	var lago = isla.get_node("Lugares/Lago").global_position
	for i in 60:
		var p = lago + Vector3(4.0 + i * 0.15, 0, 0)
		if terreno.nivel_agua(p.x, p.z) - terreno.altura(p.x, p.z) < 0.25:
			await ir_a(p, Vector3(lago.x, terreno.nivel_agua(lago.x, lago.z), lago.z))
			break
	j.mirada = -0.9
	await esperar(0.4)
	while Necesidades.sed < 80.0:
		var antes = Necesidades.sed
		await tocar("usar")
		await esperar(2.4)
		if Necesidades.sed <= antes:
			break
	comprobar("comio y bebio", Necesidades.hambre > 60.0 and Necesidades.sed > 60.0, "%.0f %.0f" % [Necesidades.hambre, Necesidades.sed])


func juntar(tipo, cuantas):
	var intentos = 0
	while Inventario.cantidad(tipo) < cuantas and intentos < 40:
		intentos += 1
		var cosas = isla.get_node("Sueltos").get_children().filter(func(o): return o is Recogible and o.tipo == tipo and not o.agotado)
		if tipo == "fibra":
			cosas += get_tree().get_nodes_in_group("arbustos").filter(func(m): return not m.agotado)
		if cosas.is_empty():
			break
		await ir_y_usar(cosas.pick_random())
		await esperar(0.9)
	comprobar("junta %d de %s" % [cuantas, tipo], Inventario.cantidad(tipo) >= cuantas, "%d en %d intentos" % [Inventario.cantidad(tipo), intentos])


func talar(cuanta):
	for arbol in isla.get_node("Palmeras").get_children():
		if Inventario.cantidad("madera") >= cuanta:
			break
		await pegarle(arbol)
	comprobar("madera talando", Inventario.cantidad("madera") >= cuanta, Inventario.cantidad("madera"))


func pegarle(arbol):
	var p = arbol.global_position
	await ir_a(p + Vector3(1.3, 0, 0), p + Vector3.UP * 1.3)
	for i in 14:
		if not is_instance_valid(arbol) or arbol.cayendo:
			break
		await tocar("golpear")
		await esperar(0.95)
	await esperar(1.0)


func subir_al_refugio():
	var refugio = get_tree().get_first_node_in_group("refugio")
	var pie = refugio.pie_de_rampa()
	await ir_a(pie)
	var arriba = refugio.to_global(Vector3(0, 7.1, -0.6))
	Input.action_press("adelante")
	await hasta_que(func():
		mirar_a(arriba)
		return refugio.to_local(j.global_position).z < 0.2, 7)
	Input.action_release("adelante")
	await esperar(0.4)
	comprobar("sube al refugio", Necesidades.en_refugio)
	return refugio


func dormir(dia):
	var refugio = await subir_al_refugio()
	Engine.time_scale = 10.0
	await hasta_que(func(): return reloj.hora > 17.1, 600)
	Engine.time_scale = 1.0
	mirar_a(refugio.get_node("Cama/Choque").global_position)
	await esperar(0.5)
	await tocar("usar")
	comprobar("duerme al dia %d" % dia, await hasta_que(func(): return reloj.dia == dia and j.puede_moverse, 12), "%d %.1f" % [reloj.dia, reloj.hora])
