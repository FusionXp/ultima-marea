class_name Usable
extends Area3D
# Cualquier cosa que se usa con la E: se resalta, dice su ayuda y hace algo al tocarla.

const RESALTADO = preload("res://materiales/resaltado.tres")

@export var texto = "Usar"
# Animacion de la mano: recoger, comer, beber, acariciar o nada.
@export var gesto = "recoger"

var agotado = false
var brillo = null


func texto_ayuda():
	return "[E]  " + texto


func mallas():
	return find_children("*", "MeshInstance3D", true, false)


func resaltar(si):
	if si and brillo == null and not mallas().is_empty():
		brillo = RESALTADO.duplicate()
		var material = mallas()[0].get_active_material(0)
		brillo.set_shader_parameter("dibujo", material.get("albedo_texture"))
	for malla in mallas():
		malla.material_overlay = brillo if si and not agotado else null


func centro():
	return $Choque.global_position


# La mano empieza a moverse.
func empezar():
	pass


# La mano ya llego. Cada cosa hace lo suyo.
func tomar(_mano):
	pass
