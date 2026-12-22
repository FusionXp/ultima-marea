# Brazos de primera persona. Los dedos se posan aqui, no en el juego.
# La camara esta en el origen y mira hacia +Y. X es derecha y Z es arriba.
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "../..")).replace("\\", "/") + "/"
# Copia del proyecto de Unity, al lado de este.
ORIGINAL = RAIZ + "../UltimaMarea/"

import bpy, bmesh, math, sys, json
from mathutils import Vector, Matrix, Quaternion

ORIGEN = ORIGINAL + "Assets/Resources/Personaje/Nico/Nico.fbx"
PROYECTO = RAIZ
OJOS = Vector((0, 0.06, 1.66))
FPS = 60
DEDOS = ["index", "middle", "ring", "pinky"]
MANGO = {"r": 0.0165, "l": 0.017}


def V(*a):
    return Vector(a)


def cargar():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=ORIGEN)
    rig = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]
    malla = bpy.data.objects["Human"]
    for o in list(bpy.data.objects):
        if o not in (rig, malla):
            bpy.data.objects.remove(o)
    malla.parent = None
    for m in list(malla.modifiers):
        malla.modifiers.remove(m)
    giro = Matrix.Translation(-OJOS) @ Matrix.Rotation(math.pi, 4, "Z")
    for o in (rig, malla):
        o.matrix_world = giro @ o.matrix_world
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    rig.name = "Esqueleto"
    malla.name = "Brazos"
    malla.data.name = "Brazos"
    return rig, malla


def es_brazo(n):
    return any(n.startswith(k) for k in ("upperarm", "lowerarm", "hand", "thumb", "index", "middle", "ring", "pinky"))


def recortar(malla):
    nombres = {g.index: g.name for g in malla.vertex_groups}
    bm = bmesh.new()
    bm.from_mesh(malla.data)
    capa = bm.verts.layers.deform.active
    fuera = [v for v in bm.verts if sum(p for g, p in v[capa].items() if es_brazo(nombres[g])) < 0.6]
    bmesh.ops.delete(bm, geom=fuera, context="VERTS")
    bm.to_mesh(malla.data)
    bm.free()
    for g in list(malla.vertex_groups):
        if not es_brazo(g.name):
            malla.vertex_groups.remove(g)


def datos_mano(rig, lado):
    b = rig.data.bones
    d = {}
    d["hombro"] = b["upperarm_" + lado].head_local.copy()
    d["codo"] = b["lowerarm_" + lado].head_local.copy()
    d["muneca"] = b["hand_" + lado].head_local.copy()
    nud = b["middle_01_" + lado].head_local
    d["largo"] = (nud - d["muneca"]).length
    d["D"] = (nud - d["muneca"]).normalized()
    h = b["index_01_" + lado].head_local - b["pinky_01_" + lado].head_local
    d["H"] = (h - d["D"] * h.dot(d["D"])).normalized()
    n = d["D"].cross(d["H"]).normalized()
    punta = b["middle_03_" + lado].tail_local - nud
    if punta.dot(n) < 0:
        n = -n
    d["N"] = n
    inclinado = math.radians(17)
    d["T"] = (d["H"] * math.cos(inclinado) + d["D"] * math.sin(inclinado)).normalized()
    d["G"] = d["muneca"] + d["D"] * d["largo"] * 0.74 + n * 0.030
    return d


def armar_huesos(rig, manos):
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    eb = rig.data.edit_bones
    base = eb.new("base")
    base.head = (0, -0.1, -0.3)
    base.tail = (0, 0.0, -0.3)
    for lado in ("r", "l"):
        h = eb["upperarm_" + lado]
        h.use_connect = False
        h.parent = base
        ante = eb["lowerarm_" + lado]
        g = eb.new("giro_" + lado)
        g.head, g.tail, g.roll = ante.head, ante.tail, ante.roll
        g.parent = ante
        t = eb.new("herramienta_" + lado)
        m = manos[lado]
        t.head = m["G"]
        t.tail = m["G"] + m["T"] * 0.1
        t.align_roll(m["D"])
        t.parent = eb["hand_" + lado]
    for h in list(eb):
        if not (es_brazo(h.name) or h.name in ("base", "giro_r", "giro_l", "herramienta_r", "herramienta_l")):
            eb.remove(h)
    bpy.ops.object.mode_set(mode="OBJECT")


def repartir_giro(rig, malla):
    for lado in ("r", "l"):
        ante = malla.vertex_groups["lowerarm_" + lado]
        giro = malla.vertex_groups.new(name="giro_" + lado)
        b = rig.data.bones["lowerarm_" + lado]
        eje = b.tail_local - b.head_local
        for v in malla.data.vertices:
            for g in v.groups:
                if g.group == ante.index and g.weight > 0:
                    k = (v.co - b.head_local).dot(eje) / eje.length_squared
                    k = min(max((k - 0.15) / 0.8, 0), 1)
                    p = g.weight
                    ante.add([v.index], p * (1 - k), "REPLACE")
                    giro.add([v.index], p * k, "REPLACE")
                    break


def marco(y, x):
    y = y.normalized()
    x = (x - y * x.dot(y)).normalized()
    z = x.cross(y)
    return Matrix((x, y, z)).transposed()


class Brazo:
    def __init__(self, rig, lado, d):
        self.lado, self.d = lado, d
        self.huesos = {b.name: b for b in rig.data.bones}
        self.l1 = (d["codo"] - d["hombro"]).length
        self.l2 = (d["muneca"] - d["codo"]).length
        self.u0 = (d["codo"] - d["hombro"]).normalized()
        self.a0 = (d["muneca"] - d["codo"]).normalized()
        self.n0 = self.u0.cross(self.a0).normalized()

    def nom(self, n):
        return n + "_" + self.lado

    def reposo(self, n):
        return self.huesos[n].matrix_local

    def resolver(self, W, D, H, dedos):
        d, s = self.d, 1 if self.lado == "r" else -1
        S = d["hombro"]
        largo = min((W - S).length, (self.l1 + self.l2) * 0.985)
        dir_ = (W - S).normalized()
        W = S + dir_ * largo
        k = (self.l1 ** 2 + largo ** 2 - self.l2 ** 2) / (2 * largo)
        alto = math.sqrt(max(self.l1 ** 2 - k ** 2, 0))
        polo = V(0.55 * s, -0.25, -0.8)
        polo = (polo - dir_ * polo.dot(dir_)).normalized()
        codo = S + dir_ * k + polo * alto
        u, a = (codo - S).normalized(), (W - codo).normalized()
        n = u.cross(a).normalized()
        Qu = marco(u, n) @ marco(self.u0, self.n0).inverted()
        Qa = marco(a, n) @ marco(self.a0, self.n0).inverted()
        Qh = marco(D, H) @ marco(d["D"], d["H"]).inverted()
        rel = (Qa.inverted() @ Qh).to_quaternion()
        pr = Vector((rel.x, rel.y, rel.z)).dot(self.a0)
        tw = Quaternion((rel.w, *(self.a0 * pr)))
        tw.normalize()
        self.torsion = math.degrees(2 * math.atan2(pr, rel.w))
        P = {}
        self.poner(P, "upperarm", Qu, S)
        self.poner(P, "lowerarm", Qa, codo)
        self.poner(P, "giro", Qa @ tw.to_matrix(), codo)
        self.poner(P, "hand", Qh, W)
        salida = {}
        padre = {"upperarm": "base", "lowerarm": self.nom("upperarm"), "giro": self.nom("lowerarm"), "hand": self.nom("lowerarm")}
        for h, m in P.items():
            p = padre[h]
            pr_ = self.reposo(p)
            pm = pr_ if p == "base" else P[h_sin(p)]
            rel_ = pr_.inverted() @ self.reposo(self.nom(h))
            salida[self.nom(h)] = (rel_.inverted() @ pm.inverted() @ m)
        for h, q in dedos.items():
            salida[h] = q.to_matrix().to_4x4()
        return salida

    def poner(self, P, h, Q, pos):
        m = (Q @ self.reposo(self.nom(h)).to_3x3()).to_4x4()
        m.translation = pos
        P[h] = m

    # ---- dedos, en la pose de reposo de la mano ----
    def dedo_abierto(self, angulos, pulgar):
        pose = {}
        for i, dedo in enumerate(DEDOS):
            for j in range(3):
                self.girar_local(pose, "%s_0%d" % (dedo, j + 1), self.d["N"], angulos[i][j])
        self.pulgar_libre(pose, pulgar)
        return pose

    def pulgar_libre(self, pose, ang):
        self.girar_local(pose, "thumb_01", self.d["N"], ang[0])
        self.girar_local(pose, "thumb_02", self.d["D"] * -0.3 - self.d["H"] * 1.0, ang[1])
        self.girar_local(pose, "thumb_03", self.d["D"] * -0.3 - self.d["H"] * 1.0, ang[2])

    def girar_local(self, pose, hueso, hacia, grados):
        b = self.huesos[self.nom(hueso)]
        f = (b.tail_local - b.head_local).normalized()
        eje = f.cross(hacia).normalized()
        local = b.matrix_local.to_3x3().inverted() @ eje
        pose[self.nom(hueso)] = Quaternion(local, math.radians(grados))

    def cerrar(self, radio):
        d, pose = self.d, {}
        for dedo in DEDOS:
            gordo = 0.0085 if dedo != "pinky" else 0.0072
            self.enrollar(pose, [dedo + "_01", dedo + "_02", dedo + "_03"], radio + gordo, None, [88, 100, 50])
        self.pulgar_mango(pose, radio)
        return pose

    def enrollar(self, pose, cadena, dist, eje_fijo, maximos):
        d = self.d
        M = Matrix.Identity(4)
        for nombre, maximo in zip(cadena, maximos):
            b = self.huesos[self.nom(nombre)]
            cab, col = M @ b.head_local, M @ b.tail_local
            f = (col - cab).normalized()
            if eje_fijo:
                eje = eje_fijo
            else:
                eje = f.cross(M.to_3x3() @ d["N"]).normalized()
                eje = (eje - f * eje.dot(f)).normalized()
            ang = 0
            while ang < maximo:
                R = Matrix.Translation(cab) @ Matrix.Rotation(math.radians(ang + 1), 4, eje) @ Matrix.Translation(-cab)
                if self.distancia(cab, R @ col) < dist:
                    break
                ang += 1
            R = Matrix.Translation(cab) @ Matrix.Rotation(math.radians(ang), 4, eje) @ Matrix.Translation(-cab)
            antes = (M @ b.matrix_local).to_3x3()
            local = antes.inverted() @ eje
            pose[self.nom(nombre)] = Quaternion(local.normalized(), math.radians(ang)) if nombre not in self.previo else self.previo[nombre] @ Quaternion(local.normalized(), math.radians(ang))
            M = R @ M

    previo = {}

    def distancia(self, a, b):
        g, t = self.d["G"], self.d["T"]
        mejor = 9
        for i in range(3, 11):
            p = a.lerp(b, i / 10)
            r = p - g
            mejor = min(mejor, (r - t * r.dot(t)).length)
        return mejor

    def pulgar_mango(self, pose, radio):
        d = self.d
        g, t = d["G"], d["T"]
        M = Matrix.Identity(4)
        # objetivo de cada punta: por delante del mango, sobre el indice
        obj = {"thumb_01": g + t * 0.034 - d["D"] * 0.030 + d["N"] * 0.000,
               "thumb_02": g + t * 0.034 - d["D"] * 0.012 + d["N"] * (radio + 0.0125),
               "thumb_03": g + t * 0.022 + d["D"] * 0.014 + d["N"] * (radio + 0.0125)}
        for nombre in ("thumb_01", "thumb_02", "thumb_03"):
            b = self.huesos[self.nom(nombre)]
            cab, col = M @ b.head_local, M @ b.tail_local
            f, o = (col - cab).normalized(), (obj[nombre] - cab).normalized()
            q = f.rotation_difference(o)
            eje, ang = q.to_axis_angle()
            ang = min(ang, math.radians(62))
            R = Matrix.Translation(cab) @ Matrix.Rotation(ang, 4, eje) @ Matrix.Translation(-cab)
            local = (M @ b.matrix_local).to_3x3().inverted() @ eje
            pose[self.nom(nombre)] = Quaternion(local.normalized(), ang)
            M = R @ M


def h_sin(n):
    return n[:-2]


def mezclar(a, b, k):
    return {h: a[h].slerp(b[h], k) for h in a}


def suave(k):
    return k * k * (3 - 2 * k)


# ---------- poses: muneca, direccion de los nudillos y direccion del mango ----------
def espejo(p):
    return {"W": V(-p["W"].x, p["W"].y, p["W"].z), "D": V(-p["D"].x, p["D"].y, p["D"].z),
            "H": V(-p["H"].x, p["H"].y, p["H"].z), "dedos": p["dedos"]}


def pose(W, D, H, dedos):
    return {"W": V(*W), "D": V(*D).normalized(), "H": V(*H).normalized(), "dedos": dedos}


VACIA = pose((0.25, 0.20, -0.44), (-0.10, 0.80, -0.55), (-0.55, 0.35, 0.60), "suelta")
VACIA_CORRE = pose((0.22, 0.24, -0.33), (-0.20, 0.90, 0.25), (-0.25, -0.15, 0.95), "puno")
HACHA = pose((0.215, 0.33, -0.235), (-0.28, 0.93, 0.02), (-0.14, 0.16, 0.97), "mango")
HACHA_CORRE = pose((0.23, 0.23, -0.27), (-0.50, 0.80, 0.25), (-0.45, -0.10, 0.88), "mango")
ANTORCHA = pose((0.225, 0.30, -0.235), (-0.25, 0.95, 0.05), (0.02, 0.10, 0.99), "mango")
ANTORCHA_CORRE = pose((0.23, 0.28, -0.25), (-0.32, 0.90, 0.2), (-0.10, -0.08, 0.98), "mango")
ABAJO = pose((0.27, 0.10, -0.62), (-0.10, 0.75, -0.65), (-0.20, 0.55, 0.60), "suelta")
ABAJO_MANGO = dict(ABAJO, dedos="mango")

ARRIBA = pose((0.275, 0.13, -0.03), (-0.05, 0.62, 0.78), (0.18, -0.72, 0.62), "mango")
CONTACTO = pose((0.105, 0.40, -0.205), (-0.22, 0.82, -0.52), (-0.36, 0.50, 0.78), "mango")
REBOTE = pose((0.135, 0.36, -0.20), (-0.22, 0.90, -0.30), (-0.32, 0.30, 0.88), "mango")

ALCANZA = pose((0.085, 0.45, -0.185), (-0.20, 0.95, -0.22), (-0.60, 0.05, 0.62), "abierta")
AGARRA = pose((0.075, 0.45, -0.20), (-0.20, 0.92, -0.30), (-0.60, 0.05, 0.62), "puno")
TRAE = pose((0.20, 0.24, -0.38), (-0.25, 0.85, -0.30), (-0.50, 0.30, 0.70), "puno")

# Con la palma hacia arriba, para el coco y el agua.
COPA_BUSCA = pose((0.10, 0.44, -0.30), (-0.25, 0.93, -0.25), (0.80, 0.30, 0.40), "abierta")
COPA = pose((0.12, 0.33, -0.25), (-0.45, 0.87, 0.05), (0.88, 0.44, 0.05), "copa")
COPA_BOCA = pose((0.12, 0.215, -0.185), (-0.62, 0.62, 0.45), (0.74, 0.62, 0.15), "copa")
COPA_MUERDE = pose((0.115, 0.185, -0.165), (-0.60, 0.55, 0.58), (0.74, 0.62, 0.15), "copa")
CUENCO = pose((0.08, 0.40, -0.40), (-0.35, 0.93, -0.10), (0.92, 0.35, 0.05), "cuenco")
CUENCO_BOCA = pose((0.11, 0.20, -0.17), (-0.62, 0.62, 0.42), (0.74, 0.62, 0.10), "cuenco")
# Con la palma hacia abajo, para el gato.
CARICIA_A = pose((0.09, 0.50, -0.22), (-0.42, 0.86, 0.28), (-0.88, -0.44, 0.10), "caricia")
CARICIA_B = pose((0.13, 0.38, -0.25), (-0.42, 0.87, 0.18), (-0.88, -0.44, 0.10), "caricia")
CARICIA_SUBE = pose((0.11, 0.43, -0.18), (-0.42, 0.84, 0.34), (-0.88, -0.44, 0.10), "caricia")

CLAVES = {
    "golpe": [(0.0, HACHA), (0.24, ARRIBA), (0.36, CONTACTO), (0.43, CONTACTO), (0.55, REBOTE), (0.85, HACHA)],
    "sacar": [(0.0, ABAJO_MANGO), (0.45, HACHA)],
    "guardar": [(0.0, HACHA), (0.32, ABAJO_MANGO)],
    "sacar_antorcha": [(0.0, ABAJO_MANGO), (0.45, ANTORCHA)],
    "guardar_antorcha": [(0.0, ANTORCHA), (0.32, ABAJO_MANGO)],
    "recoger": [(0.0, VACIA), (0.24, ALCANZA), (0.34, AGARRA), (0.52, TRAE), (0.75, VACIA)],
    "comer": [(0.0, VACIA), (0.24, COPA_BUSCA), (0.36, COPA), (0.55, COPA), (0.95, COPA_BOCA), (1.12, COPA_MUERDE), (1.35, COPA_BOCA),
              (1.52, COPA_MUERDE), (1.75, COPA_BOCA), (2.15, ABAJO), (2.5, VACIA)],
    "beber": [(0.0, VACIA), (0.40, CUENCO), (0.62, CUENCO), (1.05, CUENCO_BOCA), (1.5, CUENCO_BOCA), (2.0, VACIA)],
    "acariciar": [(0.0, VACIA), (0.45, CARICIA_A), (0.95, CARICIA_B), (1.2, CARICIA_SUBE), (1.45, CARICIA_A), (1.95, CARICIA_B),
                  (2.2, CARICIA_SUBE), (2.45, CARICIA_A), (2.95, CARICIA_B), (3.4, VACIA)],
}
RAPIDAS = {("golpe", 1): "acelera"}
CICLOS = {
    "vacia_quieto": (VACIA, 4.0, 0.004, 0.0), "vacia_caminar": (VACIA, 1.02, 0.018, 0.035), "vacia_correr": (VACIA_CORRE, 0.80, 0.030, 0.085),
    "hacha_quieto": (HACHA, 4.0, 0.004, 0.0), "hacha_caminar": (HACHA, 1.02, 0.012, 0.014), "hacha_correr": (HACHA_CORRE, 0.80, 0.022, 0.040),
    "antorcha_quieto": (ANTORCHA, 4.0, 0.004, 0.0), "antorcha_caminar": (ANTORCHA, 1.02, 0.011, 0.012), "antorcha_correr": (ANTORCHA_CORRE, 0.80, 0.020, 0.035),
}


def en_tiempo(claves, t, nombre):
    for i in range(len(claves) - 1):
        t0, a = claves[i]
        t1, b = claves[i + 1]
        if t <= t1:
            k = min(max((t - t0) / (t1 - t0), 0), 1)
            k = k ** 2.2 if RAPIDAS.get((nombre, i)) else suave(k)
            return a, b, k
    return claves[-1][1], claves[-1][1], 0


def calcular(brazo, dedos, a, b, k):
    if brazo.lado == "l":
        a, b = espejo(a), espejo(b)
    W = a["W"].lerp(b["W"], k)
    qa = marco(a["D"], a["H"]).to_quaternion()
    qb = marco(b["D"], b["H"]).to_quaternion()
    m = qa.slerp(qb, k).to_matrix()
    return W, m.col[1].copy(), m.col[0].copy(), mezclar(dedos[a["dedos"]], dedos[b["dedos"]], k)


def ciclo(brazo, dedos, datos, fase):
    p, _, alto, largo = datos
    W, D, H, ds = calcular(brazo, dedos, p, p, 0)
    s = 1 if brazo.lado == "r" else -1
    f = fase * 2 * math.pi
    if largo == 0:
        W = W + V(0, 0, math.sin(f) * alto)
        return W, D, H, ds
    paso = math.sin(f) * s
    W = W + V(math.cos(f) * 0.010, paso * largo, -abs(math.cos(f)) * alto + abs(paso) * alto * 0.4)
    cab = Matrix.Rotation(paso * largo * 1.6, 3, "X")
    return W, cab @ D, cab @ H, ds


def grabar(rig, brazo, dedos, nombre, dur, funcion, bucle):
    ac = bpy.data.actions.new(("der_" if brazo.lado == "r" else "izq_") + nombre)
    rig.animation_data_create()
    rig.animation_data.action = ac
    n = max(int(round(dur * FPS)), 1)
    peor = 0
    for i in range(n + 1):
        W, D, H, ds = funcion(i / n)
        for h, m in brazo.resolver(W, D, H, ds).items():
            pb = rig.pose.bones[h]
            pb.rotation_mode = "QUATERNION"
            q = m.to_quaternion()
            if i > 0 and pb.rotation_quaternion.dot(q) < 0:
                q = -q
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=i)
        peor = max(peor, abs(brazo.torsion))
    ac.use_fake_user = True
    pista = rig.animation_data.nla_tracks.new()
    pista.name = ac.name
    pista.strips.new(ac.name, 0, ac)
    pista.mute = True
    rig.animation_data.action = None
    print("   %-24s %.2f s  torsion %3.0f" % (ac.name, dur, peor))


def reiniciar(rig):
    for pb in rig.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)


def main():
    rig, malla = cargar()
    recortar(malla)
    manos = {l: datos_mano(rig, l) for l in ("r", "l")}
    armar_huesos(rig, manos)
    repartir_giro(rig, malla)
    malla.parent = rig
    malla.modifiers.new("Esqueleto", "ARMATURE").object = rig
    for p in malla.data.polygons:
        p.material_index = 0
        p.use_smooth = True
    piel = malla.data.materials[0]
    malla.data.materials.clear()
    piel.name = "piel"
    malla.data.materials.append(piel)

    brazos = {l: Brazo(rig, l, manos[l]) for l in ("r", "l")}
    dedos = {}
    for l, b in brazos.items():
        dedos[l] = {
            "suelta": b.dedo_abierto([(18, 22, 12), (24, 28, 14), (28, 32, 16), (32, 34, 18)], (6, 4, 8)),
            "abierta": b.dedo_abierto([(4, 10, 6), (6, 12, 6), (8, 14, 8), (8, 16, 10)], (-4, -6, 0)),
            "puno": b.dedo_abierto([(66, 88, 50), (70, 92, 52), (72, 92, 52), (74, 90, 50)], (28, 30, 34)),
            "mango": b.cerrar(MANGO[l]),
            "copa": b.dedo_abierto([(16, 16, 8), (17, 17, 9), (18, 18, 10), (20, 20, 12)], (-10, 4, 8)),
            "cuenco": b.dedo_abierto([(24, 22, 14), (26, 24, 14), (28, 26, 16), (32, 28, 18)], (14, 10, 10)),
            "caricia": b.dedo_abierto([(8, 12, 8), (10, 14, 8), (12, 16, 10), (14, 18, 12)], (2, 4, 6)),
        }
    for l, b in brazos.items():
        for nombre, datos in CICLOS.items():
            grabar(rig, b, dedos[l], nombre, datos[1], lambda f: ciclo(b, dedos[l], datos, f), True)
        for nombre, claves in CLAVES.items():
            if (l == "l" and nombre in ("golpe", "sacar", "guardar")) or (l == "r" and "antorcha" in nombre):
                continue
            dur = claves[-1][0]
            grabar(rig, b, dedos[l], nombre, dur, lambda f: calcular(b, dedos[l], *en_tiempo(claves, f * dur, nombre)), False)
    reiniciar(rig)
    malla.data.calc_loop_triangles()
    print("   triangulos", len(malla.data.loop_triangles), "huesos", len(rig.data.bones))
    bpy.context.scene.render.fps = FPS
    bpy.ops.wm.save_as_mainfile(filepath=PROYECTO + "herramientas/blender/brazos.blend")
    bpy.ops.export_scene.gltf(filepath=PROYECTO + "modelos/brazos/brazos.glb", export_format="GLB", export_image_format="NONE",
                              export_animations=True, export_animation_mode="NLA_TRACKS", export_force_sampling=True,
                              export_optimize_animation_size=False, export_tangents=False, export_def_bones=False)


main()
