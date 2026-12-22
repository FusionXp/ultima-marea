extends "res://herramientas/8_supervivencia.gd"
# Arma los diarios y el ahogado. Correr antes que 6_zonas -- diarios y 7_isla.

const VESTIDOS = {"cuero": "cuero", "papel": "papel", "pagina": "pagina", "expediente": "expediente", "vidrio": "vidrio", "corcho": "corcho"}


func _ready():
	crear_materiales()
	for cual in [["botella", "Leer el mensaje de la botella"], ["cuaderno", "Leer diario"], ["pagina", "Leer página"], ["expediente", "Leer expediente"]]:
		crear_diario(cual[0], cual[1])
	crear_ahogado()
	get_tree().quit()


func crear_materiales():
	material("cuero", "historia/cuero")
	material("corcho", "", Color(0.45, 0.3, 0.17))
	for cual in ["pagina", "expediente"]:
		var m = StandardMaterial3D.new()
		m.albedo_texture = load("res://texturas/historia/%s_color.jpg" % cual)
		m.cull_mode = BaseMaterial3D.CULL_DISABLED
		m.roughness = 0.9
		guardar(m, "res://materiales/%s.tres" % cual)
	var papel = StandardMaterial3D.new()
	papel.albedo_color = Color(0.78, 0.70, 0.54)
	papel.cull_mode = BaseMaterial3D.CULL_DISABLED
	guardar(papel, "res://materiales/papel.tres")
	var vidrio = StandardMaterial3D.new()
	vidrio.albedo_color = Color(0.22, 0.45, 0.32, 0.38)
	vidrio.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	vidrio.roughness = 0.06
	vidrio.metallic_specular = 0.8
	guardar(vidrio, "res://materiales/vidrio.tres")
	var haz = ShaderMaterial.new()
	haz.shader = load("res://materiales/haz_faro.gdshader")
	guardar(haz, "res://materiales/haz_faro.tres")
	var sombra = ShaderMaterial.new()
	sombra.shader = load("res://materiales/ahogado.gdshader")
	sombra.set_shader_parameter("ruido", load("res://materiales/isla/ruido.tres"))
	guardar(sombra, "res://materiales/ahogado.tres")


func crear_diario(nombre, texto):
	empezar(Area3D.new(), nombre.to_pascal_case(), "diario")
	hacer_usable(raiz, texto, "")
	var piezas = {}
	var escena = load("res://modelos/historia/%s.glb" % nombre).instantiate()
	for m in escena.find_children("*", "MeshInstance3D", true, false):
		piezas[String(m.name)] = [m.mesh, m.position]
	escena.free()
	for pieza in piezas:
		var m = colgar(raiz, MeshInstance3D.new(), pieza.to_pascal_case())
		var ruta = "res://modelos/historia/%s_%s.res" % [nombre, pieza]
		guardar(vestir(piezas[pieza][0], VESTIDOS), ruta)
		m.mesh = load(ruta)
	var c = colgar(raiz, CollisionShape3D.new(), "Choque")
	c.shape = SphereShape3D.new()
	c.shape.radius = 0.28
	c.position.y = 0.06
	var luz = colgar(raiz, OmniLight3D.new(), "Brillo")
	luz.position.y = 0.45
	luz.light_color = Color(1, 0.85, 0.55)
	luz.light_energy = 0.5
	luz.omni_range = 1.8
	luz.distance_fade_enabled = true
	luz.distance_fade_begin = 40.0
	terminar(nombre)


func crear_ahogado():
	empezar(MeshInstance3D.new(), "Ahogado", "ahogado")
	raiz.mesh = QuadMesh.new()
	raiz.mesh.size = Vector2(1.2, 2.0)
	raiz.mesh.center_offset = Vector3(0, 1.0, 0)
	raiz.material_override = load("res://materiales/ahogado.tres")
	raiz.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	raiz.extra_cull_margin = 1.0
	terminar("ahogado")
