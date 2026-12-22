# Tiempos de la toma de prueba, iguales para los dos estilos.
import math

FPS = 30
CUADROS = 150


def suave(a, b, x):
    x = min(1.0, max(0.0, (x - a) / (b - a)))
    return x * x * (3 - 2 * x)


def pulso(t, inicio, fuerza, baja):
    if t < inicio:
        return 0.0
    return fuerza * math.exp(-(t - inicio) / baja)


# Luz del relampago: uno fuerte a los 1.9 s que descubre la ola y otro lejano al final.
def relampago(t):
    luz = max(pulso(t, 1.90, 0.55, 0.06), pulso(t, 2.06, 1.0, 0.30), pulso(t, 2.62, 0.45, 0.22))
    return max(luz, pulso(t, 4.15, 0.45, 0.07), pulso(t, 4.30, 0.75, 0.28))
