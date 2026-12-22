# Bigotes completo: malla, huesos, pesos y animaciones.   blender -b --factory-startup -P gato.py [-- rapido]
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "../..")).replace("\\", "/") + "/"

import bpy
import math
import sys
import os
from mathutils import Matrix, Vector

sys.path.insert(0, RAIZ + "herramientas/blender")
import gato_malla as forma

AQUI = RAIZ + "herramientas/blender/"
SALIDA = RAIZ + "modelos/gato/"
FPS = 60
H = forma.HUESOS
LADOS = {"d": 1, "i": -1}


def rx(g):
    return Matrix.Rotation(math.radians(g), 3, "X")


def ry(g):
    return Matrix.Rotation(math.radians(g), 3, "Y")


def rz(g):
    return Matrix.Rotation(math.radians(g), 3, "Z")


def P(n, cual=0):
    return Vector(H[n][cual])


def onda(f, desfase=0.0):
    return math.sin(math.tau * (f + desfase))


def suave(k):
    k = min(max(k, 0), 1)
    return k * k * (3 - 2 * k)


# ---------- esqueleto ----------

def armar():
    datos = bpy.data.armatures.new("Esqueleto")
    rig = bpy.data.objects.new("Esqueleto", datos)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for n, (a, b, padre) in H.items():
        e = datos.edit_bones.new(n)
        e.head, e.tail = a, b
        e.align_roll(Vector((1, 0, 0)))
        if padre:
            e.parent = datos.edit_bones[padre]
    bpy.ops.object.mode_set(mode="OBJECT")
    datos.bones["raiz"].use_deform = False
    return rig


def pegar(rig, malla, extras):
    bpy.ops.object.select_all(action="DESELECT")
    malla.select_set(True)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    bpy.context.view_layer.objects.active = malla
    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    sin_peso = sum(1 for v in malla.data.vertices if sum(g.weight for g in v.groups) < 0.5)
    print("@@ puntos sin peso", sin_peso)
    for o in extras:
        g = o.vertex_groups.new(name="cabeza")
        g.add(range(len(o.data.vertices)), 1.0, "REPLACE")
        o.parent = rig
        o.modifiers.new("Armature", "ARMATURE").object = rig


# ---------- pose ----------

class Pose:
    def __init__(self):
        self.sube = 0.0        # cuerpo arriba o abajo
        self.avanza = 0.0
        self.cuerpo = (0, 0, 0)    # cabeceo, balanceo y giro del cuerpo entero
        self.pelvis = 0.0
        self.lomo = (0, 0)     # cabeceo y giro
        self.pecho = (0, 0)
        self.cuello = (0, 0)   # respecto al mundo
        self.cabeza = (0, 0, 0)
        self.cola = [(0, 0)] * 6   # cabeceo y giro de cada tramo
        self.cola_suelo = 0.0  # 1: los giros de la cola son respecto al mundo, para acostarla en el suelo
        self.orejas = 0.0
        self.oreja_i = 0.0
        self.pata = {}         # "ad", "ai", "td", "ti" -> (dx, y, z, punta, talon)
        self.hombro = {"d": 0.0, "i": 0.0}


def marco(eje, lado):
    y = eje.normalized()
    x = (lado - y * lado.dot(y)).normalized()
    return Matrix((x, y, x.cross(y))).transposed()


def dos_huesos(a, c, l1, l2, dobla):
    d = c - a
    largo = d.length
    falta = max(0.0, largo - (l1 + l2) * 0.999)
    corto = max(0.0, abs(l1 - l2) * 1.001 - largo)
    largo = min(max(largo, abs(l1 - l2) * 1.001), (l1 + l2) * 0.999)
    u = d.normalized()
    k = (l1 * l1 - l2 * l2 + largo * largo) / (2 * largo)
    h = math.sqrt(max(0.0, l1 * l1 - k * k))
    v = (dobla - u * dobla.dot(u)).normalized()
    return a + u * k + v * h, a + u * largo, falta + corto


class Titere:
    def __init__(self, rig):
        self.rig = rig
        self.rest = {b.name: b.matrix_local.copy() for b in rig.data.bones}
        self.peor = 0.0
        self.donde = ""

    def poner(self, n, lugar, giro):
        m = giro.to_4x4() @ self.rest[n].to_3x3().to_4x4()
        m.translation = lugar
        self.m[n] = m

    def giro_de(self, n):
        return self.m[n].to_3x3() @ self.rest[n].to_3x3().inverted()

    def lleva(self, n, p):
        return self.m[n].translation + self.giro_de(n) @ (Vector(p) - P(n))

    def apuntar(self, n, desde, hasta, lado):
        eje = P(n, 1) - P(n)
        g = marco(hasta - desde, lado) @ marco(eje, Vector((1, 0, 0))).transposed()
        self.poner(n, desde, g)

    def calcular(self, p, nombre=""):
        self.m = {"raiz": self.rest["raiz"].copy()}
        cuerpo = rz(p.cuerpo[2]) @ ry(p.cuerpo[1]) @ rx(p.cuerpo[0])
        o = P("lomo") + Vector((0, p.avanza, p.sube))
        self.poner("pelvis", o, cuerpo @ rx(p.pelvis))
        lomo = cuerpo @ rz(p.lomo[1]) @ rx(p.lomo[0])
        self.poner("lomo", o, lomo)
        pecho = lomo @ rz(p.pecho[1]) @ rx(p.pecho[0])
        self.poner("pecho", self.lleva("lomo", H["pecho"][0]), pecho)
        self.poner("cuello", self.lleva("pecho", H["cuello"][0]), rz(p.cuello[1]) @ rx(p.cuello[0]))
        self.poner("cabeza", self.lleva("cuello", H["cabeza"][0]), rz(p.cabeza[1]) @ rx(p.cabeza[0]) @ ry(p.cabeza[2]))
        giro = self.giro_de("pelvis")
        padre = "pelvis"
        suma = 0.0
        for i in range(6):
            n = "cola%d" % (i + 1)
            giro = giro @ rz(p.cola[i][1]) @ rx(-p.cola[i][0])
            if p.cola_suelo:
                suma += p.cola[i][1]
                giro = rz(suma) @ rx(-p.cola[i][0])
            self.poner(n, self.lleva(padre, H[n][0]), giro)
            padre = n
        for s, signo in LADOS.items():
            n = "oreja_" + s
            cae = p.orejas + (p.oreja_i if s == "i" else 0.0)
            self.poner(n, self.lleva("cabeza", H[n][0]), self.giro_de("cabeza") @ rz(-signo * cae * 0.8) @ rx(cae))
            self.adelante(p, s, signo, nombre)
            self.atras(p, s, signo, nombre)
        return self.m

    def adelante(self, p, s, signo, nombre):
        dx, y, z, punta, _ = p.pata["a" + s]
        n = "hombro_" + s
        self.poner(n, self.lleva("pecho", H[n][0]), self.giro_de("pecho") @ rx(p.hombro[s]))
        a = self.lleva(n, H["brazo_" + s][0])
        toca = Vector((H["mano_" + s][1][0] + dx * signo, y, z + 0.010))
        giro = rx(-punta)
        muneca = toca + giro @ (P("mano_" + s) - P("mano_" + s, 1))
        l1 = (P("brazo_" + s, 1) - P("brazo_" + s)).length
        l2 = (P("antebrazo_" + s, 1) - P("antebrazo_" + s)).length
        lado = self.giro_de("pecho") @ Vector((1, 0, 0))
        codo, fin, falta = dos_huesos(a, muneca, l1, l2, self.giro_de("pecho") @ Vector((0.12 * signo, -1, -0.1)))
        self.apuntar("brazo_" + s, a, codo, lado)
        self.apuntar("antebrazo_" + s, codo, fin, lado)
        self.poner("mano_" + s, fin, giro)
        self.anotar(falta, nombre + " a" + s)

    def atras(self, p, s, signo, nombre):
        dx, y, z, punta, talon = p.pata["t" + s]
        a = self.lleva("pelvis", H["muslo_" + s][0])
        toca = Vector((H["pie_" + s][1][0] + dx * signo, y, z + 0.010))
        bola = toca + rx(-punta) @ (P("pie_" + s) - P("pie_" + s, 1))
        corva = bola + rx(-talon) @ (P("metatarso_" + s) - P("metatarso_" + s, 1))
        l1 = (P("muslo_" + s, 1) - P("muslo_" + s)).length
        l2 = (P("pierna_" + s, 1) - P("pierna_" + s)).length
        lado = self.giro_de("pelvis") @ Vector((1, 0, 0))
        rodilla, fin, falta = dos_huesos(a, corva, l1, l2, self.giro_de("pelvis") @ Vector((0.25 * signo, 1, -0.45)))
        self.apuntar("muslo_" + s, a, rodilla, lado)
        self.apuntar("pierna_" + s, rodilla, fin, lado)
        self.apuntar("metatarso_" + s, fin, fin + (bola - corva), Vector((1, 0, 0)))
        self.poner("pie_" + s, fin + (bola - corva), rx(-punta))
        self.anotar(falta, nombre + " t" + s)

    def anotar(self, falta, donde):
        if falta > self.peor:
            self.peor, self.donde = falta, donde

    def aplicar(self, cuadro):
        for b in self.rig.pose.bones:
            m = self.m[b.name]
            if b.parent:
                base = self.rest[b.parent.name].inverted() @ self.rest[b.name]
                local = base.inverted() @ self.m[b.parent.name].inverted() @ m
            else:
                local = self.rest[b.name].inverted() @ m
            b.rotation_mode = "QUATERNION"
            q = local.to_quaternion()
            if b.name in self.antes and self.antes[b.name].dot(q) < 0:
                q.negate()
            self.antes[b.name] = q.copy()
            b.rotation_quaternion = q
            b.location = local.to_translation()
            b.keyframe_insert("rotation_quaternion", frame=cuadro)
            if b.name in ("lomo", "pelvis"):
                b.keyframe_insert("location", frame=cuadro)

    def grabar(self, nombre, segundos, funcion):
        accion = bpy.data.actions.new(nombre)
        accion.use_fake_user = True
        self.rig.animation_data_create()
        self.rig.animation_data.action = accion
        self.antes = {}
        total = round(segundos * FPS)
        self.peor = 0.0
        for c in range(total + 1):
            self.calcular(funcion(c / total), nombre)
            self.aplicar(c)
        print("@@ %-11s %.2f s  lo que no alcanza %.1f mm %s" % (nombre, segundos, self.peor * 1000, self.donde if self.peor > 0 else ""))
        pista = self.rig.animation_data.nla_tracks.new()
        pista.name = nombre
        pista.strips.new(nombre, 0, accion)
        pista.mute = True
        self.rig.animation_data.action = None


# ---------- pasos ----------

Y_ADELANTE = 0.126
Y_ATRAS = -0.150


# Donde va la pata en su vuelta. Mientras apoya retrocede a velocidad pareja, asi no resbala.
def paso(f, largo, apoyo, alto, centro, punta_max, talon):
    f = f % 1.0
    if f < apoyo:
        k = f / apoyo
        levanta = suave((k - 0.72) / 0.28)
        return centro + largo * (0.5 - k), 0.0, punta_max * 0.35 * levanta, talon[0] + (talon[1] - talon[0]) * suave(k)
    s = (f - apoyo) / (1 - apoyo)
    # Sale y llega con la misma velocidad que lleva el suelo
    v = -largo * min((1 - apoyo) / apoyo, 0.9)
    y = largo * (-0.5) * (2 * s**3 - 3 * s**2 + 1) + v * (s**3 - 2 * s**2 + s) + largo * 0.5 * (-2 * s**3 + 3 * s**2) + v * (s**3 - s**2)
    z = alto * math.sin(math.pi * s ** 0.85) ** (1.3 if apoyo > 0.5 else 0.7)
    punta = punta_max * (0.35 * (1 - suave(s * 3)) + math.sin(math.pi * min(s * 1.15, 1)) ** 1.2)
    return centro + y, z, punta, talon[1] + (talon[2] - talon[1]) * math.sin(math.pi * s) + (talon[0] - talon[1]) * suave((s - 0.4) / 0.6)


def cola_con(base, curva, vaiven, f, veces=1):
    return [(base if i == 0 else curva[i], vaiven * onda(f * veces, -i * 0.11) * (0.5 + i * 0.25)) for i in range(6)]


def caminar(f):
    p = Pose()
    fases = {"td": 0.0, "ad": 0.25, "ti": 0.5, "ai": 0.75}
    for q, ini in fases.items():
        delante = q[0] == "a"
        y, z, punta, talon = paso(f - ini, 0.215, 0.62, 0.030 if delante else 0.024, Y_ADELANTE + 0.004 if delante else Y_ATRAS + 0.004, 62 if delante else 40, (-10, 24, 34))
        p.pata[q] = (-0.016, y, z, punta, talon)
        if delante:
            p.hombro[q[1]] = (y - Y_ADELANTE) * 130
    p.sube = -0.010 + 0.0035 * onda(f * 2, 0.10)
    p.cuerpo = (0.8 * onda(f * 2, 0.3), 2.2 * onda(f, 0.18), 0)
    p.lomo = (0, 3.2 * onda(f, 0.05))
    p.pecho = (0, -5.5 * onda(f, 0.05))
    p.cuello = (-10 + 1.5 * onda(f * 2, 0.4), 0)
    p.cabeza = (-4 + 1.2 * onda(f * 2, 0.55), 0, 0)
    p.cola = cola_con(-18, [0, -14, -14, -6, 10, 18], 4.0, f)
    return p


def trote(f):
    p = Pose()
    fases = {"td": 0.0, "ai": 0.0, "ti": 0.5, "ad": 0.5}
    for q, ini in fases.items():
        delante = q[0] == "a"
        y, z, punta, talon = paso(f - ini, 0.225, 0.42, 0.045 if delante else 0.036, Y_ADELANTE + 0.004 if delante else Y_ATRAS + 0.004, 75 if delante else 50, (-10, 28, 40))
        p.pata[q] = (-0.013, y, z, punta, talon)
        if delante:
            p.hombro[q[1]] = (y - Y_ADELANTE) * 140
    p.sube = -0.010 + 0.008 * onda(f * 2, -0.02)
    p.cuerpo = (1.0 * onda(f * 2, 0.2), 1.5 * onda(f, 0.2), 0)
    p.lomo = (0, 2.5 * onda(f, 0.0))
    p.pecho = (0, -4.0 * onda(f, 0.0))
    p.cuello = (-16, 0)
    p.cabeza = (-5 + 1.0 * onda(f * 2, 0.4), 0, 0)
    p.cola = cola_con(-6, [0, -6, -6, -2, 6, 10], 3.0, f)
    p.orejas = 4
    return p


def correr(f):
    p = Pose()
    # atras empujan juntas, luego vuela, luego adelante
    fases = {"td": 0.0, "ti": 0.07, "ai": 0.44, "ad": 0.53}
    encoge = math.cos(math.tau * (f - 0.94))
    for q, ini in fases.items():
        delante = q[0] == "a"
        centro = Y_ADELANTE + 0.004 if delante else Y_ATRAS + 0.050
        y, z, punta, talon = paso(f - ini, 0.25, 0.17, 0.060 if delante else 0.030, centro, 80 if delante else 45, (-25, 35, 30))
        p.pata[q] = (-0.012, y, z, punta, talon)
        if delante:
            p.hombro[q[1]] = (y - Y_ADELANTE) * 150
    p.sube = -0.030 + 0.011 * onda(f * 2, -0.10)
    p.cuerpo = (6.0 * onda(f, 0.02), 0, 0)
    p.pelvis = 14 + 14 * encoge
    p.lomo = (4 + 9 * encoge, 0)
    p.pecho = (-8 - 15 * encoge, 0)
    p.cuello = (-24 + 4 * encoge, 0)
    p.cabeza = (-7 + 3 * encoge, 0, 0)
    p.cola = cola_con(0, [0, 0, 0, 0, 3, 4], 2.0, f)
    p.cola = [(a - 6 * encoge * (1 if i < 2 else 0.3), b) for i, (a, b) in enumerate(p.cola)]
    p.orejas = 22
    return p


# ---------- quieto en un lugar ----------

def de_pie(p):
    for s in LADOS:
        p.pata["a" + s] = (0, Y_ADELANTE, 0, 0, 0)
        p.pata["t" + s] = (0, Y_ATRAS, 0, 0, 0)


def quieto(f):
    p = Pose()
    de_pie(p)
    aire = onda(f * 3)
    p.sube = -0.004 + 0.0008 * aire
    p.pecho = (0.5 * aire, 0)
    p.cuello = (2 + 1.0 * onda(f, 0.1), 3 * onda(f, 0.3))
    p.cabeza = (1.5 * onda(f, 0.2), 6 * onda(f, 0.3), 1.5 * onda(f, 0.5))
    p.cola = cola_con(-22, [0, -12, -10, 2, 16, 24], 8.0, f, 2)
    p.oreja_i = 16 * math.exp(-((f - 0.62) / 0.018) ** 2)
    return p


def sentado(f):
    p = Pose()
    aire = onda(f * 3)
    for s in LADOS:
        p.pata["a" + s] = (-0.012, Y_ADELANTE - 0.002, 0, 0, 0)
        p.pata["t" + s] = (0.020, 0.062, 0, 0, -56)
    p.sube = -0.140
    p.avanza = 0.034
    p.cuerpo = (31, 0, 0)
    p.pelvis = 12
    p.lomo = (3, 0)
    p.pecho = (3 + 0.7 * aire, 0)
    p.cuello = (15 + 1.0 * onda(f, 0.1), 5 * onda(f, 0.3))
    p.cabeza = (1.5 * onda(f, 0.2), 9 * onda(f, 0.3), 2 * onda(f, 0.5))
    p.cola_suelo = 1.0
    p.cola = [(-13, 22), (0, 34), (9, 36), (10, 34), (6, 30), (-6 + 6 * abs(onda(f * 2)), 24 + 14 * onda(f * 2))]
    p.oreja_i = 16 * math.exp(-((f - 0.35) / 0.018) ** 2)
    return p


def lamer(f):
    p = sentado(f * 0.0)
    lame = onda(f * 4)
    p.pata["ad"] = (-0.030, 0.192 + 0.004 * lame, 0.166 + 0.006 * lame, 62, 0)
    p.hombro["d"] = 26
    p.cuerpo = (31, -3, 0)
    p.cuello = (2 + 3 * lame, -4)
    p.cabeza = (-34 + 7 * lame, -7, 8)
    p.orejas = 10
    return p


def nervioso(f):
    p = Pose()
    de_pie(p)
    tiembla = onda(f * 16) * 0.0012
    for s in LADOS:
        p.pata["a" + s] = (0.004, Y_ADELANTE + 0.018, 0, 0, 0)
        p.pata["t" + s] = (0.006, Y_ATRAS + 0.020, 0, 0, -22)
    p.sube = -0.082 + tiembla
    p.cuerpo = (-3, 0, 0)
    p.pelvis = 6
    p.lomo = (6, 2 * onda(f))
    p.pecho = (-8, -2 * onda(f))
    p.cuello = (-26, 10 * onda(f, 0.2))
    p.cabeza = (4, 22 * onda(f, 0.15), 0)
    p.orejas = 42
    p.cola = [(-34, 0), (-14, 14 * onda(f * 2)), (0, 18 * onda(f * 2, -0.1)), (8, 20 * onda(f * 2, -0.2)), (8, 20 * onda(f * 2, -0.3)), (6, 20 * onda(f * 2, -0.4))]
    return p


def acariciado(f):
    p = Pose()
    de_pie(p)
    peso = onda(f)
    empuja = 0.5 + 0.5 * onda(f, -0.25)
    p.pata["ad"] = (0, Y_ADELANTE, 0.010 * max(0, peso), 25 * max(0, peso), 0)
    p.pata["ai"] = (0, Y_ADELANTE, 0.010 * max(0, -peso), 25 * max(0, -peso), 0)
    p.sube = -0.002 + 0.006 * empuja
    p.cuerpo = (-2, 2.0 * peso, 0)
    p.pelvis = -8 * empuja
    p.lomo = (8 * empuja, 0)
    p.pecho = (-13 * empuja, 0)
    p.cuello = (14 + 5 * empuja, 7 * peso)
    p.cabeza = (14 + 7 * empuja, 10 * peso, 10 * peso)
    p.orejas = 14
    p.cola = [(60, 3 * peso), (30, 4 * peso), (6, 5 * peso), (0, 6 * peso), (-16, 8 * peso), (-34, 10 * peso)]
    return p


def mezcla(a, b, k):
    if isinstance(a, dict):
        return {n: mezcla(a[n], b[n], k) for n in a}
    if isinstance(a, (tuple, list)):
        return type(a)(mezcla(x, y, k) for x, y in zip(a, b))
    return a + (b - a) * k


def entre(a, b, k):
    p = Pose()
    for n in a.__dict__:
        setattr(p, n, mezcla(getattr(a, n), getattr(b, n), k))
    return p


# Se agacha, salta con las manos por delante y cae.
def atacar(f):
    base = quieto(0.0)
    agacha = quieto(0.0)
    agacha.sube, agacha.avanza = -0.075, -0.035
    agacha.cuerpo, agacha.cuello, agacha.orejas = (-7, 0, 0), (-18, 0), 6
    agacha.pata["td"] = agacha.pata["ti"] = (0, Y_ATRAS, 0, 0, -18)
    vuela = quieto(0.0)
    vuela.sube, vuela.avanza, vuela.cuerpo = 0.075, 0.05, (14, 0, 0)
    vuela.cuello, vuela.cabeza, vuela.orejas = (-8, 0), (-14, 0, 0), 12
    vuela.hombro = {"d": 35, "i": 35}
    vuela.pata["ad"] = (-0.012, 0.300, 0.175, 10, 0)
    vuela.pata["ai"] = (-0.012, 0.285, 0.160, 10, 0)
    vuela.pata["td"] = vuela.pata["ti"] = (0, -0.225, 0.045, 45, 45)
    cae = quieto(0.0)
    cae.sube, cae.avanza, cae.cuerpo = -0.050, 0.03, (-13, 0, 0)
    cae.cuello, cae.cabeza = (-30, 0), (-20, 0, 0)
    cae.pata["ad"] = cae.pata["ai"] = (-0.016, 0.215, 0, 0, 0)
    cae.pata["td"] = cae.pata["ti"] = (0, Y_ATRAS + 0.03, 0, 0, 0)
    for v in (agacha, vuela, cae):
        v.cola = [(10, 0), (4, 0), (4, 0), (4, 0), (6, 0), (8, 0)]
    claves = [(0.0, base), (0.26, agacha), (0.32, agacha), (0.50, vuela), (0.66, cae), (0.80, cae), (1.0, base)]
    for (t1, a), (t2, b) in zip(claves, claves[1:]):
        if f <= t2:
            return entre(a, b, suave((f - t1) / (t2 - t1)))
    return base


TODAS = {"quieto": (4.0, quieto), "sentado": (4.0, sentado), "lamer": (3.0, lamer), "nervioso": (2.0, nervioso), "acariciado": (2.4, acariciado),
         "atacar": (0.9, atacar), "caminar": (1.0, caminar), "trote": (1.0, trote), "correr": (1.0, correr)}


# ---------- fotos para revisar ----------

def fotos(titere, malla):
    s = bpy.context.scene
    s.render.engine = "BLENDER_WORKBENCH"
    s.display.shading.light, s.display.shading.show_cavity = "STUDIO", True
    s.render.resolution_x, s.render.resolution_y = 480, 320
    s.render.image_settings.file_format = "JPEG"
    camara = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
    s.collection.objects.link(camara)
    s.camera = camara
    camara.data.clip_start = 0.01
    camara.data.lens = 52
    bpy.ops.mesh.primitive_plane_add(size=6)
    for n, (_, f) in TODAS.items():
        for i in range(4):
            titere.antes = {}
            titere.calcular(f(i / 4 if n != "atacar" else (0.28, 0.5, 0.7, 0.9)[i]))
            titere.aplicar(0)
            s.frame_set(0)
            p = Vector((0.95, 0.42, 0.36)) if i % 2 == 0 or n in ("caminar", "trote", "correr") else Vector((0.45, 1.05, 0.42))
            if n in ("caminar", "trote", "correr"):
                p = Vector((1.2, -0.05, 0.22))
            camara.location = p
            camara.rotation_euler = (Vector((0, -0.06, 0.17)) - p).to_track_quat("-Z", "Y").to_euler()
            s.render.filepath = RAIZ + "pruebas/capturas/fase4/a_%s_%d.jpg" % (n, i)
            bpy.ops.render.render(write_still=True)


def main():
    guardada = AQUI + "gato.blend"
    if "rapido" in sys.argv and os.path.exists(guardada):
        bpy.ops.wm.open_mainfile(filepath=guardada)
        rig = bpy.data.objects["Esqueleto"]
        malla = bpy.data.objects["Gato"]
        rig.animation_data_clear()
        for a in list(bpy.data.actions):
            bpy.data.actions.remove(a)
    else:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        malla = forma.crear_malla()
        extras = forma.crear_ojos() + [forma.crear_bigotes()]
        rig = armar()
        pegar(rig, malla, extras)
        for o in [malla] + extras:
            o.data.materials.append(bpy.data.materials.new(o.name.lower()))
    bpy.context.scene.render.fps = FPS
    titere = Titere(rig)
    if "fotos" in sys.argv:
        fotos(titere, malla)
        return
    for n, (dur, f) in TODAS.items():
        titere.grabar(n, dur, f)
    for b in rig.pose.bones:
        b.rotation_quaternion = (1, 0, 0, 0)
        b.location = (0, 0, 0)
    bpy.ops.wm.save_as_mainfile(filepath=guardada)
    os.makedirs(SALIDA, exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=SALIDA + "gato.glb", export_format="GLB", export_animation_mode="NLA_TRACKS",
                              export_optimize_animation_size=False, export_def_bones=False, export_yup=True)


main()
