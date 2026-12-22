# Revela los cuadros EXR del estilo A: niebla, lluvia, resplandor, color y grano.
# blender -b --factory-startup -P revelar_a.py -- entrada salida primero ultimo
import math
import os
import sys

import numpy as np
import OpenImageIO as oiio

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from toma import FPS, relampago

args = sys.argv[sys.argv.index("--") + 1:]
ENTRADA, SALIDA, PRIMERO, ULTIMO = args[0], args[1], int(args[2]), int(args[3])
os.makedirs(SALIDA, exist_ok=True)


def leer(ruta):
    color = oiio.ImageBuf(ruta, 0, 0).get_pixels(oiio.FLOAT)[..., :3]
    lejos = oiio.ImageBuf(ruta, 1, 0).get_pixels(oiio.FLOAT)[..., 0]
    return color, lejos


def borroso(img, sigma):
    m = int(sigma * 3) + 1      # margen, para que el brillo no de la vuelta por el borde
    lados = ((m, m), (m, m)) + ((0, 0),) * (img.ndim - 2)
    return borroso_plano(np.pad(img, lados, mode="edge"), sigma)[m:-m, m:-m]


def borroso_plano(img, sigma):
    h, w = img.shape[:2]
    fy = np.fft.fftfreq(h)[:, None]
    fx = np.fft.rfftfreq(w)[None]
    filtro = np.exp(-2 * (math.pi * sigma) ** 2 * (fx ** 2 + fy ** 2))
    if img.ndim == 3:
        filtro = filtro[..., None]
    return np.fft.irfft2(np.fft.rfft2(img, axes=(0, 1)) * filtro, s=(h, w), axes=(0, 1)).astype(np.float32)


def rayas(h, w, cantidad, largo, grueso, angulo, semilla):
    """Capa de lluvia: cada gota es una raya corta y suave."""
    dado = np.random.default_rng(semilla)
    capa = np.zeros((h, w), np.float32)
    x0 = dado.uniform(-0.1 * w, 1.1 * w, cantidad)
    y0 = dado.uniform(-0.1 * h, 1.05 * h, cantidad)
    l = largo * h * dado.uniform(0.5, 1.5, cantidad)
    brillo = dado.uniform(0.25, 1.0, cantidad) ** 1.6
    a = angulo + dado.normal(0, 0.035, cantidad)
    pasos = int(largo * h * 1.5)
    s = np.linspace(0, 1, pasos)[:, None]
    xs = x0 + np.sin(a) * l * s
    ys = y0 + np.cos(a) * l * s
    peso = np.sin(s * math.pi) * brillo * (l / pasos)
    xi, yi = np.floor(xs).astype(int), np.floor(ys).astype(int)
    fx = xs - xi
    for dx, p in ((0, 1 - fx), (1, fx)):
        ok = (xi + dx >= 0) & (xi + dx < w) & (yi >= 0) & (yi < h)
        np.add.at(capa, (yi[ok], xi[ok] + dx), (peso * p)[ok])
    return borroso(capa, grueso * h / 1080)


def agx(x):
    """Curva de pelicula: aguanta los blancos del rayo sin quemarlos."""
    a, b, c, d, e = 2.51, 0.03, 2.43, 0.59, 0.14
    return np.clip((x * (a * x + b)) / (x * (c * x + d) + e), 0, 1)


for cuadro in range(PRIMERO, ULTIMO + 1):
    ruta = os.path.join(ENTRADA, "%04d.exr" % cuadro)
    if not os.path.exists(ruta):
        continue
    t = cuadro / FPS
    luz = relampago(t)
    img, z = leer(ruta)
    h, w = z.shape
    e = h / 1080
    cielo = z > 1e5
    z = np.where(cielo, 420, z)
    # niebla de lluvia y espuma, que se enciende con el rayo
    yy = np.linspace(0, 1, h)[:, None]
    xx = np.linspace(0, 1, w)[None]
    cerca_rayo = np.exp(-(((xx - 0.66) / 0.34) ** 2 + ((yy - 0.30) / 0.45) ** 2))
    niebla = 1 - np.exp(-np.maximum(z - 14, 0) / 430)
    niebla = np.where(cielo, niebla * 0.55, niebla)[..., None]
    base = np.array([0.0068, 0.0105, 0.0150])
    rayo = np.array([0.17, 0.23, 0.32]) * luz * (0.25 + 0.9 * cerca_rayo[..., None])
    img = img * (1 - niebla) + (base + rayo) * niebla
    # lluvia: brilla donde hay luz detras o cerca del barco
    fondo = borroso(img, 26 * e)
    ang = 0.30 + 0.03 * math.sin(t * 1.3)
    lejos_ = rayas(h, w, int(5200 * e * e * 1.0) + 1500, 0.05, 0.55, ang, cuadro * 3)
    media = rayas(h, w, 1500, 0.11, 0.9, ang * 1.05, cuadro * 3 + 1)
    cerca = rayas(h, w, 170, 0.30, 2.2, ang * 1.12, cuadro * 3 + 2)
    lluvia = (0.42 * lejos_ + 0.55 * media + 0.9 * cerca)[..., None]
    img = img + lluvia * (fondo * 0.85 + np.array([0.006, 0.0085, 0.011]) + np.array([0.05, 0.062, 0.08]) * luz)
    # resplandor de las lamparas y del rayo
    fuerte = np.minimum(np.maximum(img - 0.55, 0), 12)
    brillo = borroso(fuerte, 5 * e) * 0.35 + borroso(fuerte, 22 * e) * 0.22 + borroso(fuerte, 85 * e) * 0.14
    img = np.maximum(img + brillo, 0)
    # color: sombras frias, luces calidas, y vinieta
    img = img * 2.05
    gris = img.mean(-1, keepdims=True)
    img = gris + (img - gris) * 1.06
    r2 = ((xx - 0.5) ** 2 * 1.15 + (yy - 0.5) ** 2)[..., None]
    img = img * (1 - 0.75 * r2)
    img = agx(img) ** (1 / 2.2)
    img = img + np.array([0.004, 0.010, 0.016]) * (1 - img)
    grano = np.random.default_rng(cuadro).normal(0, 1, (h, w)).astype(np.float32)
    grano = grano * 0.55 + borroso(grano, 0.8) * 1.1
    img = img + grano[..., None] * 0.012 * (1.1 - img)
    out = oiio.ImageBuf(oiio.ImageSpec(w, h, 3, "uint8"))
    out.set_pixels(oiio.ROI(), np.ascontiguousarray(np.clip(img, 0, 1).astype(np.float32)))
    out.write(os.path.join(SALIDA, "%04d.png" % cuadro))
    print("REVELADO", cuadro, flush=True)
