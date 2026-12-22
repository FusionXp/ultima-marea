extends Node
# Reparte arboles, rocas, plantas y construcciones por la isla. Guarda una escena por zona,
# para poder corregir a mano. Correr CON ventana: sin ella Godot no guarda los MultiMesh.
# Para rehacer solo algunas zonas:  -- rocas,manglar

const ALTOS = {"palmera_alta": 9.38, "palmera_curva": 7.38, "palmera_media": 6.08, "palmera_baja": 4.28, "arbol_grande": 8.41,
	"arbol_chico": 5.97, "arbol_ancho": 8.78, "arbol_torcido": 5.85, "pachira": 4.48}
const ROCAS = ["roca_grande", "roca_redonda", "roca_musgo_1", "roca_musgo_2", "roca_musgo_3", "roca_musgo_4", "roca_musgo_5"]
const ROCAS_RIO = ["roca_musgo_1", "roca_musgo_2", "roca_musgo_3", "roca_musgo_4", "roca_musgo_5", "roca_plana", "roca_redonda"]
const ZONAS = ["faro", "bunker", "cuevas", "barco", "campamento", "rocas", "manglar", "selva", "palmeras", "sueltos", "matas", "diarios", "hierba", "cocos", "hallazgos"]
const INICIO = Vector2(-7.45, 213.37)
const BARCO = Vector2(-94.46, 202.56)
const CAMPAMENTO = Vector2(23.9, -25.5)
const FARO = Vector2(47.5, -112.5)
const LAGO = Vector2(-79.75, -21.75)
const SELVA = Vector2(-46, 136.25)
const BUNKER = Vector2(21.75, 101.5)
const CUEVAS = [Vector2(-161.75, 88), Vector2(8.25, -194.75)]
const MANGLAR = Vector2(-216, -50)

var dado = RandomNumberGenerator.new()
var terreno = null
var raiz = null
var selva = PackedFloat32Array()
var pintura = null
var ocupados = []
var plantas = {}


func _ready():
	terreno = load("res://escenas/isla/terreno.tscn").instantiate()
	add_child(terreno)
	selva = FileAccess.get_file_as_bytes("res://herramientas/isla/selva.f32").to_float32_array()
	pintura = load("res://texturas/isla/mezcla_suelo.png").get_image()
	for lugar in [[INICIO, 6], [BARCO, 9], [CAMPAMENTO, 8], [FARO, 9], [BUNKER, 9], [CUEVAS[0], 17], [CUEVAS[1], 17]]:
		ocupados.append(Vector3(lugar[0].x, lugar[1], lugar[0].y))
	var argumentos = OS.get_cmdline_user_args()
	for zona in ZONAS:
		dado.seed = hash(zona) + 1974
		raiz = Node3D.new()
		raiz.name = zona.to_pascal_case()
		add_child(raiz)
		call("crear_" + zona)
		if argumentos.is_empty() or zona in argumentos[0].split(","):
			empacar(zona)
		print(zona, "  ", raiz.get_child_count())
		raiz.free()
	get_tree().quit()


func empacar(zona):
	var e = PackedScene.new()
	e.pack(raiz)
	var fin = ".scn" if zona in ["hierba", "matas"] else ".tscn"
	var error = ResourceSaver.save(e, "res://escenas/isla/" + zona + fin, ResourceSaver.FLAG_COMPRESS)
	if error:
		print("ERROR al guardar ", zona, " ", error)


# ---------- ayudas ----------

func colgar(padre, hijo, nombre):
	hijo.name = nombre
	padre.add_child(hijo, true)
	hijo.owner = raiz
	return hijo


func entre(menor, mayor):
	return dado.randf_range(menor, mayor)


func uno_de(lista):
	return lista[dado.randi() % lista.size()]


func punto_en(centro, radio):
	return centro + Vector2.from_angle(dado.randf() * TAU) * sqrt(dado.randf()) * radio


func mas_bajo(x, z, radio):
	var bajo = terreno.altura(x, z)
	for k in 8:
		var p = Vector2(x, z) + Vector2.from_angle(TAU * k / 8.0) * radio
		bajo = min(bajo, terreno.altura(p.x, p.y))
	return bajo


func hay_agua_cerca(x, z, radio):
	if terreno.es_agua_dulce(x, z):
		return true
	for k in 8:
		var p = Vector2(x, z) + Vector2.from_angle(TAU * k / 8.0) * radio
		if terreno.es_agua_dulce(p.x, p.y):
			return true
	return false


func esta_libre(x, z, radio):
	for o in ocupados:
		if Vector2(o.x - x, o.z - z).length() < o.y + radio:
			return false
	return true


# Busca un punto con la altura pedida, seco y sin nada encima.
func punto_libre(menor, mayor, radio):
	for intento in 400:
		var p = punto_en(Vector2.ZERO, 240)
		var h = terreno.altura(p.x, p.y)
		if h > menor and h < mayor and esta_libre(p.x, p.y, radio) and not hay_agua_cerca(p.x, p.y, 2.5):
			return p
	return null


func ruido_selva(x, z):
	return selva[(340 - roundi(z)) * 681 + roundi(x) + 340]


func pasto_en(x, z):
	return pintura.get_pixel(roundi(x) + 340, roundi(z) + 340).r


func poner_arbol(nombre, p, alto, padre = raiz):
	var o = load("res://escenas/arboles/%s.tscn" % nombre).instantiate()
	colgar(padre, o, nombre.to_pascal_case())
	var escala = alto / ALTOS[nombre]
	o.scale = Vector3.ONE * escala
	o.position = Vector3(p.x, mas_bajo(p.x, p.y, 0.45 * escala) - 0.03, p.y)
	o.rotation.y = dado.randf() * TAU
	o.golpes_para_caer = clampi(roundi(alto / 2.5), 2, 6)
	o.madera = clampi(roundi(alto / 3.0), 1, 5)
	ocupados.append(Vector3(p.x, 0.5 * escala, p.y))
	return o


# Apoya la pieza en el punto mas bajo de su huella y la hunde un poco.
func poner_pieza(nombre, p, alto, hundir = 0.12, padre = raiz):
	var o = load("res://escenas/isla/piezas/%s.tscn" % nombre).instantiate()
	colgar(padre, o, nombre.to_pascal_case())
	var caja = o.get_node("Malla").mesh.get_aabb()
	var escala = alto / caja.size.y
	o.scale = Vector3.ONE * escala
	o.rotation.y = dado.randf() * TAU
	var huella = min(caja.size.x, caja.size.z) * 0.35 * escala
	o.position = Vector3(p.x, mas_bajo(p.x, p.y, huella) - hundir * alto, p.y)
	return o


func anotar_planta(nombre, p, alto, hundir = 0.03):
	var b = Basis(Vector3.UP, dado.randf() * TAU).scaled(Vector3.ONE * alto)
	if not nombre in plantas:
		plantas[nombre] = []
	plantas[nombre].append(Transform3D(b, Vector3(p.x, mas_bajo(p.x, p.y, 0.12) - hundir, p.y)))


# ---------- vegetacion ----------

func crear_palmeras():
	var tipos = ["palmera_alta", "palmera_curva", "palmera_media", "palmera_baja"]
	var menor = [8.0, 6.5, 5.2, 3.6]
	var mayor = [10.5, 8.5, 6.8, 4.8]
	for i in 330:
		var p = punto_libre(0.9, 14.0, 1.6)
		if p:
			var t = dado.randi() % 4
			poner_arbol(tipos[t], p, entre(menor[t], mayor[t]))


func crear_selva():
	var suelta = colgar(raiz, Node3D.new(), "SelvaSuelta")
	var puestos = 0
	for intento in 9000:
		var p = punto_en(Vector2.ZERO, 235)
		var h = terreno.altura(p.x, p.y)
		if puestos >= 380 or h < 4 or h > 20 or ruido_selva(p.x, p.y) < 0.38 or p.distance_to(SELVA) < 50:
			continue
		if terreno.pendiente(p.x, p.y) > 30 or not esta_libre(p.x, p.y, 1.8) or hay_agua_cerca(p.x, p.y, 2.5):
			continue
		poner_arbol_de_selva(p, 1.0, suelta)
		puestos += 1
	var honda = colgar(raiz, Node3D.new(), "SelvaHonda")
	for i in 160:
		var p = punto_en(SELVA, 48)
		if terreno.altura(p.x, p.y) > 2.5 and terreno.pendiente(p.x, p.y) < 32 and esta_libre(p.x, p.y, 1.5) and honda.get_child_count() < 85:
			poner_arbol_de_selva(p, 1.3, honda)
	for i in 9:
		var p = punto_en(SELVA, 40)
		if esta_libre(p.x, p.y, 0.8):
			poner_tronco_caido(p, honda)
	for i in 420:
		var p = punto_en(SELVA, 50)
		if not hay_agua_cerca(p.x, p.y, 1) and terreno.altura(p.x, p.y) > 2.4:
			anotar_planta(uno_de(["helecho_1", "helecho_2", "anturio", "acedera"]), p, entre(0.6, 1.3))
	crear_niebla_selva(honda)


func poner_arbol_de_selva(p, mas, padre):
	var nombre = uno_de(["arbol_grande", "arbol_ancho", "arbol_grande", "arbol_chico", "arbol_torcido", "pachira"])
	var chico = nombre in ["arbol_chico", "arbol_torcido", "pachira"]
	poner_arbol(nombre, p, (entre(4.0, 7.0) if chico else entre(9.0, 15.0)) * mas, padre)
	for k in 3:
		var m = p + Vector2.from_angle(dado.randf() * TAU) * entre(1.0, 3.2)
		if not hay_agua_cerca(m.x, m.y, 0.5):
			anotar_planta(uno_de(["helecho_1", "helecho_2", "anturio", "acedera"]), m, entre(0.45, 1.0))


# El tronco se inclina con el suelo: mira la altura en sus dos puntas.
func poner_tronco_caido(p, padre):
	var o = poner_pieza("tronco_caido", p, entre(0.45, 0.7), 0.15, padre)
	var lado = o.global_basis.x.normalized() * 2.5
	var a = terreno.altura(p.x + lado.x, p.y + lado.z)
	var b = terreno.altura(p.x - lado.x, p.y - lado.z)
	o.position.y = (a + b) * 0.5 - 0.1
	o.rotate_object_local(Vector3.BACK, atan2(a - b, 5.0))


func crear_niebla_selva(padre):
	var n = colgar(padre, FogVolume.new(), "Niebla")
	n.size = Vector3(110, 16, 110)
	n.position = Vector3(SELVA.x, terreno.altura(SELVA.x, SELVA.y) + 4, SELVA.y)
	n.shape = RenderingServer.FOG_VOLUME_SHAPE_ELLIPSOID
	n.material = FogMaterial.new()
	n.material.density = 0.03
	n.material.albedo = Color(0.72, 0.8, 0.68)
	n.material.height_falloff = 0.12
	n.material.edge_fade = 0.6


func crear_sueltos():
	regar("arbusto", 230, 1.6, 22.0, 0.7)
	regar("rama", 60, 0.4, 15.0, 0.5)
	regar("piedra", 45, 0.4, 20.0, 0.5)
	regar("planta", 60, 3.0, 20.0, 0.6)
	for par in [["rama", 4, -6], ["rama", 6, -5], ["rama", -3, -8], ["piedra", 2, -8], ["piedra", -5, -4]]:
		poner_objeto(par[0], INICIO + Vector2(par[1], par[2]))
	for i in 30:
		var p = punto_libre(0.35, 1.6, 0.3)
		if p:
			poner_pieza("caracola", p, entre(0.07, 0.13), 0.2)
	for i in 12:
		var p = punto_libre(3.0, 16.0, 1.2)
		if p and i % 2 == 0:
			poner_pieza("tocon", p, entre(0.5, 0.9), 0.1)
		elif p:
			poner_tronco_caido(p, raiz)


func regar(nombre, cuantos, menor, mayor, radio):
	for i in cuantos:
		var p = punto_libre(menor, mayor, radio)
		if p and terreno.pendiente(p.x, p.y) < 30:
			poner_objeto(nombre, p)


func poner_objeto(nombre, p):
	var o = colgar(raiz, load("res://escenas/objetos/%s.tscn" % nombre).instantiate(), nombre.to_pascal_case())
	o.position = Vector3(p.x, mas_bajo(p.x, p.y, 0.15) - 0.01, p.y)
	o.basis = Basis(Quaternion(Vector3.UP, terreno.normal(p.x, p.y))) * Basis(Vector3.UP, dado.randf() * TAU)
	if nombre in ["arbusto", "planta"]:
		o.rotation = Vector3(0, dado.randf() * TAU, 0)
	ocupados.append(Vector3(p.x, 0.3, p.y))


# Seis de cada diez palmeras tienen un coco debajo. Tambien van aqui los cangrejos de la playa.
func crear_cocos():
	var palmeras = load("res://escenas/isla/palmeras.tscn").instantiate()
	var lugares = [INICIO + Vector2(3, -7), INICIO + Vector2(-6, -9)]
	for palmera in palmeras.get_children():
		if dado.randf() < 0.6:
			var lado = Vector2.from_angle(dado.randf() * TAU) * entre(0.9, 2.5)
			lugares.append(Vector2(palmera.position.x, palmera.position.z) + lado)
	palmeras.free()
	for p in lugares:
		if terreno.nivel_agua(p.x, p.y) < terreno.altura(p.x, p.y):
			poner_objeto("coco", p)
	for i in 26:
		var p = punto_libre(0.15, 1.6, 0.4)
		if p:
			var c = colgar(raiz, load("res://escenas/objetos/cangrejo.tscn").instantiate(), "Cangrejo")
			c.position = Vector3(p.x, terreno.altura(p.x, p.y), p.y)


# Cofres y lugares secretos. Bigotes guia hasta ellos.
func crear_hallazgos():
	var datos = JSON.parse_string(FileAccess.get_file_as_string("res://herramientas/isla/lugares_unity.json"))
	poner_cofre("CofreGaviota", Vector2(datos.cofre_gaviota[0], -datos.cofre_gaviota[2]), "pieza_radio", 1, "Abrir cofre del Gaviota")
	poner_cofre("CajaCuerdas", Vector2(datos.caja_cuerdas[0], -datos.caja_cuerdas[2]), "fibra", 3, "Abrir caja con cuerdas")
	poner_cofre("CajaEste", Vector2(datos.caja[0], -datos.caja[2]), "pieza_radio", 1, "Abrir caja arrastrada por el mar")
	poner_cofre("CajaFarero", en_campamento(-1.8, 1.2), "pieza_radio", 1, "Abrir la caja del farero")
	var cuevas = load("res://escenas/isla/cuevas.tscn").instantiate()
	for i in 2:
		var cueva = cuevas.get_child(i)
		var piso = piso_de_cueva(cueva, Vector3(1.6, 2.5, -4.5))
		var cofre = poner_cofre("CajaCueva%d" % (i + 1), Vector2(piso.x, piso.z), "madera", 4, "Abrir caja escondida en la cueva")
		cofre.position.y = piso.y - 0.02
		cofre.basis = Basis(Vector3.UP, cueva.rotation.y)
		poner_secreto("SecretoCueva%d" % (i + 1), piso)
	cuevas.free()
	poner_secreto("SecretoBunker", Vector3(BUNKER.x, terreno.altura(BUNKER.x, BUNKER.y), BUNKER.y))


func crear_diarios():
	var frente = hacia_centro(FARO)
	var letrero = FARO + Vector2(frente.x, frente.z) * 9.6 + Vector2(frente.z, -frente.x) * 4.1
	poner_diario(0, "botella", Vector2(-48.93, 211.93))
	poner_diario(1, "cuaderno", en_campamento(0.4, 1.8))
	poner_diario(2, "cuaderno", LAGO + Vector2(borde_lago(0.0) + 2.5, 1.0))
	poner_diario(3, "cuaderno", letrero)
	poner_diario(4, "pagina", sitio_en_la_selva())
	var ruinas = load("res://escenas/isla/bunker.tscn").instantiate().get_node("Ruinas")
	var expediente = poner_diario(5, "expediente", BUNKER)
	expediente.position = ruinas.transform * Vector3(0.35, 1.01, 2.5)
	expediente.basis = ruinas.basis * Basis(Vector3.UP, PI + 0.2)
	ruinas.get_parent().free()


func poner_diario(numero, objeto, p):
	var o = colgar(raiz, load("res://escenas/objetos/%s.tscn" % objeto).instantiate(), "Diario%d" % numero)
	o.numero = numero
	o.basis = Basis(Quaternion(Vector3.UP, terreno.normal(p.x, p.y))) * Basis(Vector3.UP, dado.randf() * TAU)
	o.position = Vector3(p.x, terreno.altura(p.x, p.y) + 0.01, p.y)
	return o


# Un claro: lejos de los troncos y sin mucha cuesta.
func sitio_en_la_selva():
	var arboles = load("res://escenas/isla/selva.tscn").instantiate()
	var mejor = SELVA
	var mas = 0.0
	for i in 60:
		var p = punto_en(SELVA, 12)
		var cerca = 99.0
		for a in arboles.find_children("*", "StaticBody3D", true, false):
			cerca = min(cerca, p.distance_to(Vector2(a.position.x, a.position.z)))
		if cerca > mas and terreno.pendiente(p.x, p.y) < 15:
			mas = cerca
			mejor = p
	arboles.free()
	return mejor


func piso_de_cueva(cueva, desde):
	var choque = cueva.get_node("Malla").mesh.generate_triangle_mesh()
	var toque = choque.intersect_ray(desde, Vector3.DOWN)
	var p = cueva.transform * (toque.position if toque else Vector3(desde.x, 0, desde.z))
	p.y = max(p.y, terreno.altura(p.x, p.z))
	return p


func poner_cofre(nombre, p, cosa, cuantos, texto):
	var o = colgar(raiz, load("res://escenas/objetos/cofre.tscn").instantiate(), nombre)
	o.contenido = cosa
	o.cantidad = cuantos
	o.texto = texto
	o.basis = Basis(Quaternion(Vector3.UP, terreno.normal(p.x, p.y))) * Basis(Vector3.UP, dado.randf() * TAU)
	o.position = Vector3(p.x, terreno.altura(p.x, p.y) - 0.04, p.y)
	return o


func poner_secreto(nombre, p):
	var o = colgar(raiz, Area3D.new(), nombre)
	o.set_script(load("res://scripts/secreto.gd"))
	o.position = p
	o.collision_layer = 0
	o.collision_mask = 8
	var c = colgar(o, CollisionShape3D.new(), "Forma")
	c.shape = SphereShape3D.new()
	c.shape.radius = 6.0


# Plantas que solo se ven: se juntan en trozos y se dibujan de una vez.
func crear_matas():
	for i in 1700:
		var p = punto_en(Vector2.ZERO, 235)
		var h = terreno.altura(p.x, p.y)
		if h > 2.6 and h < 20 and not hay_agua_cerca(p.x, p.y, 1.0) and esta_libre(p.x, p.y, 0.2) and terreno.pendiente(p.x, p.y) < 34:
			anotar_planta(uno_de(["helecho_1", "helecho_2", "acedera", "acedera"]), p, entre(0.4, 0.9))
	for i in 25:
		var c = punto_libre(2.6, 18.0, 1.0)
		for k in 9:
			if c:
				anotar_planta(uno_de(["mata_1", "mata_2"]), c + Vector2.from_angle(dado.randf() * TAU) * entre(0.2, 1.6), entre(0.35, 0.65))
	for nombre in plantas:
		var malla = load("res://modelos/isla/%s.res" % nombre)
		hacer_trozos(nombre, malla, plantas[nombre], 45.0, 75.0, false)


# Alrededor de los diarios no crece, para que se vean.
func crear_hierba():
	var material = material_hierba()
	var grupo = load("res://escenas/isla/diarios.tscn").instantiate()
	var diarios = grupo.get_children()
	for nombre in ["hierba_1", "hierba_2"]:
		var escena = load("res://modelos/objetos/%s.glb" % nombre).instantiate()
		var malla = escena.find_children("*", "MeshInstance3D", true, false)[0].mesh.duplicate()
		escena.free()
		malla.surface_set_material(0, material)
		ResourceSaver.save(malla, "res://modelos/isla/%s.res" % nombre)
		malla.take_over_path("res://modelos/isla/%s.res" % nombre)
		var lugares = []
		for i in 420000:
			var x = entre(-235, 235)
			var z = entre(-235, 235)
			if pasto_en(x, z) < 0.4 + dado.randf() * 0.4 or terreno.altura(x, z) < 1.6 or terreno.es_agua_dulce(x, z) or bajo_techo(x, z):
				continue
			var b = Basis(Vector3.UP, dado.randf() * TAU).scaled(Vector3.ONE * entre(0.9, 1.9))
			if not diarios.any(func(d): return Vector2(d.position.x - x, d.position.z - z).length() < 0.45):
				lugares.append(Transform3D(b, Vector3(x, terreno.altura(x, z) - 0.03, z)))
		hacer_trozos(nombre, malla, lugares, 28.0, 55.0, true)
	grupo.free()


func bajo_techo(x, z):
	var p = Vector2(x, z)
	return p.distance_to(CUEVAS[0]) < 11.5 or p.distance_to(CUEVAS[1]) < 11.5 or p.distance_to(BUNKER) < 5.8


func material_hierba():
	var m = ShaderMaterial.new()
	m.shader = load("res://materiales/hojas.gdshader")
	m.set_shader_parameter("dibujo", load("res://texturas/hierba_color.png"))
	m.set_shader_parameter("relieve", load("res://texturas/hierba_normal.jpg"))
	m.set_shader_parameter("tinte", Color(1.0, 1.25, 0.75))
	m.set_shader_parameter("hacia_arriba", 0.8)
	m.set_shader_parameter("viento", 0.2)
	m.set_shader_parameter("desaparece", 52.0)
	ResourceSaver.save(m, "res://materiales/isla/hierba.tres")
	m.take_over_path("res://materiales/isla/hierba.tres")
	return m


func hacer_trozos(nombre, malla, lugares, lado, lejos, es_hierba):
	var trozos = {}
	for t in lugares:
		var clave = Vector2i(floori(t.origin.x / lado), floori(t.origin.z / lado))
		if not clave in trozos:
			trozos[clave] = []
		trozos[clave].append(t)
	for clave in trozos:
		var centro = Vector3((clave.x + 0.5) * lado, 0, (clave.y + 0.5) * lado)
		var mm = MultiMesh.new()
		mm.transform_format = MultiMesh.TRANSFORM_3D
		mm.mesh = malla
		mm.instance_count = trozos[clave].size()
		for i in mm.instance_count:
			mm.set_instance_transform(i, trozos[clave][i].translated(-centro))
		var nodo = colgar(raiz, MultiMeshInstance3D.new(), nombre.to_pascal_case())
		nodo.multimesh = mm
		nodo.position = centro
		nodo.visibility_range_end = lejos + lado * 0.5
		if es_hierba:
			nodo.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			nodo.add_to_group("hierba", true)


# ---------- rocas y orillas ----------

func crear_rocas():
	var grandes = colgar(raiz, Node3D.new(), "Grandes")
	for i in 80:
		var p = punto_libre(-3.0, 30.0, 2.2)
		if p:
			var alto = entre(1.2, 3.2)
			poner_pieza(uno_de(ROCAS), p, alto, 0.18, grandes)
			ocupados.append(Vector3(p.x, alto * 0.7, p.y))
	for i in 40:
		var p = punto_en(Vector2(-75, 55) * 1.45, 65)
		if esta_libre(p.x, p.y, 2.5) and not hay_agua_cerca(p.x, p.y, 2):
			var alto = entre(2.0, 5.5)
			poner_pieza(uno_de(ROCAS), p, alto, 0.2, grandes)
			ocupados.append(Vector3(p.x, alto * 0.7, p.y))
	for i in 25:
		var p = punto_libre(-0.3, 1.8, 0.8)
		if p:
			poner_pieza(uno_de(ROCAS_RIO), p, entre(0.4, 1.1), 0.25, grandes)
	crear_acantilado(colgar(raiz, Node3D.new(), "Acantilado"))
	crear_orilla_rio(colgar(raiz, Node3D.new(), "Rio"))
	crear_orilla_lago(colgar(raiz, Node3D.new(), "Lago"))


func crear_acantilado(padre):
	for i in 70:
		var hacia = Vector2.from_angle(-deg_to_rad(110 + entre(-38, 38)))
		var r = 160.0
		while r < 330 and terreno.altura(hacia.x * r, hacia.y * r) > 1.5:
			r += 1.0
		var p = hacia * (r + entre(-1.0, 3.0))
		var fondo = min(-4.0, mas_bajo(p.x, p.y, 3.0) - 0.5)
		var alto = entre(3.0, 11.0) - fondo
		var o = poner_pieza(uno_de(["pared_1", "pared_2", "roca_grande"]), p, alto, 0.0, padre)
		o.position.y = fondo
		while terreno.altura(p.x, p.y) > fondo + alto - 1.5:
			p += hacia
			o.position = Vector3(p.x, fondo, p.y)


func crear_orilla_rio(padre):
	var puntos = JSON.parse_string(FileAccess.get_file_as_string("res://herramientas/isla/rio.json"))
	for i in 76:
		var q = uno_de(puntos)
		var lado = Vector2(-q[4], q[3]).normalized() * uno_de([-1, 1])
		var p = Vector2(q[0], q[2])
		if i < 46:
			p += lado * (entre(0.7, 2.9) if dado.randf() < 0.2 else entre(5.2, 8.1))
			poner_pieza(uno_de(ROCAS_RIO), p, entre(0.6, 1.8), 0.4, padre)
		else:
			anotar_planta(uno_de(["helecho_1", "helecho_2", "anturio"]), p + lado * entre(7.0, 9.4), entre(0.6, 1.2), 0.05)


func borde_lago(a):
	var r = 8.0
	while terreno.nivel_agua(LAGO.x + cos(a) * r, LAGO.y + sin(a) * r) > terreno.altura(LAGO.x + cos(a) * r, LAGO.y + sin(a) * r) and r < 20:
		r += 0.25
	return r


func crear_orilla_lago(padre):
	for i in 14:
		var a = dado.randf() * TAU
		poner_pieza(uno_de(ROCAS_RIO), LAGO + Vector2.from_angle(a) * (borde_lago(a) + entre(-0.5, 1.5)), entre(0.5, 1.4), 0.35, padre)
	for i in 34:
		var a = dado.randf() * TAU
		anotar_planta(uno_de(["helecho_1", "helecho_2", "anturio"]), LAGO + Vector2.from_angle(a) * (borde_lago(a) + entre(0.4, 4.5)), entre(0.6, 1.3), 0.05)
	var hoja = CylinderMesh.new()
	hoja.top_radius = 0.26
	hoja.bottom_radius = 0.26
	hoja.height = 0.008
	hoja.radial_segments = 16
	hoja.material = StandardMaterial3D.new()
	hoja.material.albedo_color = Color(0.09, 0.2, 0.06)
	hoja.material.roughness = 0.45
	for i in 14:
		var a = dado.randf() * TAU
		var p = LAGO + Vector2.from_angle(a) * borde_lago(a) * entre(0.2, 0.8)
		var n = colgar(padre, MeshInstance3D.new(), "Nenufar")
		n.mesh = hoja
		n.position = Vector3(p.x, 6.585, p.y)
		n.scale = Vector3(entre(0.8, 1.5), 1, entre(0.8, 1.5))
		n.visibility_range_end = 60.0


func crear_manglar():
	for k in 260:
		var p = punto_en(MANGLAR, 30)
		var h = terreno.altura(p.x, p.y)
		if h > 1.5 or h < -1.0 or raiz.get_child_count() > 95 or not esta_libre(p.x, p.y, 0.5):
			continue
		var o = poner_pieza("raices", p, entre(1.0, 2.2), 0.1)
		ocupados.append(Vector3(p.x, 0.9, p.y))
		if k % 2 == 0:
			var q = p + Vector2.from_angle(dado.randf() * TAU) * 0.5
			poner_arbol("pachira", q, entre(3.5, 7.0))
		o.name = "RaicesManglar"


# ---------- construcciones ----------

func hacia_centro(p):
	return Vector3(-p.x, 0, -p.y).normalized()


func crear_faro():
	var frente = hacia_centro(FARO)
	var base = colgar(raiz, Node3D.new(), "Torre")
	base.position = Vector3(FARO.x, mas_bajo(FARO.x, FARO.y, 3.4) - 0.15, FARO.y)
	base.basis = Basis.looking_at(-frente)
	for pieza in ["faro", "faro_lente", "faro_lampara"]:
		colgar(base, load("res://escenas/isla/piezas/%s.tscn" % pieza).instantiate(), pieza.to_pascal_case())
	var lado = Vector3(frente.z, 0, -frente.x)
	var p = Vector3(FARO.x, 0, FARO.y) + frente * 9.0 + lado * 2.5
	var letrero = colgar(raiz, load("res://escenas/isla/piezas/letrero.tscn").instantiate(), "Letrero")
	letrero.position = Vector3(p.x, terreno.altura(p.x, p.z) - 0.3, p.z)
	letrero.basis = Basis.looking_at(-frente) * Basis.from_euler(Vector3(0, 0.12, 0.04))
	for i in 6:
		poner_pieza(uno_de(["roca_musgo_1", "roca_musgo_2", "roca_musgo_3"]), FARO + Vector2.from_angle(dado.randf() * TAU) * entre(5.0, 8.0), entre(0.5, 1.1), 0.3)


func concreto(foto, tinte):
	var ruta = "res://materiales/isla/%s_bloque.tres" % foto
	var m = ORMMaterial3D.new()
	m.albedo_texture = load("res://texturas/isla/%s_color.jpg" % foto)
	m.orm_texture = load("res://texturas/isla/%s_orm.jpg" % foto)
	m.normal_enabled = true
	m.normal_texture = load("res://texturas/isla/%s_normal.jpg" % foto)
	m.uv1_triplanar = true
	m.uv1_scale = Vector3.ONE * 0.4
	m.albedo_color = tinte
	ResourceSaver.save(m, ruta)
	m.take_over_path(ruta)
	return m


# Medidas del original de Unity: z y los giros van al reves en Godot.
func bloque(nombre, lugar, tam, material, giro = Vector3.ZERO):
	var cuerpo = colgar(raiz.get_node("Ruinas"), StaticBody3D.new(), nombre)
	cuerpo.collision_layer = 1
	cuerpo.collision_mask = 0
	cuerpo.position = Vector3(lugar.x, lugar.y, -lugar.z)
	cuerpo.rotation_degrees = Vector3(-giro.x, -giro.y, giro.z)
	var m = colgar(cuerpo, MeshInstance3D.new(), "Malla")
	m.mesh = BoxMesh.new()
	m.mesh.size = tam
	m.mesh.material = material
	var c = colgar(cuerpo, CollisionShape3D.new(), "Choque")
	c.shape = BoxShape3D.new()
	c.shape.size = tam
	return cuerpo


func crear_bunker():
	var r = colgar(raiz, Node3D.new(), "Ruinas")
	r.position = Vector3(BUNKER.x, mas_bajo(BUNKER.x, BUNKER.y, 5.0) - 0.16, BUNKER.y)
	r.basis = Basis.looking_at(hacia_centro(BUNKER))
	var musgo = concreto("concrete_moss", Color(0.42, 0.46, 0.38))
	var piso = concreto("concrete_floor_damaged_01", Color(0.8, 0.8, 0.8))
	var oxido = concreto("rusty_painted_metal", Color(1, 1, 1))
	bloque("Piso", Vector3(0, -0.3, 0), Vector3(9, 1.0, 7), piso)
	bloque("Muro", Vector3(-4.35, 1.6, 0), Vector3(0.3, 3.2, 7), piso)
	bloque("Muro", Vector3(4.35, 1.0, -1.2), Vector3(0.3, 2.0, 4.6), piso)
	bloque("Muro", Vector3(4.35, 2.6, -2.4), Vector3(0.3, 1.2, 2.2), piso)
	bloque("Muro", Vector3(-1.6, 1.6, -3.35), Vector3(5.4, 3.2, 0.3), piso)
	bloque("Muro", Vector3(3.25, 1.6, -3.35), Vector3(1.9, 3.2, 0.3), piso)
	bloque("Muro", Vector3(1.7, 0.55, -3.35), Vector3(1.2, 1.1, 0.3), piso)
	bloque("Muro", Vector3(1.7, 2.85, -3.35), Vector3(1.2, 0.7, 0.3), piso)
	bloque("Muro", Vector3(-2.75, 1.6, 3.35), Vector3(2.9, 3.2, 0.3), piso)
	bloque("Muro", Vector3(2.85, 1.2, 3.35), Vector3(2.7, 2.4, 0.3), piso)
	bloque("Dintel", Vector3(-0.5, 2.75, 3.35), Vector3(1.6, 0.9, 0.29), piso)
	bloque("Techo", Vector3(-2.0, 3.38, 0), Vector3(5.2, 0.38, 7.2), musgo)
	bloque("Techo", Vector3(2.55, 3.38, -2.1), Vector3(3.9, 0.36, 3.0), musgo)
	bloque("LosaCaida", Vector3(2.4, 1.7, 1.4), Vector3(3.6, 0.35, 3.4), musgo, Vector3(18, 8, -34))
	for k in 9:
		var t = entre(0.2, 0.7)
		bloque("Cascote", Vector3(entre(1.5, 5.5), t * 0.3 + 0.1, entre(0.6, 4.5)), Vector3(t, t * 0.6, t * 0.8), piso, Vector3(entre(0, 40), entre(0, 360), entre(0, 40)))
	for k in 6:
		bloque("Varilla", Vector3(0.62 + k * 0.05, 3.42, -0.3 + k * 0.6), Vector3(0.9, 0.025, 0.025), oxido, Vector3(0, entre(-20, 20), entre(-35, 5)))
	bloque("Puerta", Vector3(0.75, 1.3, 3.95), Vector3(0.08, 2.2, 1.3), oxido, Vector3(0, 38, 0))
	bloque("Mesa", Vector3(0, 0.6, -2.6), Vector3(2.4, 0.8, 0.9), oxido)
	crear_antena(oxido)
	for c in [["radio", -0.5, 1.0, -2.6, 180, 0.35], ["caja_militar", -3.2, 0.2, -2.2, 15, 0.45], ["caja_militar", -3.3, 0.65, -2.3, -10, 0.4],
			["bidon", 3.4, 0.2, -2.5, 40, 0.5], ["farol", 1.0, 1.0, -2.5, 0, 0.35]]:
		var o = colgar(r, load("res://escenas/isla/piezas/%s.tscn" % c[0]).instantiate(), c[0].to_pascal_case())
		o.position = Vector3(c[1], c[2], -c[3])
		o.rotation_degrees.y = c[4]
		o.scale = Vector3.ONE * c[5] / o.get_node("Malla").mesh.get_aabb().size.y
	var luz = poner_luz(r, "LuzBunker", Vector3(0.9, 2.4, 2.2), Color(1, 0.7, 0.4), 8.0, 1.6)
	luz.shadow_enabled = true
	for k in 14:
		var p = punto_en(BUNKER, 14)
		if p.distance_to(BUNKER) > 6.5:
			anotar_planta(uno_de(["helecho_1", "helecho_2"]), p, entre(0.6, 1.2))


func crear_antena(oxido):
	for k in 4:
		var x = -0.6 if k % 2 == 0 else 0.6
		var z = -0.6 if k < 2 else 0.6
		bloque("Pata", Vector3(6.5 + x * 0.6, 6.3, -1 + z * 0.6), Vector3(0.12, 13.4, 0.12), oxido, Vector3(-z * 3, 0, x * 3))
	for k in 7:
		var ancho = 1.3 - k * 0.17
		bloque("Barra", Vector3(6.5, 1.5 + k * 1.7, -1), Vector3(ancho, 0.06, ancho), oxido)
	var foco = poner_luz(raiz.get_node("Ruinas"), "LuzAntena", Vector3(6.5, 13.2, 1), Color(1, 0.15, 0.08), 25.0, 5.0)
	foco.set_script(load("res://scripts/luz_antena.gd"))
	var m = colgar(foco, MeshInstance3D.new(), "Bombilla")
	m.mesh = SphereMesh.new()
	m.mesh.radius = 0.13
	m.mesh.height = 0.26
	m.mesh.material = StandardMaterial3D.new()
	m.mesh.material.albedo_color = Color(1, 0.1, 0.05)
	m.mesh.material.emission_enabled = true
	m.mesh.material.emission = Color(1, 0.12, 0.05)
	m.mesh.material.emission_energy_multiplier = 6.0


func poner_luz(padre, nombre, lugar, color, alcance, fuerza):
	var l = colgar(padre, OmniLight3D.new(), nombre)
	l.position = lugar
	l.light_color = color
	l.omni_range = alcance
	l.light_energy = fuerza
	l.distance_fade_enabled = true
	l.distance_fade_begin = 90.0
	return l


func crear_cuevas():
	var malla = load("res://modelos/isla/cueva.res")
	var bola = SphereMesh.new()
	bola.radius = 0.5
	bola.height = 1.0
	bola.radial_segments = 8
	bola.rings = 4
	bola.material = StandardMaterial3D.new()
	bola.material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	bola.material.albedo_color = Color(0.3, 1.0, 1.0)
	bola.material.emission_enabled = true
	bola.material.emission = Color(0.2, 0.9, 1.0)
	for lugar in CUEVAS:
		var c = colgar(raiz, load("res://escenas/isla/piezas/cueva.tscn").instantiate(), "Cueva")
		var adentro = Vector3(1.62, 0, -13)
		var meta = hacia_centro(lugar)
		c.rotation.y = adentro.signed_angle_to(meta, Vector3.UP)
		c.position = Vector3(lugar.x, 0, lugar.y)
		var boca = c.transform * Vector3(0, 0.5, 12)
		c.position.y = terreno.altura(boca.x, boca.z) + 0.03
		poner_luz(c, "Brillo", Vector3(1.62, 1.6, -1), Color(0.4, 0.8, 1.0), 12.0, 1.8).shadow_enabled = false
		poner_cristales(c, malla, bola)


func poner_cristales(cueva, malla, bola):
	var choque = malla.generate_triangle_mesh()
	var lugares = []
	for k in 200:
		var desde = Vector3(entre(-9, 9), 2.0, entre(-9, 9))
		var toque = choque.intersect_ray(desde, Vector3.UP)
		if toque and toque.normal.y < 0:
			lugares.append(Transform3D(Basis().scaled(Vector3.ONE * entre(0.03, 0.06)), toque.position - Vector3.UP * entre(0.0, 0.2)))
	var mm = MultiMesh.new()
	mm.transform_format = MultiMesh.TRANSFORM_3D
	mm.mesh = bola
	mm.instance_count = lugares.size()
	for i in lugares.size():
		mm.set_instance_transform(i, lugares[i])
	var nodo = colgar(cueva, MultiMeshInstance3D.new(), "Cristales")
	nodo.multimesh = mm
	nodo.visibility_range_end = 70.0
	nodo.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


func punto_de_playa(grados, alto):
	var hacia = Vector2.from_angle(-deg_to_rad(grados))
	var r = 150.0
	while r < 330 and terreno.altura(hacia.x * r, hacia.y * r) > alto:
		r += 0.5
	return hacia * r


func crear_barco():
	var mar = -hacia_centro(BARCO)
	var proa = (-mar).rotated(Vector3.UP, -deg_to_rad(62))
	var p = Vector3(BARCO.x, 0, BARCO.y) - mar * 2.0
	var barco = colgar(raiz, load("res://escenas/isla/piezas/barco.tscn").instantiate(), "Gaviota")
	barco.position = Vector3(p.x, terreno.altura(p.x, p.z) - 0.25, p.z)
	barco.basis = Basis.looking_at(proa) * Basis.from_euler(Vector3(deg_to_rad(-7), 0, deg_to_rad(27)))
	var caida = Vector3(BARCO.x, 0, BARCO.y) + proa * 3.0 - proa.cross(Vector3.UP) * 4.5
	var mastil = colgar(raiz, load("res://escenas/isla/piezas/mastil.tscn").instantiate(), "Mastil")
	acostar(mastil, caida, proa.rotated(Vector3.UP, -0.5))
	var tabla = load("res://materiales/isla/weathered_planks.tres")
	for i in 10:
		var q = punto_en(BARCO, 10)
		var m = colgar(raiz, MeshInstance3D.new(), "Tabla")
		m.mesh = BoxMesh.new()
		m.mesh.size = Vector3(0.22, 0.05, entre(0.9, 2.4))
		m.mesh.material = tabla
		m.position = Vector3(q.x, terreno.altura(q.x, q.y) + 0.03, q.y)
		m.basis = Basis(Quaternion(Vector3.UP, terreno.normal(q.x, q.y))) * Basis(Vector3.UP, dado.randf() * TAU)
		m.visibility_range_end = 90.0
	for i in 7:
		poner_pieza(uno_de(["roca_musgo_1", "roca_musgo_3", "roca_plana"]), punto_en(BARCO, 7) + Vector2(mar.x, mar.z) * 4, entre(0.4, 0.9), 0.35)
	for c in [["caja_madera", 0.55], ["bidon", 0.45], ["salvavidas", 0.75], ["boya", 1.7], ["barril", 0.95]]:
		var o = poner_pieza(c[0], punto_de_playa(entre(236, 262), entre(0.4, 1.5)), c[1], 0.1)
		if c[0] in ["salvavidas", "boya"]:
			acostar(o, o.position, Vector3.RIGHT.rotated(Vector3.UP, dado.randf() * TAU))


# Deja una pieza larga tirada sobre la arena apuntando a un lado.
func acostar(o, lugar, hacia):
	var caja = o.get_node("Malla").mesh.get_aabb()
	var escala = o.scale.y
	var gordo = min(caja.size.x, caja.size.z) * 0.5 * escala
	var fin = lugar + hacia * caja.size.y * escala
	var a = Vector3(lugar.x, terreno.altura(lugar.x, lugar.z) + gordo * 0.7, lugar.z)
	var b = Vector3(fin.x, terreno.altura(fin.x, fin.z) + gordo * 0.7, fin.z)
	var medio = (lugar + fin) * 0.5
	var baja = clamp(terreno.altura(medio.x, medio.z) + gordo * 0.7 - (a.y + b.y) * 0.5, -0.4, 0.0)
	a.y += baja
	b.y += baja
	var arriba = (b - a).normalized()
	var lado = arriba.cross(Vector3.UP).normalized()
	var delgado = Basis(lado, arriba, lado.cross(arriba))
	if caja.size.x < caja.size.z:
		delgado = Basis(lado.cross(arriba), arriba, -lado)
	o.basis = delgado.scaled(Vector3.ONE * escala)
	var pie = caja.get_center()
	pie.y = caja.position.y
	o.position = a - o.basis * pie


func en_campamento(x, z):
	var g = deg_to_rad(200)
	return CAMPAMENTO + Vector2(x * cos(g) + z * sin(g), -(-x * sin(g) + z * cos(g)))


func crear_campamento():
	poner_pieza("circulo_piedras", en_campamento(0, 3), 0.35, 0.1)
	poner_pieza("barril", en_campamento(-2.2, -0.5), 0.9, 0.03)
	poner_tronco_caido(en_campamento(3.4, 0.0), raiz)
	poner_tronco_caido(en_campamento(1.0, 4.6), raiz)
	poner_pieza("caja_madera", en_campamento(-2.6, 1.6), 0.45, 0.03)
