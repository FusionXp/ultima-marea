# Forma de Bigotes: se suman bolas y conos redondeados en un volumen y de ahi sale una sola malla.
import bpy
import numpy as np
import openvdb
from mathutils import Vector

VOX = 0.0016
# El gato mira hacia +Y. Solo se calcula el lado derecho y se refleja.
MIN = np.array([0.0, -0.56, -0.006])
MAX = np.array([0.105, 0.35, 0.44])

OJO = Vector((0.0205, 0.2835, 0.3205))
RADIO_OJO = 0.0112
MIRA_OJO = Vector((0.36, 0.92, 0.12)).normalized()

# La cabeza se modela aparte y luego se agranda y se baja un poco.
CENTRO = Vector((0, 0.243, 0.316))
MUEVE = Vector((0, -0.022, -0.016))
ESCALA = 1.09


def en_cabeza(p):
    return CENTRO + (Vector(p) - CENTRO) * ESCALA + MUEVE


# Huesos en reposo: nombre -> (cabeza, cola, padre)
COLA = [(0, -0.222, 0.236), (0, -0.265, 0.238), (0, -0.312, 0.228), (0, -0.360, 0.214), (0, -0.408, 0.202), (0, -0.456, 0.196), (0, -0.505, 0.198)]
HUESOS = {
    "raiz": ((0, 0, 0), (0, 0.08, 0), None),
    "pelvis": ((0, -0.13, 0.225), (0, -0.215, 0.225), "raiz"),
    "lomo": ((0, -0.13, 0.225), (0, -0.02, 0.228), "raiz"),
    "pecho": ((0, -0.02, 0.228), (0, 0.125, 0.232), "lomo"),
    "cuello": ((0, 0.125, 0.240), (0, 0.182, 0.274), "pecho"),
    "cabeza": ((0, 0.182, 0.274), (0, 0.262, 0.296), "cuello"),
}
for i in range(6):
    HUESOS["cola%d" % (i + 1)] = (COLA[i], COLA[i + 1], "cola%d" % i if i else "pelvis")
LADO = {
    "oreja": (tuple(en_cabeza((0.0265, 0.240, 0.344))), tuple(en_cabeza((0.0375, 0.236, 0.384))), "cabeza"),
    "hombro": ((0.030, 0.085, 0.262), (0.041, 0.122, 0.198), "pecho"),
    "brazo": ((0.041, 0.122, 0.198), (0.044, 0.082, 0.128), "hombro"),
    "antebrazo": ((0.044, 0.082, 0.128), (0.041, 0.100, 0.040), "brazo"),
    "mano": ((0.041, 0.100, 0.040), (0.041, 0.126, 0.010), "antebrazo"),
    "muslo": ((0.040, -0.165, 0.205), (0.050, -0.112, 0.128), "pelvis"),
    "pierna": ((0.050, -0.112, 0.128), (0.045, -0.212, 0.068), "muslo"),
    "metatarso": ((0.045, -0.212, 0.068), (0.045, -0.186, 0.014), "pierna"),
    "pie": ((0.045, -0.186, 0.014), (0.045, -0.150, 0.010), "metatarso"),
}


def espejo(p):
    return (-p[0], p[1], p[2])


for n, (a, b, padre) in LADO.items():
    for s in ("d", "i"):
        f = (lambda p: p) if s == "d" else espejo
        HUESOS[n + "_" + s] = (f(a), f(b), padre + "_" + s if padre in LADO else padre)


# ---------- volumen ----------

forma = np.ceil((MAX - MIN) / VOX).astype(int)
ejes = [(MIN[i] + np.arange(forma[i]) * VOX).astype(np.float32) for i in range(3)]
X, Y, Z = np.meshgrid(*ejes, indexing="ij")


def bola(c, r):
    r = np.array(r if hasattr(r, "__len__") else (r, r, r), dtype=np.float32)
    dx, dy, dz = (X - c[0]) / r[0], (Y - c[1]) / r[1], (Z - c[2]) / r[2]
    k0 = np.sqrt(dx * dx + dy * dy + dz * dz)
    k1 = np.sqrt((dx / r[0]) ** 2 + (dy / r[1]) ** 2 + (dz / r[2]) ** 2)
    return k0 * (k0 - 1) / np.maximum(k1, 1e-6)


def cono(a, b, ra, rb):
    a, b = np.array(a), np.array(b)
    e = b - a
    t = np.clip(((X - a[0]) * e[0] + (Y - a[1]) * e[1] + (Z - a[2]) * e[2]) / e.dot(e), 0, 1)
    d = np.sqrt((X - a[0] - e[0] * t) ** 2 + (Y - a[1] - e[1] * t) ** 2 + (Z - a[2] - e[2] * t) ** 2)
    return d - (ra + (rb - ra) * t)


def unir(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def quitar(a, b, k):
    return -unir(-a, b, k)


def cadena(puntos, radios, k=0.004):
    d = None
    for i in range(len(puntos) - 1):
        c = cono(puntos[i], puntos[i + 1], radios[i], radios[i + 1])
        d = c if d is None else np.minimum(d, c)
    return d


def crear_volumen():
    cuerpo = bola((0, 0.055, 0.205), (0.052, 0.105, 0.064))
    cuerpo = unir(cuerpo, bola((0, 0.128, 0.208), (0.044, 0.044, 0.055)), 0.03)
    cuerpo = unir(cuerpo, bola((0, -0.06, 0.208), (0.047, 0.10, 0.052)), 0.04)
    cuerpo = unir(cuerpo, bola((0, -0.170, 0.212), (0.048, 0.062, 0.050)), 0.035)
    cuello = cono((0, 0.115, 0.228), (0, 0.190, 0.282), 0.044, 0.036)
    cuerpo = unir(cuerpo, cuello, 0.03)
    # patas de adelante
    s = LADO
    adelante = cadena([(0.030, 0.095, 0.235), s["brazo"][0], s["antebrazo"][0], s["mano"][0]], [0.024, 0.026, 0.0185, 0.0125])
    adelante = unir(adelante, cono(s["mano"][0], (0.041, 0.112, 0.016), 0.0125, 0.0125), 0.006)
    adelante = unir(adelante, bola((0.041, 0.117, 0.0125), (0.0165, 0.023, 0.0125)), 0.007)
    for x, y in ((-0.0115, 0.131), (-0.004, 0.1375), (0.004, 0.1375), (0.0115, 0.131)):
        adelante = unir(adelante, bola((0.041 + x, y, 0.0085), (0.0056, 0.0085, 0.0082)), 0.003)
    # patas de atras
    atras = cadena([(0.030, -0.170, 0.205), (0.043, -0.140, 0.165), s["pierna"][0]], [0.043, 0.039, 0.025], 0.012)
    atras = unir(atras, cadena([s["pierna"][0], (0.048, -0.165, 0.097), s["metatarso"][0]], [0.025, 0.0175, 0.0105]), 0.012)
    atras = unir(atras, cono(s["metatarso"][0], (0.045, -0.188, 0.017), 0.0110, 0.0115), 0.006)
    atras = unir(atras, bola((0.045, -0.176, 0.0120), (0.0155, 0.025, 0.0120)), 0.007)
    for x, y in ((-0.011, -0.158), (-0.0038, -0.1515), (0.0038, -0.1515), (0.011, -0.158)):
        atras = unir(atras, bola((0.045 + x, y, 0.0082), (0.0054, 0.0085, 0.0078)), 0.003)
    cuerpo = unir(cuerpo, adelante, 0.022)
    cuerpo = unir(cuerpo, atras, 0.024)
    cuerpo = unir(cuerpo, cadena([(0, -0.200, 0.226)] + COLA[1:], [0.018, 0.0135, 0.0125, 0.012, 0.0115, 0.0105, 0.008], 0.01), 0.02)
    return unir(cuerpo, cabeza_en_su_lugar(), 0.018)


def cabeza_en_su_lugar():
    global X, Y, Z
    antes = X, Y, Z
    X = (X - CENTRO.x - MUEVE.x) / ESCALA + CENTRO.x
    Y = (Y - CENTRO.y - MUEVE.y) / ESCALA + CENTRO.y
    Z = (Z - CENTRO.z - MUEVE.z) / ESCALA + CENTRO.z
    c = crear_cabeza() * ESCALA
    X, Y, Z = antes
    return c


def crear_cabeza():
    c = bola((0, 0.243, 0.318), (0.0445, 0.046, 0.0405))
    c = unir(c, bola((0.020, 0.258, 0.304), (0.027, 0.028, 0.023)), 0.012)
    c = unir(c, cono((0, 0.272, 0.327), (0, 0.3035, 0.3095), 0.0175, 0.0072), 0.012)
    c = unir(c, bola((0.0078, 0.2965, 0.2995), (0.0118, 0.0125, 0.0092)), 0.006)
    c = unir(c, bola((0, 0.2905, 0.2895), (0.0105, 0.0115, 0.0075)), 0.004)
    c = unir(c, bola((0, 0.3085, 0.3085), (0.0062, 0.0042, 0.0042)), 0.003)
    # surco bajo la nariz
    c = quitar(c, cono((0, 0.3125, 0.3035), (0, 0.3095, 0.2955), 0.0012, 0.0012), 0.002)
    c = quitar(c, cono((0, 0.3090, 0.2948), (0.0125, 0.2990, 0.2925), 0.0011, 0.0010), 0.002)
    # parpados y hueco del ojo
    c = unir(c, bola(OJO - MIRA_OJO * 0.001, RADIO_OJO + 0.0026), 0.006)
    lado = MIRA_OJO.cross(Vector((0, 0, 1))).normalized()
    lado = (lado * 0.95 + Vector((0, 0, 0.30))).normalized()
    alto = lado.cross(MIRA_OJO).normalized()
    p = [X - OJO.x, Y - OJO.y, Z - OJO.z]
    u = p[0] * lado.x + p[1] * lado.y + p[2] * lado.z
    v = p[0] * alto.x + p[1] * alto.y + p[2] * alto.z
    w = p[0] * MIRA_OJO.x + p[1] * MIRA_OJO.y + p[2] * MIRA_OJO.z
    almendra = np.maximum(np.sqrt(u * u + (v + 0.0033) ** 2) - 0.0108, np.sqrt(u * u + (v - 0.0033) ** 2) - 0.0108)
    almendra = np.maximum(almendra, -w)
    c = quitar(c, almendra, 0.0014)
    c = quitar(c, bola(OJO, RADIO_OJO + 0.0003), 0.0006)
    # orejas: cono aplastado con un hueco adelante
    b, punta = np.array((0.0265, 0.240, 0.342)), np.array((0.0385, 0.236, 0.386))
    e = punta - b
    largo = np.linalg.norm(e)
    e = e / largo
    ancho = np.array((0.93, -0.30, -0.22))
    ancho -= e * ancho.dot(e)
    ancho /= np.linalg.norm(ancho)
    frente = np.cross(ancho, e)
    frente = frente if frente[1] > 0 else -frente
    q = [X - b[0], Y - b[1], Z - b[2]]
    h = q[0] * e[0] + q[1] * e[1] + q[2] * e[2]
    a = q[0] * ancho[0] + q[1] * ancho[1] + q[2] * ancho[2]
    f = q[0] * frente[0] + q[1] * frente[1] + q[2] * frente[2]
    k = np.clip(h / largo, -0.3, 1.0)
    mitad = np.where(k > 0, 0.0205 * (1 - np.maximum(k, 0)) ** 0.72 + 0.0024, 0.0229 + k * 0.03)
    fondo = f + a * a * 14.0
    grueso = 0.0030 - 0.0010 * k
    lamina = np.maximum(np.maximum(np.abs(a) - mitad, np.abs(fondo) - grueso), np.maximum(h - largo, -h - 0.016))
    return unir(c, lamina * 0.8, 0.006)


def crear_malla():
    mitad = crear_volumen().astype(np.float32)
    todo = np.concatenate([mitad[:0:-1], mitad], axis=0)
    todo = np.clip(todo, -3 * VOX, 3 * VOX)
    red = openvdb.FloatGrid(background=float(3 * VOX))
    red.copyFromArray(todo.astype(np.float32))
    red.transform = openvdb.createLinearTransform(voxelSize=VOX)
    puntos, caras = red.convertToQuads(isovalue=0.0)
    puntos = puntos + np.array([-(forma[0] - 1) * VOX, MIN[1], MIN[2]])
    malla = bpy.data.meshes.new("Gato")
    malla.from_pydata(puntos.tolist(), [], caras[:, ::-1].tolist())
    malla.update()
    o = bpy.data.objects.new("Gato", malla)
    bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    suave = o.modifiers.new("Suave", "SMOOTH")
    suave.factor, suave.iterations = 0.5, 2
    menos = o.modifiers.new("Menos", "DECIMATE")
    menos.ratio = 15000 / (len(malla.polygons) * 2)
    menos.use_symmetry = True
    menos.symmetry_axis = "X"
    for m in ("Suave", "Menos"):
        bpy.ops.object.modifier_apply(modifier=m)
    limpiar_sueltos(o)
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def limpiar_sueltos(o):
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.verts.ensure_lookup_table()
    vistos, grupos = set(), []
    for v in bm.verts:
        if v in vistos:
            continue
        pila, g = [v], []
        vistos.add(v)
        while pila:
            a = pila.pop()
            g.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b not in vistos:
                    vistos.add(b)
                    pila.append(b)
        grupos.append(g)
    grupos.sort(key=len)
    print("@@ grupos", [len(g) for g in grupos])
    bmesh.ops.delete(bm, geom=[v for g in grupos[:-1] for v in g], context="VERTS")
    # normales hacia afuera
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(o.data)
    bm.free()


def crear_ojos():
    ojos = []
    for s in (1, -1):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=RADIO_OJO * ESCALA)
        o = bpy.context.object
        o.name = "Ojo_" + ("d" if s > 0 else "i")
        mira = Vector((MIRA_OJO.x * s, MIRA_OJO.y, MIRA_OJO.z))
        # El eje +Z de la esfera queda hacia donde mira el ojo
        giro = mira.to_track_quat("Z", "Y").to_matrix().to_4x4()
        c = en_cabeza(OJO)
        giro.translation = Vector((c.x * s, c.y, c.z))
        o.data.transform(giro)
        for p in o.data.polygons:
            p.use_smooth = True
        ojos.append(o)
    return ojos


# Hilos blancos y curvos a los lados del hocico y sobre los ojos.
def crear_bigotes():
    puntos, caras = [], []
    for s in (1, -1):
        for fila in range(3):
            for i in range(4):
                a = Vector((0.0165 + i * 0.0010, 0.3015 - i * 0.0035, 0.3035 - fila * 0.0036))
                largo = 0.068 - i * 0.006 - abs(fila - 1) * 0.008
                d = Vector((0.93, 0.30 - i * 0.22, 0.16 - fila * 0.17)).normalized()
                hebra(puntos, caras, a, d, largo, s, 0.00042)
        for i in range(3):
            hebra(puntos, caras, Vector((0.019 + i * 0.003, 0.286, 0.336)), Vector((0.45 + i * 0.2, 0.35, 0.8)).normalized(), 0.030, s, 0.0003)
    malla = bpy.data.meshes.new("Hebras")
    malla.from_pydata(puntos, [], caras)
    o = bpy.data.objects.new("Hebras", malla)
    bpy.context.scene.collection.objects.link(o)
    return o


def hebra(puntos, caras, a, d, largo, s, r):
    base = len(puntos)
    partes = 6
    l1 = d.orthogonal().normalized()
    l2 = d.cross(l1)
    for i in range(partes + 1):
        k = i / partes
        c = a + d * largo * k + Vector((0, -0.18, -0.20)) * largo * k * k
        rr = r * (1 - k * 0.8)
        for l in (l1, l2 * 0.87 - l1 * 0.5, -l2 * 0.87 - l1 * 0.5):
            p = en_cabeza(c + l * rr)
            puntos.append((p.x * s, p.y, p.z))
        if i:
            for j in range(3):
                q = [base + (i - 1) * 3 + j, base + (i - 1) * 3 + (j + 1) % 3, base + i * 3 + (j + 1) % 3, base + i * 3 + j]
                caras.append(q if s > 0 else q[::-1])
