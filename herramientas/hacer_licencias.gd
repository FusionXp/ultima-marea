extends SceneTree
# Junta en un archivo los textos de licencia que hay que repartir con el juego.
# godot --headless --path . --script herramientas/hacer_licencias.gd

const DESTINO = "res://exportado/LICENCIAS.txt"
const LETRAS = [
	"Barlow Semi Condensed: Copyright 2017 The Barlow Project Authors (https://github.com/jpt/barlow)",
	"Kalam: Copyright (c) 2014 Indian Type Foundry (info@indiantypefoundry.com)",
]


func _init():
	var raya = "\n\n" + "=".repeat(70) + "\n\n"
	var archivo = FileAccess.open(DESTINO, FileAccess.WRITE)
	archivo.store_string("ÚLTIMA MAREA\nUn juego de Joel Serrano · Bigotes Group\n")
	archivo.store_string("\nModelos y texturas de Poly Haven (polyhaven.com) y MakeHuman, con licencia CC0.\nEfectos de sonido de Mixkit (mixkit.co), con la Mixkit Sound Effects Free License.")
	archivo.store_string(raya + "LETRAS\n\n" + "\n".join(LETRAS) + "\n\n" + Engine.get_license_info()["OFL-1.1"])
	archivo.store_string(raya + "GODOT ENGINE\n\n" + Engine.get_license_text())
	archivo.store_string(raya + "PARTES DE TERCEROS DENTRO DE GODOT\n")
	for parte in Engine.get_copyright_info():
		archivo.store_string("\n" + parte.name + "\n")
		for trozo in parte.parts:
			archivo.store_string("  " + "\n  ".join(trozo.copyright) + "\n  Licencia: " + trozo.license + "\n")
	var textos = Engine.get_license_info()
	for nombre in textos:
		archivo.store_string(raya + nombre + "\n\n" + textos[nombre])
	quit()
