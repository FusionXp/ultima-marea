# Prepara la forma final de la isla con las alturas del juego original.
# Solo cambia dos cosas del rio: la salida del lago y la llegada al mar.
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..")).replace("\\", "/") + "/"

import json
import numpy as np
from PIL import Image

CARPETA = RAIZ + "herramientas/isla/"
LADO = 681
ESCALA = 1.45
RIO = np.array([(-55, 15), (-80, 32), (-108, 38), (-135, 30), (-160, 40), (-190, 48), (-225, 52)], float) * ESCALA
LAGO = (-79.75, 21.75)
NIVEL_LAGO = 6.574


def leer(nombre):
    return np.fromfile(CARPETA + nombre + ".f32", "<f4").reshape(LADO, LADO)


def suave(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def medir_rio(x, z):
    """Distancia al rio y cuanto se ha avanzado por el (de 0 a 1)."""
    mejor, avance, camino = np.full(x.shape, 9999.0), np.zeros(x.shape), 0.0
    for a, b in zip(RIO, RIO[1:]):
        largo = np.linalg.norm(b - a)
        d = (b - a) / largo
        t = np.clip((x - a[0]) * d[0] + (z - a[1]) * d[1], 0, largo)
        lejos = np.hypot(x - a[0] - d[0] * t, z - a[1] - d[1] * t)
        cerca = lejos < mejor
        mejor = np.where(cerca, lejos, mejor)
        avance = np.where(cerca, camino + t, avance)
        camino += largo
    return mejor, avance / camino


def nivel_viejo(k):
    return 7.5 - 9.0 * k ** 0.8 + 0.9


def nivel_nuevo(k):
    bajada = suave((k - 0.42) / 0.17)
    return np.minimum(nivel_viejo(k), NIVEL_LAGO) * (1 - bajada) + 0.02 * bajada


def cambiar_rio(h, d, k):
    fondo = nivel_nuevo(k) - 0.55 - 0.35 * suave((k - 0.1) / 0.1)
    salida = (1 - suave((d - 2.5) / 5)) * (k > 0.012) * (1 - suave((k - 0.14) / 0.05))
    h = np.where(salida > 0, np.minimum(h, h * (1 - salida) + fondo * salida), h)
    baja = nivel_viejo(k) - nivel_nuevo(k)
    ancho = 8 + 12 * suave((k - 0.45) / 0.15)
    cuanto = baja * (1 - suave((d - 6) / ancho)) * (k > 0.4)
    return np.maximum(h - cuanto, np.minimum(h, -0.9))


def alisar(h, veces=3):
    for _ in range(veces):
        h = sum(np.roll(h, (a, b), (0, 1)) for a in range(-3, 4) for b in range(-3, 4)) / 49
    return h


def abrir_boca(h, d, k):
    """La llegada al mar queda como una orilla suave, sin lomos a los lados."""
    zona = suave((k - 0.50) / 0.05) * (1 - suave((k - 0.68) / 0.05)) * (1 - suave((d - 16) / 12))
    h = h * (1 - zona) + (alisar(h) - 0.15) * zona
    cauce = (1 - suave((d - 3) / 6)) * (k > 0.45)
    return np.where(cauce > 0, np.minimum(h, h * (1 - cauce) + (nivel_nuevo(k) - 0.95) * cauce), h)


def aplanar(h, x, z, centro, radio, alto):
    """Deja el suelo parejo debajo de una construccion."""
    cuanto = 1 - suave((np.hypot(x - centro[0], z - centro[1]) - radio) / 5)
    return h * (1 - cuanto) + alto * cuanto


def hacer_hueco(h, x, z, lugar):
    """Baja la tierra dentro de la cueva para que se pise el piso de roca."""
    zg = -z
    hacia = np.array([-lugar[0], -lugar[1]]) / np.hypot(*lugar)
    dentro = np.array([1.62, -13.0]) / np.hypot(1.62, 13)
    c = dentro @ hacia
    s = dentro[0] * hacia[1] - dentro[1] * hacia[0]
    dx, dz = x - lugar[0], zg - lugar[1]
    lx, lz = c * dx + s * dz, -s * dx + c * dz
    boca = np.hypot(lx, lz - 12)
    alto = h[boca < 1.5].mean()
    h = h * (1 - (1 - suave((boca - 3) / 4))) + alto * (1 - suave((boca - 3) / 4))
    cuarto = 1 - suave((np.hypot(lx - 1.6, lz + 1) - 6.0) / 1.5)
    tunel = (1 - suave((np.abs(lx - 1.4) - 3.0) / 1.0)) * (1 - suave((lz - 8.2) / 1.8)) * (lz > -1)
    h = h * (1 - tunel) + np.minimum(h, alto - 0.6) * tunel
    return h * (1 - cuarto) + np.minimum(h, alto - 2.4) * cuarto


def radio_lago(x, z, radios):
    angulo = np.arctan2(z - LAGO[1], x - LAGO[0]) % (2 * np.pi) / (2 * np.pi) * 64
    return np.interp(angulo, np.arange(65), radios + radios[:1]) * ESCALA


def pintar(h, x, z, agua):
    dz, dx = np.gradient(h)
    pendiente = np.degrees(np.arctan(np.hypot(dx, dz)))
    limite = 2.2 + leer("playa") * 1.2
    arena = 1 - suave((h - limite + 0.6) / 1.2)
    roca = suave((pendiente - 28) / 12)
    roca = np.maximum(roca, suave((h - 22) / 4) * suave((pendiente - 9) / 10 + leer("cima") - 0.6))
    tierra = suave((leer("manchas") - 0.45) / 0.2)
    tierra = np.maximum(tierra, suave((agua - h + 0.5) / 0.5))
    arena = arena * (1 - roca)
    resto = 1 - roca - arena
    capas = np.stack([resto * (1 - tierra), resto * tierra, roca], axis=2)
    return (np.clip(capas, 0, 1) * 255 + 0.5).astype(np.uint8)


def puntos_rio():
    lista = []
    for i in range(len(RIO) - 1):
        a, b = RIO[i], RIO[i + 1]
        pasos = int(np.ceil(np.linalg.norm(b - a) / 1.5))
        antes = RIO[i] - RIO[i - 1] if i else b - a
        for n in range(pasos):
            t = n / pasos
            p = a + (b - a) * t
            f = min(t * 3, 1)
            d = antes / np.linalg.norm(antes) * (1 - f) + (b - a) / np.linalg.norm(b - a) * f
            k = medir_rio(np.array([p[0]]), np.array([p[1]]))[1][0]
            if 0.05 < k < 0.6:
                lista.append([p[0], float(nivel_nuevo(k)), -p[1], d[0], -d[1]])
    return lista


z, x = np.mgrid[-340:341, -340:341].astype(float)
datos = json.load(open(CARPETA + "lugares_unity.json"))
d, k = medir_rio(x, z)
altura = abrir_boca(cambiar_rio(leer("alturas"), d, k), d, k)
altura = aplanar(altura, x, z, (21.75, -101.5), 6.5, 3.1)
for cueva in [(-161.75, 88), (8.25, -194.75)]:
    altura = hacer_hueco(altura, x, z, cueva)
agua = np.where((d < 7.5) & (k > 0.05) & (k < 0.6), nivel_nuevo(k), -99.0)
en_lago = np.hypot(x - LAGO[0], z - LAGO[1]) < radio_lago(x, z, datos["radios_lago"]) + 0.9
agua = np.where(en_lago, NIVEL_LAGO, agua)
capas = pintar(altura, x, z, agua)
altura[::-1].astype("<f4").tofile(CARPETA + "final_alturas.f32")
agua[::-1].astype("<f4").tofile(CARPETA + "final_agua.f32")
ruta = RAIZ + "texturas/isla/mezcla_suelo.png"
Image.fromarray(capas[::-1]).save(ruta)
with open(ruta + ".import", "w") as f:
    f.write('[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[params]\n\ncompress/mode=0\nmipmaps/generate=true\ndetect_3d/compress_to=0\n')
json.dump(puntos_rio(), open(CARPETA + "rio.json", "w"))
cambio = np.abs(altura - leer("alturas")) > 0.05
print("celdas cambiadas", cambio.sum(), "de", LADO * LADO, "| mayor cambio", round(float(np.abs(altura - leer("alturas")).max()), 2))
