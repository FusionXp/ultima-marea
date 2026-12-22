extends Node
# Revisa la isla: choque del suelo, cosas flotando o enterradas, nado, cueva, bunker, reloj y tala.
# Se puede partir:  -- suelo apoyos reloj

var isla = null
var terreno = null
var j = null
var fallos = 0


func _ready():
	Partida.con_menu = false
	Partida.ruta = "user://prueba.dat"
	isla = load("res://escenas/isla.tscn").instantiate()
	add_child(isla)
	terreno = isla.get_node("Terreno")
	j = isla.get_node("Jugador")
	isla.get_node("Clima").automatico = false
	await esperar(0.5)
	var partes = OS.get_cmdline_user_args()
	for parte in ["suelo", "apoyos", "reloj", "nado", "caminos", "tala", "carrera"]:
		if partes.is_empty() or parte in partes:
			await call("revisar_" + parte)
	print("fallos ", fallos)
	get_tree().quit()


func esperar(segundos):
	await get_tree().create_timer(segundos).timeout


func comprobar(que, bien, detalle = ""):
	print("bien   " if bien else "FALLO  ", que, "  ", detalle)
	if not bien:
		fallos += 1


func rayo(desde, hasta, capa):
	var q = PhysicsRayQueryParameters3D.create(desde, hasta, capa)
	return j.get_world_3d().direct_space_state.intersect_ray(q)


func revisar_suelo():
	var peor = 0.0
	var sin_suelo = 0
	for i in 3000:
		var x = randf_range(-300, 300)
		var z = randf_range(-300, 300)
		var h = terreno.altura(x, z)
		var q = rayo(Vector3(x, h + 0.6, z), Vector3(x, h - 0.6, z), 1)
		if q.is_empty():
			sin_suelo += 1
		elif q.collider == terreno:
			peor = max(peor, abs(q.position.y - h))
	comprobar("el choque sigue al suelo", peor < 0.02 and sin_suelo == 0, "diferencia %.3f m, sin suelo %d" % [peor, sin_suelo])


# Compara el punto mas bajo de cada cosa con el suelo que tiene debajo.
func revisar_apoyos():
	var flotan = []
	var enterradas = []
	var total = 0
	for zona in ["Rocas", "Palmeras", "Selva", "Manglar", "Sueltos", "Campamento", "Barco"]:
		for cosa in isla.get_node(zona).find_children("*", "CollisionObject3D", true, false):
			var malla = cosa.find_children("*", "MeshInstance3D", true, false)[0]
			var caja = malla.global_transform * malla.get_aabb()
			var c = caja.get_center()
			var suelo = terreno.altura(c.x, c.z)
			total += 1
			if cosa is Arbol:
				suelo = terreno.altura(cosa.position.x, cosa.position.z)
			if caja.position.y > suelo + 0.04:
				flotan.append("%s/%s %.2f" % [zona, cosa.name, caja.position.y - suelo])
			if caja.end.y < suelo + 0.02:
				enterradas.append("%s/%s %.2f" % [zona, cosa.name, suelo - caja.end.y])
	comprobar("nada flota", flotan.is_empty(), "%d de %d %s" % [flotan.size(), total, flotan.filter(func(t): return not "Rocas" in t).slice(0, 12) + flotan.slice(0, 3)])
	comprobar("nada enterrado", enterradas.is_empty(), "%d %s" % [enterradas.size(), enterradas.slice(0, 6)])


func revisar_reloj():
	var reloj = isla.get_node("Reloj")
	var avisos = []
	reloj.nuevo_dia.connect(func(d): avisos.append("dia %d" % d))
	reloj.anochecio.connect(func(): avisos.append("noche"))
	reloj.amanecio.connect(func(): avisos.append("amanece"))
	for i in 240:
		reloj.avanzar(0.1)
	comprobar("el reloj avisa", avisos == ["noche", "dia 2", "amanece"], str(avisos) + "  " + reloj.texto())


func llevar(p, mira = Vector3.ZERO):
	j.global_position = p
	j.velocity = Vector3.ZERO
	j.reset_physics_interpolation()
	if mira != Vector3.ZERO:
		var d = mira - p
		j.giro = atan2(-d.x, -d.z)


func revisar_nado():
	llevar(Vector3(0, -3, 245))
	await esperar(2.5)
	comprobar("flota en el mar", j.nadando() and abs(j.global_position.y + 1.15) < 0.25 and not j.bajo_agua, "pies en %.2f" % j.global_position.y)
	Input.action_press("adelante")
	j.giro = PI
	await esperar(6.0)
	Input.action_release("adelante")
	comprobar("la corriente lo devuelve", Vector2(j.global_position.x, j.global_position.z).length() < 272, "a %.0f m del centro" % Vector2(j.global_position.x, j.global_position.z).length())
	llevar(Vector3(-79.75, 6.0, -21.75))
	await esperar(1.5)
	comprobar("agua dulce del lago", j.en_agua(), "hundido %.2f" % j.hundido)


func caminar_a(meta, segundos):
	Input.action_press("adelante")
	var t = 0.0
	while t < segundos:
		var d = meta - j.global_position
		if Vector2(d.x, d.z).length() < 0.6:
			break
		j.giro = atan2(-d.x, -d.z)
		await get_tree().physics_frame
		t += get_physics_process_delta_time()
	Input.action_release("adelante")
	var falta = meta - j.global_position
	return Vector2(falta.x, falta.z).length()


func foto(nombre):
	j.mirada = -0.1
	await esperar(0.4)
	get_viewport().get_texture().get_image().save_jpg("res://pruebas/capturas/isla/%s.jpg" % nombre, 0.9)


func revisar_caminos():
	isla.get_node("Reloj").hora = 11.0
	for n in 2:
		var c = isla.get_node("Cuevas").get_child(n)
		var afuera = c.transform * Vector3(0.5, 0, 16)
		llevar(Vector3(afuera.x, terreno.altura(afuera.x, afuera.z) + 0.3, afuera.z))
		await esperar(0.4)
		await caminar_a(c.transform * Vector3(1.4, 0, 8), 5.0)
		var falta = await caminar_a(c.transform * Vector3(1.6, 0, -3), 5.0)
		var y = (c.transform.affine_inverse() * j.global_position).y
		comprobar("entra a la cueva %d" % (n + 1), falta < 0.7 and y > -1.8 and y < 0.5, "faltan %.1f m, piso %.2f" % [falta, y])
		await foto("cueva_%d_jugador" % (n + 1))
		falta = await caminar_a(afuera, 7.0)
		comprobar("sale de la cueva %d" % (n + 1), falta < 0.7, "faltan %.1f m" % falta)
	var r = isla.get_node("Bunker/Ruinas")
	var puerta = r.transform * Vector3(-0.45, 0.3, -7)
	llevar(Vector3(puerta.x, terreno.altura(puerta.x, puerta.z) + 0.3, puerta.z))
	await esperar(0.4)
	await caminar_a(r.transform * Vector3(-0.45, 0, -3), 4.0)
	var lejos = await caminar_a(r.transform * Vector3(-1.5, 0, 1.0), 4.0)
	comprobar("entra al búnker", lejos < 0.7, "faltan %.1f m" % lejos)
	await foto("bunker_jugador")
	llevar(Vector3(-7.45, 2.2, 213.37))
	await esperar(0.3)
	lejos = await caminar_a(Vector3(10, 0, 150), 25.0)
	comprobar("camina de la playa a la isla", lejos < 1.0, "faltan %.1f m" % lejos)


func revisar_tala():
	Inventario.herramientas = ["hacha", "antorcha"]
	j.brazos.cambiar_a("hacha")
	for tipo in ["Selva/SelvaSuelta/ArbolGrande", "Selva/SelvaSuelta/ArbolAncho", "Selva/SelvaSuelta/ArbolTorcido", "Manglar/Pachira"]:
		var arbol = isla.get_node(tipo)
		var antes = Inventario.cosas.get("madera", 0)
		await acercarse(arbol)
		for g in 14:
			if not is_instance_valid(arbol) or arbol.cayendo:
				break
			j.brazos.golpear()
			await esperar(0.85)
		var ahora = Inventario.cosas.get("madera", 0)
		comprobar("tala " + tipo.get_file(), ahora > antes, "madera %d" % (ahora - antes))


# Busca un lado desde el que se vea el tronco a la altura del pecho y se pone a un paso.
func acercarse(arbol):
	var p = arbol.global_position
	for k in 48:
		var hacia = Vector3.RIGHT.rotated(Vector3.UP, TAU * k / 48.0)
		var h = terreno.altura(p.x, p.z) + 1.1
		var q = rayo(Vector3(p.x, h, p.z) + hacia * 5.0, Vector3(p.x, h, p.z) - hacia, 3)
		if q and q.collider == arbol:
			var pie = q.position + hacia * 1.0
			llevar(Vector3(pie.x, terreno.altura(pie.x, pie.z) + 0.1, pie.z), q.position)
			await esperar(0.4)
			var ojo = q.position - j.camara.global_position
			j.mirada = atan2(ojo.y, Vector2(ojo.x, ojo.z).length())
			await esperar(0.3)
			return
	print("no encontre por donde llegar a ", arbol.name)


# Mapa de 2 m por celda: no se pasa por cuestas fuertes, agua honda, troncos ni rocas.
func hacer_mapa():
	var mapa = AStarGrid2D.new()
	mapa.region = Rect2i(-125, -125, 250, 250)
	mapa.cell_size = Vector2(2, 2)
	mapa.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_ONLY_IF_NO_OBSTACLES
	mapa.update()
	for i in range(-125, 125):
		for k in range(-125, 125):
			var h = terreno.altura(i * 2.0, k * 2.0)
			var tapado = hay_algo(Vector3(i * 2.0, h + 1.2, k * 2.0))
			if tapado or terreno.pendiente(i * 2.0, k * 2.0) > 43 or terreno.nivel_agua(i * 2.0, k * 2.0) - h > 1.0:
				mapa.set_point_solid(Vector2i(i, k))
	return mapa


func hay_algo(punto):
	var q = PhysicsShapeQueryParameters3D.new()
	q.shape = SphereShape3D.new()
	q.shape.radius = 0.95
	q.transform.origin = punto
	q.collision_mask = 3
	q.exclude = [terreno.get_rid()]
	return not j.get_world_3d().direct_space_state.intersect_shape(q, 1).is_empty()


func celda_libre(mapa, p):
	var c = Vector2i(roundi(p.x / 2.0), roundi(p.z / 2.0))
	for r in 9:
		for i in range(-r, r + 1):
			for k in range(-r, r + 1):
				if not mapa.is_point_solid(c + Vector2i(i, k)):
					return c + Vector2i(i, k)
	return c


# Busca camino a todos los lugares y corre de verdad de la playa al faro en plena tormenta.
func revisar_carrera():
	var mapa = hacer_mapa()
	var lugares = isla.get_node("Lugares")
	var inicio = celda_libre(mapa, lugares.get_node("Inicio").position)
	for lugar in lugares.get_children():
		var meta = lugar.position
		if lugar.name.begins_with("Cueva"):
			meta = isla.get_node("Cuevas").get_child(int(String(lugar.name)[-1]) - 1).transform * Vector3(0.5, 0, 16)
		if lugar.name == "Bunker":
			meta = isla.get_node("Bunker/Ruinas").transform * Vector3(-0.45, 0, -7)
		var ruta = mapa.get_point_path(inicio, celda_libre(mapa, meta))
		comprobar("hay camino a " + lugar.name, ruta.size() > 0 or lugar.name == "Inicio", "%d m" % (ruta.size() * 2))
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	isla.get_node("Clima").poner_ya("tormenta")
	llevar(Vector3(-7.45, 2.2, 213.37))
	await esperar(1.0)
	var camino = mapa.get_point_path(inicio, celda_libre(mapa, lugares.get_node("Faro").position))
	Input.action_press("adelante")
	Input.action_press("correr")
	var tiempos = []
	var antes = Time.get_ticks_usec()
	var paso = 0
	var suma = 0.0
	var llegada = 0.0
	while paso < camino.size() and suma < 72000:
		await get_tree().process_frame
		var ahora = Time.get_ticks_usec()
		tiempos.append((ahora - antes) / 1000.0)
		suma += tiempos[-1]
		antes = ahora
		var d = camino[paso] - Vector2(j.global_position.x, j.global_position.z)
		j.giro = atan2(-d.x, -d.y)
		if d.length() < 1.2:
			paso += 1
			llegada = suma
		if suma - llegada > 4000 and suma - llegada < 60000:
			print("parado en ", j.global_position, " contra ", choques())
			await foto("parado")
			break
	Input.action_release("adelante")
	Input.action_release("correr")
	var lentos = tiempos.filter(func(t): return t > 16.7).size()
	tiempos.sort()
	print("cuadros %d, lentos %d, medio %.1f ms, 1%% peor %.1f ms, maximo %.1f ms" % [tiempos.size(), lentos, tiempos[tiempos.size() / 2], tiempos[int(tiempos.size() * 0.99)], tiempos[-1]])
	comprobar("corre hasta el faro", paso == camino.size(), "%d de %d pasos, en %.0f s, %s" % [paso, camino.size(), suma / 1000.0, j.global_position])
	await foto("carrera_faro")


func choques():
	var lista = []
	for i in j.get_slide_collision_count():
		var c = j.get_slide_collision(i)
		lista.append("%s inclinado %d°" % [c.get_collider().name, rad_to_deg(c.get_normal().angle_to(Vector3.UP))])
	return lista
