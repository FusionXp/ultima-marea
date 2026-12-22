extends Node
# Junta todas las zonas en escenas/isla.tscn con el jugador, el reloj, el clima y los sonidos.

const ZONAS = ["terreno.tscn", "agua.tscn", "rocas.tscn", "palmeras.tscn", "selva.tscn", "manglar.tscn", "matas.scn", "hierba.scn",
	"cuevas.tscn", "faro.tscn", "bunker.tscn", "barco.tscn", "campamento.tscn", "sueltos.tscn", "cocos.tscn", "hallazgos.tscn", "diarios.tscn"]
const VOCES = {"Olas": "playa_olas", "Aves": "selva_aves", "Grillos": "selva_noche", "Ranas": "selva_ranas", "Rio": "rio",
	"Viento": "viento", "VientoFuerte": "viento_tormenta", "Lluvia": "tormenta_lluvia"}

var raiz = Node3D.new()


func _ready():
	raiz.name = "Isla"
	raiz.set_script(load("res://scripts/isla.gd"))
	for z in ZONAS:
		colgar(raiz, load("res://escenas/isla/" + z).instantiate(), z.get_basename().to_pascal_case())
	crear_lugares()
	crear_reloj()
	crear_clima()
	colgar(raiz, Node3D.new(), "Puestos").set_script(load("res://scripts/puestos.gd"))
	colgar(raiz, Node.new(), "Marea").set_script(load("res://scripts/marea.gd"))
	var jugador = colgar(raiz, load("res://escenas/jugador.tscn").instantiate(), "Jugador")
	jugador.position = Vector3(-7.45, 1.95, 213.37)
	colgar(raiz, load("res://escenas/hud.tscn").instantiate(), "Hud")
	colgar(raiz, Node.new(), "Caminos").set_script(load("res://scripts/caminos.gd"))
	colgar(raiz, Node3D.new(), "Constructor").set_script(load("res://scripts/constructor.gd"))
	colgar(raiz, load("res://escenas/bigotes.tscn").instantiate(), "Bigotes").position = Vector3(-9.0, 1.9, 211.5)
	crear_sonidos()
	colgar(raiz, Node.new(), "TeclasPrueba").set_script(load("res://scripts/teclas_prueba.gd"))
	crear_historia()
	var e = PackedScene.new()
	e.pack(raiz)
	print("isla guardada ", ResourceSaver.save(e, "res://escenas/isla.tscn"))
	raiz.free()
	get_tree().quit()


func colgar(padre, hijo, nombre):
	hijo.name = nombre
	padre.add_child(hijo, true)
	hijo.owner = raiz
	return hijo


# Puntos del juego original que usan las fases siguientes: diarios, cajas y zonas.
func crear_lugares():
	var datos = JSON.parse_string(FileAccess.get_file_as_string("res://herramientas/isla/lugares_unity.json"))
	var grupo = colgar(raiz, Node3D.new(), "Lugares")
	for n in datos:
		if n != "radios_lago" and n != "manglar":
			colgar(grupo, Marker3D.new(), n.to_pascal_case()).position = Vector3(datos[n][0], datos[n][1], -datos[n][2])
	colgar(grupo, Marker3D.new(), "Manglar").position = Vector3(-216, 0.5, -50)


func con_guion(nodo, nombre, guion):
	colgar(raiz, nodo, nombre).set_script(load("res://scripts/%s.gd" % guion))
	return nodo


func voz(padre, nombre, sonido, volumen):
	var v = colgar(padre, AudioStreamPlayer.new(), nombre)
	if sonido:
		v.stream = load("res://sonidos/" + sonido)
	v.volume_db = volumen
	return v


func crear_historia():
	con_guion(Node.new(), "Historia", "historia").add_to_group("historia", true)
	voz(con_guion(Node.new(), "Dialogo", "dialogo"), "Estatica", "radio_estatica.wav", -14.0)
	voz(con_guion(Node.new(), "Senal", "senal"), "Pitido", "pitido.wav", -12.0)
	con_guion(Node3D.new(), "Ahogados", "ahogados")
	crear_luz_faro()
	var cine = con_guion(Node3D.new(), "Cine", "cine")
	var camara = colgar(cine, Camera3D.new(), "Camara")
	camara.fov = 60.0
	camara.far = 1500.0
	camara.physics_interpolation_mode = Node.PHYSICS_INTERPOLATION_MODE_OFF
	voz(cine, "Trueno", "trueno_profundo.mp3", -6.0)
	var musica = con_guion(Node.new(), "Musica", "musica")
	musica.process_mode = Node.PROCESS_MODE_ALWAYS
	for n in ["A", "B"]:
		voz(musica, n, "", -60.0).bus = "Musica"


# Dos rayos que giran en lo alto de la torre. Empieza apagada.
func crear_luz_faro():
	var torre = raiz.get_node("Faro/Torre")
	var lampara = torre.get_node("FaroLampara")
	var malla = lampara.find_children("*", "MeshInstance3D", true, false)[0]
	var luz = con_guion(Node3D.new(), "LuzFaro", "luz_faro")
	luz.position = torre.transform * lampara.transform * malla.get_aabb().get_center()
	var brillo = colgar(luz, OmniLight3D.new(), "Brillo")
	brillo.light_color = Color(1, 0.85, 0.55)
	brillo.light_energy = 6.0
	brillo.omni_range = 26.0
	var destello = colgar(luz, Sprite3D.new(), "Destello")
	destello.texture = GradientTexture2D.new()
	destello.texture.fill = GradientTexture2D.FILL_RADIAL
	destello.texture.fill_from = Vector2(0.5, 0.5)
	destello.texture.fill_to = Vector2(1.0, 0.5)
	destello.texture.gradient = Gradient.new()
	destello.texture.gradient.offsets = [0.0, 0.12, 0.45, 1.0]
	destello.texture.gradient.colors = [Color(1, 0.95, 0.8, 1), Color(1, 0.82, 0.5, 0.35), Color(1, 0.75, 0.4, 0.07), Color(1, 0.7, 0.35, 0)]
	destello.pixel_size = 0.14
	destello.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	var haces = colgar(luz, Node3D.new(), "Haces")
	for i in 2:
		var haz = colgar(haces, SpotLight3D.new(), "Haz%d" % i)
		haz.rotation = Vector3(-0.09, PI * i, 0)
		haz.light_color = Color(1, 0.88, 0.62)
		haz.light_energy = 40.0
		haz.spot_range = 160.0
		haz.spot_angle = 5.0
		var cono = colgar(haz, MeshInstance3D.new(), "Cono")
		cono.mesh = cono_de_luz(0.45, 7.0, 90.0)
		cono.material_override = load("res://materiales/haz_faro.tres")
		cono.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


func cono_de_luz(r1, r2, largo):
	var s = SurfaceTool.new()
	s.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in 32:
		var a = Vector3(cos(TAU * i / 32), sin(TAU * i / 32), 0)
		var b = Vector3(cos(TAU * (i + 1) / 32), sin(TAU * (i + 1) / 32), 0)
		for v in [[a, 0], [b, 0], [b, 1], [a, 0], [b, 1], [a, 1]]:
			s.set_normal(v[0])
			s.set_uv(Vector2(0, v[1]))
			s.add_vertex(v[0] * lerp(r1, r2, v[1]) + Vector3.FORWARD * largo * v[1])
	return s.commit()


func luz_cielo(padre, nombre, color, fuerza):
	var l = colgar(padre, DirectionalLight3D.new(), nombre)
	l.light_color = color
	l.light_energy = fuerza
	l.shadow_enabled = true
	l.directional_shadow_max_distance = 90.0
	l.directional_shadow_fade_start = 0.85
	l.light_angular_distance = 0.5
	l.sky_mode = DirectionalLight3D.SKY_MODE_LIGHT_ONLY
	l.add_to_group("luz_cielo", true)


func crear_reloj():
	var reloj = colgar(raiz, Node.new(), "Reloj")
	reloj.set_script(load("res://scripts/reloj.gd"))
	luz_cielo(reloj, "Sol", Color(1, 0.94, 0.84), 1.8)
	luz_cielo(reloj, "Luna", Color(0.62, 0.74, 1.0), 0.16)
	var pintura = ShaderMaterial.new()
	pintura.shader = load("res://materiales/cielo_isla.gdshader")
	pintura.set_shader_parameter("ruido", load("res://materiales/isla/ruido.tres"))
	reloj.cielo = pintura
	var a = Environment.new()
	a.background_mode = Environment.BG_SKY
	a.sky = Sky.new()
	a.sky.sky_material = pintura
	a.sky.process_mode = Sky.PROCESS_MODE_REALTIME
	a.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	a.tonemap_mode = Environment.TONE_MAPPER_AGX
	a.tonemap_exposure = 1.15
	a.ssao_enabled = true
	a.ssao_radius = 0.7
	a.ssao_intensity = 1.6
	a.glow_enabled = true
	a.glow_intensity = 0.35
	a.fog_enabled = true
	a.fog_sky_affect = 0.0
	a.volumetric_fog_enabled = true
	a.volumetric_fog_density = 0.0
	a.volumetric_fog_length = 90.0
	var nodo = colgar(reloj, WorldEnvironment.new(), "Ambiente")
	nodo.environment = a
	nodo.add_to_group("ambiente", true)


func crear_clima():
	var clima = colgar(raiz, Node3D.new(), "Clima")
	clima.set_script(load("res://scripts/clima.gd"))
	var g = colgar(clima, GPUParticles3D.new(), "Gotas")
	g.amount = 16000
	g.lifetime = 1.2
	g.emitting = false
	g.local_coords = false
	g.transform_align = GPUParticles3D.TRANSFORM_ALIGN_Y_TO_VELOCITY
	g.visibility_aabb = AABB(Vector3(-20, -30, -20), Vector3(40, 34, 40))
	g.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	g.process_material = caida_de_gotas()
	g.draw_pass_1 = forma_de_gota()
	var techo = colgar(clima, GPUParticlesCollisionHeightField3D.new(), "Techo")
	techo.size = Vector3(40, 50, 40)
	techo.resolution = GPUParticlesCollisionHeightField3D.RESOLUTION_512
	var t = colgar(clima, AudioStreamPlayer.new(), "Trueno")
	t.volume_db = -5.0


func caida_de_gotas():
	var p = ParticleProcessMaterial.new()
	p.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX
	p.emission_box_extents = Vector3(11, 1, 11)
	p.direction = Vector3(0.12, -1, 0.05)
	p.spread = 1.5
	p.initial_velocity_min = 17.0
	p.initial_velocity_max = 21.0
	p.gravity = Vector3(0, -4, 0)
	p.collision_mode = ParticleProcessMaterial.COLLISION_HIDE_ON_CONTACT
	return p


func forma_de_gota():
	var q = QuadMesh.new()
	q.size = Vector2(0.011, 0.6)
	var m = StandardMaterial3D.new()
	m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	m.albedo_color = Color(0.8, 0.86, 0.94, 0.34)
	m.cull_mode = BaseMaterial3D.CULL_DISABLED
	m.billboard_mode = BaseMaterial3D.BILLBOARD_DISABLED
	m.roughness = 0.4
	m.distance_fade_mode = BaseMaterial3D.DISTANCE_FADE_PIXEL_ALPHA
	m.distance_fade_min_distance = 0.4
	m.distance_fade_max_distance = 3.0
	q.material = m
	return q


func crear_sonidos():
	var grupo = colgar(raiz, Node.new(), "Sonidos")
	grupo.set_script(load("res://scripts/sonido_ambiente.gd"))
	for n in VOCES:
		var s = colgar(grupo, AudioStreamPlayer.new(), n)
		s.stream = load("res://sonidos/%s.mp3" % VOCES[n])
		s.volume_db = -60.0
		s.autoplay = true
