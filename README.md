![Una antorcha en la mano de Nico y el faro al anochecer](docs/portada.jpg)

# Última Marea

Juego de supervivencia en primera persona, con historia, hecho en Godot 4.

Nico naufraga con su gato Bigotes cuando su barco, *El Gaviota*, se hunde en una tormenta. Despierta en una isla donde la marea sube cada vez más. Tiene que sobrevivir, descubrir qué pasó ahí y pedir ayuda desde el faro.

**[Página del juego](https://fusionxp.github.io/ultima-marea/)** · **[Descargar la demo para Windows](https://github.com/FusionXp/ultima-marea/releases/tag/v0.1-demo)**

## Estado

Es una **demo jugable**: el Acto I completo, desde la tormenta hasta el faro. La historia termina ahí por ahora.

- Una isla con playas, río, lago, selva, manglar, cuevas, un búnker y un faro
- Hambre, sed, calor y vida, con día y noche, clima y mareas
- Fabricas hacha, antorcha, fogata, refugio y radio
- Bigotes pasea, caza cangrejos y te guía hacia lo que falta por encontrar
- Diarios que se pierden si el agua llega antes que tú
- Cuatro cinemáticas en tinta y acuarela
- La partida se guarda sola al dormir y al cumplir un objetivo

## Cómo jugar

1. Descarga el `.zip` y descomprímelo.
2. Abre `UltimaMarea.exe`. No hay que instalar nada.

Windows puede avisar que protegió tu PC porque el programa no está firmado. Para abrirlo, elige **Más información** y luego **Ejecutar de todas formas**.

Para comprobar que el archivo es el original, su SHA-256 es:

```
8ec81f6712ed93ad3ccb9dcd7439350a71e3e3ff8553748b7327abf302337a18
```

| Tecla | Acción |
|---|---|
| WASD | Caminar |
| Mouse | Mirar |
| Shift | Correr |
| Espacio | Saltar, nadar hacia arriba y pasar las cinemáticas |
| E | Recoger, comer, leer y usar |
| Clic izquierdo | Talar con el hacha |
| Tab | Fabricar |
| F | Encender o apagar la antorcha |
| Q | Pedirle a Bigotes que te guíe |
| R | Rastrear la señal con la radio |
| Esc | Pausa y ajustes |

## Requisitos

- Windows de 64 bits
- Tarjeta gráfica compatible con Vulkan
- Unos 900 MB libres para bajar y descomprimir (el zip pesa 368 MB)

Solo lo probé en una PC con una RTX 5060: a 1080p va a unos 120 fps en calidad alta y a unos 415 en baja. No sé todavía cómo va en una PC más modesta. Si te va lento, baja la calidad en **Ajustes**.

## Problemas conocidos

- A Bigotes le resbalan un poco las patas al correr
- Los ahogados que aparecen de noche son siluetas planas
- Saltar la entrada salta toda la introducción, no solo una escena
- Los personajes no mueven la boca en las cinemáticas

## Capturas

| | |
|---|---|
| ![La playa, con el hacha en la mano y Bigotes al lado](docs/playa.jpg) | ![El refugio elevado y una fogata](docs/refugio.jpg) |
| ![Bigotes en el cerro del faro](docs/bigotes.jpg) | ![Bigotes mira el atardecer](docs/atardecer.jpg) |
| ![El río de la isla](docs/rio.jpg) | ![El Gaviota frente a la ola, en acuarela](docs/tormenta.jpg) |

## Abrir el proyecto

Necesitas [Godot 4.7.2](https://godotengine.org) y Python.

1. Clona el repositorio.
2. Ejecuta `python herramientas/sonidos_vacios.py`.
3. Abre `project.godot` y pulsa F5.

El paso 2 hace falta porque los sonidos de Mixkit no se pueden repartir con el código. En su lugar crea archivos en silencio. [sonidos/LEEME.md](sonidos/LEEME.md) dice cuáles son y de dónde sacarlos. Los videos tampoco están ([por qué](videos/LEEME.md)): sin ellos, el juego usa una entrada corta en texto.

## De dónde viene

Empezó en Unity 6 y lo cerré sin terminar. Después lo rehíce en Godot. La versión de Unity sigue en la rama [`unity-prototipo`](https://github.com/FusionXp/ultima-marea/tree/unity-prototipo).

## Créditos y licencias

Un juego de Joel Serrano · Bigotes Group.

- Modelos y texturas de [Poly Haven](https://polyhaven.com) y brazos de [MakeHuman](http://www.makehumancommunity.org), CC0
- Efectos de sonido de [Mixkit](https://mixkit.co)
- Letras Barlow Semi Condensed y Kalam, SIL Open Font License
- Hecho con [Godot Engine](https://godotengine.org), licencia MIT

El detalle está en [LICENCIAS.md](LICENCIAS.md).
