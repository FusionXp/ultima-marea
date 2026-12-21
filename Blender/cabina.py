import bpy
import bmesh
import math
import os
from mathutils import Vector

aqui = os.path.dirname(os.path.abspath(__file__))
salida = os.path.join(aqui, "..", "Assets", "Resources", "Cabina")
texturas = os.path.join(aqui, "cabina", "tex")
os.makedirs(salida, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
todos = []


def material(nombre, textura=None, color=(0.5, 0.5, 0.5, 1)):
    m = bpy.data.materials.get(nombre)
    if m is not None:
        return m
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = color
    if textura is not None:
        ruta = os.path.join(texturas, textura + "_diff.jpg")
        if os.path.exists(ruta):
            img = bpy.data.images.load(ruta)
            nodo = m.node_tree.nodes.new("ShaderNodeTexImage")
            nodo.image = img
            m.node_tree.links.new(nodo.outputs["Color"], bsdf.inputs["Base Color"])
    return m


MAT = {
    "piso": material("wood_floor_deck", "wood_floor_deck"),
    "pared": material("old_planks_02", "old_planks_02"),
    "techo": material("dark_wooden_planks", "dark_wooden_planks"),
    "viga": material("worn_planks", "worn_planks"),
    "casco": material("weathered_planks", "weathered_planks"),
    "metal": material("rusty_metal_02", "rusty_metal_02"),
    "vidrio": material("Vidrio", None, (0.6, 0.7, 0.75, 0.2)),
    "laton": material("Laton", None, (0.75, 0.55, 0.25, 1)),
    "pintura": material("PinturaBlanca", None, (0.85, 0.85, 0.8, 1)),
    "cuerda": material("Cuerda", None, (0.6, 0.5, 0.35, 1)),
    "cojin": material("Cojin", None, (0.25, 0.3, 0.4, 1)),
    "luz": material("Llama", None, (1.0, 0.7, 0.3, 1)),
    "radio": material("Radio", None, (0.12, 0.13, 0.12, 1)),
    "pantalla": material("Pantalla", None, (0.2, 0.9, 0.5, 1)),
    "carta": material("Carta", None, (0.85, 0.8, 0.65, 1)),
    "boceto": material("Boceto", None, (0.9, 0.9, 0.85, 1)),
    "nombre": material("Nombre", None, (0.1, 0.15, 0.3, 1)),
    "cascopintado": material("CascoPintado", None, (0.15, 0.25, 0.35, 1)),
    "impermeable": material("Impermeable", None, (0.85, 0.65, 0.05, 1)),
    "extintor": material("Extintor", None, (0.6, 0.05, 0.03, 1)),
    "red": material("Red", None, (0.3, 0.33, 0.25, 1)),
    "roja": material("LuzRoja", None, (1, 0.05, 0.02, 1)),
    "verde": material("LuzVerde", None, (0.05, 1, 0.2, 1)),
    "blanca": material("LuzBlanca", None, (1, 0.95, 0.8, 1)),
    "charco": material("Charco", None, (0.05, 0.08, 0.08, 1)),
    "botella": material("Botella", None, (0.1, 0.3, 0.12, 1)),
}


def caja_uv(o, escala=1.2):
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.verify()
    mw = o.matrix_world
    for f in bm.faces:
        n = (mw.to_3x3() @ f.normal)
        ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = mw @ l.vert.co
            if ax == 0:
                u, v = p.y, p.z
            elif ax == 1:
                u, v = p.x, p.z
            else:
                u, v = p.x, p.y
            l[uv].uv = (u / escala, v / escala)
    bm.to_mesh(me)
    bm.free()


def poner(o, mat, uv=1.2):
    o.data.materials.clear()
    o.data.materials.append(mat)
    if uv:
        caja_uv(o, uv)
    todos.append(o)
    return o


def caja(nombre, centro, tam, mat, uv=1.2, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=centro, rotation=rot)
    o = bpy.context.active_object
    o.name = nombre
    o.scale = tam
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return poner(o, mat, uv)


def cilindro(nombre, centro, radio, alto, mat, rot=(0, 0, 0), lados=24, uv=0.5):
    bpy.ops.mesh.primitive_cylinder_add(vertices=lados, radius=radio, depth=alto, location=centro, rotation=rot)
    o = bpy.context.active_object
    o.name = nombre
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    for p in o.data.polygons:
        p.use_smooth = True
    return poner(o, mat, uv)


def toro(nombre, centro, mayor, menor, mat, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=mayor, minor_radius=menor, location=centro, rotation=rot, major_segments=48, minor_segments=12)
    o = bpy.context.active_object
    o.name = nombre
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    for p in o.data.polygons:
        p.use_smooth = True
    return poner(o, mat, 0.4)


def vacio(nombre, pos):
    e = bpy.data.objects.new(nombre, None)
    e.location = pos
    bpy.context.scene.collection.objects.link(e)
    todos.append(e)
    return e


def lamina(nombre, centro, ancho, largo, mat, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_plane_add(size=1, location=centro, rotation=rot)
    o = bpy.context.active_object
    o.name = nombre
    o.scale = (ancho, largo, 1)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return poner(o, mat, 0)


def linea(nombre, a, b, radio, mat):
    a = Vector(a)
    b = Vector(b)
    d = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=radio, depth=d.length, location=(a + b) / 2)
    o = bpy.context.active_object
    o.name = nombre
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return poner(o, mat, 0.3)


def origen(o, punto):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.context.scene.cursor.location = punto
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.context.scene.cursor.location = (0, 0, 0)


def unir(lista, nombre):
    bpy.ops.object.select_all(action="DESELECT")
    for o in lista:
        o.select_set(True)
        if o in todos:
            todos.remove(o)
    bpy.context.view_layer.objects.active = lista[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = nombre
    todos.append(o)
    return o


# ---------------- casco y cubierta ----------------
def casco():
    largo = 12.0
    secciones = 32
    perfil = 12
    verts = []
    caras = []
    uvs = []
    popa_pts = []
    for i in range(secciones + 1):
        t = i / secciones
        y = -6.0 + t * largo
        proa = max(0.0, (t - 0.55) / 0.45)
        popa = max(0.0, (0.08 - t) / 0.08)
        ancho = 1.95 * (1 - proa ** 1.8) * (1 - 0.25 * popa)
        ancho = max(ancho, 0.03)
        borda = 1.6 + 0.6 * proa ** 2
        fondo = -1.3 + 0.9 * proa ** 1.5 + 0.3 * popa
        for j in range(perfil + 1):
            a = j / perfil
            ang = math.pi * a
            x = -math.cos(ang) * ancho
            s = math.sin(ang)
            z = borda + (fondo - borda) * (s ** 0.7)
            verts.append((x, y, z))
            uvs.append((t, 1.0 - (borda - z) / (borda + 1.3)))
            if i == 0:
                popa_pts.append((x, y, z))
    for i in range(secciones):
        for j in range(perfil):
            a = i * (perfil + 1) + j
            b = a + perfil + 1
            caras.append((a, a + 1, b + 1, b))
    me = bpy.data.meshes.new("Casco")
    me.from_pydata(verts, [], caras)
    me.update()
    capa = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            vi = me.loops[li].vertex_index
            capa.data[li].uv = uvs[vi]
    o = bpy.data.objects.new("Casco", me)
    bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    m = o.modifiers.new("s", "SOLIDIFY")
    m.thickness = 0.07
    bpy.ops.object.modifier_apply(modifier="s")
    for p in o.data.polygons:
        p.use_smooth = True
    poner(o, MAT["cascopintado"], 0)
    # espejo de popa (cierra el casco por detras)
    mp = bpy.data.meshes.new("Popa")
    mp.from_pydata(popa_pts, [], [list(range(len(popa_pts)))])
    mp.update()
    op = bpy.data.objects.new("CascoPopa", mp)
    bpy.context.scene.collection.objects.link(op)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = op
    op.select_set(True)
    m2 = op.modifiers.new("s", "SOLIDIFY")
    m2.thickness = 0.08
    bpy.ops.object.modifier_apply(modifier="s")
    return poner(op, MAT["casco"], 1.0)


casco()
# cubierta (polígono que sigue la forma del casco)
pts = []
for i in range(33):
    t = i / 32
    y = -6.0 + t * 12.0
    proa = max(0.0, (t - 0.55) / 0.45)
    popa = max(0.0, (0.08 - t) / 0.08)
    ancho = 1.9 * (1 - proa ** 1.8) * (1 - 0.25 * popa)
    pts.append((max(ancho, 0.02), y))
verts = [(-a, y, 1.0) for a, y in pts] + [(a, y, 1.0) for a, y in reversed(pts)]
me = bpy.data.meshes.new("Cubierta")
me.from_pydata(verts, [], [list(range(len(verts)))])
me.update()
cub = bpy.data.objects.new("Cubierta", me)
bpy.context.scene.collection.objects.link(cub)
bpy.context.view_layer.objects.active = cub
cub.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.extrude_region_move(TRANSFORM_OT_translate={"value": (0, 0, -0.08)})
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.object.mode_set(mode="OBJECT")
poner(cub, MAT["piso"], 1.4)

# regala (borde) superior
for lado in [-1, 1]:
    caja("Regala", (lado * 1.88, -1.0, 1.62), (0.12, 7.6, 0.06), MAT["viga"], 0.8)
caja("Bita", (0, 4.6, 1.25), (0.25, 0.25, 0.5), MAT["viga"], 0.5)
cilindro("Mastil", (0, 2.8, 4.0), 0.09, 6.0, MAT["viga"], lados=16)
cilindro("Botavara", (0, 1.4, 2.6), 0.06, 2.6, MAT["viga"], rot=(math.pi / 2, 0, 0), lados=12)
for i in range(5):
    cilindro("Rollo", (0.9, 3.8, 1.03 + i * 0.03), 0.28 - i * 0.03, 0.03, MAT["cuerda"], lados=20)
caja("Escotilla", (-0.6, 3.2, 1.05), (0.9, 0.9, 0.12), MAT["viga"], 0.6)

# ---------------- cabina ----------------
X0, X1 = -1.45, 1.45
Y0, Y1 = -3.3, 0.2
Z0, Z1 = 1.0, 3.3
gr = 0.08
caja("Techo", (0, (Y0 + Y1) / 2, Z1 + 0.05), (X1 - X0 + 0.3, Y1 - Y0 + 0.4, 0.1), MAT["pintura"], 1.0)
caja("TechoInterior", (0, (Y0 + Y1) / 2, Z1 - 0.01), (X1 - X0, Y1 - Y0, 0.02), MAT["techo"], 1.2)
for k in range(6):
    y = Y0 + 0.3 + k * 0.62
    caja("Viga", (0, y, Z1 - 0.09), (X1 - X0, 0.1, 0.14), MAT["viga"], 0.6)
caja("PisoCabina", (0, (Y0 + Y1) / 2, Z0 + 0.01), (X1 - X0, Y1 - Y0, 0.02), MAT["piso"], 1.4)

# pared frontal con 3 ventanas
vz0, vz1 = 2.05, 2.85
huecos = [(-1.15, -0.45), (-0.35, 0.35), (0.45, 1.15)]
caja("FrenteBajo", (0, Y1, (Z0 + vz0) / 2), (X1 - X0, gr, vz0 - Z0), MAT["pared"])
caja("FrenteAlto", (0, Y1, (vz1 + Z1) / 2), (X1 - X0, gr, Z1 - vz1), MAT["pared"])
bordes = [X0, -1.15, -0.45, -0.35, 0.35, 0.45, 1.15, X1]
for i in range(0, len(bordes), 2):
    a, b = bordes[i], bordes[i + 1]
    if b - a > 0.01:
        caja("FrenteColumna", ((a + b) / 2, Y1, (vz0 + vz1) / 2), (b - a, gr, vz1 - vz0), MAT["pared"])
for a, b in huecos:
    caja("Vidrio", ((a + b) / 2, Y1, (vz0 + vz1) / 2), (b - a, 0.01, vz1 - vz0), MAT["vidrio"], 0)
    caja("Marco", ((a + b) / 2, Y1 - 0.05, vz0), (b - a + 0.06, 0.06, 0.05), MAT["viga"], 0.5)
    caja("Marco", ((a + b) / 2, Y1 - 0.05, vz1), (b - a + 0.06, 0.06, 0.05), MAT["viga"], 0.5)
    caja("Marco", (a, Y1 - 0.05, (vz0 + vz1) / 2), (0.05, 0.06, vz1 - vz0), MAT["viga"], 0.5)
    caja("Marco", (b, Y1 - 0.05, (vz0 + vz1) / 2), (0.05, 0.06, vz1 - vz0), MAT["viga"], 0.5)

# paredes laterales con una ventana cada una
for lado in [-1, 1]:
    x = lado * X1
    wy0, wy1 = -1.2, -0.3
    caja("Lado", (x, (Y0 + wy0) / 2, (Z0 + Z1) / 2), (gr, wy0 - Y0, Z1 - Z0), MAT["pared"])
    caja("Lado", (x, (wy1 + Y1) / 2, (Z0 + Z1) / 2), (gr, Y1 - wy1, Z1 - Z0), MAT["pared"])
    caja("Lado", (x, (wy0 + wy1) / 2, (Z0 + 2.1) / 2), (gr, wy1 - wy0, 2.1 - Z0), MAT["pared"])
    caja("Lado", (x, (wy0 + wy1) / 2, (2.75 + Z1) / 2), (gr, wy1 - wy0, Z1 - 2.75), MAT["pared"])
    caja("Vidrio", (x, (wy0 + wy1) / 2, 2.425), (0.01, wy1 - wy0, 0.65), MAT["vidrio"], 0)
    caja("Zocalo", (x - lado * 0.05, (Y0 + Y1) / 2, Z0 + 0.6), (0.03, Y1 - Y0, 0.08), MAT["viga"], 0.5)

# pared trasera con puerta
caja("Trasera", (-0.85, Y0, (Z0 + Z1) / 2), (1.2, gr, Z1 - Z0), MAT["pared"])
caja("Trasera", (0.95, Y0, (Z0 + Z1) / 2), (1.0, gr, Z1 - Z0), MAT["pared"])
caja("Trasera", (0.0, Y0, (3.05 + Z1) / 2), (0.7, gr, Z1 - 3.05), MAT["pared"])
puerta = caja("Puerta", (0.0, Y0, (Z0 + 3.05) / 2), (0.68, 0.05, 3.05 - Z0), MAT["viga"], 0.8)
cilindro("VidrioPuerta", (0.0, Y0 + 0.03, 2.55), 0.14, 0.01, MAT["vidrio"], rot=(math.pi / 2, 0, 0), uv=0)
toro("AroPuerta", (0.0, Y0 + 0.04, 2.55), 0.15, 0.022, MAT["laton"], rot=(math.pi / 2, 0, 0))
cilindro("Manija", (0.25, Y0 + 0.06, 2.0), 0.02, 0.12, MAT["laton"], rot=(0, math.pi / 2, 0), lados=10)

# consola bajo las ventanas
caja("Consola", (0, Y1 - 0.3, Z0 + 0.55), (X1 - X0 - 0.1, 0.5, 1.1), MAT["viga"], 0.8)
caja("ConsolaTapa", (0, Y1 - 0.32, Z0 + 1.12), (X1 - X0 - 0.05, 0.58, 0.05), MAT["techo"], 0.8)
caja("Radio", (0.85, Y1 - 0.3, Z0 + 1.28), (0.45, 0.3, 0.28), MAT["radio"], 0)
caja("RadioPantalla", (0.85, Y1 - 0.455, Z0 + 1.3), (0.2, 0.01, 0.07), MAT["pantalla"], 0)
for k in range(3):
    cilindro("Perilla", (0.7 + k * 0.08, Y1 - 0.46, Z0 + 1.2), 0.018, 0.03, MAT["laton"], rot=(math.pi / 2, 0, 0), lados=12)
for k in range(2):
    cilindro("Reloj", (-0.75 + k * 0.32, Y1 - 0.56, Z0 + 0.92), 0.09, 0.04, MAT["laton"], rot=(math.pi / 2, 0, 0))
    cilindro("RelojCara", (-0.75 + k * 0.32, Y1 - 0.585, Z0 + 0.92), 0.075, 0.01, MAT["pintura"], rot=(math.pi / 2, 0, 0))
caja("Palanca", (0.45, Y1 - 0.5, Z0 + 1.25), (0.03, 0.03, 0.25), MAT["metal"], 0, rot=(0.4, 0, 0))
cilindro("PomoPalanca", (0.45, Y1 - 0.55, Z0 + 1.37), 0.035, 0.06, MAT["radio"], lados=12)
lamina("Mapa", (-0.4, Y1 - 0.35, Z0 + 1.152), 0.5, 0.34, MAT["carta"], rot=(0.0, 0, 0.12))

# timon (pieza aparte para que gire)
cy = Y1 - 0.62
cz = Z0 + 0.98
partes = [toro("Aro", (0, cy, cz), 0.31, 0.022, MAT["viga"], rot=(math.pi / 2, 0, 0))]
partes.append(cilindro("Cubo", (0, cy, cz), 0.07, 0.12, MAT["laton"], rot=(math.pi / 2, 0, 0)))
for k in range(8):
    a = k * math.pi / 4
    d = Vector((math.cos(a), 0, math.sin(a)))
    c = Vector((0, cy, cz)) + d * 0.25
    rayo = cilindro("Rayo", c, 0.016, 0.38, MAT["viga"], lados=10)
    rayo.rotation_euler = (0, -a + math.pi / 2, 0)
    bpy.context.view_layer.objects.active = rayo
    bpy.ops.object.select_all(action="DESELECT")
    rayo.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    partes.append(rayo)
    h = Vector((0, cy, cz)) + d * 0.44
    mango = cilindro("Mango", h, 0.022, 0.11, MAT["viga"], lados=10)
    mango.rotation_euler = (0, -a + math.pi / 2, 0)
    bpy.ops.object.select_all(action="DESELECT")
    mango.select_set(True)
    bpy.context.view_layer.objects.active = mango
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    partes.append(mango)
timon = unir(partes, "Timon")
cilindro("Eje", (0, cy + 0.15, cz), 0.03, 0.3, MAT["metal"], rot=(math.pi / 2, 0, 0), lados=12)

# banco, estante, cajas
caja("Banco", (-1.15, -2.2, Z0 + 0.25), (0.5, 1.6, 0.5), MAT["viga"], 0.8)
caja("BancoCojin", (-1.15, -2.2, Z0 + 0.53), (0.48, 1.55, 0.08), MAT["cojin"], 0)
caja("Estante", (1.3, -1.9, Z0 + 1.6), (0.25, 1.2, 0.03), MAT["viga"], 0.6)
caja("Estante", (1.3, -1.9, Z0 + 1.1), (0.25, 1.2, 0.03), MAT["viga"], 0.6)
for k in range(4):
    caja("Libro", (1.3, -2.3 + k * 0.08, Z0 + 1.72), (0.16, 0.05, 0.22), MAT["cojin"] if k % 2 else MAT["radio"], 0)
caja("Botiquin", (1.3, -1.6, Z0 + 1.22), (0.18, 0.25, 0.2), MAT["pintura"], 0)

# farol colgante (pieza aparte para que se balancee)
fx, fy = 0.85, -2.1
partes = [cilindro("FarolCadena", (fx, fy, Z1 - 0.25), 0.006, 0.5, MAT["metal"], lados=6)]
partes.append(cilindro("FarolTapa", (fx, fy, Z1 - 0.52), 0.07, 0.04, MAT["laton"], lados=16))
partes.append(cilindro("FarolBase", (fx, fy, Z1 - 0.78), 0.075, 0.04, MAT["laton"], lados=16))
for k in range(4):
    a = k * math.pi / 2
    partes.append(cilindro("FarolBarra", (fx + math.cos(a) * 0.065, fy + math.sin(a) * 0.065, Z1 - 0.65), 0.006, 0.26, MAT["laton"], lados=6))
farol = unir(partes, "Farol")
bpy.context.scene.cursor.location = (fx, fy, Z1)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
bpy.context.scene.cursor.location = (0, 0, 0)
vidrio_f = cilindro("FarolVidrio", (fx, fy, Z1 - 0.65), 0.058, 0.22, MAT["vidrio"], lados=16, uv=0)
llama = cilindro("FarolLlama", (fx, fy, Z1 - 0.68), 0.012, 0.05, MAT["luz"], lados=8, uv=0)
for o in [vidrio_f, llama]:
    o.parent = farol
    o.matrix_parent_inverse = farol.matrix_world.inverted()

# ---------------- detalles extra ----------------
# mesa de cartas bajo la ventana derecha
caja("MesaCartas", (1.12, -0.75, Z0 + 0.9), (0.5, 0.9, 0.05), MAT["viga"], 0.6)
for py in [-1.15, -0.35]:
    caja("PataMesa", (0.92, py, Z0 + 0.45), (0.05, 0.05, 0.9), MAT["viga"], 0.5)
caja("BordeMesa", (0.88, -0.75, Z0 + 0.94), (0.02, 0.9, 0.04), MAT["laton"], 0)
caja("BordeMesa", (1.12, -1.19, Z0 + 0.94), (0.5, 0.02, 0.04), MAT["laton"], 0)
caja("BordeMesa", (1.12, -0.31, Z0 + 0.94), (0.5, 0.02, 0.04), MAT["laton"], 0)
lamina("CartaNautica", (1.12, -0.75, Z0 + 0.927), 0.82, 0.44, MAT["carta"], rot=(0, 0, math.pi / 2 + 0.05))
cilindro("Lapiz", (1.0, -0.6, Z0 + 0.935), 0.004, 0.16, MAT["impermeable"], rot=(0, math.pi / 2, 0.4), lados=6)
linea("Compas", (1.2, -0.9, Z0 + 0.93), (1.28, -0.78, Z0 + 0.98), 0.003, MAT["metal"])
linea("Compas", (1.36, -0.88, Z0 + 0.93), (1.28, -0.78, Z0 + 0.98), 0.003, MAT["metal"])
lamina("Boceto", (1.40, -1.55, Z0 + 1.55), 0.21, 0.29, MAT["boceto"], rot=(math.pi / 2, 0.08, -math.pi / 2))
cilindro("Chincheta", (1.395, -1.55, Z0 + 1.68), 0.008, 0.01, MAT["extintor"], rot=(0, math.pi / 2, 0), lados=8)

# limpiaparabrisas (giran en Unity)
for k, xc in enumerate([-0.8, 0.0, 0.8]):
    piv = (xc, Y1 + 0.07, vz0 + 0.05)
    hoja = caja("Limpia%d" % k, (xc, Y1 + 0.07, vz0 + 0.05 + 0.33), (0.018, 0.02, 0.62), MAT["radio"], 0)
    origen(hoja, piv)
    cilindro("EjeLimpia", (xc, Y1 + 0.05, vz0 + 0.05), 0.02, 0.06, MAT["metal"], rot=(math.pi / 2, 0, 0), lados=10)

# tuberias en el techo
cilindro("Tubo", (1.28, (Y0 + Y1) / 2, Z1 - 0.2), 0.025, Y1 - Y0, MAT["metal"], rot=(math.pi / 2, 0, 0), lados=12)
cilindro("Tubo", (1.2, (Y0 + Y1) / 2, Z1 - 0.15), 0.014, Y1 - Y0, MAT["laton"], rot=(math.pi / 2, 0, 0), lados=10)
cilindro("Tubo", (1.28, Y1 - 0.12, (Z1 - 0.2 + Z0 + 1.1) / 2), 0.025, Z1 - 0.2 - Z0 - 1.1, MAT["metal"], lados=12)
for k in range(5):
    caja("Abrazadera", (1.28, Y0 + 0.4 + k * 0.75, Z1 - 0.12), (0.07, 0.03, 0.14), MAT["metal"], 0)

# red de pesca sobre el banco
bpy.ops.mesh.primitive_grid_add(x_subdivisions=28, y_subdivisions=14, size=1, location=(0, 0, 0))
red = bpy.context.active_object
red.name = "Red"
for v in red.data.vertices:
    u = v.co.x + 0.5
    w = v.co.y + 0.5
    y = -2.95 + u * 1.5
    z = Z0 + 2.15 - w * 1.0 - math.sin(u * math.pi) * 0.25 * (1 - w)
    x = -1.39 + math.sin(u * math.pi * 3) * 0.02 + w * 0.04
    v.co = (x, y, z)
mod = red.modifiers.new("w", "WIREFRAME")
mod.thickness = 0.008
bpy.ops.object.modifier_apply(modifier="w")
poner(red, MAT["red"], 0.3)
for k in range(5):
    cilindro("Boya", (-1.36, -2.85 + k * 0.32, Z0 + 2.1 - math.sin(k / 4 * math.pi) * 0.22), 0.045, 0.07, MAT["impermeable"] if k % 2 else MAT["extintor"], rot=(0, math.pi / 2, 0), lados=12)

# impermeable colgado (se balancea)
partes = []
partes.append(cilindro("Gancho", (-0.5, Y0 + 0.08, Z0 + 1.98), 0.01, 0.08, MAT["laton"], rot=(math.pi / 2, 0, 0), lados=8))
cuerpo = cilindro("Abrigo", (-0.5, Y0 + 0.16, Z0 + 1.48), 0.2, 0.95, MAT["impermeable"], lados=16, uv=0.6)
for v in cuerpo.data.vertices:
    k = (v.co.z - (Z0 + 1.0)) / 0.95
    ancho = 0.75 + (1 - k) * 0.35
    v.co.x = -0.5 + (v.co.x + 0.5) * ancho
    v.co.y = Y0 + 0.16 + (v.co.y - Y0 - 0.16) * 0.45
partes.append(cuerpo)
partes.append(cilindro("Capucha", (-0.5, Y0 + 0.16, Z0 + 1.93), 0.1, 0.12, MAT["impermeable"], lados=12))
abrigo = unir(partes, "Colgante_Abrigo")
origen(abrigo, (-0.5, Y0 + 0.08, Z0 + 1.98))

# rollo de cuerda colgado en la pared izquierda (se balancea)
cuerda = toro("Colgante_Cuerda", (-1.36, -0.55, Z0 + 1.45), 0.16, 0.035, MAT["cuerda"], rot=(0, math.pi / 2, 0))
origen(cuerda, (-1.38, -0.55, Z0 + 1.62))
cilindro("Gancho", (-1.4, -0.55, Z0 + 1.62), 0.01, 0.07, MAT["laton"], rot=(0, math.pi / 2, 0), lados=8)

# microfono de la radio colgando de su cable (se balancea)
partes = [linea("CableMic", (0.62, Y1 - 0.42, Z0 + 1.2), (0.62, Y1 - 0.47, Z0 + 0.85), 0.006, MAT["radio"])]
partes.append(caja("Mic", (0.62, Y1 - 0.47, Z0 + 0.8), (0.06, 0.03, 0.1), MAT["radio"], 0))
mic = unir(partes, "Colgante_Microfono")
origen(mic, (0.62, Y1 - 0.42, Z0 + 1.2))
for k in range(6):
    cilindro("Rejilla", (0.92, Y1 - 0.46, Z0 + 1.18 + k * 0.022), 0.003, 0.14, MAT["metal"], rot=(0, math.pi / 2, 0), lados=6)

# extintor
cilindro("Extintor", (-1.33, -0.25, Z0 + 0.32), 0.07, 0.5, MAT["extintor"], lados=16)
cilindro("ExtintorValvula", (-1.33, -0.25, Z0 + 0.62), 0.025, 0.1, MAT["metal"], lados=10)
caja("ExtintorSoporte", (-1.4, -0.25, Z0 + 0.4), (0.02, 0.1, 0.15), MAT["metal"], 0)

# botellas en el estante con baranda
for k in range(5):
    cilindro("Botella", (1.3, -2.4 + k * 0.1, Z0 + 1.24), 0.03, 0.22, MAT["botella"], lados=10, uv=0)
caja("Baranda", (1.18, -1.9, Z0 + 1.2), (0.01, 1.2, 0.01), MAT["laton"], 0)
caja("Baranda", (1.18, -1.9, Z0 + 1.7), (0.01, 1.2, 0.01), MAT["laton"], 0)

# charco en el piso
lamina("Charco", (0.1, -1.7, Z0 + 0.03), 2.2, 2.4, MAT["charco"])

# luces de navegacion y aparejos
cilindro("LuzNavRoja", (-1.52, -0.1, Z1 + 0.18), 0.05, 0.12, MAT["roja"], lados=12, uv=0)
cilindro("LuzNavVerde", (1.52, -0.1, Z1 + 0.18), 0.05, 0.12, MAT["verde"], lados=12, uv=0)
cilindro("LuzNavBlanca", (0, 2.8, 7.05), 0.05, 0.1, MAT["blanca"], lados=12, uv=0)
for destino in [(0, 6.0, 1.7), (1.85, 2.0, 1.62), (-1.85, 2.0, 1.62), (1.85, 0.4, 1.62), (-1.85, 0.4, 1.62)]:
    linea("Obenque", (0, 2.8, 6.9), destino, 0.008, MAT["cuerda"])
linea("Antena", (-0.9, Y0 + 0.5, Z1 + 0.1), (-0.9, Y0 + 0.5, Z1 + 1.6), 0.01, MAT["metal"])

# nombre pintado en la proa
for lado in [-1, 1]:
    lamina("Nombre", (lado * 1.9, 1.6, 1.28), 1.3, 0.43, MAT["nombre"], rot=(math.pi / 2, 0, lado * math.pi / 2 + (0.165 * lado)))

# puntos de referencia
vacio("PuntoJugador", (0, cy - 0.34, Z0 + 1.62))
vacio("PuntoMirar", (0, 30.0, 2.5))
vacio("PuntoGato", (-1.1, -1.7, Z0 + 0.62))
vacio("PuntoLuz", (fx, fy, Z1 - 0.66))
vacio("PuntoRadio", (0.85, Y1 - 0.3, Z0 + 1.3))
vacio("Prop_lifebuoy_0.75", (0.75, Y0 + 0.08, Z0 + 1.55))
vacio("Prop_seadogs_compass_0.22", (-0.55, Y1 - 0.3, Z0 + 1.15))
vacio("Prop_wooden_crate_01_0.55", (0.95, -2.7, Z0))
vacio("Prop_wooden_crate_01_0.45", (0.6, 4.2, 1.0))
vacio("Prop_wooden_bucket_01_0.3", (-0.9, 0.9, 1.0))
vacio("Prop_oil_tin_0.22", (1.3, -2.0, Z0 + 1.13))
vacio("Prop_pocket_watch_0.06", (1.25, -0.55, Z0 + 0.93))
vacio("Prop_binoculars_0.16", (0.98, -1.0, Z0 + 0.93))
vacio("Prop_rubber_boots_0.38", (0.55, -2.95, Z0))
vacio("Prop_metal_jerrycan_0.45", (1.15, -3.0, Z0))
vacio("Prop_old_military_crate_0.45", (-0.9, 2.2, 1.0))
vacio("Prop_wooden_barrels_01_1.0", (0.85, -4.6, 1.0))
vacio("Prop_ocean_buoy_0.7", (-0.9, -4.7, 1.0))
vacio("Pared_wall_clock_0.3", (-1.05, Y0 + 0.07, Z0 + 1.95))
vacio("Techo_caged_hanging_light_0.32", (0.0, -1.55, Z1 - 0.03))
vacio("PuntoRincon", (1.12, -0.72, Z0 + 0.02))
vacio("PuntoBajoBanco", (-0.75, -2.0, Z0 + 0.02))

bpy.ops.object.select_all(action="SELECT")
ruta = os.path.join(salida, "gaviota_cabina.fbx")
bpy.ops.export_scene.fbx(filepath=ruta, use_selection=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", object_types={"MESH", "EMPTY"})
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(aqui, "cabina", "gaviota_cabina.blend"))
print("EXPORTADO", ruta)
print("LISTO")
