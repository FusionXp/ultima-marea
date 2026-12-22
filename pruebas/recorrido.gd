extends Node
# Mide los cuadros por segundo dando una vuelta entera en varios puntos de la isla.
# -- 0  mide la calidad baja, 1 la media y 2 la alta. Correr uno a la vez.

const PUNTOS = {"playa": Vector3(-7, 0, 213), "selva": Vector3(-46, 0, 130), "selva_honda": Vector3(-60, 0, 150), "bunker": Vector3(12, 0, 92),
	"campamento": Vector3(28, 0, -30), "lago": Vector3(-64, 0, -10), "rio": Vector3(-150, 0, -36), "manglar": Vector3(-206, 0, -36),
	"rocas": Vector3(-80, 0, 78), "faro": Vector3(38, 0, -98), "cueva": Vector3(9, 0, -215), "barco": Vector3(-80, 0, 200)}

var isla = null
var camara = Camera3D.new()


func _ready():
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	Partida.con_menu = false
	Partida.ruta = "user://prueba.dat"
	isla = load("res://escenas/isla.tscn").instantiate()
	add_child(isla)
	var argumentos = OS.get_cmdline_user_args()
	Calidad.poner(int(argumentos[0]) if argumentos else 2)
	isla.get_node("Clima").automatico = false
	isla.get_node("Clima").poner_ya(argumentos[1] if argumentos.size() > 1 else "despejado")
	camara.far = 2600
	camara.fov = 70
	add_child(camara)
	camara.current = true
	print("calidad ", Calidad.NOMBRES[Calidad.nivel], "  ventana ", get_window().size, "  imagen ", get_viewport().get_texture().get_size())
	var todos = []
	for nombre in PUNTOS:
		todos.append_array(await dar_vuelta(nombre, PUNTOS[nombre]))
	contar("TOTAL", todos)
	print("memoria de video ", int(RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED) / 1048576.0), " MB")
	get_tree().quit()


func dar_vuelta(nombre, p):
	p.y = isla.get_node("Terreno").altura(p.x, p.z) + 1.62
	camara.position = p
	await get_tree().create_timer(0.5).timeout
	var tiempos = []
	for i in 240:
		camara.rotation.y = TAU * i / 240.0
		var antes = Time.get_ticks_usec()
		await get_tree().process_frame
		tiempos.append((Time.get_ticks_usec() - antes) / 1000.0)
	contar(nombre, tiempos)
	return tiempos


func contar(nombre, tiempos):
	var orden = tiempos.duplicate()
	orden.sort()
	var suma = 0.0
	for t in tiempos:
		suma += t
	print("%-12s medio %5.1f ms (%3d fps)   el 1%% peor %5.1f ms" % [nombre, suma / tiempos.size(), 1000.0 * tiempos.size() / suma, orden[int(orden.size() * 0.99)]])
