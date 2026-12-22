class_name Constructor
extends Node3D
# Muestra donde va a quedar la fogata o el refugio. Clic construye, Escape o clic derecho cancela.

const DISTANCIA = {"fogata": 2.6, "refugio": 11.0}
# Caja que tiene que estar libre: centro y tamano.
const HUECOS = {
	"fogata": [[Vector3(0, 0.9, 0), Vector3(1.3, 1.0, 1.3)]],
	"refugio": [[Vector3(0, 4.6, 0), Vector3(4.6, 7.4, 4.6)], [Vector3(0, 3.6, 5.6), Vector3(1.6, 4.0, 6.6)]],
}
const BIEN = Color(0.35, 1.0, 0.5, 0.35)
const MAL = Color(1.0, 0.25, 0.15, 0.35)

var id = ""
var muestra = null
var motivo = ""
var tinte = StandardMaterial3D.new()

@onready var jugador = $"../Jugador"
@onready var terreno = $"../Terreno"
@onready var puestos = $"../Puestos"


func _ready():
	Inventario.quiere_construir.connect(empezar)
	tinte.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	tinte.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	set_physics_process(false)


func empezar(cual):
	cancelar()
	id = cual
	muestra = Puestos.ESCENAS[id].instantiate()
	muestra.set_script(null)
	muestra.process_mode = Node.PROCESS_MODE_DISABLED
	for choque in muestra.find_children("*", "CollisionShape3D", true, false):
		choque.disabled = true
	for malla in muestra.find_children("*", "MeshInstance3D", true, false):
		malla.material_override = tinte
		malla.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	for efecto in muestra.find_children("*", "GPUParticles3D", true, false) + muestra.find_children("*", "Light3D", true, false):
		efecto.visible = false
	add_child(muestra)
	set_physics_process(true)
	Inventario.aviso.emit("[Clic]  Construir aquí        [Esc]  Cancelar")


func cancelar():
	if muestra:
		muestra.queue_free()
	muestra = null
	set_physics_process(false)


func _physics_process(_delta):
	muestra.transform = lugar()
	motivo = por_que_no(muestra.transform)
	tinte.albedo_color = MAL if motivo else BIEN


# La rampa del refugio queda mirando al jugador.
func lugar():
	var hacia = Basis(Vector3.UP, jugador.giro)
	var p = jugador.global_position + hacia * Vector3.FORWARD * DISTANCIA[id]
	p.y = terreno.altura(p.x, p.z)
	return Transform3D(hacia, p)


func por_que_no(sitio):
	var p = sitio.origin
	if terreno.nivel_agua(p.x, p.z) > p.y - 0.2:
		return "No puedes construir en el agua."
	if terreno.pendiente(p.x, p.z) > 24.0:
		return "El suelo está muy inclinado."
	if id == "refugio" and not la_rampa_llega(sitio):
		return "El suelo está muy inclinado."
	for hueco in HUECOS[id]:
		if ocupado(sitio, hueco):
			return "No hay espacio aquí."
	return ""


# El suelo al final de la rampa no puede quedar muy abajo ni muy arriba.
func la_rampa_llega(sitio):
	var pie = sitio * Vector3(0, 0, 10.5)
	var diferencia = terreno.altura(pie.x, pie.z) - sitio.origin.y
	return diferencia > -1.3 and diferencia < 1.5


func ocupado(sitio, hueco):
	var q = PhysicsShapeQueryParameters3D.new()
	q.shape = BoxShape3D.new()
	q.shape.size = hueco[1]
	q.transform = sitio * Transform3D(Basis(), hueco[0])
	q.collision_mask = 3
	q.exclude = [terreno.get_rid()]
	return not get_world_3d().direct_space_state.intersect_shape(q, 1).is_empty()


func _input(evento):
	if muestra == null:
		return
	var derecho = evento is InputEventMouseButton and evento.pressed and evento.button_index == MOUSE_BUTTON_RIGHT
	if evento.is_action_pressed("golpear"):
		construir()
	elif derecho or evento.is_action_pressed("pausa") or evento.is_action_pressed("fabricar"):
		cancelar()
	else:
		return
	get_viewport().set_input_as_handled()


func construir():
	if motivo:
		Inventario.aviso.emit(motivo)
		return
	puestos.poner(id, muestra.transform)
	Efectos.sonar(puestos, muestra.global_position, "fabricar")
	cancelar()
	Inventario.terminar(id)
