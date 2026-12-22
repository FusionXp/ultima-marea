class_name Textos
# Textos de la historia, copiados de Historia.cs, Jugador.cs y Cinematica.cs del juego original.

const TITULOS = [
	"Mensaje en una botella",
	"Diario del farero — página 14",
	"Diario del farero — página 22",
	"Diario del farero — última página",
	"Página arrancada — Selva",
	"PROYECTO ALCYONE — Expediente 7",
]
const DIARIOS = [
	"Si encontraste esto, ya llegaste. No pierdas tiempo llorando por el barco: el mar no devuelve nada.\n\nBusca fibra en los arbustos, ramas en la arena y piedras junto a las rocas. Con eso se hace un hacha.\n\nY escucha bien: cada siete días el mar sube. Pero a veces se adelanta. Cuando la orilla se quede seca y los animales se pongan nerviosos, sube. Sube alto.\n\n— E. M., farero",
	"Llevo once años en esta isla. Encuentro piezas de radio en las cajas que trae la marea, casi siempre del mismo modelo, como si alguien las dejara a propósito.\n\nPor la noche, en la orilla, veo gente parada mirando el mar. No contestan. Si los alumbras, desaparecen.\n\nNo los sigas al agua.",
	"El agua del manantial es dulce y fría. Es lo único bueno que tiene este lugar. Los de la estación la llamaban \"la fuente\".\n\nAntes de irse grabaron una palabra en todas partes: ALCYONE. Está en el letrero del faro, arriba en la montaña.\n\nAllí arriba la radio suena sola, siempre en el canal siete.",
	"Ya no recuerdo el nombre de mi esposa. Recuerdo el olor del café, pero no su cara. La marea se lleva eso: lo que toca, lo olvida.\n\nSi escuchas a una mujer en la radio, no le digas todo. No hasta que sepas qué quiere.\n\nEl gato sabe más que nosotros. Síguelo.",
	"No hay pájaros en esta parte de la selva. Ni uno.\n\nLos árboles crecen torcidos hacia el sur, todos hacia el mismo lado, como si algo los llamara.\n\nEncontré un cable enterrado entre las raíces. Sube por la colina, hacia el búnker. Todavía está tibio.",
	"EXPEDIENTE 7 — CLASIFICADO\n\nObjetivo: estudiar la anomalía de marea del sector Alcyone. Cada ciclo de siete días el mar sube y la memoria de los sujetos expuestos al agua se degrada.\n\nEl transmisor del canal siete no debe apagarse. Mientras emita, la marea respeta la isla.\n\nSi estás leyendo esto, el transmisor sigue encendido. Alguien lo mantiene.\n\n— Dra. L. Arce",
]
const INICIO = [
	"Nico|¿Dónde... dónde estoy?",
	"Nico|El Gaviota... se hundió. ¿Dónde están todos?",
	"Nico|¿Bigotes? Menos mal, gato. Al menos estás tú.",
	"Nico|Tengo la garganta seca. Necesito agua... o algo de comer.",
]
const BARCO = [
	"Nico|El Gaviota... no queda nadie a bordo.",
]
const MAR_SE_VA = [
	"Nico|El agua... se está yendo. Eso no es normal.",
	"Nico|Bigotes está muy nervioso. Esta noche viene algo.",
]
const YA_VIENE = [
	"Lía|¡Nico! ¡Ya viene! ¡Sube, sube ahora!",
]
const DESPUES = [
	"Lía|Nico... ¿sigues ahí?",
	"Nico|Sigo aquí. Bigotes también.",
	"Lía|Bien. Ahora ya sabes que no te mentí.",
	"Lía|Sube a la montaña del norte, al faro. Hay algo que tienes que ver.",
	"Lía|Lo dejaron ahí en 1974... antes de olvidarse de todo.",
]
const RADIO = [
	"Nico|Vamos... que funcione.",
	"Lía|...¿hola? ¿Alguien me escucha? Canal siete...",
	"Nico|¡Sí! ¡Te escucho! Me llamo Nico. Naufragué en la playa del sur.",
	"Lía|Nico... Yo soy Lía. Estoy al otro lado de la isla. No puedo llegar hasta ti.",
	"Lía|Escúchame bien: la marea grande viene cada siete días. Pero esta vez se adelantó.",
	"Lía|Será la noche del tercer día. Construye arriba, lejos de la arena.",
	"Lía|Lo que toca el agua... se olvida.",
	"Nico|¿Qué significa eso?",
	"Lía|Te llamaré cuando baje el agua. Y Nico... cuida al gato.",
	"Nico|...¿Cómo sabe que tengo un gato?",
]
const FINAL = [
	"Lía|Lo lograste. Mira el faro, Nico.",
	"Nico|Está encendido... pero nadie lo prendió.",
	"Lía|Nadie se va de esta isla sin que ella lo sepa.",
	"Lía|Mañana te diré quién soy. Por ahora... descansa.",
]
# Subtitulos de los videos: cuando empieza, cuanto dura y la frase.
const VIDEOS = {
	"tormenta": [
		[1.2, 3.6, "Nico|Vamos, Gaviota... aguanta. Aguanta un poco más."],
		[10.6, 3.6, "Nico|Tranquilo, Bigotes. Quédate ahí abajo, no te muevas."],
		[14.9, 3.6, "Radio|...Gaviota... ¿me copian?... perdemos su seña..."],
		[18.9, 3.8, "Nico|¡Aquí el Gaviota! ¡Mayday, mayday! ¡Nos está entrando agua!"],
		[23.6, 3.0, "Nico|¡No, no, no! ¡Vuelve! ¡VUELVE!"],
		[28.8, 2.8, "Nico|...Dios mío."],
		[36.3, 2.5, "Nico|¡Bigotes! ¡Agárrate!"],
	],
	"despertar": [
		[5.4, 3.4, "Nico|...¿Bigotes? ...Estás vivo..."],
	],
	"final": [
		[1.0, 3.6, "Lía|Lo lograste. Mira el faro, Nico."],
		[6.9, 3.0, "Nico|Está encendido... pero nadie lo prendió."],
		[10.6, 3.8, "Lía|Nadie se va de esta isla sin que ella lo sepa."],
		[14.8, 3.9, "Lía|Mañana te diré quién soy. Por ahora... descansa."],
	],
}
const SENAL = [
	"Nico|Es aquí. La señal sale de este lugar.",
	"Nico|Alguien mantuvo esto funcionando todos estos años...",
]
const INTRO = ["Océano Pacífico Sur\n2 de marzo, 1:47 a.m.", "El Gaviota llevaba seis días buscando\nun sonido que no debía existir.", "Esa noche, por fin, lo escuchamos."]
# Cada objetivo: que hacer y una pista.
const OBJETIVOS = [
	["Busca algo de comer o beber.", "Los cocos caen bajo las palmeras."],
	["Revisa los restos del barco.", "Está en la orilla, al oeste de la playa."],
	["Busca algo útil entre los restos del barco.", "Algo brilla en la arena."],
	["Junta 3 ramas, 2 piedras y 2 de fibra.\nFabrica un hacha  [Tab].", ""],
	["Encuentra las piezas de radio  (%d/3).", "Una caja del barco, una caja en la playa del este\ny el campamento del farero, subiendo hacia la montaña."],
	["Repara la radio  [Tab].", ""],
	["Construye un refugio elevado  [Tab]\nantes de la noche del día 3.", "Necesitas 8 de madera: tala palmeras con el hacha."],
	["Espera la Gran Marea en un lugar alto.", "Llegará la noche del día 3."],
	["Sube al faro, en la cima de la montaña del norte.", ""],
]
const EN_LA_MAREA = ["¡Sobrevive a la Gran Marea!", "Quédate en un lugar alto."]
const CONSEJOS = [
	[14.0, "WASD para caminar  ·  Mouse para mirar  ·  Shift para correr"],
	[5.0, "Mira un objeto y pulsa E para usarlo."],
	[5.0, "Pulsa Tab para fabricar herramientas."],
	[40.0, "¿Perdido? Pulsa Q: Bigotes sabe dónde buscar."],
]
const MOJADO = "El agua borró casi todo. Debiste leerlo antes de la marea."
const CIERRE = "Sobreviviste %d días en la isla.\nLía, el Proyecto Alcyone y los Ahogados te esperan en el Acto 2."
