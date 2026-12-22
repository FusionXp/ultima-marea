# Junta los cuadros con el sonido: hace el master en MP4 y el .ogv que lee Godot.
# python montar.py carpeta_de_cuadros tormenta_a
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "../..")).replace("\\", "/") + "/"
# Copia del proyecto de Unity, al lado de este.
ORIGINAL = RAIZ + "../UltimaMarea/"

import os
import subprocess
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
VIDEOS = os.path.join(AQUI, "../../videos")
SONIDOS = ORIGINAL + "Assets/Resources/Sonidos/"

# archivo, desde que segundo se lee, cuando entra (s), volumen, corte de agudos (Hz)
PISTAS = [
    ("mar_tormenta.mp3", 4, 0.0, 0.85, 20000),
    ("tormenta_lluvia.mp3", 3, 0.0, 1.00, 20000),
    ("viento_tormenta.mp3", 2, 0.0, 0.28, 3000),
    ("barco_madera.mp3", 1.5, 0.2, 0.90, 20000),
    ("ola_impacto.mp3", 0, 0.70, 0.38, 20000),
    ("trueno_cerca.mp3", 0.3, 2.05, 1.30, 20000),
    ("trueno_profundo.mp3", 0, 2.15, 0.75, 20000),
    ("ola_impacto.mp3", 0, 3.00, 0.30, 20000),
    ("olas_fuertes.mp3", 6, 2.40, 0.90, 900),
    ("trueno_lejos.mp3", 0, 4.45, 0.30, 20000),
]


def ffmpeg(*partes):
    subprocess.run(["ffmpeg", "-v", "error", "-y", *partes], check=True)


def mezclar(salida):
    entradas, filtros, nombres = [], [], ""
    for i, (archivo, desde, entra, volumen, agudos) in enumerate(PISTAS):
        entradas += ["-ss", str(desde), "-t", "5", "-i", SONIDOS + archivo]
        filtros.append(
            f"[{i}]aresample=48000,aformat=channel_layouts=stereo,lowpass=f={agudos},"
            f"afade=t=in:d=0.04,volume={volumen},adelay={int(entra * 1000)}:all=1[p{i}]")
        nombres += f"[p{i}]"
    filtros.append(
        f"{nombres}amix=inputs={len(PISTAS)}:normalize=0:duration=longest,apad,atrim=0:5,"
        "alimiter=limit=0.89:level=0,afade=t=in:d=0.25,afade=t=out:st=4.45:d=0.55[m]")
    ffmpeg(*entradas, "-filter_complex", ";".join(filtros), "-map", "[m]", salida)


def montar(cuadros, nombre):
    sonido = os.path.join(cuadros, "sonido.wav")
    master = os.path.join(VIDEOS, "master", nombre + ".mp4")
    mezclar(sonido)
    ffmpeg("-framerate", "30", "-i", os.path.join(cuadros, "%04d.png"), "-i", sonido,
           "-vf", "scale=out_color_matrix=bt709:out_range=tv,format=yuv420p",
           "-c:v", "libx264", "-crf", "14", "-preset", "slow",
           "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709",
           "-c:a", "aac", "-b:a", "256k", "-t", "5", master)
    ffmpeg("-i", master, "-q:v", "8", "-q:a", "6", "-g:v", "64", os.path.join(VIDEOS, nombre + ".ogv"))


if __name__ == "__main__":
    montar(sys.argv[1], sys.argv[2])
