class_name Cofre
extends Usable

@export var contenido = "madera"
@export var cantidad = 4

@onready var tapa = $Tapa


func _ready():
	add_to_group("cofres")


func llenar(cosa, cuantos, ayuda):
	contenido = cosa
	cantidad = cuantos
	texto = ayuda


func texto_ayuda():
	return "[E]  " + (texto if cantidad > 0 else "Cofre vacío")


func titulo():
	var nombre = texto.trim_prefix("Abrir ")
	return nombre.left(1).to_upper() + nombre.substr(1)


func tomar(_mano):
	mover_tapa(-1.8, "cofre_abrir")
	get_tree().call_group("hud", "abrir_cofre", self)


func cerrar():
	mover_tapa(0.0, "cofre_cerrar")


func vaciar():
	if cantidad > 0:
		Inventario.agregar(contenido, cantidad)
		Efectos.sonar(get_parent(), global_position, "recoger", -8.0)
	cantidad = 0


func mover_tapa(angulo, sonido):
	Efectos.sonar(get_parent(), global_position, sonido)
	var t = create_tween().set_trans(Tween.TRANS_SINE)
	t.tween_property(tapa, "rotation:x", angulo, 0.6)
