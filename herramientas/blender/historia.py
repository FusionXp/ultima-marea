# Botella, cuaderno, pagina y expediente de la Fase 5.   blender -b --factory-startup -P historia.py
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "../..")).replace("\\", "/") + "/"

import bpy, bmesh, math, random, sys
from mathutils import Vector
SALIDA = RAIZ + "modelos/historia/"
dado = random.Random(7)


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def exportar(nombre):
    bpy.ops.export_scene.gltf(filepath=SALIDA + nombre + ".glb", export_format="GLB", export_image_format="NONE", export_animations=False, export_tangents=True)
    for o in bpy.data.objects:
        print("@@", nombre, o.name, len(o.data.polygons), [round(x, 3) for x in o.dimensions])


def objeto(nombre, bm, material, suave=False):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for f in bm.faces:
        f.smooth = suave
    m = bpy.data.meshes.new(nombre)
    bm.to_mesh(m)
    bm.free()
    m.materials.append(bpy.data.materials.new(material))
    o = bpy.data.objects.new(nombre, m)
    bpy.context.scene.collection.objects.link(o)
    return o


# Mapa visto desde arriba: la foto cubre el rectangulo completo.
def mapa_plano(bm, ancho, largo):
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        for l in f.loops:
            l[uv].uv = (l.vert.co.x / ancho + 0.5, l.vert.co.y / largo + 0.5)


def caja(centro, tam, chaflan=0.0015, mover=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        v.co = Vector((v.co.x * tam[0], v.co.y * tam[1], v.co.z * tam[2]))
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=chaflan, segments=2, affect="EDGES")
    for v in bm.verts:
        v.co += Vector(centro)
    return bm


# Hoja con las puntas levantadas. rota: el lado izquierdo sale desgarrado.
def hoja(ancho, largo, alto, curva, rota=False, nx=14, ny=20):
    bm = bmesh.new()
    filas = []
    for j in range(ny + 1):
        fila = []
        for i in range(nx + 1):
            u, v = i / nx, j / ny
            x, y = (u - .5) * ancho, (v - .5) * largo
            if rota and i == 0:
                x += dado.uniform(0, 0.014)
            z = alto + curva * (abs(u - .5) * 2) ** 3 * (0.35 + abs(v - .5) * 1.6) + 0.0015 * math.sin(u * 9 + v * 5)
            fila.append(bm.verts.new((x, y, z)))
        filas.append(fila)
    for j in range(ny):
        for i in range(nx):
            bm.faces.new((filas[j][i], filas[j][i + 1], filas[j + 1][i + 1], filas[j + 1][i]))
    mapa_plano(bm, ancho, largo)
    return bm


def torno(perfil, lados=28):
    bm = bmesh.new()
    uv = bm.loops.layers.uv.verify()
    anillos = [[bm.verts.new((r * math.cos(math.tau * k / lados), y, r * math.sin(math.tau * k / lados))) for k in range(lados)] for r, y in perfil]
    for a in range(len(perfil) - 1):
        for k in range(lados):
            k2 = (k + 1) % lados
            f = bm.faces.new((anillos[a][k], anillos[a][k2], anillos[a + 1][k2], anillos[a + 1][k]))
            for l, p in zip(f.loops, ((k, a), (k + 1, a), (k + 1, a + 1), (k, a + 1))):
                l[uv].uv = (p[0] / lados, p[1] / (len(perfil) - 1))
    for anillo in (anillos[0], anillos[-1]):
        bm.faces.new(anillo)
    return bm


def cuaderno():
    limpiar()
    a, l, g = 0.165, 0.235, 0.034
    tapas = caja((0, 0, 0.003), (a, l, 0.005))
    for otra in (caja((0.002, 0, g - 0.001), (a, l, 0.005)), caja((-a / 2, 0, g / 2), (0.006, l, g)),
                 caja((0.035, 0, g / 2), (0.016, l + 0.004, g + 0.007), 0.001), caja((a / 2 + 0.001, 0, g / 2), (0.003, 0.02, g + 0.004), 0.001)):
        m = bpy.data.meshes.new("t")
        otra.to_mesh(m)
        tapas.from_mesh(m)
    mapa_plano(tapas, 0.4, 0.4)
    objeto("tapas", tapas, "cuero")
    hojas = bmesh.new()
    for i in range(7):
        t = caja((0.001 + dado.uniform(-.003, .002), dado.uniform(-.002, .002), 0.0075 + i * 0.0036), (a - 0.013, l - 0.012, 0.0032), 0.0006)
        m = bpy.data.meshes.new("t")
        t.to_mesh(m)
        hojas.from_mesh(m)
    mapa_plano(hojas, 0.9, 0.9)
    objeto("hojas", hojas, "papel")
    exportar("cuaderno")


def pagina():
    limpiar()
    objeto("hoja", hoja(0.21, 0.297, 0.004, 0.022, True), "pagina", True)
    exportar("pagina")


def expediente():
    limpiar()
    objeto("tapa", hoja(0.24, 0.335, 0.012, 0.007), "expediente", True)
    fondo = hoja(0.245, 0.34, 0.001, 0.001)
    objeto("fondo", fondo, "expediente", True)
    dentro = bmesh.new()
    for i, (x, y) in enumerate(((0.006, 0.004), (0.012, -0.006), (0.009, 0.011))):
        t = hoja(0.215, 0.30, 0.004 + i * 0.0025, 0.004)
        for v in t.verts:
            v.co += Vector((x, y, 0))
        m = bpy.data.meshes.new("t")
        t.to_mesh(m)
        dentro.from_mesh(m)
    objeto("papeles", dentro, "papel", True)
    exportar("expediente")


# Acostada: el cuello mira hacia +Y y descansa en el suelo.
def botella():
    limpiar()
    r = 0.042
    vidrio = torno([(0.012, -0.135), (r * .8, -0.14), (r, -0.13), (r, 0.03), (r * .93, 0.055), (r * .6, 0.085), (0.0165, 0.105), (0.0145, 0.15), (0.0175, 0.152), (0.0175, 0.163), (0.0125, 0.164)])
    rollo = torno([(0.004, -0.10), (0.017, -0.10), (0.018, 0.0), (0.016, 0.055), (0.004, 0.055)], 18)
    corcho = torno([(0.0105, 0.142), (0.0118, 0.165), (0.0125, 0.178), (0.0115, 0.181)], 16)
    cinta = torno([(0.0185, -0.03), (0.0188, -0.028), (0.0188, -0.018), (0.0185, -0.016)], 18)
    for bm, n, mat, baja in ((vidrio, "vidrio", "vidrio", 0), (rollo, "rollo", "papel", 0.018), (corcho, "corcho", "corcho", 0), (cinta, "cinta", "cuero", 0.018)):
        for v in bm.verts:
            v.co.z += r - baja
        objeto(n, bm, mat, True)
    exportar("botella")


cuaderno(); pagina(); expediente(); botella()
