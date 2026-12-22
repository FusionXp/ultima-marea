# Cuero, pagina escrita y portada del expediente. Correr desde la carpeta del proyecto.
import numpy as np, re
from PIL import Image, ImageDraw, ImageFont, ImageFilter
rng = np.random.default_rng(1974)
SALIDA = "texturas/historia/"

def ruido(n, celdas):
    a = Image.fromarray((rng.random((celdas, celdas)) * 255).astype("uint8")).resize((n, n), Image.BICUBIC)
    return np.asarray(a, dtype=float) / 255

def manchas(n):
    return sum(ruido(n, c) * p for c, p in ((4, .4), (9, .25), (30, .2), (120, .15)))

def normal(alto, fuerza):
    dy, dx = np.gradient(alto)
    v = np.dstack([-dx * fuerza, dy * fuerza, np.ones_like(alto)])
    v /= np.linalg.norm(v, axis=2, keepdims=True)
    return Image.fromarray(((v * .5 + .5) * 255).astype("uint8"))

def cuero():
    n = 512
    grano = ruido(n, 170) * .6 + ruido(n, 90) * .4
    m = manchas(n)
    c = np.array([92, 54, 32]) * (0.55 + m[..., None] * .8) * (0.85 + grano[..., None] * .3)
    Image.fromarray(np.clip(c, 0, 255).astype("uint8")).save(SALIDA + "cuero_color.jpg", quality=92)
    normal(grano * .7 + m, 5).save(SALIDA + "cuero_normal.jpg", quality=92)

def papel(ancho, alto, tono):
    m = np.asarray(Image.fromarray((manchas(512) * 255).astype("uint8")).resize((ancho, alto), Image.BICUBIC), dtype=float) / 255
    c = np.array(tono) * (0.72 + m[..., None] * .5)
    y, x = np.mgrid[0:alto, 0:ancho]
    orilla = np.minimum(np.minimum(x, ancho - x) / ancho, np.minimum(y, alto - y) / alto)
    c *= (0.7 + 0.3 * np.clip(orilla * 14, 0, 1))[..., None]
    return Image.fromarray(np.clip(c, 0, 255).astype("uint8"))

def pagina():
    historia = open("scripts/textos.gd", encoding="utf-8").read()
    texto = re.search(r'"(No hay pájaros.*?)",\n', historia).group(1).replace("\\n", "\n")
    img = papel(720, 1020, (226, 208, 170))
    d = ImageDraw.Draw(img)
    letra = ImageFont.truetype("interfaz/Kalam-Regular.ttf", 40)
    y = 70
    for parrafo in texto.split("\n"):
        linea = ""
        for palabra in parrafo.split(" ") + [None]:
            if palabra is None or d.textlength(linea + " " + palabra, font=letra) > 580:
                d.text((75 + rng.integers(-3, 4), y), linea.strip(), font=letra, fill=(44, 38, 52))
                y += 48
                linea = ""
            linea += " " + (palabra or "")
    img.filter(ImageFilter.GaussianBlur(.6)).save(SALIDA + "pagina_color.jpg", quality=92)

def expediente():
    img = papel(720, 1020, (206, 176, 118))
    d = ImageDraw.Draw(img)
    f = lambda t: ImageFont.truetype("interfaz/BarlowSemiCondensed-SemiBold.ttf", t)
    d.rectangle((90, 190, 630, 420), fill=(232, 222, 196), outline=(70, 60, 50), width=3)
    d.text((360, 250), "PROYECTO ALCYONE", font=f(58), fill=(40, 36, 34), anchor="mm")
    d.text((360, 340), "Expediente 7", font=f(52), fill=(40, 36, 34), anchor="mm")
    sello = Image.new("RGBA", (560, 150), (0, 0, 0, 0))
    s = ImageDraw.Draw(sello)
    s.rectangle((6, 6, 553, 143), outline=(150, 28, 24, 210), width=9)
    s.text((280, 74), "CLASIFICADO", font=f(92), fill=(150, 28, 24, 210), anchor="mm")
    sello = sello.rotate(14, expand=True, resample=Image.BICUBIC)
    img.paste(sello, (80, 600), sello)
    img.save(SALIDA + "expediente_color.jpg", quality=92)

cuero(); pagina(); expediente()
