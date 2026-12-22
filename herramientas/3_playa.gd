extends Node
# Genera la isleta de prueba una sola vez y la guarda como escena, para corregirla a mano.
# Correr CON ventana: con --headless Godot no guarda las matas de hierba (MultiMesh).

const LADO = 110
const ARBOLES = [
	["palmera_curva", -5.5, -3.0, 40], ["palmera_alta", 6.0, -6.0, 200], ["palmera_baja", -10.0, -12.0, 100],
	["arbol_grande", 1.0, -15.0, 20], ["arbol_chico", 11.0, -14.0, 250],
]

var bulto = FastNoiseLite.new()
var raiz = Node3D.new()
var dado = RandomNumberGenerator.new()


func _ready():
	dado.seed = 1974
	bulto.seed = 7
	bulto.frequency = 0.045
	raiz.name = "Playa"
	raiz.set_script(load("res://scripts/playa.gd"))
	crear_suelo()
	crear_mar_y_cielo()
	for a in ARBOLES:
		poner("arboles/" + a[0], a[1], a[2], a[3], raiz)
	var cosas = colgar(raiz, Node3D.new(), "Cosas")
	regar("rama", 9, cosas, 3.0, 24.0)
	regar("piedra", 7, cosas, 3.0, 24.0)
	regar("planta", 5, cosas, 8.0, 19.0)
	regar("arbusto", 4, cosas, 8.0, 20.0)
	crear_hierba("hierba_1", 1100, 0.7, 1.3)
	crear_hierba("hierba_2", 1300, 0.7, 1.5)
	crear_limite()
	var jugador = colgar(raiz, load("res://escenas/jugador.tscn").instantiate(), "Jugador")
	jugador.position = Vector3(0, altura(0, 8) + 0.05, 8)
	colgar(raiz, load("res://escenas/hud.tscn").instantiate(), "Hud")
	var olas = colgar(raiz, AudioStreamPlayer.new(), "Olas")
	olas.stream = load("res://sonidos/playa_olas.mp3")
	olas.volume_db = -14.0
	olas.autoplay = true
	var e = PackedScene.new()
	e.pack(raiz)
	print("playa guardada ", ResourceSaver.save(e, "res://escenas/playa.tscn"))
	get_tree().quit()


func colgar(padre, hijo, nombre):
	hijo.name = nombre
	padre.add_child(hijo, true)
	hijo.owner = raiz
	return hijo


func altura(x, z):
	var r = Vector2(x, z + 6).length() + bulto.get_noise_2d(x * 0.8, z * 0.8) * 7.0
	var h = 2.1 * (1.0 - smoothstep(6.0, 33.0, r)) - 3.2 * smoothstep(27.0, 58.0, r)
	return h + bulto.get_noise_2d(x * 3.0 + 90, z * 3.0) * 0.10


func cuanto_pasto(x, z):
	var r = Vector2(x, z + 10).length()
	return clamp(1.15 - r / 17.0 + bulto.get_noise_2d(x * 2.5, z * 2.5 + 40) * 0.9, 0.0, 1.0)


func crear_suelo():
	var s = SurfaceTool.new()
	s.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in LADO + 1:
		for j in LADO + 1:
			var x = i - LADO * 0.5
			var z = j - LADO * 0.5
			s.set_color(Color(cuanto_pasto(x, z), 0, 0))
			s.set_uv(Vector2(x, z))
			s.add_vertex(Vector3(x, altura(x, z), z))
	for i in LADO:
		for j in LADO:
			var a = i * (LADO + 1) + j
			var b = a + LADO + 1
			for k in [a, b, a + 1, b, b + 1, a + 1]:
				s.add_index(k)
	s.generate_normals()
	s.generate_tangents()
	s.set_material(material_suelo())
	var malla = s.commit()
	ResourceSaver.save(malla, "res://modelos/isleta.res")
	malla.take_over_path("res://modelos/isleta.res")
	var cuerpo = colgar(raiz, StaticBody3D.new(), "Suelo")
	cuerpo.collision_layer = 1
	cuerpo.collision_mask = 0
	colgar(cuerpo, MeshInstance3D.new(), "Malla").mesh = malla
	colgar(cuerpo, CollisionShape3D.new(), "Choque").shape = malla.create_trimesh_shape()


func material_suelo():
	var m = ShaderMaterial.new()
	m.shader = load("res://materiales/suelo.gdshader")
	m.set_shader_parameter("arena", load("res://texturas/arena_color.jpg"))
	m.set_shader_parameter("arena_relieve", load("res://texturas/arena_normal.jpg"))
	m.set_shader_parameter("pasto", load("res://texturas/pasto_color.jpg"))
	m.set_shader_parameter("pasto_relieve", load("res://texturas/pasto_normal.jpg"))
	return m


func textura_ruido():
	var f = FastNoiseLite.new()
	f.frequency = 0.012
	f.fractal_octaves = 5
	var t = NoiseTexture2D.new()
	t.noise = f
	t.seamless = true
	t.width = 512
	t.height = 512
	t.generate_mipmaps = true
	return t


func crear_mar_y_cielo():
	var ruido = textura_ruido()
	var m = ShaderMaterial.new()
	m.shader = load("res://materiales/mar.gdshader")
	m.set_shader_parameter("ruido", ruido)
	m.render_priority = -1
	var plano = PlaneMesh.new()
	plano.size = Vector2(900, 900)
	plano.subdivide_width = 220
	plano.subdivide_depth = 220
	plano.material = m
	colgar(raiz, MeshInstance3D.new(), "Mar").mesh = plano

	var sol = colgar(raiz, DirectionalLight3D.new(), "Sol")
	sol.rotation_degrees = Vector3(-46, -140, 0)
	sol.light_color = Color(1, 0.94, 0.84)
	sol.light_energy = 1.7
	sol.shadow_enabled = true
	sol.directional_shadow_max_distance = 70.0
	sol.light_angular_distance = 0.5
	var pintura = ShaderMaterial.new()
	pintura.shader = load("res://materiales/cielo.gdshader")
	pintura.set_shader_parameter("ruido", ruido)
	var ambiente = Environment.new()
	ambiente.background_mode = Environment.BG_SKY
	ambiente.sky = Sky.new()
	ambiente.sky.sky_material = pintura
	ambiente.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	ambiente.ambient_light_energy = 0.9
	ambiente.tonemap_mode = Environment.TONE_MAPPER_AGX
	ambiente.tonemap_exposure = 1.15
	ambiente.ssao_enabled = true
	ambiente.ssao_radius = 0.7
	ambiente.ssao_intensity = 1.6
	ambiente.glow_enabled = true
	ambiente.glow_intensity = 0.35
	ambiente.fog_enabled = true
	ambiente.fog_light_color = Color(0.70, 0.82, 0.9)
	ambiente.fog_density = 0.0016
	ambiente.fog_sky_affect = 0.0
	colgar(raiz, WorldEnvironment.new(), "Ambiente").environment = ambiente


func poner(escena, x, z, grados, padre):
	var o = load("res://escenas/%s.tscn" % escena).instantiate()
	colgar(padre, o, escena.get_file().to_pascal_case())
	o.position = Vector3(x, altura(x, z), z)
	o.rotation_degrees.y = grados
	return o


func lejos_de_arboles(x, z, minimo):
	for a in ARBOLES:
		if Vector2(a[1] - x, a[2] - z).length() < minimo:
			return false
	return true


func regar(nombre, cuantos, padre, minimo, maximo):
	var puestos = 0
	while puestos < cuantos:
		var g = dado.randf() * TAU
		var r = dado.randf_range(minimo, maximo)
		var x = cos(g) * r
		var z = sin(g) * r - 5
		if altura(x, z) < 0.35 or not lejos_de_arboles(x, z, 1.4):
			continue
		var o = poner("objetos/" + nombre, x, z, dado.randf() * 360, padre)
		if nombre == "piedra":
			o.position.y -= 0.02
		puestos += 1


func crear_hierba(nombre, cuantas, menor, mayor):
	var escena = load("res://modelos/objetos/%s.glb" % nombre).instantiate()
	var malla = escena.find_children("*", "MeshInstance3D", true, false)[0].mesh
	malla.surface_set_material(0, load("res://materiales/hierba.tres"))
	var mm = MultiMesh.new()
	mm.transform_format = MultiMesh.TRANSFORM_3D
	mm.mesh = malla
	mm.instance_count = cuantas
	var i = 0
	while i < cuantas:
		var x = dado.randf_range(-22, 22)
		var z = dado.randf_range(-32, 12)
		if cuanto_pasto(x, z) < 0.45 + dado.randf() * 0.3 or not lejos_de_arboles(x, z, 0.5):
			continue
		var b = Basis(Vector3.UP, dado.randf() * TAU).scaled(Vector3.ONE * dado.randf_range(menor, mayor))
		mm.set_instance_transform(i, Transform3D(b, Vector3(x, altura(x, z) - 0.02, z)))
		i += 1
	var nodo = colgar(raiz, MultiMeshInstance3D.new(), nombre.to_pascal_case())
	nodo.multimesh = mm
	nodo.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	escena.free()


func crear_limite():
	var cuerpo = colgar(raiz, StaticBody3D.new(), "Limite")
	cuerpo.collision_layer = 1
	for i in 28:
		var a = TAU * i / 28.0
		var c = colgar(cuerpo, CollisionShape3D.new(), "Pared")
		c.shape = BoxShape3D.new()
		c.shape.size = Vector3(10, 12, 1)
		c.position = Vector3(cos(a) * 39, 3, sin(a) * 39 - 6)
		c.rotation.y = -a + PI * 0.5
