# Mezcla el sonido de cada video, hace el master en MP4 y el .ogv que lee Godot.
# python sonido.py carpeta_de_cuadros tormenta
# python sonido.py --cambiar carpeta tormenta   (solo el sonido, sin tocar la imagen)
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "../..")).replace("\\", "/") + "/"
# Copia del proyecto de Unity, al lado de este.
ORIGINAL = RAIZ + "../UltimaMarea/"

import os
import subprocess
import sys
import wave

import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
VIDEOS = os.path.join(AQUI, "../../videos")
ORIGEN = ORIGINAL + "Assets/Resources/Sonidos/"
PROPIOS = os.path.join(AQUI, "../../sonidos/")
HZ = 48000

# Cuanto se baja cada video al final, para que ninguno grite.
NIVEL = {"tormenta": 0.62, "despertar": 1.0, "marea": 0.62, "final": 1.2}

DURA = {"tormenta": 46.0, "despertar": 17.0, "marea": 7.0, "final": 19.5}

# archivo, desde que segundo se lee, cuando entra, cuanto dura, volumen en dB, entrada y salida suaves, corte de agudos
PISTAS = {
    "tormenta": [
        # 1 el barco de lejos
        ("mar_tormenta.mp3", 4, 0.0, 5.3, -20, 0.8, 0.5, 0), ("tormenta_lluvia.mp3", 3, 0.0, 5.3, -24, 0.8, 0.5, 0),
        ("viento_tormenta.mp3", 1, 0.0, 5.5, -29, 0.8, 0.8, 3000), ("trueno_lejos.mp3", 0, 1.0, 6, -20, 0.02, 2, 0), ("trueno_profundo.mp3", 0, 3.75, 7, -20, 0.02, 3, 0),
        # 2 a 5 dentro de la cabina
        ("lluvia_techo.mp3", 5, 4.8, 22.3, -27, 0.4, 0.3, 0), ("lluvia_vidrio.mp3", 2, 4.8, 22.3, -30, 0.4, 0.3, 0),
        ("mar_tormenta.mp3", 20, 4.8, 22.3, -27, 0.4, 0.3, 700), ("barco_madera.mp3", 1.5, 4.9, 22.3, -23, 0.4, 0.5, 0),
        ("trueno_cerca.mp3", 0.3, 7.45, 6, -17, 0.01, 2.5, 0), ("ola_golpe_metal.mp3", 0, 9.3, 4, -24, 0.02, 1, 0),
        ("lata_cae.mp3", 0, 10.9, 1.4, -30, 0.01, 0.2, 0), ("gato_miedo.mp3", 0, 12.95, 1.4, -21, 0.01, 0.2, 0), ("trueno_cerca.mp3", 0.3, 12.75, 6, -20, 0.01, 2.5, 0),
        ("radio_estatica.mp3", 3, 14.5, 7.8, -27, 0.15, 0.05, 0), ("radio_estatica.mp3", 15, 18.9, 3.4, -24, 0.3, 0.05, 0),
        ("ola_impacto.mp3", 0, 18.6, 5, -21, 0.02, 1.5, 0), ("madera_cruje.mp3", 0, 21.9, 1, -20, 0.01, 0.1, 0),
        # 5 el barco se acuesta
        ("tablas_caen.mp3", 0, 23.3, 1.7, -18, 0.01, 0.2, 0), ("metal_cae.mp3", 0, 23.9, 1.3, -20, 0.01, 0.1, 0), ("papeles_viento.mp3", 0, 23.2, 4, -25, 0.1, 0.6, 0),
        ("ola_golpe_metal.mp3", 0, 23.0, 4, -17, 0.01, 0.5, 0), ("chapuzon.mp3", 0, 24.2, 1.7, -19, 0.02, 0.2, 0), ("rio.mp3", 5, 24.0, 3.1, -24, 1.0, 0.2, 0),
        ("madera_cruje.mp3", 0, 25.3, 1, -18, 0.01, 0.1, 0), ("esfuerzo.mp3", 0, 25.9, 1.1, -22, 0.01, 0.1, 0), ("trueno_cerca.mp3", 0.3, 25.4, 4, -19, 0.01, 2, 0),
        # 6 la ola: primero casi silencio
        ("viento.mp3", 8, 26.9, 5.3, -27, 0.4, 0.4, 0), ("tormenta_lluvia.mp3", 12, 26.9, 5.3, -31, 0.4, 0.3, 0),
        ("trueno_cerca.mp3", 0.3, 27.95, 8, -13, 0.01, 3, 0), ("trueno_profundo.mp3", 0, 28.1, 9, -16, 0.02, 3, 0), ("olas_fuertes.mp3", 6, 28.2, 4.0, -20, 1.5, 0.4, 500), ("trueno_cerca.mp3", 0.3, 30.3, 5, -18, 0.01, 2, 0),
        # 7 Nico la mira
        ("lluvia_vidrio.mp3", 8, 31.8, 4.4, -27, 0.3, 0.3, 0), ("olas_fuertes.mp3", 12, 31.8, 4.4, -23, 0.5, 0.3, 300), ("trueno_profundo.mp3", 2, 34.35, 5, -20, 0.02, 2, 0),
        # 8 la ola tapa los vidrios
        ("olas_fuertes.mp3", 16, 35.8, 5.6, -17, 1.8, 0.3, 1400), ("barco_madera.mp3", 12, 35.8, 5.2, -21, 0.2, 0.2, 0), ("gato_miedo.mp3", 0, 36.5, 1.4, -20, 0.01, 0.2, 0),
        ("tormenta_whoosh.mp3", 0, 38.6, 4, -18, 1.0, 0.8, 0), ("madera_cruje.mp3", 0, 39.5, 1, -17, 0.01, 0.1, 0), ("ola_impacto.mp3", 0, 40.1, 4, -16, 0.05, 1, 0),
        # 9 cae
        ("mar_bravo.mp3", 10, 40.9, 4.4, -16, 0.2, 2.6, 0), ("ola_impacto.mp3", 0, 42.2, 3.6, -12, 0.03, 1.6, 0), ("ola_golpe_metal.mp3", 0, 42.35, 3.5, -16, 0.01, 1.5, 0), ("trueno_profundo.mp3", 0, 42.2, 3.8, -16, 0.05, 2.2, 600),
    ],
    "despertar": [
        ("olas_cerca.mp3", 2, 0.0, 3.6, -34, 0.6, 1.0, 500), ("olas_cerca.mp3", 5, 2.7, 14.3, -26, 1.2, 1.2, 0), ("selva_aves.mp3", 4, 3.0, 14.0, -33, 1.5, 1.2, 0),
        ("tos.mp3", 0, 1.6, 2.8, -28, 0.05, 0.3, 1800), ("gaviotas.mp3", 0, 3.4, 9, -33, 0.5, 2, 0),
        ("gato_atencion.mp3", 0, 4.6, 0.7, -21, 0.01, 0.1, 0), ("gato_ronroneo.mp3", 0, 6.4, 3.4, -26, 0.2, 0.4, 0), ("gato_dulce.mp3", 0, 8.2, 0.9, -23, 0.01, 0.1, 0),
        ("esfuerzo.mp3", 0, 9.4, 1.1, -26, 0.01, 0.2, 0), ("paso_pasto.mp3", 0, 10.0, 0.6, -28, 0.01, 0.1, 0), ("brisa_arboles.mp3", 1, 9.0, 8, -32, 1, 1.5, 0), ("ola_suave.mp3", 0, 13.0, 4, -26, 0.3, 1, 0),
    ],
    "marea": [
        ("viento.mp3", 5, 0.0, 3.6, -28, 0.3, 0.6, 0), ("gaviotas.mp3", 0, 0.1, 3.4, -25, 0.1, 0.6, 0), ("trueno_rumor.mp3", 3, 0.0, 6.8, -20, 1.6, 0.8, 250),
        ("olas_fuertes.mp3", 6, 0.8, 6.0, -19, 2.6, 0.7, 900), ("tormenta_whoosh.mp3", 0, 3.3, 3.4, -20, 1.2, 0.6, 0), ("mar_bravo.mp3", 12, 2.9, 4.0, -16, 0.9, 0.8, 0), ("ola_impacto.mp3", 0, 5.2, 1.8, -12, 0.03, 0.9, 0),
    ],
    "final": [
        ("viento.mp3", 12, 0.0, 19.5, -31, 1.0, 3.0, 0), ("olas_rocas.mp3", 8, 0.0, 5.4, -29, 1.0, 0.6, 0), ("olas_rocas.mp3", 20, 9.6, 9.6, -28, 1.0, 3.0, 0),
        ("madera_cruje.mp3", 0, 5.6, 1, -30, 0.01, 0.2, 0), ("@golpe.wav", 0, 6.05, 0.3, -27, 0.0, 0.1, 0), ("@golpe.wav", 0, 6.48, 0.3, -24, 0.0, 0.1, 0),
        ("trueno_lejos.mp3", 0, 6.6, 9, -24, 0.3, 4, 0), ("trueno_rumor.mp3", 8, 6.5, 4.0, -26, 1.2, 1.0, 180), ("ola_suave.mp3", 0, 16.4, 3.1, -25, 0.8, 1.0, 0),
    ],
}


def ffmpeg(*partes, **mas):
    return subprocess.run(["ffmpeg", "-v", "error", "-y", *partes], check=True, **mas)


def leer(archivo, desde, dura, agudos):
    ruta = PROPIOS + archivo[1:] if archivo[0] == "@" else ORIGEN + archivo
    filtro = ["-af", "lowpass=f=%d,lowpass=f=%d" % (agudos, agudos)] if agudos else []
    r = ffmpeg("-ss", str(desde), "-t", str(dura), "-i", ruta, *filtro, "-ar", str(HZ), "-ac", "2", "-f", "f32le", "-", stdout=subprocess.PIPE)
    return np.frombuffer(r.stdout, np.float32).reshape(-1, 2).copy()


def fuerza(s):
    """El volumen del pedacito mas fuerte, para emparejar grabaciones muy distintas."""
    n = min(len(s), int(0.4 * HZ))
    suma = np.cumsum(np.concatenate([[0], (s ** 2).mean(1)]).astype(np.float64))
    return decibeles(np.sqrt((suma[n:] - suma[:-n]).max() / n))


def decibeles(x):
    return 20 * np.log10(max(float(x), 1e-6))


def mezclar(video, salida):
    total = np.zeros((int(DURA[video] * HZ), 2), np.float32)
    for archivo, desde, entra, dura, db, sube, baja, agudos in PISTAS[video]:
        s = leer(archivo, desde, dura, agudos)
        s *= 10 ** ((db - fuerza(s)) / 20)
        t = np.arange(len(s)) / HZ
        s *= np.clip(np.minimum((t + 1e-4) / max(sube, 1e-3), (len(s) / HZ - t) / max(baja, 1e-3)), 0, 1)[:, None].astype(np.float32)
        a = int(entra * HZ)
        s = s[:len(total) - a]
        total[a:a + len(s)] += s
    n = int(0.05 * HZ)
    total[-n:] *= np.linspace(1, 0, n)[:, None]
    total = np.tanh(total * 1.9) * NIVEL[video]
    pico = np.abs(total).max()
    print(video, "pico %.2f, fuerte %.1f dB" % (pico, fuerza(total)))
    with wave.open(salida, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(HZ)
        w.writeframes((np.clip(total, -0.98, 0.98) * 32767).astype("<i2").tobytes())


def montar(cuadros, video):
    sonido = os.path.join(cuadros, video + ".wav")
    master = os.path.join(VIDEOS, "master", video + ".mp4")
    mezclar(video, sonido)
    ffmpeg("-framerate", "30", "-i", os.path.join(cuadros, video, "%04d.jpg"), "-i", sonido,
           "-vf", "scale=in_range=pc:out_color_matrix=bt709:out_range=tv,format=yuv420p", "-c:v", "libx264", "-crf", "14", "-preset", "medium",
           "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-c:a", "aac", "-b:a", "256k", master)
    ffmpeg("-i", master, "-q:v", "6", "-q:a", "6", "-g:v", "64", os.path.join(VIDEOS, video + ".ogv"))


def cambiar_sonido(carpeta, video):
    sonido = os.path.join(carpeta, video + ".wav")
    mezclar(video, sonido)
    for ruta, codec in ((os.path.join(VIDEOS, "master", video + ".mp4"), ["-c:a", "aac", "-b:a", "256k"]), (os.path.join(VIDEOS, video + ".ogv"), ["-q:a", "6"])):
        nuevo = ruta[:-4] + "_nuevo" + ruta[-4:]
        ffmpeg("-i", ruta, "-i", sonido, "-map", "0:v", "-map", "1:a", "-c:v", "copy", *codec, nuevo)
        os.replace(nuevo, ruta)


if __name__ == "__main__":
    if sys.argv[1] == "--solo-sonido":
        for v in DURA:
            mezclar(v, os.path.join(sys.argv[2], v + ".wav"))
    elif sys.argv[1] == "--cambiar":
        cambiar_sonido(sys.argv[2], sys.argv[3])
    else:
        montar(sys.argv[1], sys.argv[2])
