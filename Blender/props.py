import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix

aqui = os.path.dirname(os.path.abspath(__file__))
salida = os.path.join(aqui, "..", "Assets", "Props")
logs = os.path.join(aqui, "..", "Logs")
os.makedirs(salida, exist_ok=True)


def importar(nombre):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(aqui, "..", "Assets", "PH", nombre, nombre + ".fbx"))
    mallas = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    for o in mallas:
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in mallas:
        o.select_set(True)
    bpy.context.view_layer.objects.active = mallas[0]
    if len(mallas) > 1:
        bpy.ops.object.join()
    for o in [o for o in bpy.context.scene.objects if o.type != "MESH"]:
        bpy.data.objects.remove(o)
    return bpy.context.active_object


def caja(objetos):
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for o in objetos:
        for v in o.data.vertices:
            p = o.matrix_world @ v.co
            mn = Vector((min(mn.x, p.x), min(mn.y, p.y), min(mn.z, p.z)))
            mx = Vector((max(mx.x, p.x), max(mx.y, p.y), max(mx.z, p.z)))
    return mn, mx


def origen(o, punto):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.context.scene.cursor.location = punto
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")


def exportar(objetos, nombre):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objetos:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(salida, nombre), use_selection=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", object_types={"MESH"})


def render(nombre, objetos):
    mn, mx = caja(objetos)
    centro = (mn + mx) / 2
    tam = (mx - mn).length
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    bpy.context.scene.collection.objects.link(cam)
    cam.location = centro + Vector((tam * 1.1, -tam * 1.4, tam * 0.9))
    d = centro - cam.location
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam
    sol = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN"))
    bpy.context.scene.collection.objects.link(sol)
    sol.rotation_euler = (0.8, 0.2, 0.6)
    s = bpy.context.scene
    s.render.engine = "BLENDER_WORKBENCH"
    s.render.resolution_x = 640
    s.render.resolution_y = 480
    s.render.filepath = os.path.join(logs, nombre)
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
    bpy.data.objects.remove(sol)


# ---------------- COFRE ----------------
o = importar("treasure_chest")
mn, mx = caja([o])
print("COFRE caja", mn, mx)
alto = mx.z - mn.z
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.separate(type="LOOSE")
bpy.ops.object.mode_set(mode="OBJECT")
partes = [p for p in bpy.context.scene.objects if p.type == "MESH"]
print("COFRE partes", len(partes))
tapa = []
cuerpo = []
for p in partes:
    a, b = caja([p])
    c = (a + b) / 2
    if a.z > mn.z + alto * 0.5 or c.z > mn.z + alto * 0.68:
        tapa.append(p)
    else:
        cuerpo.append(p)
print("COFRE tapa", len(tapa), "cuerpo", len(cuerpo))
centro = (mn + mx) / 2
frente = Vector((0, -1, 0))
pequeno = None
for p in cuerpo:
    a, b = caja([p])
    vol = (b - a).x * (b - a).y * (b - a).z
    c = (a + b) / 2
    lateral = Vector((c.x - centro.x, c.y - centro.y, 0))
    if c.z > mn.z + alto * 0.35 and lateral.length > 0.25 * max(mx.x - mn.x, mx.y - mn.y) and (pequeno is None or vol < pequeno[0]):
        pequeno = (vol, lateral.normalized())
if pequeno is not None:
    frente = pequeno[1]
if abs(frente.x) > abs(frente.y):
    frente = Vector((math.copysign(1, frente.x), 0, 0))
else:
    frente = Vector((0, math.copysign(1, frente.y), 0))
print("COFRE frente", frente)

def unir(lista, nombre):
    bpy.ops.object.select_all(action="DESELECT")
    for p in lista:
        p.select_set(True)
    bpy.context.view_layer.objects.active = lista[0]
    if len(lista) > 1:
        bpy.ops.object.join()
    r = bpy.context.active_object
    r.name = nombre
    return r

c_obj = unir(cuerpo, "Cuerpo")
t_obj = unir(tapa, "Tapa")
ta, tb = caja([t_obj])
# girar todo para que el frente quede hacia -Y
angulo = math.atan2(frente.x, -frente.y)
for ob in [c_obj, t_obj]:
    ob.matrix_world = Matrix.Rotation(-angulo, 4, "Z") @ ob.matrix_world
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
mn, mx = caja([c_obj, t_obj])
ta, tb = caja([t_obj])
bisagra = Vector(((mn.x + mx.x) / 2, tb.y - 0.02 * (tb.y - ta.y), ta.z + 0.02 * (tb.z - ta.z)))
origen(t_obj, bisagra)
origen(c_obj, Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z)))
render("cofre_cerrado.png", [c_obj, t_obj])
t_obj.rotation_euler = (math.radians(-70), 0, 0)
render("cofre_abierto.png", [c_obj, t_obj])
t_obj.rotation_euler = (0, 0, 0)
exportar([c_obj, t_obj], "cofre.fbx")
print("COFRE exportado")

# ---------------- HACHA ----------------
o = importar("hatchet")
mn, mx = caja([o])
tam = mx - mn
eje = max(range(3), key=lambda i: tam[i])
largo = tam[eje]
mitad = (mn[eje] + mx[eje]) / 2
ancho_bajo = 0
ancho_alto = 0
otros = [i for i in range(3) if i != eje]
for v in o.data.vertices:
    p = v.co
    ancho = max(abs(p[otros[0]] - (mn[otros[0]] + mx[otros[0]]) / 2), abs(p[otros[1]] - (mn[otros[1]] + mx[otros[1]]) / 2))
    if p[eje] > mitad:
        ancho_alto = max(ancho_alto, ancho)
    else:
        ancho_bajo = max(ancho_bajo, ancho)
destino = Vector((0, 0, 1))
fuente = Vector((0, 0, 0))
fuente[eje] = 1 if ancho_alto >= ancho_bajo else -1
rot = fuente.rotation_difference(destino).to_matrix().to_4x4()
o.matrix_world = rot @ o.matrix_world
bpy.ops.object.select_all(action="DESELECT")
o.select_set(True)
bpy.context.view_layer.objects.active = o
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
mn, mx = caja([o])
# filo de la hoja hacia +Y
cx = (mn.x + mx.x) / 2
cy = (mn.y + mx.y) / 2
lejos = Vector((0, 0, 0))
for v in o.data.vertices:
    if v.co.z > mn.z + (mx.z - mn.z) * 0.75:
        d = Vector((v.co.x - cx, v.co.y - cy, 0))
        if d.length > lejos.length:
            lejos = d
ang = math.atan2(lejos.x, lejos.y)
o.matrix_world = Matrix.Rotation(ang, 4, "Z") @ o.matrix_world
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
mn, mx = caja([o])
o.name = "Hacha"
origen(o, Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z)))
o.location = (0, 0, 0)
print("HACHA largo", largo, "caja", mn, mx)
render("hacha.png", [o])
exportar([o], "hacha.fbx")
print("LISTO")
