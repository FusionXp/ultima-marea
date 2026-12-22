class_name Secreto
extends Area3D

var visto = false


func _ready():
	add_to_group("secretos")
	body_entered.connect(func(_cuerpo): visto = true)
