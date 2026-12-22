class_name Puestos
extends Node3D
# Guarda como hijos todo lo que aparece durante la partida: fogatas, refugio, cocos nuevos y restos.

const ESCENAS = {
	"rama": preload("res://escenas/objetos/rama.tscn"),
	"piedra": preload("res://escenas/objetos/piedra.tscn"),
	"coco": preload("res://escenas/objetos/coco.tscn"),
	"fogata": preload("res://escenas/objetos/fogata.tscn"),
	"refugio": preload("res://escenas/objetos/refugio.tscn"),
	"cofre": preload("res://escenas/objetos/cofre.tscn"),
}

@onready var terreno = $"../Terreno"
@onready var reloj = $"../Reloj"


func _ready():
	reloj.nuevo_dia.connect(al_nuevo_dia)


func poner(tipo, lugar):
	var o = ESCENAS[tipo].instantiate()
	o.set_meta("tipo", tipo)
	o.transform = lugar
	add_child(o, true)
	return o


func poner_en_suelo(tipo, x, z):
	var base = Basis(Quaternion(Vector3.UP, terreno.normal(x, z))) * Basis(Vector3.UP, randf() * TAU)
	return poner(tipo, Transform3D(base, Vector3(x, terreno.altura(x, z) - 0.01, z)))


func al_nuevo_dia(_dia):
	for mata in get_tree().get_nodes_in_group("arbustos"):
		mata.renacer()
	for i in 10:
		poner_al_azar("rama", 0.6, 14.0)
	for i in 5:
		poner_al_azar("piedra", 0.6, 18.0)
	var palmeras = get_tree().get_nodes_in_group("palmeras")
	for i in min(10, palmeras.size()):
		var p = palmeras.pick_random().global_position
		var lado = Vector2.from_angle(randf() * TAU) * randf_range(0.8, 2.5)
		poner_en_suelo("coco", p.x + lado.x, p.z + lado.y)


func poner_al_azar(tipo, menor, mayor):
	for intento in 60:
		var p = Vector2.from_angle(randf() * TAU) * sqrt(randf()) * 235.0
		var h = terreno.altura(p.x, p.y)
		if h > menor and h < mayor and terreno.nivel_agua(p.x, p.y) < h and terreno.pendiente(p.x, p.y) < 30.0:
			return poner_en_suelo(tipo, p.x, p.y)
	return null


# Lo que esta suelto y queda bajo el agua se lo lleva la marea.
func llevarse_lo_hundido(nivel):
	for cosa in get_tree().get_nodes_in_group("sueltos"):
		if cosa.global_position.y < nivel - 0.3 and not cosa.is_queued_for_deletion():
			Partida.anotar(cosa)
			cosa.queue_free()


func traer_restos():
	for i in 14:
		en_la_playa("rama", 0.0, 360.0)
	for i in 8:
		en_la_playa("coco", 0.0, 360.0)
	en_la_playa("cofre", 200.0, 300.0).llenar("madera", 4, "Abrir caja que trajo la marea")
	en_la_playa("cofre", 0.0, 90.0).llenar("fibra", 4, "Abrir caja que trajo la marea")


func en_la_playa(tipo, desde, hasta):
	var hacia = Vector2.from_angle(-deg_to_rad(randf_range(desde, hasta)))
	var r = 150.0
	while r < 330.0 and terreno.altura(hacia.x * r, hacia.y * r) > 1.6:
		r += 0.5
	return poner_en_suelo(tipo, hacia.x * r, hacia.y * r)


func guardar():
	var lista = []
	for o in get_children():
		if o.has_meta("tipo") and not o.is_queued_for_deletion():
			var datos = {"tipo": o.get_meta("tipo"), "lugar": o.transform}
			if datos.tipo == "cofre":
				datos.dentro = [o.contenido, o.cantidad, o.texto]
			lista.append(datos)
	return lista


func cargar(lista):
	for datos in lista:
		var o = poner(datos.tipo, datos.lugar)
		if datos.has("dentro"):
			o.llenar(datos.dentro[0], datos.dentro[1], datos.dentro[2])
