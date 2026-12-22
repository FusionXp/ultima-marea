extends Node
# Fotos de Bigotes de cerca.   -- poses | isla

const CARPETA = "res://pruebas/capturas/fase4/"
var camara = Camera3D.new()
var isla = null
var gato = null
var cuerpo = null


func _ready():
	Partida.con_menu = false
	Partida.ruta = "user://prueba_gato.dat"
	isla = load("res://escenas/isla.tscn").instantiate()
	add_child(isla)
	isla.get_node("Clima").automatico = false
	isla.get_node("Hud").visible = false
	isla.get_node("Reloj").corre = false
	isla.get_node("Reloj").hora = 9.0
	add_child(camara)
	camara.near = 0.02
	camara.fov = 40
	gato = isla.get_node("Bigotes")
	cuerpo = gato.cuerpo
	await esperar(0.5)
	gato.set_physics_process(false)
	isla.get_node("Jugador").visible = false
	camara.current = true
	await poses()
	get_tree().quit()


func esperar(s):
	await get_tree().create_timer(s).timeout


func foto(nombre):
	await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_jpg(CARPETA + nombre + ".jpg", 0.92)


func ver(desde, a):
	camara.global_position = gato.to_global(desde)
	camara.look_at(gato.to_global(a))


func poses():
	gato.poner_en(Vector3(-9, isla.get_node("Terreno").altura(-9, 209), 209))
	gato.rotation.y = 2.4
	cuerpo.dar_pasos(0.0, 0.0)
	await esperar(0.8)
	ver(Vector3(-0.75, 0.42, -0.75), Vector3(0, 0.18, 0.02))
	await esperar(0.1)
	await foto("gato_quieto")
	ver(Vector3(-0.17, 0.34, -0.62), Vector3(0, 0.28, -0.2))
	await esperar(0.1)
	await foto("gato_cara")
	ver(Vector3(0.9, 0.35, 0.05), Vector3(0, 0.18, 0.05))
	await esperar(0.1)
	await foto("gato_lado")
	cuerpo.pose("sentado")
	await esperar(1.0)
	ver(Vector3(-0.7, 0.42, -0.8), Vector3(0, 0.18, 0.0))
	await esperar(0.1)
	await foto("gato_sentado")
	cuerpo.pose("lamer")
	await esperar(1.0)
	await foto("gato_lamer")
	cuerpo.pose("nervioso")
	await esperar(1.0)
	await foto("gato_nervioso")
