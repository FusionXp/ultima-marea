extends OmniLight3D
# Foco rojo de la antena: prende 0.35 segundos cada 2.2.

var tiempo = 0.0


func _process(delta):
	tiempo = fmod(tiempo + delta, 2.2)
	visible = tiempo < 0.35
