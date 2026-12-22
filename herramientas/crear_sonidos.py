# Golpe, crujido, recoger y fabricar: las mismas formulas de Sonidos.cs, guardadas una vez como archivo.
import math, random, struct, wave
FS = 44100
random.seed(7)
R = lambda: random.uniform(-1, 1)

def guardar(nombre, d, pico):
    m = max(abs(x) for x in d)
    with wave.open("sonidos/%s.wav" % nombre, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(FS)
        w.writeframes(b"".join(struct.pack("<h", int(x / m * pico * 32000)) for x in d))

def golpe():
    d, fase = [], 0
    for i in range(int(0.3 * FS)):
        t = i / FS
        fase += 2 * math.pi * (90 + 120 * math.exp(-t * 30)) / FS
        d.append(math.sin(fase) * math.exp(-t * 14) + R() * math.exp(-t * 60) * 0.6)
    guardar("golpe", d, 0.9)

def arbol():
    d, y = [], 0
    for i in range(int(1.6 * FS)):
        t = i / FS
        y += 0.1 * (R() - y)
        cruje = R() * math.exp(-t * 4) * (1 if math.sin(t * 90) > 0.6 else 0.2) * 0.5
        d.append(cruje + y * math.exp(-t * 2))
    guardar("arbol_cruje", d, 0.8)

def barrido(nombre, a, b, dur):
    d, fase = [], 0
    n = int(dur * FS)
    for i in range(n):
        k = i / n
        fase += 2 * math.pi * (a + (b - a) * k) / FS
        d.append(math.sin(fase) * (1 - k) * min(1, k * 20))
    guardar(nombre, d, 0.5)

def comer():
    d = [0.0] * int(0.5 * FS)
    for ini in (0, 0.15, 0.3):
        for i in range(int(0.08 * FS)):
            d[int(ini * FS) + i] += R() * math.exp(-i / FS * 40)
    guardar("comer", d, 0.7)

def beber():
    d = [0.0] * int(0.7 * FS)
    for g in range(3):
        fase = 0
        for i in range(int(0.12 * FS)):
            t = i / FS
            fase += 2 * math.pi * (250 + t * 1500) / FS
            d[int(g * 0.22 * FS) + i] += math.sin(fase) * math.sin(math.pi * t / 0.12)
    guardar("beber", d, 0.6)

def fuego():
    n, extra = 6 * FS, FS
    d, y = [], 0
    for i in range(n + extra):
        y += 0.06 * (R() - y)
        d.append(y * 0.6)
    for c in range(40):
        a = int(random.random() * (len(d) - 400))
        for i in range(300):
            d[a + i] += R() * math.exp(-i / 40) * 0.8
    for i in range(extra):
        k = i / extra
        d[i] = d[i] * k + d[n + i] * (1 - k)
    guardar("fuego", d[:n], 0.6)

golpe(); arbol(); barrido("recoger", 520, 1040, 0.12); barrido("fabricar", 330, 660, 0.35)
comer(); beber(); fuego()
barrido("pitido", 1180, 1180, 0.09)
