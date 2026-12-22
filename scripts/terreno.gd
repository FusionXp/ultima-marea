class_name Terreno
extends StaticBody3D
# Dice la altura del suelo y el nivel del agua en cualquier punto de la isla.

const MITAD = 340

@export var forma: HeightMapShape3D
@export var agua_dulce: Image

var nivel_mar = 0.0


func _ready():
	add_to_group("terreno")


func dato(i, j):
	return forma.map_data[j * forma.map_width + i]


func altura(x, z):
	var a = clamp(x + MITAD, 0.0, MITAD * 2 - 0.001)
	var b = clamp(z + MITAD, 0.0, MITAD * 2 - 0.001)
	var i = int(a)
	var j = int(b)
	var u = a - i
	var v = b - j
	if u + v < 1.0:
		var h = dato(i, j)
		return h + (dato(i + 1, j) - h) * u + (dato(i, j + 1) - h) * v
	var h = dato(i + 1, j + 1)
	return h + (dato(i, j + 1) - h) * (1.0 - u) + (dato(i + 1, j) - h) * (1.0 - v)


func nivel_agua(x, z):
	var i = clamp(roundi(x + MITAD), 0, MITAD * 2)
	var j = clamp(roundi(z + MITAD), 0, MITAD * 2)
	return max(nivel_mar, agua_dulce.get_pixel(i, j).r)


func es_agua_dulce(x, z):
	return nivel_agua(x, z) > nivel_mar + 0.01


# Camina desde el centro hacia afuera hasta llegar a esa altura.
func punto_de_playa(angulo, alto):
	var hacia = Vector2.from_angle(angulo)
	var r = 150.0
	while r < 330.0 and altura(hacia.x * r, hacia.y * r) > alto:
		r += 0.5
	return Vector3(hacia.x * r, altura(hacia.x * r, hacia.y * r), hacia.y * r)


func pendiente(x, z):
	var dx = altura(x + 1.0, z) - altura(x - 1.0, z)
	var dz = altura(x, z + 1.0) - altura(x, z - 1.0)
	return rad_to_deg(atan(Vector2(dx, dz).length() * 0.5))


func normal(x, z):
	var dx = altura(x + 0.7, z) - altura(x - 0.7, z)
	var dz = altura(x, z + 0.7) - altura(x, z - 0.7)
	return Vector3(-dx, 1.4, -dz).normalized()
