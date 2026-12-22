extends Node
# Fotos de los objetos de la Fase 4 y de los gestos de la mano.   -- objetos | gestos

const CARPETA = "res://pruebas/capturas/fase4/"

var playa = null
var j = null
var camara = Camera3D.new()


func _ready():
	DirAccess.make_dir_recursive_absolute(CARPETA)
	playa = load("res://escenas/playa.tscn").instantiate()
	add_child(playa)
	j = playa.get_node("Jugador")
	playa.get_node("Hud").visible = false
	await esperar(0.5)
	var que = OS.get_cmdline_user_args()
	if "objetos" in que:
		await ver_objetos()
	if "gestos" in que:
		await ver_gestos()
	get_tree().quit()


func esperar(s):
	await get_tree().create_timer(s).timeout


func foto(nombre):
	await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_jpg(CARPETA + nombre + ".jpg", 0.9)


func poner(nombre, p, giro = 0.0):
	var o = load("res://escenas/objetos/%s.tscn" % nombre).instantiate()
	playa.add_child(o)
	o.global_position = p
	o.rotation.y = giro
	return o


func mirar(desde, a):
	camara.look_at_from_position(desde, a)
	await esperar(0.35)


func ver_objetos():
	add_child(camara)
	camara.current = true
	j.visible = false
	var suelo = MeshInstance3D.new()
	suelo.mesh = PlaneMesh.new()
	suelo.mesh.size = Vector2(60, 60)
	suelo.mesh.material = StandardMaterial3D.new()
	suelo.mesh.material.albedo_color = Color(0.55, 0.5, 0.4)
	add_child(suelo)
	var y = 20.0
	suelo.position = Vector3(0, y, 0)
	poner("refugio", Vector3(0, y, 0))
	poner("fogata", Vector3(8, y, 4))
	var cofre = poner("cofre", Vector3(12, y, 4))
	var abierto = poner("cofre", Vector3(13.5, y, 4))
	abierto.get_node("Tapa").rotation.x = -1.8
	poner("coco", Vector3(12, y, 5.5))
	poner("cangrejo", Vector3(12.6, y, 5.5)).set_script(null)
	await mirar(Vector3(8, y + 5, 14), Vector3(0, y + 4, 0))
	await foto("refugio_fuera")
	await mirar(Vector3(0.2, y + 7.1, 1.8), Vector3(0.6, y + 5.9, -1.5))
	await foto("refugio_dentro")
	await mirar(Vector3(9.3, y + 1.5, 5.6), Vector3(8, y + 0.4, 4))
	await foto("fogata")
	await mirar(Vector3(12.9, y + 1.2, 6.8), Vector3(12.7, y + 0.2, 4.2))
	await foto("cofres")


func ver_gestos():
	j.global_position += Vector3(0, 0.2, 0)
	j.mirada = -0.45
	for herramienta in ["", "antorcha"]:
		Inventario.herramientas = ["antorcha"]
		j.brazos.cambiar_a(herramienta)
		await esperar(1.2)
		for gesto in {"comer": [0.3, 0.6, 1.0, 1.5], "beber": [0.5, 1.0, 1.3, 1.7], "acariciar": [0.5, 0.95, 1.4, 1.9]}:
			await fotos_gesto(gesto, {"comer": [0.3, 0.6, 1.0, 1.5], "beber": [0.5, 1.0, 1.3, 1.7], "acariciar": [0.5, 0.95, 1.4, 1.9]}[gesto], herramienta)


func fotos_gesto(gesto, tiempos, herramienta):
	var cosa = Usable.new()
	cosa.gesto = gesto
	j.brazos.recoger(cosa)
	var antes = 0.0
	for i in tiempos.size():
		await esperar(tiempos[i] - antes)
		antes = tiempos[i]
		await foto("gesto_%s_%s%d" % [gesto, herramienta, i])
	while j.brazos.ocupado:
		await get_tree().process_frame
	await esperar(0.3)
	cosa.free()
