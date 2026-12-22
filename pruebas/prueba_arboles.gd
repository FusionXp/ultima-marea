extends Node3D
# Pega al jugador a cada arbol desde cuatro lados, con hacha, antorcha, golpe y recogiendo.
# Guarda una foto de cada caso y revisa con rayos que ningun punto visible entre en el tronco.

# Se puede partir:  -- palmera_alta,arbol_chico    y con  control  se apaga la proteccion.

const ARBOLES = ["palmera_alta", "palmera_curva", "palmera_media", "palmera_baja", "arbol_grande", "arbol_chico", "arbol_ancho", "arbol_torcido", "pachira"]
const LADOS = 4
const MIRADAS = [0.0, -0.45, 0.3, -0.2]
const FILO = Vector3(0, 0.262, 0.068)
const CAPA_TRONCO = 512
const CARPETA = "res://pruebas/capturas/arboles/"

var malos = 0
var casos = 0
var peor = 0.0
var recorte_menor = 1.0
var arbol = null
var informe = []
var control = false
var donde = ""
var golpes_dados = 0
var filo_lejos = 0.0

@onready var jugador = $Jugador
@onready var brazos = $Jugador.brazos


func _ready():
	DirAccess.make_dir_recursive_absolute(CARPETA)
	jugador.puede_moverse = false
	Inventario.herramientas = ["hacha", "antorcha"]
	brazos.toco.connect(func(_a): golpes_dados += 1)
	var lista = ARBOLES
	for texto in OS.get_cmdline_user_args():
		if texto == "control":
			control = true
			brazos.materiales.clear()
		else:
			lista = texto.split(",")
	for nombre in lista:
		await poner_arbol(nombre)
		for modo in ["hacha", "golpe", "antorcha", "recoger"]:
			brazos.cambiar_a("antorcha" if modo == "antorcha" else "hacha")
			await esperar(0.65)
			for lado in LADOS:
				await probar(nombre, modo, lado)
	print("golpes que tocaron ", golpes_dados, "  filo lejos del punto como mucho ", snapped(filo_lejos * 100, 0.1), " cm")
	print("casos ", casos, "  con algo dentro del tronco ", malos, "  lo mas hondo ", snapped(peor * 100, 0.1), " cm  recorte menor ", snapped(recorte_menor, 0.01))
	for linea in informe:
		print(linea)
	get_tree().quit()


func poner_arbol(nombre):
	if arbol:
		arbol.queue_free()
	arbol = load("res://escenas/arboles/%s.tscn" % nombre).instantiate()
	arbol.golpes_para_caer = 999
	add_child(arbol)
	var cuerpo = StaticBody3D.new()
	cuerpo.collision_layer = CAPA_TRONCO
	var forma = CollisionShape3D.new()
	forma.shape = arbol.get_node("Modelo/Tronco").mesh.create_trimesh_shape()
	forma.shape.backface_collision = true
	cuerpo.add_child(forma)
	arbol.add_child(cuerpo)
	await get_tree().physics_frame


func probar(nombre, modo, lado):
	var angulo = TAU * lado / LADOS + 0.35
	var fuera = Vector3(sin(angulo), 0, cos(angulo))
	jugador.global_position = fuera * 1.6 + Vector3.UP * 0.02
	jugador.giro = angulo
	jugador.mirada = MIRADAS[lado]
	jugador.velocity = Vector3.ZERO
	jugador.move_and_collide(-fuera * 1.6)
	jugador.reset_physics_interpolation()
	await esperar(0.22)
	var momento = 0.0
	if modo == "golpe":
		brazos.golpear()
		momento = 0.36
	elif modo == "recoger":
		brazos.ocupado = true
		brazos.izquierda.travel("recoger")
		momento = 0.34
	var hondo = await vigilar(momento, modo == "golpe")
	await foto("%s_%s_%d" % [nombre, modo, lado])
	hondo = max(hondo, revisar(1))
	casos += 1
	if hondo > 0.0:
		malos += 1
		informe.append("  MAL %s %s lado %d: %.1f cm, %s" % [nombre, modo, lado, hondo * 100, donde])
	peor = max(peor, hondo)
	while brazos.ocupado:
		await get_tree().process_frame


func esperar(segundos):
	await get_tree().create_timer(segundos).timeout


# Durante el movimiento revisa uno de cada nueve puntos en cada cuadro.
func vigilar(segundos, es_golpe):
	var hondo = 0.0
	var antes = golpes_dados
	var inicio = Time.get_ticks_msec()
	while Time.get_ticks_msec() < inicio + segundos * 1000 or (es_golpe and golpes_dados == antes and Time.get_ticks_msec() < inicio + 800):
		await RenderingServer.frame_pre_draw
		hondo = max(hondo, revisar(9))
		if es_golpe and golpes_dados > antes:
			break
	if es_golpe and golpes_dados > antes:
		var toque = jugador.interaccion.mirar_arbol(1.9)
		filo_lejos = max(filo_lejos, toque.position.distance_to(brazos.punto_hueso("herramienta_r", FILO)))
	return hondo


func revisar(cada):
	var recorte = 1.0 if control else brazos.recorte
	recorte_menor = min(recorte_menor, recorte)
	var ojo = brazos.camara.global_position
	var hondo = 0.0
	for malla in mallas_visibles():
		var puntos = malla.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
		if malla.skin:
			puntos = malla.bake_mesh_from_current_skeleton_pose().surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
		for i in range(0, puntos.size(), cada):
			var p = malla.global_transform * puntos[i]
			if brazos.camara.is_position_in_frustum(p):
				var d = dentro(ojo, ojo + (p - ojo) * recorte)
				if d > hondo:
					hondo = d
					donde = "%s en %s" % [malla.name, brazos.camara.to_local(p).snapped(Vector3.ONE * 0.01)]
	return hondo


func mallas_visibles():
	var lista = [brazos.esqueleto.get_node("Malla")]
	if brazos.hacha.visible:
		lista.append(brazos.hacha)
	if brazos.antorcha.visible:
		lista.append(brazos.antorcha.get_node("Palo"))
		lista.append(brazos.antorcha.get_node("Tela"))
	return lista


func dentro(ojo, punto):
	var rayo = PhysicsRayQueryParameters3D.create(ojo, punto, CAPA_TRONCO)
	var toque = get_world_3d().direct_space_state.intersect_ray(rayo)
	return punto.distance_to(toque.position) if toque else 0.0


func foto(nombre):
	await RenderingServer.frame_post_draw
	var imagen = get_viewport().get_texture().get_image()
	imagen.resize(640, 360, Image.INTERPOLATE_BILINEAR)
	imagen.save_jpg(CARPETA + nombre + ".jpg", 0.9)
