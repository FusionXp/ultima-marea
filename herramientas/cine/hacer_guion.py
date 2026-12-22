# Junta las imagenes de las tomas en una pagina: guion.html
import base64
import io
import os

from PIL import Image

AQUI = os.path.dirname(os.path.abspath(__file__))
FOTOS = os.path.join(AQUI, "../../pruebas/capturas/guion")

VIDEOS = [
    ("La tormenta", "46 s", "Antes, en negro: «Océano Pacífico Sur / 2 de marzo, 1:47 a.m.» y «El Gaviota llevaba seis días buscando un sonido que no debía existir.» Después, en negro: «Esa noche, por fin, lo escuchamos.»", [
        ("t1", "0–5 s", "El Gaviota, muy pequeño, sube y baja entre las olas. Un relámpago lejano prende las nubes por dentro.", ["Nico: Vamos, Gaviota... aguanta. Aguanta un poco más."]),
        ("t2", "5–10 s", "Nico al timón, de espaldas. El farol se mece, el limpiaparabrisas no alcanza.", []),
        ("t3", "10–14.5 s", "Bigotes escondido bajo el banco. Una taza rueda junto al charco.", ["Nico: Tranquilo, Bigotes. Quédate ahí abajo, no te muevas."]),
        ("t4", "14.5–23 s", "La radio. La aguja tiembla, la luz del dial falla y el micrófono cuelga del cordón.", ["Radio: ...Gaviota... ¿me copian?... perdemos su seña...", "Nico: ¡Aquí el Gaviota! ¡Mayday, mayday! ¡Nos está entrando agua!"]),
        ("t5", "23–27 s", "El barco se acuesta. El timón gira solo, vuelan los papeles y entra el agua.", ["Nico: ¡No, no, no! ¡Vuelve! ¡VUELVE!"]),
        ("t6", "27–32 s", "Un relámpago descubre la ola gigante.", ["Nico: ...Dios mío."]),
        ("t7", "32–36 s", "Toma quieta. Nico la ve venir detrás del vidrio y se le nota la cicatriz de la mejilla.", []),
        ("t8", "36–41 s", "La ola llena las ventanas. Bigotes se trepa al hombro de Nico.", ["Nico: ¡Bigotes! ¡Agárrate!"]),
        ("t9", "41–46 s", "La ola cae y la tinta se corre. La luz del barco es lo último que se apaga. Negro.", []),
    ]),
    ("El despertar", "17 s", "", [
        ("d1", "0–4 s", "Nico parpadea. Palmeras borrosas contra el cielo.", []),
        ("d2", "4–9 s", "Bigotes se asoma a su cara, lo mira y ladea la cabeza.", ["Nico: ...¿Bigotes? ...Estás vivo..."]),
        ("d3", "9–13 s", "Nico se incorpora. Alrededor están los restos del barco.", []),
        ("d4", "13–17 s", "Lo que ve Nico. La acuarela se borra y debajo aparece el juego. El último cuadro es igual a la primera vista de la partida. Esta imagen es la mitad del cambio.", []),
    ]),
    ("La Gran Marea", "7 s", "", [
        ("m1", "0–3 s", "El mar se fue. Peces y una lancha en el fondo seco, las aves huyen y una línea blanca aparece en el horizonte.", []),
        ("m2", "3–7 s", "Vuelve como una pared. Dentro del agua se ven los Ahogados, de pie. Lo de los Ahogados es idea mía: si no te gusta, los quito.", []),
    ]),
    ("El final", "19.5 s", "", [
        ("f1", "0–5 s", "El faro apagado, al caer la tarde. Nico y Bigotes lo miran.", ["Lía: Lo lograste. Mira el faro, Nico."]),
        ("f2", "5–10 s", "La lente se enciende sola. No hay nadie adentro.", ["Nico: Está encendido... pero nadie lo prendió."]),
        ("f3", "10–19.5 s", "La cámara se aleja y el rayo gira. En toda la orilla hay gente parada, mirando el faro. El agua lo borra todo. La gente en la orilla también es idea mía.", ["Lía: Nadie se va de esta isla sin que ella lo sepa.", "Lía: Mañana te diré quién soy. Por ahora... descansa."]),
    ]),
]

ESTILO = """
body { margin: 0; background: #12161c; color: #e9e2d2; font: 18px/1.5 Georgia, serif; }
main { max-width: 1100px; margin: auto; padding: 40px 20px 80px; }
h1 { font-size: 40px; margin: 0 0 8px; }
h2 { font-size: 30px; margin: 72px 0 8px; }
figure { margin: 28px 0 44px; }
img { width: 100%; display: block; }
figcaption { padding-top: 12px; }
b { color: #f0b657; }
.voz { display: block; font-style: italic; color: #b9cbd8; margin-top: 6px; }
"""


def foto(nombre):
    im = Image.open(os.path.join(FOTOS, nombre + ".png")).resize((1280, 720), Image.LANCZOS)
    caja = io.BytesIO()
    im.save(caja, "JPEG", quality=86)
    return "data:image/jpeg;base64," + base64.b64encode(caja.getvalue()).decode()


def pagina():
    h = ["<!DOCTYPE html><html lang='es'><meta charset='utf-8'><meta name='viewport' content='width=device-width'>"]
    h.append("<title>Guion de los videos</title><style>%s</style><main><h1>Última Marea: guion de los videos</h1>" % ESTILO)
    h.append("<p>Una imagen fija por toma. Los diálogos son subtítulos del juego, no van pintados en el video.</p>")
    for titulo, dura, nota, tomas in VIDEOS:
        h.append("<h2>%s (%s)</h2><p>%s</p>" % (titulo, dura, nota))
        for nombre, tiempo, pasa, voces in tomas:
            voz = "".join("<span class='voz'>%s</span>" % v for v in voces)
            h.append("<figure><img alt='Toma %s' src='%s'><figcaption><b>%s · %s</b> %s%s</figcaption></figure>" % (nombre.upper(), foto(nombre), nombre.upper(), tiempo, pasa, voz))
    return "\n".join(h) + "</main></html>"


open(os.path.join(AQUI, "guion.html"), "w", encoding="utf-8").write(pagina())
