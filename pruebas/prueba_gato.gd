extends Node
# Revisa a Bigotes.   -- pasos | seguir | guiar | refugio | mimo

const CARPETA = "res://pruebas/capturas/fase4/"
var isla = null
var terreno = null
var gato = null
var j = null
var huesos = null
var fallos = 0
var avisos = []
var camara = Camera3D.new()


var proximo_aviso = 0


func _ready():
	Partida.con_menu = false
	Partida.ruta = "user://prueba_gato.dat"
	Inventario.aviso.connect(func(t): avisos.append(t))
	isla = load("res://escenas/isla.tscn").instantiate()
	add_child(isla)
	add_child(camara)
	camara.near = 0.02
	camara.fov = 45
	camara.physics_interpolation_mode = Node.PHYSICS_INTERPOLATION_MODE_OFF
	isla.get_node("Clima").automatico = false
	isla.get_node("Reloj").corre = false
	isla.get_node("Reloj").hora = 9.0
	terreno = isla.get_node("Terreno")
	gato = isla.get_node("Bigotes")
	j = isla.get_node("Jugador")
	huesos = gato.find_children("*", "Skeleton3D", true, false)[0]
	await esperar(0.8)
	var parte = OS.get_cmdline_user_args()[0]
	await call("revisar_" + parte)
	print("fallos ", parte, " ", fallos)
	get_tree().quit()


func esperar(s):
	await get_tree().create_timer(s).timeout


func comprobar(que, bien, detalle = ""):
	print("bien   " if bien else "FALLO  ", que, "  ", detalle)
	if not bien:
		fallos += 1


func foto(nombre):
	await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_jpg(CARPETA + nombre + ".jpg", 0.92)


func suelo(x, z):
	return Vector3(x, terreno.altura(x, z) + 0.05, z)


func punta(pata):
	var h = huesos.find_bone(pata)
	var hoja = 0.036 if "pie" in pata else 0.040
	return huesos.global_transform * (huesos.get_bone_global_pose(h) * Vector3(0, hoja, 0))


# Mientras una pata esta abajo no deberia moverse. Mide cuanto se corre respecto a lo que avanza el gato.
func revisar_pasos():
	gato.set_physics_process(false)
	Engine.physics_ticks_per_second = 240
	Engine.max_physics_steps_per_frame = 16
	gato.cuerpo.arbol.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_PHYSICS
	for v in [0.6, 1.2, 1.44, 2.2, 3.3, 3.8, 4.5, 7.5]:
		gato.poner_en(suelo(-60, 195) + Vector3.UP * 50)
		gato.rotation.y = -PI / 2.0
		var notas = []
		var antes = {}
		var dibujo = gato.global_position
		for i in 600:
			gato.global_position.x += v / 240.0
			gato.cuerpo.dar_pasos(v, 0.0)
			await get_tree().physics_frame
			if i < 200:
				continue
			for pata in ["mano_d", "mano_i", "pie_d", "pie_i"]:
				var p = punta(pata)
				var bajo = p.y - gato.global_position.y < 0.0115
				if antes.has(pata) and bajo and antes[pata].y - gato.global_position.y < 0.0115:
					notas.append(Vector2(p.x - antes[pata].x, p.z - antes[pata].z).length() * 240.0 / v)
				antes[pata] = p
		notas.sort()
		comprobar("patas a %.1f m/s" % v, notas[notas.size() / (2 if v < 4.0 else 4)] < 0.12, "lo normal %d %%, tres de cada cuatro menos de %d %%  (%d)" % [notas[notas.size() / 2] * 100, notas[notas.size() * 3 / 4] * 100, notas.size()])


# El jugador camina y corre por la selva: el gato tiene que llegar por su cuenta.
func revisar_seguir():
	var viejo = 0
	for lugar in [Vector2(20, 180), Vector2(-40, 150), Vector2(-20, 110), Vector2(24, 60)]:
		var desde = j.global_position
		var hasta = suelo(lugar.x, lugar.y)
		var t = desde.distance_to(hasta) / 5.0
		var antes = gato.global_position
		var saltos = 0
		for i in int(t * 60):
			var p = desde.lerp(hasta, i / (t * 60.0))
			j.teletransportar(suelo(p.x, p.z))
			await get_tree().physics_frame
			if gato.global_position.distance_to(antes) > 1.0:
				saltos += 1
				print("   salto de ", antes.snappedf(0.1), " a ", gato.global_position.snappedf(0.1))
			ver_trabado()
			antes = gato.global_position
		var espera = 0.0
		while gato.lejos_de(j) > 4.0 and espera < 12.0:
			await esperar(0.1)
			ver_trabado()
			espera += 0.1
		comprobar("llega a %s" % lugar, gato.lejos_de(j) <= 4.0 and saltos == 0, "%.1f m, %.1f s despues, saltos %d" % [gato.lejos_de(j), espera, saltos])


func ver_trabado():
	if gato.trabado > 0.9 and Time.get_ticks_msec() > proximo_aviso:
		proximo_aviso = Time.get_ticks_msec() + 500
		var choca = gato.get_last_slide_collision()
		print("   trabado en ", gato.global_position.snappedf(0.1), " con ", choca.get_collider().get_path() if choca else "nada", " ruta ", gato.ruta.slice(0, 3))


func revisar_guiar():
	gato.guiar()
	var destino = gato.destino
	print("   destino ", destino.name if destino else "nada", " a ", gato.lejos_de(destino) if destino else 0.0)
	comprobar("avisa", avisos.any(func(a): return "Síguelo" in a))
	var t = 0.0
	var peor = 0.0
	while gato.modo == "guiar" and t < 70.0:
		var d = gato.global_position - j.global_position
		if d.length() > 3.0:
			var p = j.global_position + d.normalized() * 4.3 / 60.0
			j.teletransportar(suelo(p.x, p.z))
			j.giro = atan2(-d.x, -d.z)
			j.mirada = -0.2
		await get_tree().physics_frame
		t += 1.0 / 60.0
		if absf(t - 5.0) < 0.01:
			await foto("gato_guia")
	comprobar("llega al destino", gato.modo == "llego" and gato.lejos_de(destino) < 2.6, "%.0f s" % t)
	gato.modo = "quieto"
	gato.espera_guia = 5.0
	gato.guiar()
	comprobar("descansa entre guias", avisos.any(func(a): return "lame una pata" in a))
	print("   faltan ", gato.cosas_por_encontrar().size())


func revisar_refugio():
	var c = isla.get_node("Constructor")
	Inventario.cosas = {"madera": 8, "fibra": 6, "rama": 4}
	Inventario.fabricar("refugio")
	for i in 4000:
		var p = Vector2.from_angle(randf() * TAU) * randf_range(60, 200)
		if terreno.altura(p.x, p.y) > 1.8:
			j.teletransportar(suelo(p.x, p.y))
			j.giro = randf() * TAU
			c._physics_process(0.0)
			if c.motivo == "":
				break
	c.construir()
	await esperar(0.2)
	gato.aparecer_cerca()
	await esperar(0.5)
	var r = get_tree().get_first_node_in_group("refugio")
	j.teletransportar(r.lugar_arriba())
	for p in [Vector3(0, 0, 6), Vector3(0.5, 0, -5), Vector3(4, 0, 0), Vector3(-1, 0, 1)]:
		var q = r.to_global(p)
		gato.poner_en(suelo(q.x, q.z))
		gato.quedarse("quieto", 0.1, 0.2)
		var tarda = await hasta(func(): return r.to_local(gato.global_position).y > 5.3, 14.0)
		comprobar("sube desde %s" % p, tarda < 13.5, "%.1f s   %s hacia %s, modo %s, ruta %d" % [tarda, r.to_local(gato.global_position).snappedf(0.1), r.to_local(gato.trepar()).snappedf(0.1), gato.modo, gato.ruta.size()])
	var t = await hasta(func(): return r.to_local(gato.global_position).y > 5.3 and gato.modo != "seguir", 20.0)
	comprobar("sube al refugio", r.to_local(gato.global_position).y > 5.3, "%.1f s" % t)
	Engine.time_scale = 3.0
	await esperar(30.0)
	Engine.time_scale = 1.0
	comprobar("se queda arriba", r.to_local(gato.global_position).y > 5.3, str(r.to_local(gato.global_position)))
	camara.current = true
	camara.global_position = r.to_global(Vector3(-1.5, 6.6, -1.6))
	camara.look_at(gato.global_position + Vector3.UP * 0.15)
	await esperar(0.2)
	await foto("gato_refugio")
	print("   pie ", r.to_local(r.pie_de_rampa()))
	var abajo = r.pie_de_rampa() + r.global_basis.z * 4.0
	j.teletransportar(suelo(abajo.x, abajo.z))
	t = await hasta(func(): return gato.global_position.y - terreno.altura(gato.global_position.x, gato.global_position.z) < 0.3, 20.0)
	comprobar("baja del refugio", t < 19.5 and gato.lejos_de(j) < 9.0, "%.1f s" % t)


func hasta(listo, tope):
	var t = 0.0
	while not listo.call() and t < tope:
		await esperar(0.1)
		t += 0.1
	return t


func revisar_mimo():
	gato.set_physics_process(false)
	gato.poner_en(suelo(-7.4, 211.6))
	gato.rotation.y = 2.0
	gato.modo = "sentado"
	j.giro = 0.0
	j.mirada = -0.7
	gato.set_physics_process(true)
	gato.falta = 9.0
	await esperar(0.5)
	comprobar("ofrece acariciar", j.interaccion.elegido == gato.get_node("Caricia"), isla.get_node("Hud/Ayuda").text)
	Necesidades.vida = 50.0
	j.brazos.recoger(j.interaccion.elegido)
	for i in 5:
		await esperar(0.55)
		await foto("mimo_%d" % i)
	comprobar("cura", Necesidades.vida > 54.9)
	await esperar(1.0)
	comprobar("termina", not j.brazos.ocupado and gato.modo != "mimo" and j.agachado < 0.3, "%s %.2f" % [gato.modo, j.agachado])


func seguir_con_camara(desde):
	camara.global_position = gato.get_global_transform_interpolated().origin + Basis(Vector3.UP, gato.rotation.y) * desde
	camara.look_at(gato.get_global_transform_interpolated().origin + Vector3.UP * 0.16)


func revisar_fotos():
	isla.get_node("Hud").visible = false
	j.visible = false
	camara.current = true
	# cuesta arriba, andando y corriendo
	for caso in [["cuesta", 1.2, Vector3(1.3, 0.35, -0.2)], ["corre", 7.5, Vector3(1.5, 0.35, -0.3)]]:
		var c = buscar_cuesta()
		gato.poner_en(suelo(c.x, c.z))
		gato.rotation.y = atan2(c.x, c.z)
		gato.set_physics_process(false)
		for i in 60:
			gato.meta = Vector3.ZERO
			gato.ruta = []
			gato.falta_ruta = 9.0
			gato.ruta_hasta = Vector3.ZERO
			gato.avanzar(caso[1], 1.0 / 60.0)
			gato.cuerpo.dar_pasos(gato.rapidez, gato.vuelta)
			gato.cuerpo.inclinar(gato.flota, 1.0 / 60.0)
			await get_tree().physics_frame
			seguir_con_camara(caso[2])
		await foto("m_" + caso[0])
		print("   ", caso[0], " cabeceo ", snapped(rad_to_deg(gato.cuerpo.cabeceo), 0.1), " rapidez ", snapped(gato.rapidez, 0.01))
	gato.set_physics_process(true)
	# nada
	var z = 215.0
	while terreno.altura(-7, z) > -0.6:
		z += 0.5
	j.teletransportar(suelo(-7, z + 5.0))
	gato.poner_en(Vector3(-7, 0.1, z))
	gato.empezar("seguir", 20.0)
	await esperar(1.2)
	seguir_con_camara(Vector3(0.9, 0.5, -0.8))
	await foto("m_nada")
	comprobar("flota", gato.flota and gato.global_position.y > -0.6, "%.2f" % gato.global_position.y)
	# caza
	j.teletransportar(suelo(-7, 205))
	gato.poner_en(suelo(-9, 210))
	var cangrejo = get_tree().get_first_node_in_group("cangrejos")
	cangrejo.global_position = suelo(-12, 213)
	cangrejo.casa = cangrejo.global_position
	gato.presa = cangrejo
	gato.empezar("cazar", 5.0)
	var t = await hasta(func(): return gato.modo != "cazar", 5.0)
	comprobar("alcanza al cangrejo", t < 4.5, "%.1f s" % t)
	await esperar(0.35)
	seguir_con_camara(Vector3(1.0, 0.45, -0.7))
	await foto("m_caza")
	# marea
	isla.get_node("Marea").etapa = "retirada"
	gato.falta_voz = 0.0
	gato.empezar("nervioso", 4.0)
	await esperar(1.0)
	seguir_con_camara(Vector3(0.9, 0.4, -0.8))
	await foto("m_nervioso")


func buscar_cuesta():
	for i in 5000:
		var p = Vector2.from_angle(randf() * TAU) * randf_range(60, 200)
		var h = terreno.altura(p.x, p.y)
		var frente = p * (1.0 - 8.0 / p.length())
		var sube = terreno.altura(frente.x, frente.y) - h
		if h > 2.0 and sube > 3.0 and sube < 4.5 and terreno.pendiente(p.x, p.y) < 32 and terreno.pendiente(frente.x, frente.y) < 32:
			return Vector3(p.x, h, p.y)
	return Vector3.ZERO


func revisar_fps():
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	j.giro = 0.0
	j.mirada = -0.3
	gato.set_physics_process(false)
	for caso in [["sin gato", false], ["gato a 0.8 m", true]]:
		gato.visible = caso[1]
		gato.poner_en(suelo(-7.45, 212.5))
		await esperar(1.0)
		var tiempos = []
		for i in 400:
			var antes = Time.get_ticks_usec()
			await get_tree().process_frame
			tiempos.append((Time.get_ticks_usec() - antes) / 1000.0)
		tiempos.sort()
		print("   ", caso[0], "  fps ", snapped(1000.0 / tiempos[200], 1), "   cuadro lento ", snapped(tiempos[395], 0.1), " ms")


# El gato a un lado del tronco y el jugador al otro, justo enfrente.
func revisar_troncos():
	var arboles = isla.get_node("Selva/SelvaHonda").get_children().filter(func(n): return n is StaticBody3D)
	seed(int(OS.get_cmdline_user_args()[-1]))
	arboles.shuffle()
	var pasa = 0
	var total = 0
	for arbol in arboles:
		var a = arbol.global_position
		var lado = Vector2.from_angle(randf() * TAU)
		var aqui = suelo(a.x + lado.x * 3.5, a.z + lado.y * 3.5)
		var alla = suelo(a.x - lado.x * 7.0, a.z - lado.y * 7.0)
		if terreno.pendiente(a.x, a.z) > 30.0 or absf(aqui.y - alla.y) > 4.0 or total == 14:
			continue
		total += 1
		gato.poner_en(aqui)
		j.teletransportar(alla)
		gato.empezar("seguir", 60.0)
		var t = await hasta(func(): return gato.lejos_de(j) < 4.2, 7.0)
		pasa += int(t < 6.9)
		if t >= 6.9:
			print("   no pasa ", arbol.name, " queda en ", gato.global_position.snappedf(0.1), " a ", snappedf(gato.lejos_de(j), 0.1))
	comprobar("rodea los troncos", pasa == total and total > 8, "%d de %d" % [pasa, total])
