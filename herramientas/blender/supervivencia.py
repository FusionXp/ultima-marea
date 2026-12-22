# Cofre, coco, refugio y cangrejo de la Fase 4.   blender -b --factory-startup -P supervivencia.py -- [nombres]
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "../..")).replace("\\", "/") + "/"
# Copia del proyecto de Unity, al lado de este.
ORIGINAL = RAIZ + "../UltimaMarea/"

import bpy
import bmesh
import math
import random
import sys
from mathutils import Matrix, Vector

UNITY = ORIGINAL + "Assets/"
SALIDA = RAIZ + "modelos/supervivencia/"
ALTO = 5.5
dado = random.Random(1974)


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def exportar(nombre):
    bpy.ops.export_scene.gltf(filepath=SALIDA + nombre + ".glb", export_format="GLB", export_image_format="NONE",
                              export_animations=False, export_tangents=True)
    for o in bpy.data.objects:
        if o.type == "MESH":
            o.data.calc_loop_triangles()
            print("@@", nombre, o.name, len(o.data.loop_triangles), [round(x, 2) for x in o.dimensions], [round(x, 2) for x in o.location])


def G(x, y, z):
    return Vector((x, -z, y))


# ---------- mallas hechas a mano ----------

class Malla:
    def __init__(self):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")

    # Tabla entre dos puntos. El mapa sigue lo largo de la tabla.
    def tabla(self, a, b, ancho, grueso, arriba=Vector((0, 0, 1)), chaflan=0.012, metros=1.6):
        eje = (b - a).normalized()
        lado = eje.cross(arriba).normalized()
        alto = lado.cross(eje).normalized()
        largo = (b - a).length
        base = Matrix((lado, eje, alto)).transposed().to_4x4()
        base.translation = (a + b) / 2
        tmp = bmesh.new()
        bmesh.ops.create_cube(tmp, size=1, matrix=Matrix.Diagonal((ancho, largo, grueso, 1)))
        if chaflan:
            bmesh.ops.bevel(tmp, geom=tmp.edges[:], offset=chaflan, segments=1, affect="EDGES")
        u0, v0 = dado.random() * 5, dado.random() * 5
        self.copiar(tmp, base, lambda p, n: self.plano(p, n, u0, v0, metros))

    @staticmethod
    def plano(p, n, u0, v0, metros):
        q = (abs(n.x), abs(n.y), abs(n.z))
        if q[2] >= max(q[0], q[1]):
            return (u0 + p.x / metros, v0 + p.y / metros)
        if q[0] >= q[1]:
            return (u0 + p.z / metros, v0 + p.y / metros)
        return (u0 + p.x / metros, v0 + p.z / metros)

    # Tronco un poco torcido entre dos puntos.
    def tronco(self, a, b, r1, r2, lados=10, partes=5, torcido=0.03, metros=1.0):
        eje = (b - a).normalized()
        lado = eje.orthogonal().normalized()
        otro = eje.cross(lado)
        anillos = []
        for i in range(partes + 1):
            k = i / partes
            c = a.lerp(b, k) + (lado * dado.uniform(-1, 1) + otro * dado.uniform(-1, 1)) * torcido * (0 if i in (0, partes) else 1)
            r = r1 + (r2 - r1) * k
            anillos.append([self.bm.verts.new(c + (lado * math.cos(t) + otro * math.sin(t)) * r * dado.uniform(0.95, 1.05))
                            for t in [math.tau * j / lados for j in range(lados)]])
        largo = (b - a).length
        for i in range(partes):
            for j in range(lados):
                j2 = (j + 1) % lados
                f = self.bm.faces.new((anillos[i][j], anillos[i][j2], anillos[i + 1][j2], anillos[i + 1][j]))
                f.smooth = True
                for l, (u, v) in zip(f.loops, ((j, i), (j + 1, i), (j + 1, i + 1), (j, i + 1))):
                    l[self.uv].uv = (u / lados * max(1, round(math.tau * r1 / metros * 2)), v / partes * largo / metros)
        for anillo, vuelta in ((anillos[0], -1), (anillos[-1], 1)):
            f = self.bm.faces.new(anillo[::vuelta])
            for l in f.loops:
                l[self.uv].uv = (l.vert.co.x, l.vert.co.y)

    def copiar(self, tmp, base, mapa):
        nuevos = {v: self.bm.verts.new(base @ v.co) for v in tmp.verts}
        for f in tmp.faces:
            g = self.bm.faces.new([nuevos[v] for v in f.verts])
            for l, v in zip(g.loops, f.verts):
                l[self.uv].uv = mapa(v.co, f.normal)
        tmp.free()

    # Hoja seca larga y fina del techo.
    def paja(self, a, b, ancho, arriba):
        lado = (b - a).cross(arriba).normalized() * ancho / 2
        medio = (a + b) / 2 + arriba * 0.02
        v = [self.bm.verts.new(p) for p in (a - lado, a + lado, medio + lado, medio - lado, b)]
        c = dado.random()
        for cara, vs in (((v[0], v[1], v[2], v[3]), (0, 0, .5, .5)), ((v[3], v[2], v[4]), (.5, .5, 1))):
            f = self.bm.faces.new(cara)
            for l, k in zip(f.loops, vs):
                l[self.uv].uv = (c, k)

    def objeto(self, nombre, material):
        malla = bpy.data.meshes.new(nombre)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces[:]) if material != "paja" else None
        self.bm.to_mesh(malla)
        self.bm.free()
        malla.materials.append(bpy.data.materials.new(material))
        o = bpy.data.objects.new(nombre, malla)
        bpy.context.scene.collection.objects.link(o)
        return o


# ---------- piezas ----------

def aligerar(o, caras):
    o.data.calc_loop_triangles()
    m = o.modifiers.new("Reducir", "DECIMATE")
    m.ratio = min(1, caras / len(o.data.loop_triangles))
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.modifier_apply(modifier=m.name)


def crear_cofre():
    limpiar()
    bpy.ops.import_scene.fbx(filepath=UNITY + "Props/cofre.fbx")
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        # Queda con el largo en X, la tapa abre hacia atras y la bisagra en el origen de la tapa.
        lugar = Vector((0, 0.25, 0.36)) if o.name == "Tapa" else Vector((0, 0, 0))
        giro = Matrix.Translation(-lugar) @ Matrix.Rotation(math.radians(90), 4, "Z") @ o.matrix_world
        o.data = o.data.copy()
        o.data.transform(giro)
        o.matrix_world = Matrix.Translation(lugar)
        aligerar(o, 5200 if o.name == "Cuerpo" else 4200)
        caja = [o.matrix_world @ Vector(v) for v in o.bound_box]
        print("@@caja", o.name, [(round(min(v[i] for v in caja), 2), round(max(v[i] for v in caja), 2)) for i in range(3)])
    exportar("cofre")


def bola(nombre, partes, achatar, material, solo_abajo=False, radio=1.0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=partes, ring_count=partes // 2, radius=radio)
    o = bpy.context.object
    o.name = nombre
    bm = bmesh.new()
    bm.from_mesh(o.data)
    if solo_abajo:
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0.02), plane_no=(0, 0, 1), clear_outer=True)
    for v in bm.verts:
        v.co = Vector((v.co.x * achatar[0], v.co.y * achatar[1], v.co.z * achatar[2]))
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(o.data)
    bm.free()
    o.data.materials.append(bpy.data.materials.new(material))
    return o


def crear_coco():
    limpiar()
    o = bola("coco", 24, (0.118, 0.112, 0.128), "coco")
    for v in o.data.vertices:
        d = v.co.normalized()
        lomo = 1 + 0.035 * math.cos(3 * math.atan2(d.y, d.x)) * (1 - abs(d.z)) + 0.05 * max(0, d.z) ** 6
        v.co = v.co * lomo
    o.location.z = 0
    exportar("coco")
    limpiar()
    fuera = bola("fuera", 20, (0.062, 0.062, 0.058), "coco", True)
    dentro = bola("dentro", 20, (0.053, 0.053, 0.046), "coco_dentro", True)
    dentro.data.flip_normals()
    bm = bmesh.new()
    for i in range(20):
        a, b = math.tau * i / 20, math.tau * (i + 1) / 20
        bm.faces.new([bm.verts.new((r * math.cos(t), r * math.sin(t), 0.001)) for r, t in ((0.062, a), (0.062, b), (0.050, b), (0.050, a))])
    borde = bpy.data.meshes.new("borde")
    bm.to_mesh(borde)
    borde.materials.append(dentro.data.materials[0])
    ob = bpy.data.objects.new("borde", borde)
    bpy.context.scene.collection.objects.link(ob)
    bpy.ops.object.select_all(action="SELECT")
    bpy.context.view_layer.objects.active = fuera
    bpy.ops.object.join()
    fuera.name = "medio_coco"
    exportar("medio_coco")


def crear_refugio():
    limpiar()
    tablas, troncos, cuerda, paja, cama = Malla(), Malla(), Malla(), Malla(), Malla()
    m = 1.95
    for x in (-m, m):
        for z in (-m, m):
            troncos.tronco(G(x, -2.2, z), G(x, ALTO + 2.35, z), 0.17, 0.12, 12, 9, 0.03)
            for y in (ALTO - 0.22, ALTO + 1.0, ALTO + 2.2, 2.4):
                r = 0.17 - 0.05 * (y + 2.2) / (ALTO + 4.55) + 0.022
                for k in range(5):
                    for medio, r1, r2 in ((0, r - 0.012, r), (0.014, r, r - 0.012)):
                        cuerda.tronco(G(x, y + k * 0.028 + medio, z), G(x, y + k * 0.028 + medio + 0.014, z), r1, r2, 14, 1, 0)
    for z in (-m, 0, m):
        troncos.tronco(G(-2.35, ALTO - 0.24, z), G(2.35, ALTO - 0.24, z), 0.11, 0.10, 10, 4, 0.02)
    for x in (-m, m):
        troncos.tronco(G(x, 0.6, -m), G(x, ALTO - 0.5, m), 0.07, 0.06, 8, 4, 0.03)
        troncos.tronco(G(x, 0.6, m), G(x, ALTO - 0.5, -m), 0.07, 0.06, 8, 4, 0.03)
    troncos.tronco(G(-m, 0.6, -m), G(m, ALTO - 0.5, -m), 0.07, 0.06, 8, 4, 0.03)
    # piso
    x = -2.15
    while x < 2.1:
        ancho = dado.uniform(0.19, 0.26)
        tablas.tabla(G(x + ancho / 2, ALTO - 0.06, -2.2 + dado.uniform(-0.1, 0.05)), G(x + ancho / 2, ALTO - 0.06, 2.2 + dado.uniform(-0.05, 0.08)), ancho - 0.012, 0.055 + dado.uniform(0, 0.008))
        x += ancho
    # barandas
    for y in (0.5, 1.0):
        troncos.tronco(G(-m, ALTO + y, -m), G(m, ALTO + y, -m), 0.05, 0.045, 8, 4, 0.02)
        for x in (-m, m):
            troncos.tronco(G(x, ALTO + y, -m), G(x, ALTO + y, m), 0.05, 0.045, 8, 4, 0.02)
        for s in (-1, 1):
            troncos.tronco(G(s * m, ALTO + y, m), G(s * 0.85, ALTO + y, m), 0.045, 0.045, 8, 2, 0.0)
    for s in (-1, 1):
        troncos.tronco(G(s * 0.85, ALTO - 0.3, m), G(s * 0.85, ALTO + 1.12, m), 0.055, 0.05, 8, 2, 0.0)
    # rampa: del borde del piso al suelo y un poco mas abajo
    arriba, pie = G(0, ALTO - 0.03, 2.15), G(0, 0, 9.35)
    baja = (pie - arriba).normalized()
    fin = pie + baja * 3.2
    normal = Vector((1, 0, 0)).cross(baja).normalized()
    normal = normal if normal.z > 0 else -normal
    for x in (-0.56, -0.19, 0.19, 0.56):
        d = Vector((x, 0, 0)) - normal * 0.03
        tablas.tabla(arriba + d, fin + d, 0.355, 0.05, normal)
    largo = (fin - arriba).length
    t = 0.3
    while t < largo:
        c = arriba + baja * t + normal * 0.012
        tablas.tabla(c - Vector((0.72, 0, 0)), c + Vector((0.72, 0, 0)), 0.055, 0.035, normal, 0.006)
        t += 0.36
    for s in (-1, 1):
        troncos.tronco(arriba + Vector((s * 0.78, 0, 0)) - normal * 0.06, fin + Vector((s * 0.78, 0, 0)) - normal * 0.06, 0.075, 0.09, 8, 6, 0.02)
    medio = arriba.lerp(pie, 0.5)
    for s in (-1, 1):
        p = medio + Vector((s * 0.78, 0, 0))
        troncos.tronco(Vector((p.x, p.y, p.z - 0.1)), Vector((p.x, p.y, -1.5)), 0.09, 0.1, 8, 3, 0.02)
    # techo a dos aguas con hojas secas
    cumbre = ALTO + 3.35
    for x in (-m, m):
        troncos.tronco(G(x, ALTO + 2.2, 0), G(x, cumbre, 0), 0.07, 0.06, 8, 2, 0)
        for s in (-1, 1):
            troncos.tronco(G(x, cumbre - 0.03, 0), G(x, ALTO + 1.98, s * 2.55), 0.055, 0.05, 8, 3, 0.01)
    troncos.tronco(G(-2.4, cumbre, 0), G(2.4, cumbre, 0), 0.07, 0.065, 8, 4, 0.02)
    for x in (-m, m):
        troncos.tronco(G(x, ALTO + 2.2, -m), G(x, ALTO + 2.2, m), 0.065, 0.06, 8, 3, 0.01)
    for s in (-1, 1):
        baja_t = (G(0, ALTO + 1.95, s * 2.65) - G(0, cumbre + 0.05, 0))
        n = Vector((1, 0, 0)).cross(baja_t).normalized()
        n = n if n.z > 0 else -n
        filas = 11
        for f in range(filas):
            for i in range(105):
                x = -2.5 + 5.0 * (i + dado.random()) / 105
                a = G(x, cumbre + 0.06, 0) + baja_t * (f / filas * 0.93) + n * (0.05 + dado.uniform(0, 0.03))
                b = a + baja_t.normalized() * dado.uniform(0.42, 0.72) + Vector((dado.uniform(-0.09, 0.09), 0, 0)) - n * dado.uniform(-0.01, 0.05)
                paja.paja(a, b, dado.uniform(0.05, 0.085), n)
    for i in range(150):
        x = -2.5 + 5.0 * i / 150
        s = 1 if i % 2 else -1
        a = G(x, cumbre + 0.13, -s * 0.12)
        paja.paja(a, G(x + dado.uniform(-.06, .06), cumbre - 0.12, s * dado.uniform(0.25, 0.42)), 0.08, Vector((0, 0, 1)))
    # cama de hojas y manta
    for i in range(170):
        a = G(1.05 + dado.uniform(-0.5, 0.5), ALTO + dado.uniform(0.01, 0.04), -0.6 + dado.uniform(-1.05, 0.7))
        b = a + Vector((dado.uniform(-0.25, 0.25), dado.uniform(-0.6, 0.6), dado.uniform(-0.01, 0.015)))
        paja.paja(a, b, 0.07, Vector((0, 0, 1)))
    for (x, z, ancho, largo_, alto, giro) in ((1.05, -0.35, 1.0, 1.35, 0.075, 0.03),):
        n = 14
        malla = [[None] * (n + 1) for _ in range(n + 1)]
        for i in range(n + 1):
            for j in range(n + 1):
                u, v = i / n, j / n
                borde = min(u, 1 - u, v, 1 - v)
                h = 0.03 + alto * min(1, borde * 9) + 0.014 * math.sin(u * 13 + v * 5) + 0.01 * math.sin(v * 17 - u * 6)
                malla[i][j] = cama.bm.verts.new(G(x + (u - .5) * ancho + giro * math.sin(v * 7), ALTO + h, z + (v - .5) * largo_))
        for i in range(n):
            for j in range(n):
                f = cama.bm.faces.new((malla[i][j], malla[i + 1][j], malla[i + 1][j + 1], malla[i][j + 1]))
                f.smooth = True
                for l, (a, b) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))):
                    l[cama.uv].uv = (a / n * 2, b / n * 2.6)
    cama.tronco(G(0.68, ALTO + 0.12, -1.35), G(1.42, ALTO + 0.12, -1.35), 0.10, 0.10, 12, 3, 0.008)
    for malla, nombre, material in ((tablas, "Tablas", "tablas"), (troncos, "Troncos", "troncos"), (cuerda, "Cuerda", "cuerda"), (paja, "Paja", "paja"), (cama, "Manta", "manta")):
        malla.objeto(nombre, material)
    exportar("refugio")


def crear_cangrejo():
    limpiar()
    bpy.ops.import_scene.fbx(filepath=UNITY + "Resources/Fauna/cangrejo.fbx")
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        m = o.matrix_world.copy()
        lugar = m.translation.copy()
        o.parent = None
        o.data = o.data.copy()
        o.data.transform(Matrix.Translation(-lugar) @ m)
        o.matrix_world = Matrix.Translation(lugar)
    for o in [o for o in bpy.data.objects if o.type != "MESH"]:
        bpy.data.objects.remove(o)
    exportar("cangrejo")


TODOS = {"cofre": crear_cofre, "coco": crear_coco, "refugio": crear_refugio, "cangrejo": crear_cangrejo}
pedidos = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for n in pedidos or TODOS:
    TODOS[n]()
