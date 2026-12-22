extends Usable
# No es un objeto del mundo: Interaccion lo usa cuando miras agua dulce de cerca.


func resaltar(_si):
	pass


func tomar(mano):
	Efectos.sonar(get_parent(), mano, "beber", -4.0)
	Necesidades.beber(45)
	Inventario.aviso.emit("El agua está fría y dulce.")
