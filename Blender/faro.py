import bpy
import bmesh
import math
import os
from mathutils import Vector

aqui = os.path.dirname(os.path.abspath(__file__))
salida = os.path.join(aqui, "..", "Assets", "Resources", "Faro")
os.makedirs(salida, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)


def material(nombre):
    m = bpy.data.materials.get(nombre)
    if m is None:
        m = bpy.data.materials.new(nombre)
    return m


BLANCO = material("white_plaster_rough_01")
ROJO = material("red_plaster_weathered")
METAL = material("rusty_painted_metal")
REJILLA = material("metal_grate_rusty")
PIEDRA = material("rustic_stone_wall")
MADERA = material("weathered_planks")
VIDRIO = material("Vidrio")
LENTE = material("Lente")
LAMPARA = material("Lampara")
OSCURO = material("VentanaOscura")
LETRERO = material("Letrero")
objetos = []


def uv_cilindro(o, escala=1.5):
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        cx = sum((l.vert.co.x for l in f.loops)) / len(f.loops)
        cy = sum((l.vert.co.y for l in f.loops)) / len(f.loops)
        base = math.atan2(cy, cx)
        for l in f.loops:
            p = l.vert.co
            a = math.atan2(p.y, p.x)
            if a - base > math.pi:
                a -= 2 * math.pi
            if base - a > math.pi:
                a += 2 * math.pi
            r = math.sqrt(p.x * p.x + p.y * p.y)
            if abs(f.normal.z) > 0.7:
                l[uv].uv = (p.x / escala, p.y / escala)
            else:
                l[uv].uv = (a * max(r, 0.5) / escala, p.z / escala)
    bm.to_mesh(me)
    bm.free()


def uv_caja(o, escala=1.0):
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = o.matrix_world @ l.vert.co
            if ax == 0:
                l[uv].uv = (p.y / escala, p.z / escala)
            elif ax == 1:
                l[uv].uv = (p.x / escala, p.z / escala)
            else:
                l[uv].uv = (p.x / escala, p.y / escala)
    bm.to_mesh(me)
    bm.free()


def poner(o, mat, uv="cil", escala=1.5, suave=True):
    o.data.materials.clear()
    o.data.materials.append(mat)
    if suave:
        for p in o.data.polygons:
            p.use_smooth = True
    if uv == "cil":
        uv_cilindro(o, escala)
    elif uv == "caja":
        uv_caja(o, escala)
    objetos.append(o)
    return o


def tronco(nombre, z0, z1, r0, r1, mat, lados=40, tapa=False, escala=2.0):
    bpy.ops.mesh.primitive_cone_add(vertices=lados, radius1=r0, radius2=r1, depth=z1 - z0, location=(0, 0, (z0 + z1) / 2), end_fill_type="NGON" if tapa else "NOTHING")
    o = bpy.context.active_object
    o.name = nombre
    return poner(o, mat, "cil", escala)


def caja(nombre, centro, tam, mat, rot=(0, 0, 0), escala=1.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=centro, rotation=rot)
    o = bpy.context.active_object
    o.name = nombre
    o.scale = tam
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return poner(o, mat, "caja", escala, False)


def cil(nombre, centro, radio, alto, mat, rot=(0, 0, 0), lados=16):
    bpy.ops.mesh.primitive_cylinder_add(vertices=lados, radius=radio, depth=alto, location=centro, rotation=rot)
    o = bpy.context.active_object
    o.name = nombre
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return poner(o, mat, "caja", 0.5)


def aro(nombre, z, radio, grosor, mat):
    bpy.ops.mesh.primitive_torus_add(major_radius=radio, minor_radius=grosor, location=(0, 0, z), major_segments=64, minor_segments=8)
    o = bpy.context.active_object
    o.name = nombre
    return poner(o, mat, "cil", 0.5)


# ---- base de piedra ----
tronco("Base", 0.0, 0.9, 3.4, 3.2, PIEDRA, 48, True, 2.0)
for k in range(3):
    caja("Escalon", (0, -3.3 - k * 0.32, 0.25 - k * 0.12), (1.6, 0.4, 0.5 - k * 0.12), PIEDRA, escala=1.2)

# ---- torre por franjas ----
alto = 16.0
r_abajo = 2.6
r_arriba = 1.75
franjas = 5
for i in range(franjas):
    z0 = 0.9 + (alto - 0.9) * i / franjas
    z1 = 0.9 + (alto - 0.9) * (i + 1) / franjas
    k0 = (z0 - 0.9) / (alto - 0.9)
    k1 = (z1 - 0.9) / (alto - 0.9)
    tronco("Franja%d" % i, z0, z1, r_abajo + (r_arriba - r_abajo) * k0, r_abajo + (r_arriba - r_abajo) * k1, ROJO if i % 2 == 1 else BLANCO, 48, False, 2.0)


def radio_en(z):
    k = (z - 0.9) / (alto - 0.9)
    return r_abajo + (r_arriba - r_abajo) * k


# puerta
caja("Puerta", (0, -radio_en(1.9) - 0.02, 1.95), (1.0, 0.12, 2.1), MADERA, escala=0.8)
caja("MarcoPuerta", (0, -radio_en(1.9) - 0.06, 3.05), (1.35, 0.2, 0.18), PIEDRA, escala=0.8)
caja("MarcoPuerta", (-0.6, -radio_en(1.9) - 0.06, 1.95), (0.15, 0.2, 2.1), PIEDRA, escala=0.8)
caja("MarcoPuerta", (0.6, -radio_en(1.9) - 0.06, 1.95), (0.15, 0.2, 2.1), PIEDRA, escala=0.8)
cil("Manija", (0.32, -radio_en(1.9) - 0.12, 1.9), 0.03, 0.12, METAL, rot=(math.pi / 2, 0, 0))

# ventanas pequeñas
for z, ang in [(5.0, 30), (8.4, 200), (11.6, 110), (14.2, 300)]:
    a = math.radians(ang)
    r = radio_en(z)
    d = Vector((math.cos(a), math.sin(a), 0))
    caja("Ventana", (d.x * (r - 0.02), d.y * (r - 0.02), z), (0.45, 0.45, 0.85), OSCURO, rot=(0, 0, a + math.pi / 2))
    caja("Alfeizar", (d.x * (r + 0.06), d.y * (r + 0.06), z - 0.47), (0.6, 0.6, 0.08), BLANCO, rot=(0, 0, a + math.pi / 2))

# ---- galeria ----
zg = alto
tronco("Galeria", zg - 0.05, zg + 0.12, 2.55, 2.55, REJILLA, 48, True, 1.0)
tronco("BordeGaleria", zg - 0.25, zg - 0.05, 2.35, 2.55, METAL, 48, False, 1.0)
for k in range(12):
    a = k * math.pi * 2 / 12
    d = Vector((math.cos(a), math.sin(a), 0))
    c = caja("Mensula", (d.x * 2.0, d.y * 2.0, zg - 0.5), (0.7, 0.12, 0.12), METAL, rot=(0, -0.6, a))
for k in range(24):
    a = k * math.pi * 2 / 24
    cil("Poste", (math.cos(a) * 2.45, math.sin(a) * 2.45, zg + 0.62), 0.025, 1.0, METAL, lados=8)
aro("Baranda", zg + 1.12, 2.45, 0.035, METAL)
aro("Baranda", zg + 0.62, 2.45, 0.025, METAL)

# ---- linterna ----
zl = zg + 0.12
tronco("ParedLinterna", zl, zl + 0.7, 1.3, 1.3, METAL, 32, False, 1.0)
tronco("VidrioLinterna", zl + 0.7, zl + 2.2, 1.25, 1.25, VIDRIO, 32, False, 1.0)
for k in range(10):
    a = k * math.pi * 2 / 10
    cil("Montante", (math.cos(a) * 1.27, math.sin(a) * 1.27, zl + 1.45), 0.035, 1.5, METAL, lados=8)
aro("AroLinterna", zl + 2.2, 1.28, 0.05, METAL)
tronco("Cupula", zl + 2.2, zl + 3.1, 1.5, 0.25, ROJO, 32, False, 1.0)
bpy.ops.mesh.primitive_uv_sphere_add(radius=0.28, location=(0, 0, zl + 3.3))
bola = bpy.context.active_object
bola.name = "Ventilador"
poner(bola, METAL, "caja", 0.5)
cil("Pararrayos", (0, 0, zl + 4.0), 0.02, 1.4, METAL, lados=6)

# lampara y lente
bpy.ops.mesh.primitive_uv_sphere_add(radius=0.32, location=(0, 0, zl + 1.45))
lampara = bpy.context.active_object
lampara.name = "Lampara"
poner(lampara, LAMPARA, None)
tronco("Lente", zl + 0.95, zl + 1.95, 0.6, 0.6, LENTE, 24, True, 1.0)
for k in range(7):
    aro("AroLente", zl + 1.0 + k * 0.15, 0.61, 0.012, LENTE)
cil("Pedestal", (0, 0, zl + 0.5), 0.15, 0.9, METAL, lados=12)

# antena de radio en la galeria
cil("Antena", (1.9, 0.9, zg + 2.2), 0.03, 4.2, METAL, lados=8)
caja("CajaRadio", (1.9, 0.9, zg + 0.35), (0.35, 0.25, 0.45), METAL, escala=0.5)
for k in range(3):
    cil("Travesano", (1.9, 0.9, zg + 3.0 + k * 0.5), 0.012, 0.9 - k * 0.2, METAL, rot=(0, math.pi / 2, 0), lados=6)

vacio = bpy.data.objects.new("PuntoLuz", None)
vacio.location = (0, 0, zl + 1.45)
bpy.context.scene.collection.objects.link(vacio)
objetos.append(vacio)
vacio = bpy.data.objects.new("PuntoPuerta", None)
vacio.location = (0, -radio_en(1.9) - 1.5, 0.0)
bpy.context.scene.collection.objects.link(vacio)
objetos.append(vacio)

bpy.ops.object.select_all(action="DESELECT")
for o in objetos:
    o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(salida, "faro.fbx"), use_selection=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", object_types={"MESH", "EMPTY"})
print("FARO exportado")

# ---- letrero ----
bpy.ops.wm.read_factory_settings(use_empty=True)
objetos = []
MADERA = material("weathered_planks")
LETRERO = material("Letrero")
for x in [-0.85, 0.85]:
    caja("PosteLetrero", (x, 0, 0.6), (0.14, 0.14, 2.2), MADERA, escala=0.6)
caja("Tabla", (0, 0.03, 1.15), (1.9, 0.06, 0.95), MADERA, escala=0.6)
bpy.ops.mesh.primitive_plane_add(size=1, location=(0, -0.005, 1.15), rotation=(math.pi / 2, 0, 0))
cara = bpy.context.active_object
cara.name = "CaraLetrero"
cara.scale = (1.86, 0.92, 1)
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
cara.data.materials.append(LETRERO)
objetos.append(cara)
bpy.ops.object.select_all(action="DESELECT")
for o in objetos:
    o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(salida, "letrero.fbx"), use_selection=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", object_types={"MESH", "EMPTY"})
print("LETRERO exportado")
print("LISTO")
