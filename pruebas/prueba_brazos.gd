extends Node
# Corre, golpea y cambia de herramienta. Guarda fotos y mide si la mano da saltos.

const CARPETA = "res://pruebas/capturas/brazos/"

var j = null
var numero = 0
var anterior = {}
var salto = 0.0
var donde = ""
var parte = ""
var alcance = 9.0


func _ready():
	process_priority = 20
	DirAccess.make_dir_recursive_absolute(CARPETA)
	var playa = load("res://escenas/playa.tscn").instantiate()
	add_child(playa)
	j = playa.get_node("Jugador")
	Inventario.herramientas = ["hacha", "antorcha"]
	await esperar(0.8)
	await correr("correr vacia")
	parte = "sacar hacha"
	j.brazos.cambiar_a("hacha")
	await serie(4, 0.12)
	await correr("correr hacha")
	parte = "golpe al aire"
	j.brazos.golpear()
	await serie(8, 0.09)
	await golpe_de_lejos(playa.get_node("PalmeraAlta"), 1.75)
	await golpe_de_lejos(playa.get_node("ArbolChico"), 1.5)
	parte = "cambiar a antorcha"
	j.brazos.cambiar_a("antorcha")
	await serie(4, 0.15)
	await correr("correr antorcha")
	print("salto mas grande de la mano ", snapped(salto, 0.1), " m/s en ", donde)
	print("lo mas cerca que quedo el jugador al golpear ", snapped(alcance, 0.01), " m")
	get_tree().quit()


func _process(delta):
	if j == null or delta > 0.03:
		return
	for hueso in ["hand_r", "hand_l"]:
		var p = j.camara.to_local(j.brazos.punto_hueso(hueso, Vector3.ZERO))
		if anterior.has(hueso):
			var rapidez = p.distance_to(anterior[hueso]) / delta
			if rapidez > 9.0:
				print("  salto de ", snapped(p.distance_to(anterior[hueso]) * 100, 0.1), " cm a ", snapped(rapidez, 0.1), " m/s, ", parte, " ", hueso, " mezcla ", snapped(j.brazos.rapidez, 0.01), " retraso ", snapped(j.brazos.retraso, 0.01), " estado ", j.brazos.izquierda.get_current_node(), " ", j.brazos.derecha.get_current_node(), " t ", snapped(j.brazos.izquierda.get_current_play_position(), 0.01))
			if rapidez > salto:
				salto = rapidez
				donde = "%s, %s" % [parte, hueso]
		anterior[hueso] = p


func correr(nombre):
	parte = nombre
	j.global_position = Vector3(0, 2.6, 6)
	j.giro = 1.2
	j.mirada = 0.0
	Input.action_press("adelante")
	Input.action_press("correr")
	await esperar(0.5)
	await serie(4, 0.14)
	Input.action_release("adelante")
	Input.action_release("correr")
	await esperar(0.5)


func golpe_de_lejos(arbol, lejos):
	parte = "golpe de lejos"
	j.global_position = arbol.global_position + Vector3(0, 0.1, lejos)
	j.velocity = Vector3.ZERO
	await esperar(0.4)
	var hacia = arbol.global_position + Vector3(0, 1.2, 0) - j.camara.global_position
	j.giro = atan2(-hacia.x, -hacia.z)
	j.mirada = atan2(hacia.y, Vector2(hacia.x, hacia.z).length())
	await esperar(0.2)
	j.brazos.golpear()
	await serie(8, 0.09)
	var toque = j.interaccion.mirar_arbol(3.0)
	if toque:
		alcance = min(alcance, toque.position.distance_to(j.camara.global_position))
	await esperar(0.4)


func serie(cuantas, cada):
	for i in cuantas:
		await esperar(cada)
		await RenderingServer.frame_post_draw
		var imagen = get_viewport().get_texture().get_image()
		imagen.resize(480, 270, Image.INTERPOLATE_BILINEAR)
		imagen.save_jpg(CARPETA + "%02d.jpg" % numero, 0.9)
		numero += 1


func esperar(segundos):
	await get_tree().create_timer(segundos).timeout
