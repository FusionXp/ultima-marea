extends Node
# Toma fotos de la isla desde varios puntos.  -- grupo  elige cuales; tambien avisa los fps de cada una.

const CARPETA = "res://pruebas/capturas/isla/"
# nombre: posicion, a donde mira, hora, clima
const FOTOS = {
	"aire": {
		"aire_sur": [Vector3(-60, 70, 330), Vector3(0, 5, 60), 9.0, "despejado"],
		"aire_oeste": [Vector3(-330, 60, -60), Vector3(-100, 5, -10), 15.0, "despejado"],
		"aire_norte": [Vector3(60, 45, -330), Vector3(30, 15, -120), 10.0, "despejado"],
		"playa": [Vector3(-7, 3.6, 213), Vector3(-40, 3, 170), 9.0, "despejado"],
	},
	"zonas": {
		"rio": [Vector3(-150, 8.2, -47), Vector3(-185, 3.5, -46), 10.0, "despejado"],
		"desembocadura": [Vector3(-195, 5.5, -56), Vector3(-240, 0, -52), 16.0, "despejado"],
		"lago": [Vector3(-64, 9.5, -10), Vector3(-90, 6, -30), 10.0, "despejado"],
		"manglar": [Vector3(-206, 0, -36), Vector3(-226, 1.0, -60), 9.0, "despejado"],
		"selva": [Vector3(-46, 0, 128), Vector3(-60, 0, 155), 11.0, "despejado"],
		"acantilado": [Vector3(40, 6, -290), Vector3(95, 6, -215), 9.0, "despejado"],
	},
	"obras": {
		"faro": [Vector3(38, 0, -88), Vector3(47, 41, -112), 16.5, "despejado"],
		"bunker": [Vector3(12, 0, 88), Vector3(22, 5, 101), 10.0, "despejado"],
		"bunker_dentro": [Vector3(20.5, 5.0, 99.5), Vector3(23, 4.4, 105), 10.0, "despejado"],
		"barco": [Vector3(-80, 0, 204), Vector3(-93, 2, 200), 10.0, "despejado"],
		"cueva_1": [Vector3(-190, 0, 100), Vector3(-165, 9, 89), 15.0, "despejado"],
		"cueva_2": [Vector3(9, 0, -222), Vector3(8, 22, -198), 12.0, "despejado"],
		"cueva_1_dentro": [Vector3(-172, 0, 93.4), Vector3(-160, 5.5, 87), 12.0, "despejado"],
		"cueva_2_dentro": [Vector3(9.4, 0, -206.5), Vector3(8, 18.5, -190), 12.0, "despejado"],
		"campamento": [Vector3(30, 0, -32), Vector3(23, 12, -26), 9.0, "despejado"],
		"rocas": [Vector3(-80, 0, 78), Vector3(-110, 14, 80), 15.0, "despejado"],
	},
	"cielo": {
		"atardecer": [Vector3(-7, 3.6, 213), Vector3(-100, 14, 160), 18.0, "despejado"],
		"noche": [Vector3(-7, 3.6, 213), Vector3(-40, 14, 170), 22.0, "despejado"],
		"amanecer": [Vector3(-7, 3.6, 213), Vector3(60, 14, 250), 6.3, "despejado"],
		"lluvia": [Vector3(-7, 3.6, 213), Vector3(-40, 5, 170), 13.0, "lluvia"],
		"tormenta": [Vector3(-46, 0, 128), Vector3(-60, 0, 155), 15.0, "tormenta"],
		"nublado": [Vector3(20, 6, 214), Vector3(80, 10, 180), 13.0, "nublado"],
		"bajo_agua": [Vector3(-7, -1.2, 236), Vector3(-7, -1.5, 220), 12.0, "despejado"],
	},
}

var isla = null
var camara = Camera3D.new()


func _ready():
	DirAccess.make_dir_recursive_absolute(CARPETA)
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	Partida.con_menu = false
	Partida.ruta = "user://prueba.dat"
	isla = load("res://escenas/isla.tscn").instantiate()
	add_child(isla)
	isla.get_node("Hud").visible = false
	isla.get_node("Jugador/Cabeza/Camara/Brazos").visible = false
	isla.get_node("Jugador").set_physics_process(false)
	isla.get_node("Clima").automatico = false
	isla.get_node("Reloj").corre = false
	camara.far = 2600
	camara.fov = 70
	add_child(camara)
	camara.current = true
	var pedidos = OS.get_cmdline_user_args()
	for grupo in FOTOS:
		for nombre in FOTOS[grupo]:
			if pedidos.is_empty() or grupo in pedidos or nombre in pedidos:
				await tomar(nombre, FOTOS[grupo][nombre])
	get_tree().quit()


func tomar(nombre, f):
	var terreno = isla.get_node("Terreno")
	var desde = f[0]
	if desde.y == 0:
		desde.y = terreno.altura(desde.x, desde.z) + 1.62
	var hacia = f[1]
	if hacia.y == 0:
		hacia.y = terreno.altura(hacia.x, hacia.z) + 2.0
	isla.get_node("Reloj").hora = f[2]
	isla.get_node("Clima").poner_ya(f[3])
	if nombre.ends_with("dentro") and nombre.begins_with("cueva"):
		var cueva = isla.get_node("Cuevas").get_child(int(nombre[6]) - 1)
		desde = cueva.transform * Vector3(1.4, 1.7, 7.5)
		hacia = cueva.transform * Vector3(1.6, 0.6, -5)
	camara.look_at_from_position(desde, hacia)
	isla.get_node("Jugador/VistaAgua").visible = false
	isla.get_node("Jugador").set_process(false)
	isla.get_node("Jugador/VistaAgua").visible = nombre == "bajo_agua"
	await get_tree().create_timer(1.6 if f[3] in ["lluvia", "tormenta"] else 0.5).timeout
	var antes = Time.get_ticks_usec()
	for i in 40:
		await RenderingServer.frame_post_draw
	var ms = (Time.get_ticks_usec() - antes) / 40000.0
	get_viewport().get_texture().get_image().save_jpg(CARPETA + nombre + ".jpg", 0.9)
	print(nombre, "  ", snapped(ms, 0.1), " ms  dibujos ", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME),
		"  triangulos ", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME))
