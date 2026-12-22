# Estilo A, realista. Modela la toma y renderiza cuadros EXR con color y profundidad.
# blender -b --factory-startup -P tormenta_a.py -- carpeta escala muestras primero ultimo paso
import math
import os
import sys
import time

import bpy
import numpy as np
from concurrent.futures import ThreadPoolExecutor
from mathutils import Matrix, Vector, Euler, noise

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from toma import FPS, relampago, suave

args = sys.argv[sys.argv.index("--") + 1:]
CARPETA, ESCALA, MUESTRAS = args[0], int(args[1]), int(args[2])
PRIMERO, ULTIMO, PASO = int(args[3]), int(args[4]), int(args[5])

bpy.ops.wm.read_factory_settings(use_empty=True)
escena = bpy.context.scene
dado = np.random.default_rng(74)
HILOS = ThreadPoolExecutor(10)


# ---------------- materiales ----------------
def material(nombre, color, rugoso=0.6, metal=0.0, luz=None, fuerza=0.0):
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rugoso
    b.inputs["Metallic"].default_value = metal
    if luz:
        b.inputs["Emission Color"].default_value = (*luz, 1)
        b.inputs["Emission Strength"].default_value = fuerza
    return m


def nodo(m, tipo, **valores):
    n = m.node_tree.nodes.new(tipo)
    for k, v in valores.items():
        if hasattr(n, k):
            setattr(n, k, v)
        else:
            n.inputs[k].default_value = v
    return n


def unir(m, a, b):
    m.node_tree.links.new(a, b)


def pintura_vieja(nombre, color, sucio, escala=2.5, rugoso=0.35):
    """Pintura mojada con chorretes de oxido y tablas."""
    m = material(nombre, color, rugoso)
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    c = nodo(m, "ShaderNodeTexCoord")
    mapa = nodo(m, "ShaderNodeMapping")
    mapa.inputs["Scale"].default_value = (escala, escala, escala * 0.18)
    ruido = nodo(m, "ShaderNodeTexNoise", Scale=2.0, Detail=9.0, Roughness=0.68)
    rampa = nodo(m, "ShaderNodeValToRGB")
    rampa.color_ramp.elements[0].position = 0.42
    rampa.color_ramp.elements[1].position = 0.72
    mezcla = nodo(m, "ShaderNodeMix", data_type="RGBA")
    mezcla.inputs[6].default_value = (*color, 1)
    mezcla.inputs[7].default_value = (*sucio, 1)
    unir(m, c.outputs["Object"], mapa.inputs["Vector"])
    unir(m, mapa.outputs["Vector"], ruido.inputs["Vector"])
    unir(m, ruido.outputs["Fac"], rampa.inputs["Fac"])
    unir(m, rampa.outputs["Color"], mezcla.inputs[0])
    unir(m, mezcla.outputs[2], b.inputs["Base Color"])
    tablas = nodo(m, "ShaderNodeTexWave", bands_direction="Z", Scale=1.6, Distortion=0.6)
    bulto = nodo(m, "ShaderNodeBump", Strength=0.25, Distance=0.02)
    unir(m, c.outputs["Object"], tablas.inputs["Vector"])
    unir(m, tablas.outputs["Fac"], bulto.inputs["Height"])
    unir(m, bulto.outputs["Normal"], b.inputs["Normal"])
    return m


AZUL = pintura_vieja("casco", (0.045, 0.10, 0.16), (0.09, 0.045, 0.02))
ROJO = pintura_vieja("franja", (0.30, 0.025, 0.018), (0.08, 0.03, 0.015))
BLANCO = pintura_vieja("cabina", (0.62, 0.61, 0.56), (0.20, 0.11, 0.05))
MADERA = pintura_vieja("madera", (0.13, 0.075, 0.035), (0.04, 0.025, 0.015))
METAL = material("metal", (0.16, 0.16, 0.17), 0.35, 0.9)
NEGRO = material("caucho", (0.012, 0.012, 0.012), 0.5)
NARANJA = material("salvavidas", (0.75, 0.16, 0.02), 0.4)
RED = material("red", (0.05, 0.09, 0.06), 0.8)
LETRA = material("letra", (0.72, 0.70, 0.62), 0.5)
SILUETA = material("silueta", (0.003, 0.003, 0.003), 0.95)
FOCO = material("foco", (0, 0, 0), 0.5, 0, (1.0, 0.86, 0.62), 90)
LUZ_ROJA = material("roja", (0, 0, 0), 0.5, 0, (1.0, 0.03, 0.01), 30)
LUZ_VERDE = material("verde", (0, 0, 0), 0.5, 0, (0.02, 1.0, 0.25), 14)


# ---------------- barco ----------------
barco = bpy.data.objects.new("Barco", None)
escena.collection.objects.link(barco)


def malla(nombre, puntos, caras, mats, indices=None, lisa=True):
    me = bpy.data.meshes.new(nombre)
    me.from_pydata(puntos, [], caras)
    for m in mats:
        me.materials.append(m)
    if indices:
        me.polygons.foreach_set("material_index", indices)
    if lisa:
        me.shade_smooth()
    o = bpy.data.objects.new(nombre, me)
    escena.collection.objects.link(o)
    o.parent = barco
    return o


def caja(centro, tam, mat, giro=(0, 0, 0), borde=0.02):
    x, y, z = (t / 2 for t in tam)
    p = [(a * x, b * y, c * z) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)]
    f = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    o = malla("caja", p, f, [mat], lisa=False)
    o.location = centro
    o.rotation_euler = giro
    if borde:
        v = o.modifiers.new("borde", "BEVEL")
        v.width = borde
        v.segments = 2
    return o


def tubo(puntos, radio, mat):
    c = bpy.data.curves.new("tubo", "CURVE")
    c.dimensions = "3D"
    c.bevel_depth = radio
    c.bevel_resolution = 3
    s = c.splines.new("POLY")
    s.points.add(len(puntos) - 1)
    for q, p in zip(s.points, puntos):
        q.co = (*p, 1)
    c.materials.append(mat)
    o = bpy.data.objects.new("tubo", c)
    escena.collection.objects.link(o)
    o.parent = barco
    return o


def rosca(centro, mayor, menor, mat, giro):
    p, f = [], []
    n, k = 28, 10
    for i in range(n):
        for j in range(k):
            a, b = math.tau * i / n, math.tau * j / k
            r = mayor + menor * math.cos(b)
            p.append((r * math.cos(a), r * math.sin(a), menor * math.sin(b)))
            f.append((i * k + j, ((i + 1) % n) * k + j, ((i + 1) % n) * k + (j + 1) % k, i * k + (j + 1) % k))
    o = malla("rosca", p, f, [mat])
    o.location = centro
    o.rotation_euler = giro
    return o


def bola(centro, radio, mat):
    p, f = [], []
    n, k = 16, 10
    for i in range(k + 1):
        for j in range(n):
            a, b = math.pi * i / k, math.tau * j / n
            p.append((radio * math.sin(a) * math.cos(b), radio * math.sin(a) * math.sin(b), radio * math.cos(a)))
    for i in range(k):
        for j in range(n):
            f.append((i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n, i * n + (j + 1) % n))
    o = malla("bola", p, f, [mat])
    o.location = centro
    return o


def ancho(u):
    return 1.85 * max(0.0, 1 - u ** 3.0) ** 0.72 * (0.84 + 0.16 * suave(0, 0.35, u))


def borda(u):
    return 1.05 + 0.22 * (1 - u) ** 2 + 1.15 * u ** 2.4


def casco():
    puntos, caras, mat = [], [], []
    nu, nv = 60, 26
    for i in range(nu + 1):
        u = i / nu
        quilla = -1.0 + 1.5 * u ** 7
        for j in range(nv + 1):
            v = j / nv
            z = quilla + (borda(u) - quilla) * v
            x = -5.4 + 10.6 * u + 1.1 * v * u ** 6
            puntos.append((x, ancho(u) * v ** (0.42 + 0.35 * u), z))
    base = len(puntos)
    puntos += [(x, -y, z) for x, y, z in puntos]
    for i in range(nu):
        for j in range(nv):
            a = i * (nv + 1) + j
            b = a + nv + 1
            v = (j + 0.5) / nv
            m = 1 if v < 0.36 or 0.86 < v < 0.94 else (2 if v >= 0.94 else 0)
            caras.append((a, b, b + 1, a + 1))
            caras.append((base + a, base + a + 1, base + b + 1, base + b))
            mat += [m, m]
    popa = list(range(nv + 1))
    caras.append(tuple(popa + [base + j for j in reversed(popa)]))
    mat.append(0)
    o = malla("Casco", puntos, caras, [AZUL, ROJO, BLANCO], mat)
    g = o.modifiers.new("grosor", "SOLIDIFY")
    g.thickness = 0.09
    # cubierta
    p, f = [], []
    for i in range(nu + 1):
        u = i / nu
        y = ancho(u) * 0.96
        z = 0.55 + 0.75 * u ** 3
        p += [(-5.38 + 10.6 * u + 0.6 * u ** 6, y, z), (-5.38 + 10.6 * u + 0.6 * u ** 6, -y, z)]
        if i:
            f.append((2 * i - 2, 2 * i - 1, 2 * i + 1, 2 * i))
    malla("Cubierta", p, f, [MADERA], lisa=False)
    for lado in (1, -1):
        tubo([(-5.4 + 10.6 * u + 1.1 * u ** 6, lado * (ancho(u) + 0.02), borda(u) + 0.03) for u in np.linspace(0, 0.995, 50)], 0.065, MADERA)


def cabina():
    x0, x1, y1, piso, alto = -1.3, 1.9, 1.12, 0.55, 2.35
    ventana, dintel = piso + 1.15, piso + 1.95
    largo = x1 - x0
    for lado in (1, -1):
        caja(((x0 + x1) / 2, lado * y1, piso + 0.57), (largo, 0.07, 1.16), BLANCO)
        caja(((x0 + x1) / 2, lado * y1, piso + 2.15), (largo, 0.07, 0.42), BLANCO)
        for x in (x0 + 0.05, x0 + 1.1, x0 + 2.15, x1 - 0.05):
            caja((x, lado * y1, piso + 1.55), (0.13, 0.08, 0.85), BLANCO)
    caja((x1, 0, piso + 0.57), (0.07, 2 * y1, 1.16), BLANCO)
    caja((x1, 0, piso + 2.15), (0.07, 2 * y1, 0.42), BLANCO)
    for y in (-0.38, 0.38):
        caja((x1, y, piso + 1.55), (0.08, 0.09, 0.85), BLANCO)
    # pared de atras: puerta entreabierta y una ventana
    caja((x0, 0.62, piso + 0.57), (0.07, 1.0, 1.16), BLANCO)
    caja((x0, 0, piso + 2.15), (0.07, 2 * y1, 0.42), BLANCO)
    caja((x0, -0.98, piso + 1.1), (0.07, 0.30, 2.2), BLANCO)
    caja((x0, 0.10, piso + 1.1), (0.08, 0.10, 2.2), BLANCO)
    caja((x0 - 0.33, -0.86, piso + 0.95), (0.72, 0.05, 1.85), MADERA, (0, 0, 0.35))
    caja(((x0 + x1) / 2 + 0.12, 0, piso + alto + 0.06), (largo + 0.75, 2 * y1 + 0.5, 0.11), BLANCO, (0, -0.02, 0), 0.04)
    caja(((x0 + x1) / 2 + 0.12, 0, piso + alto + 0.13), (largo + 0.55, 2 * y1 + 0.3, 0.05), ROJO, (0, -0.02, 0))
    # timon y Nico, solo como silueta contra la luz
    rosca((1.45, 0.1, piso + 1.12), 0.33, 0.028, MADERA, (0, math.pi / 2, 0))
    caja((1.62, 0, piso + 0.6), (0.4, 1.9, 1.0), MADERA)
    bola((0.75, 0.12, piso + 1.66), 0.135, SILUETA)
    cuerpo = bola((0.72, 0.12, piso + 1.12), 0.30, SILUETA)
    cuerpo.scale = (0.75, 1.0, 1.35)
    for y in (-0.12, 0.36):
        tubo([(0.78, y, piso + 1.36), (1.05, y * 1.15, piso + 1.12), (1.42, y * 0.9, piso + 1.22)], 0.055, SILUETA)


def aparejo():
    tubo([(-1.75, 0, 0.5), (-1.85, 0, 6.6)], 0.075, MADERA)
    tubo([(-1.8, 0, 3.4), (-4.9, 0, 4.6)], 0.05, MADERA)
    tubo([(-1.85, 0, 6.4), (-4.9, 0, 4.6)], 0.012, METAL)
    tubo([(-1.85, 0, 6.5), (5.9, 0, 2.45)], 0.013, METAL)
    tubo([(-1.85, 0, 6.5), (-5.3, 0, 1.4)], 0.013, METAL)
    for lado in (1, -1):
        tubo([(-1.85, 0, 6.3), (-1.9, lado * 1.75, 1.2)], 0.012, METAL)
        tubo([(-4.9, 0, 4.6), (-5.2, lado * 1.4, 1.35)], 0.010, METAL)
        # baranda de proa
        arco = [(5.75, 0, 2.95)] + [(-5.4 + 10.6 * u + 1.1 * u ** 6, lado * ancho(u) * 0.95, borda(u) + 0.68) for u in (0.97, 0.9, 0.82, 0.74, 0.67)]
        tubo(arco, 0.022, METAL)
        for u in (0.9, 0.82, 0.74, 0.67):
            x = -5.4 + 10.6 * u + 1.1 * u ** 6
            tubo([(x, lado * ancho(u) * 0.95, borda(u)), (x, lado * ancho(u) * 0.95, borda(u) + 0.68)], 0.018, METAL)
        for u in (0.12, 0.30, 0.50):
            rosca((-5.4 + 10.6 * u, lado * (ancho(u) + 0.13), 0.62), 0.27, 0.10, NEGRO, (math.pi / 2, 0, 0))
            tubo([(-5.4 + 10.6 * u, lado * (ancho(u) + 0.12), 0.85), (-5.4 + 10.6 * u, lado * ancho(u), borda(u))], 0.015, RED)
        rosca((0.1, lado * 1.20, 1.15), 0.29, 0.075, NARANJA, (math.pi / 2, 0, 0))
    tubo([(0.9, 0.7, 2.9), (0.75, 0.75, 5.2)], 0.012, METAL)
    tubo([(0.9, -0.7, 2.9), (0.8, -0.72, 4.7)], 0.010, METAL)
    caja((1.2, 0, 3.12), (0.55, 0.9, 0.16), BLANCO)
    # carga de popa: cajas, red y boyas
    caja((-3.2, 0.75, 0.80), (0.8, 0.6, 0.48), MADERA, (0, 0, 0.1))
    caja((-3.15, 0.72, 1.24), (0.7, 0.55, 0.38), MADERA, (0, 0, -0.14))
    caja((-2.4, 0.9, 0.78), (0.6, 0.5, 0.42), NARANJA, (0, 0, 0.05))
    for i in range(9):
        b = bola((-4.4 + dado.uniform(-0.5, 0.5), -0.45 + dado.uniform(-0.6, 0.6), 0.75), dado.uniform(0.25, 0.42), RED)
        b.scale = (1.2, 1.1, 0.7)
    for i in range(6):
        bola((-4.3 + dado.uniform(-0.6, 0.6), -0.4 + dado.uniform(-0.7, 0.7), 1.05), 0.12, NARANJA)
    bola((-1.86, 0, 6.72), 0.10, FOCO)
    bola((-1.98, 0, 3.7), 0.07, FOCO)
    bola((1.55, 1.2, 3.05), 0.055, LUZ_ROJA)
    bola((1.55, -1.2, 3.05), 0.055, LUZ_VERDE)
    texto = bpy.data.curves.new("nombre", "FONT")
    texto.body = "EL GAVIOTA"
    texto.size = 0.40
    texto.align_x = "CENTER"
    texto.extrude = 0.004
    texto.materials.append(LETRA)
    o = bpy.data.objects.new("nombre", texto)
    escena.collection.objects.link(o)
    o.parent = barco
    o.location = (-5.52, 0, 0.62)
    o.rotation_euler = (math.pi / 2, 0, -math.pi / 2)


def lampara(tipo, lugar, color, potencia, padre=None, radio=0.1):
    l = bpy.data.lights.new("luz", tipo)
    l.color = color
    l.energy = potencia
    if tipo != "SUN":
        l.shadow_soft_size = radio
    o = bpy.data.objects.new("luz", l)
    escena.collection.objects.link(o)
    o.location = lugar
    if padre:
        o.parent = padre
    return o


casco()
cabina()
aparejo()
lampara("POINT", (1.45, -0.25, 2.68), (1.0, 0.56, 0.22), 190, barco)
lampara("POINT", (-2.15, 0, 3.7), (1.0, 0.70, 0.38), 260, barco)
lampara("POINT", (-1.86, 0, 6.95), (1.0, 0.86, 0.66), 170, barco)
popa = lampara("SPOT", (-8.6, -2.6, 3.0), (1.0, 0.72, 0.45), 420, barco, 0.5)
popa.data.spot_size = math.radians(60)
popa.data.spot_blend = 1.0
popa.rotation_euler = (Vector((-5.0, 0, 0.7)) - Vector((-8.6, -2.6, 3.0))).to_track_quat("-Z", "Y").to_euler()
faro = lampara("SPOT", (2.1, 0, 3.25), (1.0, 0.88, 0.70), 5000, barco, 0.12)
faro.data.spot_size = math.radians(24)
faro.data.spot_blend = 0.6
faro.rotation_euler = (math.radians(76), 0, math.radians(-90))

# ---------------- mar ----------------
G = 9.81
N = 96
LARGOS = np.geomspace(62, 0.8, N) * dado.uniform(0.96, 1.04, N)
RUMBOS = -math.pi / 2 + 0.25 + dado.normal(0, 0.55, N) * np.linspace(0.55, 1.25, N)
K = math.tau / LARGOS
W = np.sqrt(G * K)
ALTO = 0.0072 * LARGOS * np.where(LARGOS > 9, 1.15, 0.85)
FASE = dado.uniform(0, math.tau, N)
DX, DY = np.cos(RUMBOS), np.sin(RUMBOS)
OLA_ALTO = 29.0
OLA_LEJOS = 142.0


def ruido1(x, semilla):
    return sum(np.sin(x * f + semilla * (i + 1.7)) * a for i, (f, a) in enumerate(((0.021, 0.5), (0.047, 0.3), (0.11, 0.14), (0.23, 0.06))))


def quebrada(x, t):
    dado_ = np.random.default_rng(5)
    suma = np.zeros_like(x)
    for f in np.geomspace(0.09, 2.6, 16):
        suma += np.sin(x * f * dado_.uniform(0.85, 1.15) + dado_.uniform(0, 6.3) + t * dado_.uniform(-0.8, 0.8)) * 0.42 * (0.09 / f) ** 0.33
    return suma


def ola_gigante(x, y, t):
    """Devuelve la altura (0 a 1) y cuanto se inclina hacia la camara."""
    centro = OLA_LEJOS - 7.5 * t + 13 * ruido1(x, 3.1)
    s = y - centro
    p = np.where(s < 0, np.exp(-((np.maximum(-s, 0) / 21.0) ** 1.75)), np.exp(-((np.maximum(s, 0) / 46.0) ** 2)))
    alto = OLA_ALTO * (1 + 0.20 * ruido1(x, 8.4)) * (0.50 + 0.50 * np.exp(-((x - 22) / 58.0) ** 2))
    return p, alto


def mar(x, y, t, separacion=None):
    """Reparte los puntos entre hilos: numpy suelta el candado al calcular senos."""
    if len(x) < 100000:
        return mar_trozo(x, y, t, separacion)
    cortes = np.array_split(np.arange(len(x)), 64)
    partes = list(HILOS.map(lambda c: mar_trozo(x[c[0]:c[-1] + 1], y[c[0]:c[-1] + 1], t, separacion[c[0]:c[-1] + 1]), cortes))
    return [np.concatenate(q) for q in zip(*partes)]


def mar_trozo(x, y, t, separacion=None):
    dx = np.zeros_like(x)
    dy = np.zeros_like(x)
    h = np.zeros_like(x)
    jxx, jyy, jxy = np.zeros_like(x), np.zeros_like(x), np.zeros_like(x)
    for i in range(N):
        a = np.float32(ALTO[i])
        if separacion is not None:
            a = a * np.clip((LARGOS[i] / separacion - 3.0) / 4.0, 0, 1)
        f = np.float32(K[i] * DX[i]) * x + np.float32(K[i] * DY[i]) * y + np.float32(FASE[i] - W[i] * t)
        c, s = np.cos(f) * a, np.sin(f) * a
        h += c
        dx -= np.float32(DX[i]) * s
        dy -= np.float32(DY[i]) * s
        kc = np.float32(K[i]) * c
        jxx += np.float32(DX[i] ** 2) * kc
        jyy += np.float32(DY[i] ** 2) * kc
        jxy += np.float32(DX[i] * DY[i]) * kc
    j = (1 - jxx) * (1 - jyy) - jxy ** 2
    p, alto = ola_gigante(x, y, t)
    calma = 1 + 0.25 * p
    X = x + dx * calma
    dientes = quebrada(x, t)
    Y = y + dy * calma - (21.0 + 2.6 * dientes) * p ** 4.2
    Z = h * calma + alto * p + 0.9 * dientes * p ** 5 - 3.0 * np.exp(-(((y - (OLA_LEJOS - 7.5 * t) + 44) / 26.0) ** 2))
    return X, Y, Z, j, p


def altura(x, y, t):
    X, Y, Z, _, _ = mar(np.array([x], np.float32), np.array([y], np.float32), t)
    return float(Z[0])


FILAS, COLUMNAS = (1280, 960) if ESCALA > 60 else (1000, 760)
dist = np.geomspace(2.0, 420, FILAS).astype(np.float32)
abre = np.linspace(-0.82, 0.82, COLUMNAS).astype(np.float32)
GX = (dist[:, None] * abre[None, :] + abre[None, :] * 6).ravel()
GY = np.repeat(dist, COLUMNAS) - 3.0
SEP = np.float32(1) * np.maximum(np.repeat(np.gradient(dist), COLUMNAS), np.repeat(dist, COLUMNAS) * 1.64 / COLUMNAS)

me_mar = bpy.data.meshes.new("Mar")
idx = np.arange(FILAS * COLUMNAS, dtype=np.int32).reshape(FILAS, COLUMNAS)
caras = np.stack([idx[:-1, :-1], idx[:-1, 1:], idx[1:, 1:], idx[1:, :-1]], -1).reshape(-1, 4)
me_mar.vertices.add(FILAS * COLUMNAS)
me_mar.loops.add(caras.size)
me_mar.polygons.add(len(caras))
me_mar.loops.foreach_set("vertex_index", caras.ravel())
me_mar.polygons.foreach_set("loop_start", np.arange(0, caras.size, 4, dtype=np.int32))
me_mar.polygons.foreach_set("use_smooth", np.ones(len(caras), bool))
me_mar.attributes.new("espuma", "FLOAT", "POINT")
me_mar.attributes.new("cresta", "FLOAT", "POINT")
me_mar.attributes.new("gigante", "FLOAT", "POINT")
me_mar.attributes.new("delgada", "FLOAT", "POINT")
me_mar.attributes.new("labio", "FLOAT", "POINT")
quieto = me_mar.attributes.new("quieto", "FLOAT_VECTOR", "POINT")
quieto.data.foreach_set("vector", np.stack([GX, GY, np.zeros_like(GX)], -1).ravel())
o_mar = bpy.data.objects.new("Mar", me_mar)
escena.collection.objects.link(o_mar)


def material_mar():
    m = material("mar", (0.006, 0.020, 0.024), 0.07)
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["IOR"].default_value = 1.333
    lugar = nodo(m, "ShaderNodeAttribute", attribute_name="quieto")
    espuma = nodo(m, "ShaderNodeAttribute", attribute_name="espuma")
    cresta = nodo(m, "ShaderNodeAttribute", attribute_name="cresta")
    # rizos finos
    n1 = nodo(m, "ShaderNodeTexNoise", noise_dimensions="4D", Scale=2.2, Detail=7.0, Roughness=0.62)
    n1.name = "rizos"
    bulto = nodo(m, "ShaderNodeBump", Strength=0.42, Distance=0.10)
    unir(m, lugar.outputs["Vector"], n1.inputs["Vector"])
    unir(m, n1.outputs["Fac"], bulto.inputs["Height"])
    # vetas de espuma: hilos entre celdas, estirados por el viento
    mapa = nodo(m, "ShaderNodeMapping")
    mapa.inputs["Scale"].default_value = (1.0, 0.42, 1.0)
    dobla = nodo(m, "ShaderNodeTexNoise", Scale=0.55, Detail=5.0)
    suma = nodo(m, "ShaderNodeVectorMath", operation="MULTIPLY_ADD")
    suma.inputs[1].default_value = (2.6, 2.6, 2.6)
    unir(m, lugar.outputs["Vector"], mapa.inputs["Vector"])
    unir(m, mapa.outputs["Vector"], dobla.inputs["Vector"])
    unir(m, dobla.outputs["Color"], suma.inputs[0])
    unir(m, mapa.outputs["Vector"], suma.inputs[2])
    celdas = nodo(m, "ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE", Scale=1.15)
    celdas2 = nodo(m, "ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE", Scale=4.2)
    unir(m, suma.outputs[0], celdas.inputs["Vector"])
    unir(m, suma.outputs[0], celdas2.inputs["Vector"])
    junta = nodo(m, "ShaderNodeMath", operation="MULTIPLY_ADD")
    junta.inputs[1].default_value = 0.55
    unir(m, celdas2.outputs["Distance"], junta.inputs[0])
    unir(m, celdas.outputs["Distance"], junta.inputs[2])
    # cuanto mas espuma, mas gruesos los hilos
    resta = nodo(m, "ShaderNodeMath", operation="SUBTRACT")
    gordo = nodo(m, "ShaderNodeMath", operation="MULTIPLY")
    gordo.inputs[1].default_value = 0.62
    unir(m, espuma.outputs["Fac"], gordo.inputs[0])
    unir(m, gordo.outputs[0], resta.inputs[0])
    unir(m, junta.outputs[0], resta.inputs[1])
    manchas = nodo(m, "ShaderNodeTexNoise", Scale=0.16, Detail=4.0)
    ajuste = nodo(m, "ShaderNodeMapRange")
    ajuste.inputs["From Min"].default_value = 0.35
    ajuste.inputs["From Max"].default_value = 0.68
    ajuste.inputs["To Min"].default_value = -0.30
    ajuste.inputs["To Max"].default_value = 0.10
    unir(m, lugar.outputs["Vector"], manchas.inputs["Vector"])
    unir(m, manchas.outputs["Fac"], ajuste.inputs["Value"])
    rota = nodo(m, "ShaderNodeMath", operation="ADD")
    unir(m, resta.outputs[0], rota.inputs[0])
    unir(m, ajuste.outputs[0], rota.inputs[1])
    gigante = nodo(m, "ShaderNodeAttribute", attribute_name="gigante")
    alarga = nodo(m, "ShaderNodeMapping")
    alarga.inputs["Scale"].default_value = (0.15, 0.040, 1.0)
    vetas = nodo(m, "ShaderNodeTexNoise", Scale=1.0, Detail=6.0, Roughness=0.56, Distortion=1.4)
    unir(m, lugar.outputs["Vector"], alarga.inputs["Vector"])
    unir(m, alarga.outputs["Vector"], vetas.inputs["Vector"])
    veta = nodo(m, "ShaderNodeMath", operation="MULTIPLY_ADD")
    veta.inputs[1].default_value = 1.5
    veta.inputs[2].default_value = -1.04
    unir(m, vetas.outputs["Fac"], veta.inputs[0])
    veta2 = nodo(m, "ShaderNodeMath", operation="MULTIPLY_ADD")
    veta2.inputs[1].default_value = 0.55
    unir(m, espuma.outputs["Fac"], veta2.inputs[0])
    unir(m, veta.outputs[0], veta2.inputs[2])
    elige = nodo(m, "ShaderNodeMix", data_type="FLOAT")
    unir(m, gigante.outputs["Fac"], elige.inputs[0])
    unir(m, rota.outputs[0], elige.inputs[2])
    unir(m, veta2.outputs[0], elige.inputs[3])
    borde = nodo(m, "ShaderNodeMapRange", interpolation_type="SMOOTHSTEP")
    borde.inputs["From Min"].default_value = -0.03
    borde.inputs["From Max"].default_value = 0.16
    unir(m, elige.outputs[0], borde.inputs["Value"])
    blanco = nodo(m, "ShaderNodeBsdfPrincipled", Roughness=0.9)
    blanco.inputs["Base Color"].default_value = (0.55, 0.60, 0.62, 1)
    blanco.inputs["Emission Color"].default_value = (0.66, 0.80, 1.0, 1)
    labio = nodo(m, "ShaderNodeAttribute", attribute_name="labio")
    grumo = nodo(m, "ShaderNodeTexNoise", Scale=1.0, Detail=11.0, Roughness=0.74)
    grumos = nodo(m, "ShaderNodeMapRange")
    grumos.inputs["From Min"].default_value = 0.36
    grumos.inputs["From Max"].default_value = 0.66
    enciende2 = nodo(m, "ShaderNodeMath", operation="MULTIPLY")
    enciende3 = nodo(m, "ShaderNodeMath", operation="MULTIPLY")
    unir(m, lugar.outputs["Vector"], grumo.inputs["Vector"])
    unir(m, grumo.outputs["Fac"], grumos.inputs["Value"])
    unir(m, grumos.outputs[0], enciende2.inputs[0])
    unir(m, labio.outputs["Fac"], enciende2.inputs[1])
    unir(m, enciende2.outputs[0], enciende3.inputs[0])
    unir(m, enciende3.outputs[0], blanco.inputs["Emission Strength"])
    claro = nodo(m, "ShaderNodeBsdfTranslucent")
    claro.inputs["Color"].default_value = (0.05, 0.22, 0.20, 1)
    agua = nodo(m, "ShaderNodeMixShader")
    fuerza = nodo(m, "ShaderNodeMath", operation="MULTIPLY")
    fuerza.inputs[1].default_value = 0.30
    unir(m, cresta.outputs["Fac"], fuerza.inputs[0])
    unir(m, fuerza.outputs[0], agua.inputs["Fac"])
    unir(m, b.outputs[0], agua.inputs[1])
    unir(m, claro.outputs[0], agua.inputs[2])
    final = nodo(m, "ShaderNodeMixShader")
    unir(m, borde.outputs["Result"], final.inputs["Fac"])
    unir(m, agua.outputs[0], final.inputs[1])
    unir(m, blanco.outputs[0], final.inputs[2])
    unir(m, bulto.outputs["Normal"], b.inputs["Normal"])
    # agua delgada de la cresta: el rayo la atraviesa y se ve verde
    delgada = nodo(m, "ShaderNodeAttribute", attribute_name="delgada")
    b.inputs["Emission Color"].default_value = (0.05, 0.42, 0.40, 1)
    enciende = nodo(m, "ShaderNodeMath", operation="MULTIPLY")
    unir(m, delgada.outputs["Fac"], enciende.inputs[0])
    unir(m, enciende.outputs[0], b.inputs["Emission Strength"])
    salida = next(n for n in m.node_tree.nodes if n.type == "OUTPUT_MATERIAL")
    unir(m, final.outputs[0], salida.inputs["Surface"])
    return m, n1, enciende.inputs[1], enciende3.inputs[1]


m_mar, rizos, brillo_ola, brillo_labio = material_mar()
me_mar.materials.append(m_mar)

# ---------------- salpicaduras ----------------
me_gotas = bpy.data.meshes.new("Gotas")
o_gotas = bpy.data.objects.new("Gotas", me_gotas)
escena.collection.objects.link(o_gotas)
m_gotas = material("gotas", (0.70, 0.76, 0.78), 0.4)
b_gotas = next(n for n in m_gotas.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
b_gotas.inputs["Emission Color"].default_value = (0.62, 0.78, 1.0, 1)
grupo = bpy.data.node_groups.new("Gotas", "GeometryNodeTree")
grupo.interface.new_socket("Geometry", in_out="INPUT", socket_type="NodeSocketGeometry")
grupo.interface.new_socket("Geometry", in_out="OUTPUT", socket_type="NodeSocketGeometry")
ge, gs = grupo.nodes.new("NodeGroupInput"), grupo.nodes.new("NodeGroupOutput")
gp = grupo.nodes.new("GeometryNodeMeshToPoints")
gr = grupo.nodes.new("GeometryNodeInputNamedAttribute")
gr.data_type = "FLOAT"
gr.inputs["Name"].default_value = "radio"
gm = grupo.nodes.new("GeometryNodeSetMaterial")
gm.inputs["Material"].default_value = m_gotas
grupo.links.new(ge.outputs[0], gp.inputs[0])
grupo.links.new(next(s for s in gr.outputs if s.enabled), gp.inputs["Radius"])
grupo.links.new(gp.outputs[0], gm.inputs[0])
grupo.links.new(gm.outputs[0], gs.inputs[0])
o_gotas.modifiers.new("puntos", "NODES").node_group = grupo

LUGAR = Vector((-3.2, 23.0, 0))
RUMBO = math.radians(62)
FRENTE = Vector((math.cos(RUMBO), math.sin(RUMBO), 0))


def pose_barco(t):
    def h(d, lado=0.0):
        p = LUGAR + FRENTE * d + Vector((-FRENTE.y, FRENTE.x, 0)) * lado
        return sum(altura(p.x, p.y, t + s) for s in (-0.18, 0, 0.18)) / 3
    proa, popa, medio = h(4.4), h(-4.2), h(0)
    cabeceo = math.atan2(proa - popa, 8.6) * 0.95
    balanceo = math.atan2(h(0, 1.7) - h(0, -1.7), 3.4) * 0.7 + 0.05 * math.sin(t * 1.9)
    z = 0.30 * proa + 0.30 * popa + 0.40 * medio - 0.05
    return z, cabeceo, balanceo


NG = 60000
g_nace = dado.uniform(-1.6, 5.2, NG)
# la proa rompe el agua sobre todo en dos golpes
golpes = np.array([0.55, 2.9])
elige = dado.random(NG)
g_nace = np.where(elige < 0.75, golpes[(dado.random(NG) < 0.55).astype(int)] + np.abs(dado.normal(0, 0.22, NG)), g_nace)
g_lado = np.where(dado.random(NG) < 0.5, 1.0, -1.0)
g_u = dado.uniform(1.6, 5.2, NG)
g_vel = np.stack([dado.normal(0.6, 1.0, NG), dado.gamma(2.2, 1.7, NG), dado.gamma(2.8, 1.9, NG)], -1)
g_rad = np.minimum(dado.gamma(1.5, 0.006, NG) + 0.004, 0.022)
NC = 230000
c_x = dado.normal(22, 48, NC)
c_edad = dado.uniform(0, 2.2, NC)
c_vel = np.stack([dado.normal(1.5, 1.6, NC), dado.normal(-7.5, 3.0, NC), dado.gamma(2.0, 1.7, NC)], -1)
c_rad = dado.gamma(1.5, 0.014, NC) + 0.012


def gotas(t):
    puntos, radios = [], []
    edad = t - g_nace
    vivos = (edad > 0) & (edad < 1.7)
    nac = g_nace[vivos]
    e = edad[vivos]
    f = np.array(FRENTE)
    l = np.array((-FRENTE.y, FRENTE.x, 0))
    poses = np.array([POSES[int(np.clip(round((n + 2) * FPS), 0, len(POSES) - 1))] for n in nac]).reshape(-1, 3)
    u = g_u[vivos]
    lado = g_lado[vivos] * np.clip(1.75 * (1 - np.clip((u - 1) / 4.6, 0, 1) ** 2.2), 0.05, 2)
    inicio = np.array(LUGAR) + f * u[:, None] + l * lado[:, None]
    inicio[:, 2] = poses[:, 0] + np.tan(poses[:, 1]) * u * 0.6 + 0.15
    v = g_vel[vivos]
    fuerza = np.clip(0.55 + poses[:, 1] * -0.5, 0.35, 1.2)[:, None]
    vel = (f * v[:, :1] + l * (v[:, 1:2] * g_lado[vivos][:, None])) * fuerza
    vel[:, 2] = v[:, 2] * fuerza[:, 0]
    viento = np.array([0.8, -4.2, 0])
    for salto in (0.0, 0.010, 0.020):
        ee = (e - salto)[:, None]
        frena = (1 - np.exp(-1.1 * ee)) / 1.1
        p = inicio + vel * frena + viento * (ee - frena) * 0.8
        p[:, 2] -= 4.3 * ee[:, 0] ** 2
        puntos.append(p)
        radios.append(g_rad[vivos] * np.clip(1.25 - e / 1.7, 0.15, 1))
    # agua que el viento arranca de la cresta gigante
    ed = (c_edad + t) % 2.2
    ps = np.linspace(40, 170, 200)
    cx = c_x
    centro = OLA_LEJOS - 7.5 * t + 13 * ruido1(cx, 3.1)
    _, alto = ola_gigante(cx, centro, t)
    p = np.stack([cx, centro - 20.0 + dado_fijo, alto + 0.2], -1) + c_vel * ed[:, None]
    p[:, 2] -= 3.0 * ed ** 2
    puntos.append(p)
    radios.append(c_rad * np.clip(1.3 - ed / 2.0, 0.1, 1))
    return np.concatenate(puntos), np.concatenate(radios)


dado_fijo = dado.normal(0, 1.6, NC)
POSES = [pose_barco(i / FPS - 2) for i in range(int(8 * FPS))]

# ---------------- cielo y rayo ----------------
mundo = bpy.data.worlds.new("Cielo")
escena.world = mundo
mundo.use_nodes = True
nt = mundo.node_tree
fondo = next(n for n in nt.nodes if n.type == "BACKGROUND")
RAYO = Vector((62, 255, 0))


def cielo():
    c = nt.nodes.new("ShaderNodeTexCoord")
    mapa = nt.nodes.new("ShaderNodeMapping")
    mapa.inputs["Scale"].default_value = (2.0, 2.0, 5.5)
    ruido = nt.nodes.new("ShaderNodeTexNoise")
    ruido.inputs["Scale"].default_value = 1.6
    ruido.inputs["Detail"].default_value = 10
    ruido.inputs["Roughness"].default_value = 0.58
    ruido.inputs["Distortion"].default_value = 0.5
    rampa = nt.nodes.new("ShaderNodeMapRange")
    rampa.interpolation_type = "SMOOTHSTEP"
    rampa.inputs["From Min"].default_value = 0.33
    rampa.inputs["From Max"].default_value = 0.72
    rampa.inputs["To Min"].default_value = 0.22
    punto = nt.nodes.new("ShaderNodeVectorMath")
    punto.operation = "DOT_PRODUCT"
    punto.inputs[1].default_value = (RAYO + Vector((0, 0, 92))).normalized()
    halo = nt.nodes.new("ShaderNodeMath")
    halo.operation = "POWER"
    halo.inputs[1].default_value = 9.0
    noche, luz = nt.nodes.new("ShaderNodeMix"), nt.nodes.new("ShaderNodeMix")
    for m in (noche, luz):
        m.data_type = "RGBA"
        m.blend_type = "MULTIPLY"
        m.inputs[0].default_value = 1
    noche.inputs[7].default_value = (0.0075, 0.0125, 0.0190, 1)
    luz.inputs[7].default_value = (0, 0, 0, 1)
    suma = nt.nodes.new("ShaderNodeMix")
    suma.data_type = "RGBA"
    suma.blend_type = "ADD"
    suma.inputs[0].default_value = 1
    mult = nt.nodes.new("ShaderNodeMath")
    mult.operation = "MULTIPLY_ADD"
    mult.inputs[2].default_value = 0.0
    L = nt.links.new
    L(c.outputs["Generated"], mapa.inputs["Vector"])
    L(mapa.outputs["Vector"], ruido.inputs["Vector"])
    L(ruido.outputs["Fac"], rampa.inputs["Value"])
    L(c.outputs["Generated"], punto.inputs[0])
    L(punto.outputs["Value"], halo.inputs[0])
    L(halo.outputs[0], mult.inputs[0])
    L(rampa.outputs["Result"], mult.inputs[1])
    L(rampa.outputs["Result"], noche.inputs[6])
    L(mult.outputs[0], luz.inputs[6])
    L(noche.outputs[2], suma.inputs[6])
    L(luz.outputs[2], suma.inputs[7])
    L(suma.outputs[2], fondo.inputs["Color"])
    return luz.inputs[7], mapa


luz_cielo, mapa_cielo = cielo()
fondo.inputs["Strength"].default_value = 1.0

m_rayo = material("rayo", (0, 0, 0), 1, 0, (0.72, 0.82, 1.0), 0)
b_rayo = next(n for n in m_rayo.node_tree.nodes if n.type == "BSDF_PRINCIPLED")


def quebrar(a, b, desvio, nivel):
    if nivel == 0:
        return [a, b]
    medio = (a + b) / 2 + Vector(dado.normal(0, desvio, 3)) * Vector((1, 0.3, 0.6)).length / 1.2
    return quebrar(a, medio, desvio * 0.52, nivel - 1)[:-1] + quebrar(medio, b, desvio * 0.52, nivel - 1)


def rayo():
    piezas = []
    tronco = quebrar(RAYO + Vector((-26, 0, 176)), RAYO + Vector((6, 0, 4)), 9, 7)
    piezas.append((tronco, 0.42))
    for i in dado.choice(np.arange(12, 100), 9, replace=False):
        a = tronco[i]
        largo = dado.uniform(18, 52)
        b = a + Vector((dado.choice([-1, 1]) * largo * 0.8, 0, -largo * dado.uniform(0.4, 0.9)))
        rama = quebrar(a, b, largo * 0.10, 5)
        piezas.append((rama, 0.17))
        c = rama[len(rama) // 2]
        piezas.append((quebrar(c, c + Vector((dado.uniform(-14, 14), 0, -16)), 1.6, 4), 0.09))
    objetos = []
    for puntos, radio in piezas:
        o = tubo(puntos, radio, m_rayo)
        o.parent = None
        for i, q in enumerate(o.data.splines[0].points):
            q.radius = 1.0 - 0.65 * i / len(puntos)
        o.visible_glossy = True
        objetos.append(o)
    return objetos


rayos = rayo()
sol = lampara("SUN", (0, 0, 0), (0.66, 0.78, 1.0), 0)
sol.data.angle = math.radians(14)
sol.rotation_euler = (Vector((0, 0, 0)) - (RAYO + Vector((0, 0, 118)))).to_track_quat("-Z", "Y").to_euler()
relleno = lampara("SUN", (0, 0, 0), (0.42, 0.56, 0.78), 0.045)
relleno.data.angle = math.radians(40)
relleno.rotation_euler = Euler((math.radians(52), 0, math.radians(-28)))

# ---------------- camara ----------------
cam = bpy.data.cameras.new("Camara")
cam.lens = 34
cam.clip_end = 2000
o_cam = bpy.data.objects.new("Camara", cam)
escena.collection.objects.link(o_cam)
escena.camera = o_cam


def mover_camara(t):
    agua = sum(altura(0.0, 1.0, t + s) for s in (-0.5, -0.25, 0, 0.25, 0.5)) / 5
    n = lambda k: noise.noise(Vector((t * 1.4, k, 0)))
    o_cam.location = (0.4 + 0.12 * n(1), -4.5 + t * 0.25, agua * 0.75 + 3.3 + 0.12 * n(5))
    sube = math.radians(2.6 + 4.6 * suave(2.0, 4.2, t))
    o_cam.rotation_euler = (math.pi / 2 + sube + 0.012 * n(9), 0.03 * n(13) + 0.01, math.radians(1.5) + 0.012 * n(21))


# ---------------- render ----------------
r = escena.render
r.engine = "CYCLES"
r.resolution_x, r.resolution_y = 1920, 1080
r.resolution_percentage = ESCALA
r.image_settings.media_type = "MULTI_LAYER_IMAGE"
r.image_settings.file_format = "OPEN_EXR_MULTILAYER"
r.image_settings.color_depth = "16"
escena.view_layers[0].use_pass_z = True
cy = escena.cycles
cy.samples = MUESTRAS
cy.use_adaptive_sampling = True
cy.adaptive_threshold = 0.05
cy.use_denoising = True
cy.denoiser = "OPENIMAGEDENOISE"
cy.denoising_use_gpu = True
cy.max_bounces = 5
cy.sample_clamp_indirect = 4
cy.caustics_reflective = False
cy.caustics_refractive = False
prefs = bpy.context.preferences.addons["cycles"].preferences
prefs.compute_device_type = "OPTIX"
prefs.get_devices()
for d in prefs.devices:
    d.use = d.type == "OPTIX"
cy.device = "GPU"
r.use_persistent_data = True


def preparar(t):
    X, Y, Z, j, p = mar(GX, GY, t, SEP)
    me_mar.vertices.foreach_set("co", np.stack([X, Y, Z], -1).ravel())
    blanca = np.clip((0.62 - j) * 1.1, 0, 1) + 0.20
    blanca = np.maximum(blanca, np.clip((p - 0.72 - 0.10 * quebrada(GX * 1.7 + 40, t)) / 0.22, 0, 1) * 1.7)
    blanca += 0.30 * np.clip(p * 1.6, 0, 1)
    # estela y agua revuelta junto al casco
    rx, ry = X - LUGAR.x, Y - LUGAR.y
    largo = rx * FRENTE.x + ry * FRENTE.y
    lado = np.abs(-rx * FRENTE.y + ry * FRENTE.x)
    cerca = np.exp(-(np.maximum(lado - 1.5, 0) / 0.9) ** 2) * (np.abs(largo) < 6.5) * np.clip((6.5 - np.abs(largo)) / 1.5, 0, 1)
    estela = np.exp(-(lado / (1.6 + np.maximum(-largo - 5, 0) * 0.22)) ** 2) * (largo < -4.5) * np.exp((largo + 4.5) / 16)
    blanca += 0.75 * cerca + 0.75 * estela
    me_mar.attributes["espuma"].data.foreach_set("value", np.clip(blanca, 0, 1.4).astype(np.float32))
    cresta = np.clip((Z - 1.4) / 3.0, 0, 1) * 0.5 + np.clip((p - 0.55) / 0.4, 0, 1)
    me_mar.attributes["cresta"].data.foreach_set("value", np.clip(cresta, 0, 1).astype(np.float32))
    me_mar.attributes["gigante"].data.foreach_set("value", np.clip((p - 0.12) / 0.25, 0, 1).astype(np.float32))
    delgada = np.exp(-((p - 0.74) / 0.20) ** 2) * np.clip(0.55 + 0.35 * quebrada(GX * 0.5, t), 0.1, 1)
    labio = np.clip((p - 0.66) / 0.3, 0, 1)
    me_mar.attributes["labio"].data.foreach_set("value", labio.astype(np.float32))
    me_mar.attributes["delgada"].data.foreach_set("value", delgada.astype(np.float32))
    me_mar.update()
    rizos.inputs["W"].default_value = t * 1.1

    z, cabeceo, balanceo = POSES[int(round((t + 2) * FPS))]
    barco.location = (LUGAR.x, LUGAR.y, z)
    barco.rotation_euler = (Matrix.Rotation(RUMBO, 3, "Z") @ Matrix.Rotation(-cabeceo, 3, "Y") @ Matrix.Rotation(balanceo, 3, "X")).to_euler()

    puntos, radios = gotas(t)
    me_gotas.clear_geometry()
    me_gotas.vertices.add(len(puntos))
    me_gotas.vertices.foreach_set("co", puntos.astype(np.float32).ravel())
    a = me_gotas.attributes.get("radio") or me_gotas.attributes.new("radio", "FLOAT", "POINT")
    a.data.foreach_set("value", radios.astype(np.float32))
    me_gotas.update()

    luz = relampago(t)
    b_gotas.inputs["Emission Strength"].default_value = 0.42 * luz
    luz_cielo.default_value = (0.95 * luz, 1.25 * luz, 1.75 * luz, 1)
    mapa_cielo.inputs["Location"].default_value = (t * 0.02, -t * 0.03, 0)
    sol.data.energy = 2.3 * luz
    # antes del relampago la ola casi no se ve; despues ya no se puede ignorar
    vista = suave(1.9, 2.6, t)
    relleno.data.energy = 0.016 + 0.070 * vista + 0.85 * luz
    brillo_ola.default_value = 0.26 * luz + 0.003 * vista
    brillo_labio.default_value = 0.62 * luz + 0.018 * vista
    fuerza = 60 * luz if t < 3.0 else 0.0
    b_rayo.inputs["Emission Strength"].default_value = fuerza
    for o in rayos:
        o.hide_render = fuerza < 0.5
    mover_camara(t)


os.makedirs(CARPETA, exist_ok=True)
for cuadro in range(PRIMERO, ULTIMO + 1, PASO):
    ruta = os.path.join(CARPETA, "%04d.exr" % cuadro)
    if os.path.exists(ruta):
        continue
    reloj = time.time()
    preparar(cuadro / FPS)
    listo = time.time()
    r.filepath = ruta
    bpy.ops.render.render(write_still=True)
    print("CUADRO", cuadro, "preparar %.1f render %.1f" % (listo - reloj, time.time() - listo), flush=True)
