import bpy
import math
import random
import os

carpeta = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Palmeras")
os.makedirs(carpeta, exist_ok=True)


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(nombre):
    m = bpy.data.materials.get(nombre)
    if m is None:
        m = bpy.data.materials.new(nombre)
    return m


def punto_curva(p0, p1, p2, t):
    a = (1 - t) * (1 - t)
    b = 2 * (1 - t) * t
    c = t * t
    return [a * p0[i] + b * p1[i] + c * p2[i] for i in range(3)]


def sumar(a, b):
    return [a[0] + b[0], a[1] + b[1], a[2] + b[2]]


def escalar(a, s):
    return [a[0] * s, a[1] * s, a[2] * s]


def normalizar(a):
    l = math.sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2])
    if l == 0:
        return [0, 0, 1]
    return [a[0] / l, a[1] / l, a[2] / l]


def cruz(a, b):
    return [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]]


def tronco(verts, caras, uvs, mats, alto, curva, giro):
    lados = 12
    tramos = 36
    p0 = [0, 0, 0]
    p1 = [curva * 0.2 * math.cos(giro), curva * 0.2 * math.sin(giro), alto * 0.5]
    p2 = [curva * math.cos(giro), curva * math.sin(giro), alto]
    inicio = len(verts)
    for i in range(tramos + 1):
        t = i / tramos
        c = punto_curva(p0, p1, p2, t)
        r = 0.17 + 0.09 * (1 - t) + 0.12 * max(0, 1 - t * 12)
        anillo = 1 + 0.06 * math.sin(t * alto * 9.0) ** 8
        for j in range(lados + 1):
            a = j / lados * math.pi * 2
            ruido = 1 + random.uniform(-0.02, 0.02)
            verts.append([c[0] + math.cos(a) * r * anillo * ruido, c[1] + math.sin(a) * r * anillo * ruido, c[2]])
            uvs.append([j / lados, t * alto / 1.2])
    for i in range(tramos):
        for j in range(lados):
            a = inicio + i * (lados + 1) + j
            b = a + lados + 1
            caras.append([a, a + 1, b + 1, b])
            mats.append(0)
    return p2


def hoja(verts, caras, uvs, mats, base, angulo, elevacion, largo):
    dir_h = [math.cos(angulo), math.sin(angulo), 0]
    pasos = 22
    puntos = []
    for i in range(pasos + 1):
        t = i / pasos
        d = t * largo
        z = math.sin(elevacion) * d - 0.55 * (d * d) / largo
        h = math.cos(elevacion) * d
        puntos.append(sumar(base, [dir_h[0] * h, dir_h[1] * h, z]))

    lado = cruz(dir_h, [0, 0, 1])
    for i in range(3, pasos):
        t = i / pasos
        p = puntos[i]
        adelante = normalizar([puntos[i + 1][k] - puntos[i - 1][k] for k in range(3)])
        largo_f = 0.85 * math.sin(math.pi * min(1, (t - 0.1) / 0.9)) + 0.15
        for k in range(4):
            sub = (i + k / 4) / pasos
            if sub > 0.98:
                continue
            for s in [-1, 1]:
                caida = random.uniform(0.25, 0.55)
                d_folio = normalizar(sumar(sumar(escalar(lado, s), escalar(adelante, 0.55)), [0, 0, -caida]))
                ancho = 0.05
                base_f = sumar(p, escalar(adelante, k * 0.04))
                n0 = len(verts)
                segmentos = 3
                for g in range(segmentos + 1):
                    u = g / segmentos
                    curv = [0, 0, -0.12 * u * u * largo_f]
                    centro = sumar(sumar(base_f, escalar(d_folio, u * largo_f)), curv)
                    w = ancho * (1 - u * 0.85)
                    verts.append(sumar(centro, escalar(adelante, -w)))
                    verts.append(sumar(centro, escalar(adelante, w)))
                    uvs.append([0, u])
                    uvs.append([1, u])
                for g in range(segmentos):
                    a = n0 + g * 2
                    caras.append([a, a + 1, a + 3, a + 2])
                    mats.append(1)

    n0 = len(verts)
    for i in range(pasos + 1):
        t = i / pasos
        w = 0.035 * (1 - t) + 0.008
        verts.append(sumar(puntos[i], escalar(lado, -w)))
        verts.append(sumar(puntos[i], escalar(lado, w)))
        uvs.append([0.48, t])
        uvs.append([0.52, t])
    for i in range(pasos):
        a = n0 + i * 2
        caras.append([a, a + 1, a + 3, a + 2])
        mats.append(1)


def cocos(cima, cantidad):
    objetos = []
    for i in range(cantidad):
        a = i / cantidad * math.pi * 2 + random.uniform(-0.3, 0.3)
        pos = (cima[0] + math.cos(a) * 0.22, cima[1] + math.sin(a) * 0.22, cima[2] - 0.25 + random.uniform(-0.08, 0.05))
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.13, location=pos)
        o = bpy.context.active_object
        o.scale = (1, 1, 1.15)
        o.data.materials.append(material("Coco"))
        objetos.append(o)
    return objetos


def palmera(nombre, alto, curva, semilla, n_hojas, n_cocos):
    limpiar()
    random.seed(semilla)
    verts = []
    caras = []
    uvs = []
    mats = []
    giro = random.uniform(0, math.pi * 2)
    cima = tronco(verts, caras, uvs, mats, alto, curva, giro)
    for i in range(n_hojas):
        a = i / n_hojas * math.pi * 2 + random.uniform(-0.2, 0.2)
        elev = random.uniform(0.15, 0.75)
        largo = random.uniform(3.4, 4.6)
        hoja(verts, caras, uvs, mats, [cima[0], cima[1], cima[2] - 0.05], a, elev, largo)

    malla = bpy.data.meshes.new(nombre)
    malla.from_pydata(verts, [], caras)
    malla.update()
    capa = malla.uv_layers.new(name="UV")
    for poly in malla.polygons:
        for li in poly.loop_indices:
            vi = malla.loops[li].vertex_index
            capa.data[li].uv = uvs[vi]
    malla.materials.append(material("Tronco"))
    malla.materials.append(material("Hojas"))
    for i, poly in enumerate(malla.polygons):
        poly.material_index = mats[i]
        poly.use_smooth = True
    obj = bpy.data.objects.new(nombre, malla)
    bpy.context.scene.collection.objects.link(obj)

    extras = cocos(cima, n_cocos)
    bpy.ops.object.select_all(action="DESELECT")
    for o in extras:
        o.select_set(True)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.join()
    bpy.ops.object.shade_smooth()

    ruta = os.path.join(carpeta, nombre + ".fbx")
    bpy.ops.export_scene.fbx(filepath=ruta, use_selection=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE")
    print("EXPORTADA", ruta, len(verts), "vertices")


palmera("palmera_alta", 9.0, 1.6, 11, 13, 5)
palmera("palmera_curva", 7.5, 3.2, 23, 12, 4)
palmera("palmera_media", 6.0, 1.0, 37, 11, 3)
palmera("palmera_baja", 4.2, 0.8, 51, 10, 0)
print("LISTO")
