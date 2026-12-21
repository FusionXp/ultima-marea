# Última Marea

Prototipo **sin terminar** de un juego de supervivencia en primera persona, hecho en Unity 6 (HDRP).
Es un intento: tiene muchas cosas a medio hacer y errores, y el proyecto quedó cerrado en este estado.

## La idea

Nico naufraga con su gato Bigotes cuando el barco *El Gaviota* se hunde en una tormenta.
Despierta en una isla y tiene que sobrevivir, entender qué pasó en la isla y pedir ayuda por radio.

## Lo que alcanzó a tener

- Intro en la cabina del barco durante la tormenta y una animación al despertar en la playa
- Isla generada por código: playas, río, laguna, selva con niebla, manglar, cuevas, faro y un búnker en ruinas
- Hambre, sed, calor y vida, ciclo de día y noche, mareas
- Fabricación de hacha, antorcha, fogata, refugio y radio
- Bigotes con su propia IA: pasea, caza cangrejos y te guía con la tecla **Q**
- Diarios que se borran si el agua los alcanza antes de que los leas
- Rastreo de señal por el canal 7 con la tecla **R**
- Manos y cuerpo en primera persona con IK propio

## Problemas conocidos

- Las manos y los dedos todavía fallan en algunas poses
- Hay rocas y plantas que no quedan bien en el terreno
- La animación del gato es rígida a ratos
- El rendimiento no está optimizado

## Qué hay en este repositorio

Solo el código y los recursos propios:

- `Assets/Scripts`: lógica del juego
- `Assets/Editor`: herramientas del editor que preparan los modelos y materiales
- `Blender/`: scripts de Blender que generan la cabina, el faro, los árboles y los props
- `Assets/Resources`: texturas, íconos e interfaz hechos para el juego

**No incluye** recursos de terceros que no se pueden redistribuir, así que el proyecto no abre completo tal cual:

| Recurso | De dónde sacarlo |
|---|---|
| Modelos y texturas de vegetación, rocas y props | [Poly Haven](https://polyhaven.com) (CC0) |
| Gato realista | Paquete *Realistic Cat Demo* |
| Personaje y animaciones | [Mixamo](https://www.mixamo.com) |
| Sonidos | [Mixkit](https://mixkit.co/free-sound-effects/) |

## Requisitos

- Unity 6000.7 con HDRP
- Blender 5.x (solo para regenerar los modelos)

## Créditos

- Fuente Barlow Semi Condensed, bajo licencia SIL Open Font License
- Recursos de Poly Haven, bajo licencia CC0
