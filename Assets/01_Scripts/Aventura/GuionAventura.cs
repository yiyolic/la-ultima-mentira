using System.Collections.Generic;

namespace LUM
{
    /// <summary>
    /// Todo el texto de la aventura. Cada línea tiene un Id para su voz:
    /// graba un audio y guárdalo como Assets/Resources/Voces/&lt;Id&gt;.wav (u .ogg/.mp3) y sonará solo.
    /// PROTA = el personaje que elegiste.
    /// </summary>
    public static class GuionAventura
    {
        static Linea L(string id, string quien, string texto, bool impacto = false) => new Linea(id, quien, texto, impacto);

        // ───────── Intro (cinemática, no se toca nada) ─────────

        public static List<Linea> IntroPuerto() => new List<Linea>
        {
            L("I01", "NARRADOR", "Puerto Chatarra. Un planeta sin nombre en el borde de la galaxia, donde los barcos vuelan y las promesas pesan menos que el humo."),
            L("I02", "NARRADOR", "Aquí llegan los que no tienen nada… buscando a los que lo tienen todo."),
        };

        public static List<Linea> IntroGrog() => new List<Linea>
        {
            L("I03", "GROG", "Eh, tú. Sí, tú, el del sombrero. Tienes cara de bolsillos vacíos."),
            L("I04", "PROTA", "Y tú tienes cara de saber algo que vale dinero."),
            L("I05", "GROG", "Algo mejor: un barco. Zarpamos esta noche hacia lugares que no salen en ningún mapa."),
            L("I06", "GROG", "Islas de oro flotante. Lunas de cristal. Un tesoro que nadie ha vuelto para contar."),
            L("I07", "GROG", "Nos falta gente con labia. ¿Quieres venir con nosotros?"),
            L("I08", "PROTA", "Depende. ¿Dónde está ese barco?"),
            L("I09", "GROG", "Ven. Te lo enseño."),
        };

        public static List<Linea> IntroBarca() => new List<Linea>
        {
            L("I10", "GROG", "Ahí la tienes: La Última Mentira."),
            L("I11", "PROTA", "¿Eso? ¿Esa barcaza oxidada es el barco de las leyendas?"),
            L("I12", "GROG", "Por fuera, una lata. Por dentro… ya verás. Solo una cosa: ahí dentro piden boleto. ¿Tienes boleto?"),
            L("I13", "PROTA", "¿Boleto? Claro. Tengo tres."),
            L("I14", "NARRADOR", "No tenía ninguno. Pero mentir… eso sí sabía hacerlo.", true),
            L("I15", "GROG", "Ja. Mientes fatal. Me caes bien. Entonces… ¿te apuntas?"),
            L("I16", "PROTA", "Me apunto."),
            L("I17", "NARRADOR", "Y así empezó todo. Con una mentira pequeña… en la puerta de un barco enorme."),
        };

        // ───────── Barco ─────────

        public static List<Linea> LlegadaBarco() => new List<Linea>
        {
            L("B01", "NARRADOR", "Por fuera era una barcaza. Por dentro… una ciudad entera de luces, humo y apuestas."),
        };

        public static List<Linea> GuardiaYPolizon() => new List<Linea>
        {
            L("B02", "GUARDIA", "Boleto."),
            L("B03", "POLIZON", "Lo… lo tengo, de verdad. Se me quedó en el otro traje."),
            L("B04", "GUARDIA", "Sin boleto no hay viaje.", true),
        };

        public static List<Linea> JuegaOMuere() => new List<Linea>
        {
            L("B05", "GUARDIA", "¿Y tú? ¿Boleto?"),
            L("B06", "PROTA", "Eh… lo estaba… buscando."),
            L("B07", "VORTICE", "¡Calma, calma, que me espantas a los clientes! Aquí el que no tiene boleto, lo gana… en mi mesa."),
            L("B08", "GUARDIA", "Ya lo oíste. Juegas a las Apuestas o acabas como él. Tienes un minuto para sentarte."),
            L("B09", "PROTA", "Mentir para vivir. Lo de siempre."),
        };

        public static List<Linea> UltimoAviso() => new List<Linea>
        {
            L("B10", "GUARDIA", "Último aviso. A la mesa. Un minuto."),
        };

        public static List<Linea> SeAcaboElMinuto() => new List<Linea>
        {
            L("B11", "GUARDIA", "Se acabó tu minuto.", true),
        };

        public static List<Linea> IntentaHuir() => new List<Linea>
        {
            L("B12", "GUARDIA", "¿Huyendo? De este barco nadie baja sin pagar.", true),
        };

        public static List<Linea> PerdioSinBoleto() => new List<Linea>
        {
            L("V05", "VORTICE", "La casa gana. Y en esta casa, el que pierde sin boleto…"),
            L("B13", "GUARDIA", "…no se queda a bordo.", true),
        };

        public static List<Linea> GuardiaPide() => new List<Linea>
        {
            L("G01", "GUARDIA", "Alto ahí. Esta puerta lleva a la cubierta de los capitanes. Boleto."),
        };

        public static List<Linea> GuardiaVerdad() => new List<Linea>
        {
            L("G02", "GUARDIA", "Sin boleto no hay paso. Los boletos se ganan en la mesa de Apuestas, la del gordo Vórtice. Ganas, eliges premio. Pierdes… pues pierdes."),
            L("G02b", "PROTA", "Mentir para ganar un boleto. Me gusta este barco."),
        };

        public static List<Linea> GuardiaAviso() => new List<Linea>
        {
            L("G03", "GUARDIA", "¿A mi compañero? Mi compañero está en el pozo de basura por mentirme. Una mentira más y te reúnes con él.", true),
        };

        public static List<Linea> GuardiaCapitan() => new List<Linea>
        {
            L("G05", "GUARDIA", "El capitán tiene tres ojos. Tú tienes dos. ¿Quieres que te haga el tercero?", true),
        };

        public static List<Linea> GuardiaDispara() => new List<Linea>
        {
            L("G04", "GUARDIA", "Te avisé.", true),
        };

        public static List<Linea> GuardiaOro() => new List<Linea>
        {
            L("G06", "PROTA", "Mira lo que tengo: oro. Mucho oro. Seguro que esto vale más que un papelito."),
            L("G07", "GUARDIA", "¿Para mí? Qué amable."),
            L("G08", "GUARDIA", "Y ahora… el boleto."),
            L("G09", "PROTA", "Pero… el oro era para…"),
            L("G10", "GUARDIA", "Aquí el oro se queda. Los mentirosos, no.", true),
        };

        public static List<Linea> GuardiaMapa() => new List<Linea>
        {
            L("G11", "PROTA", "No tengo boleto, pero tengo un mapa estelar. Vale una fortuna."),
            L("G12", "GUARDIA", "Los mapas no abren puertas, listillo. Las balas sí.", true),
        };

        public static List<Linea> GuardiaBoleto() => new List<Linea>
        {
            L("G13", "GUARDIA", "Boleto dorado… y auténtico. Adelante. Y no toques nada."),
            L("G14", "PROTA", "¿Yo? Jamás."),
        };

        public static List<Linea> GuardiaSinBoletoOtraVez() => new List<Linea>
        {
            L("G15", "GUARDIA", "Otra vez tú. ¿Boleto?"),
        };

        // ───────── Mesa del mentiroso ─────────

        public static List<Linea> VorticeSaluda() => new List<Linea>
        {
            L("V01", "VORTICE", "¡Bienvenido a la mesa de Apuestas! Aquí todos mienten… pero solo uno cobra."),
            L("V02", "VORTICE", "Gana las Apuestas y elige premio: un boleto dorado, una bolsa de oro o un mapa estelar."),
            L("V03", "PROTA", "Reparte."),
        };

        public static List<Linea> ReglasDeLaCasa() => new List<Linea>
        {
            L("V04", "VORTICE", "Reglas de la casa: cartas boca abajo, la boca bien abierta… y si te pillan mintiendo, pagas con sangre de pirata."),
        };

        public static List<Linea> MesaGanada() => new List<Linea>
        {
            L("V06", "VORTICE", "¡Vaya, vaya! Tenemos a un mentiroso de verdad. Elige tu premio, y elige bien."),
        };

        public static List<Linea> EligeOro() => new List<Linea>
        {
            L("P01", "PROTA", "¿Un boleto? Con este oro me compro diez."),
            L("P02", "NARRADOR", "Eso pensaba."),
        };

        public static List<Linea> EligeMapa() => new List<Linea>
        {
            L("P03", "PROTA", "Un mapa a lugares que no salen en los mapas. Eso tiene que valer algo."),
        };

        public static List<Linea> EligeBoleto() => new List<Linea>
        {
            L("P04", "PROTA", "El boleto. Primero entrar; luego, el oro."),
        };

        // ───────── Pasillo y caída ─────────

        public static List<Linea> Pasillo() => new List<Linea>
        {
            L("C01", "PROTA", "Qué silencio… demasiado silencio para un barco de fiesta."),
        };

        public static List<Linea> Caida() => new List<Linea>
        {
            L("C02", "PROTA", "¿Qué ha sido ese crujido…? No. No, no, no…", true),
        };

        // ───────── Precipicio ─────────

        public static List<Linea> PrecipicioInicio() => new List<Linea>
        {
            L("P10", "NARRADOR", "Bajo el barco no había fondo. Solo rocas flotando sobre el vacío… y cosas que se movían en la oscuridad."),
            L("P11", "PROTA", "Vale. Saltar. Sé saltar. Más o menos."),
        };

        public static List<Linea> AbismoInicio() => new List<Linea>
        {
            L("AB10", "NARRADOR", "Tras la puerta no había pasillo: había un abismo entero. Rocas, trampas… y al fondo, una luz cálida. El cuarto del capitán."),
            L("AB11", "PROTA", "Esta vez sin raíles, sin lados. Puedo ir por donde quiera… y caerme por donde quiera."),
            L("AB15", "NARRADOR", "Dos avisos: los slimes brillan antes de reventar. Y los brutos no matan… pero empujan."),
        };

        // ───────── Acertijo de las dos puertas ─────────

        public static List<Linea> AcertijoReglas() => new List<Linea>
        {
            L("A01", "PORTERO_ROJO", "Alto, viajero. Detrás de nosotros hay dos puertas."),
            L("A02", "PORTERO_AZUL", "Una lleva al barco. La otra, a la guarida de la bestia."),
            L("A03", "PORTERO_ROJO", "Uno de nosotros siempre dice la verdad. El otro siempre miente."),
            L("A04", "PORTERO_AZUL", "No te diremos quién es quién."),
            L("A05", "PORTERO_ROJO", "Puedes hacer UNA sola pregunta, a UNO solo de nosotros. Después, eliges puerta."),
            L("A06", "NARRADOR", "Sobre las puertas hay algo grabado: «Lo que uno diría, el otro lo torcería»."),
        };

        public static List<Linea> AcertijoPista1() => new List<Linea>
        {
            L("A07", "NARRADOR", "Una buena pregunta es la que tiene la misma respuesta… la haga quien la haga."),
        };

        public static List<Linea> AcertijoPista2() => new List<Linea>
        {
            L("A08", "NARRADOR", "Si preguntas qué puerta señalaría el otro, el sincero repetirá la mentira de su compañero… y el mentiroso torcerá la verdad del suyo."),
        };

        public static List<Linea> PuertaFalsa() => new List<Linea>
        {
            L("A30", "PROTA", "¿Hola…? Esto no parece un barco."),
            L("A31", "NARRADOR", "No lo era.", true),
            L("A32", "NARRADOR", "Algo enorme respiraba en la oscuridad. Algo con melena."),
        };

        public static List<Linea> LeonGatito() => new List<Linea>
        {
            L("A33", "PROTA", "Eh… gatito bonito… ¿quién es un gatito bueno? ¿Tú? ¿Sí?"),
            L("A34", "NARRADOR", "No era un gatito bueno.", true),
        };

        public static List<Linea> PuertaVerdadera() => new List<Linea>
        {
            L("A40", "PROTA", "Humo de puro, risas, monedas sobre una mesa… El cuarto del capitán. Lo logré."),
        };

        // ───────── Barco: el tripulante y las Apuestas ─────────

        public static List<Linea> Tripulante() => new List<Linea>
        {
            L("T01", "TRIPULANTE", "¿Quién eres y qué haces aquí?"),
            L("T02", "PROTA", "Soy parte de la tripulación."),
            L("T03", "TRIPULANTE", "No te creo. Todos los de la tripulación saben jugar a Apuestas. Si eres uno de nosotros, demuéstralo."),
            L("T04", "TRIPULANTE", "Cuatro partidas. Primero tú contra mí, con seis cartas. Luego contra dos, luego contra tres, y la última con el mazo entero."),
            L("T05", "TRIPULANTE", "Aquí todos juegan contra todos. Gana y subes de partida; pierde y bajas. Gana la cuarta y escoge tu premio."),
        };

        public static List<Linea> AntesNivel1() => new List<Linea>
        {
            L("L01", "TRIPULANTE", "Escucha bien, que solo lo explico una vez."),
            L("L02", "TRIPULANTE", "Cada ronda tiene un valor: ases, doses, treses… Por turnos pones de 1 a 4 cartas boca abajo y dices que son de ese valor."),
            L("L03", "TRIPULANTE", "Puedes decir la verdad… o mentir y poner otras cartas. Nadie las ve."),
            L("L04", "TRIPULANTE", "Si crees que el otro miente, gritas ¡MENTIROSO! Se levantan las cartas: si mentía, pierde 1 de credibilidad y se lleva la pila. Si decía la verdad, la pierdes tú."),
            L("L05", "TRIPULANTE", "La credibilidad es tu vida en la mesa. Si llegas a cero, pierdes la partida."),
            L("L06", "TRIPULANTE", "Y tienes un comodín: un truco especial que solo sirve una vez. Úsalo bien."),
            L("L07", "TRIPULANTE", "Gana quien se quede sin cartas primero. Siete cartas cada uno. Reparte la casa."),
        };

        public static List<Linea> AntesNivel2() => new List<Linea>
        {
            L("L10", "TRIPULANTE", "Nivel dos. Dos de los nuestros: diez cartas cada uno, y dos comodines para ti."),
            L("L11", "TRIPULANTE", "Aquí ya nadie te regala nada. Y cuidado: entre ellos también se acusan… a veces."),
        };

        public static List<Linea> AntesNivel3() => new List<Linea>
        {
            L("L20", "VORTICE", "Así que tú eres el que dice ser de la tripulación. Siéntate. Baraja completa: trece cartas cada uno."),
            L("L21", "VORTICE", "Yo empiezo con seis de credibilidad. Mis chicos, con tres. Tú… con lo que tengas. Y tres comodines, por ser nuevo."),
        };

        public static List<Linea> AntesDeLaMesa() => ReglasDeLaCasa();

        /// <summary>Explicación breve de la mesa: sólo la primera vez de todo el desafío.</summary>
        public static List<Linea> TutorialMesa() => new List<Linea>
        {
            L("M01", "TRIPULANTE", "Partida 1 de 4: tú y yo, seis cartas. Te lo explico una sola vez."),
            L("M02", "TRIPULANTE", "JUGAR: en tu turno botas de 1 a 4 cartas boca abajo y dices que son del valor que toca: ases, doses, treses… Si de verdad lo son, dices la VERDAD."),
            L("M03", "TRIPULANTE", "MENTIR: si no tienes ese valor, igual tienes que botar cartas y decir que lo son. Eso es mentir. Y ojo: yo también puedo mentir cuando boto las mías."),
            L("M04", "TRIPULANTE", "ACUSAR: si crees que alguien miente, pulsa ¡MENTIROSO!. Se levantan las cartas: quien se equivoca pierde 1 de credibilidad y se lleva la pila."),
            L("M05", "TRIPULANTE", "GANAR: quédate sin cartas antes que nadie. Gana y subes de partida; pierde y bajas. Gana la cuarta y el premio es tuyo."),
        };

        public static List<Linea> ResultadoNivel(int nivel, bool victoria)
        {
            if (victoria)
            {
                if (nivel == 1) return new List<Linea> { L("R01", "TRIPULANTE", "Vaya. Sabes jugar. Siguiente mesa: tú contra dos de los nuestros.") };
                if (nivel == 2) return new List<Linea> { L("R02", "TRIPULANTE", "Nadie llega a la mesa del jefe en su primer día. Tú sí. Adelante… si te atreves.") };
                return new List<Linea>
                {
                    L("R03", "VORTICE", "Imposible… Me has ganado en mi propia mesa."),
                    L("R04", "VORTICE", "Está bien, tripulante. Escoge tu premio."),
                };
            }
            if (nivel == 1) return new List<Linea> { L("R11", "TRIPULANTE", "Ja. Ni lo básico. Otra vez, desde el principio.") };
            if (nivel == 2) return new List<Linea> { L("R12", "TRIPULANTE", "Has perdido. Vuelves a la primera mesa, conmigo.") };
            return new List<Linea> { L("R13", "VORTICE", "La casa gana. Baja a la mesa de dos, polizón.") };
        }

        public static List<Linea> FinCapitulo(Premio p)
        {
            var l = new List<Linea>();
            if (p == Premio.Boleto) l.Add(L("E01", "NARRADOR", "Con el boleto dorado, nadie volvería a preguntarle quién era. La cubierta de los capitanes le esperaba."));
            else if (p == Premio.Oro) l.Add(L("E02", "NARRADOR", "Trescientos doblones. Suficiente para comprar silencio… o problemas."));
            else l.Add(L("E03", "NARRADOR", "El mapa mostraba lugares que no existían. Todavía."));
            l.Add(L("E04", "NARRADOR", "Fin del capítulo uno. La Última Mentira acaba de zarpar.", true));
            return l;
        }

        public static List<Linea> PrecipicioFinal() => new List<Linea>
        {
            L("P12", "PROTA", "Una puerta… en mitad de la nada."),
            L("P13", "NARRADOR", "Alguien había abierto ese suelo a propósito. Y ese alguien conocía su nombre.", true),
            L("P14", "NARRADOR", "La puerta no llevaba de vuelta arriba. Llevaba más abajo… al Abismo."),
        };

        public static List<Linea> Salvado() => new List<Linea>
        {
            L("S01", "GUARDIA", "…Vaya. Tienes buen ojo para las mentiras. Hoy no te mato. Hoy."),
        };

        public static List<Linea> DisparasAlGuardia() => new List<Linea>
        {
            L("G16", "GUARDIA", "¿Me has disparado? ¿A MÍ?", true),
        };

        public static List<Linea> DisparasAOtro() => new List<Linea>
        {
            L("G17", "GUARDIA", "¡Eh! Aquí el único que dispara soy yo. Guarda eso."),
        };

        public static List<Linea> Muerte() => new List<Linea>
        {
            L("M01", "NARRADOR", "Las mentiras tienen las patas cortas… y los guardias, el gatillo fácil."),
        };

        /// <summary>Todas las líneas, en orden, para el guion de voces.</summary>
        // ───────── Escena 6 · El Manotazo (cuarto del capitán) ─────────

        public static List<Linea> ManotazoLlegada() => new List<Linea>
        {
            L("M01", "NARRADOR", "El cuarto del capitán: humo de puro, una mesa redonda… y en el centro, un botón rojo que todos miran con hambre."),
            L("M02", "TRIPULANTE", "Eh, tú. ¿Quién eres? ¿Eres parte de la tripulación?"),
            L("M03", "PROTA", "Sí. Claro que sí. De toda la vida."),
            L("M04", "TRIPULANTE", "Ajá. Pues si eres de la tripulación, sabrás jugar al Manotazo. Siéntate. Primero, una ronda conmigo… para ver cómo te mueves."),
            L("T02", "TRIPULANTE", "Tu mano va donde va tu ratón. Cuando salga algo encima del botón, lánzale un manotazo con el clic. El primero que lo toca, se lo queda."),
            L("T03", "TRIPULANTE", "Moneda: 3. Montón: 5. ¿Un cofre? 10… pero se esfuma en un suspiro."),
            L("T04", "TRIPULANTE", "La dinamita, ni tocarla: te deja tieso. Y la moneda falsa tiembla y brilla morado: te cuesta 3."),
            L("T05", "TRIPULANTE", "La estrella dobla lo que ganes un rato. Y no golpees como un loco: si das manotazos sin parar, te cansas tres segundos."),
            L("T06", "TRIPULANTE", "Son cuatro rondas. Esta es de práctica. Luego… luego ya verás quién manda aquí."),
        };

        public static List<Linea> ManotazoReglasCortas() => new List<Linea>
        {
            L("T07", "TRIPULANTE", "¿Otra vez tú? Ratón y clic: oro, sí; dinamita y moneda falsa, no. No te canses. Cuatro rondas. ¡Vamos!"),
        };

        /// <summary>Después de la práctica habla el jefe: dos sirvientes contra ti… y la casa invita.</summary>
        public static List<Linea> ManotazoRonda2() => new List<Linea>
        {
            L("J01", "VORTICE", "Vaya, vaya… ¿un novato en MI mesa? Mis sirvientes no juegan con cualquiera."),
            L("J02", "VORTICE", "Segunda ronda: dos de mis chicos contra ti. Y como soy buen anfitrión… la casa te invita a una copa. Je, je."),
        };

        /// <summary>Tercera ronda: entra el capitán y las copas llegan más seguido.</summary>
        public static List<Linea> ManotazoRonda3() => new List<Linea>
        {
            L("J03", "VORTICE", "¿Sigues en pie? Entonces me siento yo también. Nadie le gana al capitán en su propia mesa."),
            L("J04", "VORTICE", "Y para que no te aburras… copas más seguido. ¡Salud!"),
            L("J05", "PROTA", "Hip… claro… salud…", true),
        };

        /// <summary>Cuarta ronda: el capitán se vuelve veloz y aparece el garfio ladrón.</summary>
        public static List<Linea> ManotazoRonda4() => new List<Linea>
        {
            L("J06", "VORTICE", "Última ronda, y todo vale doble. Basta de juegos: ahora voy en serio. Mis manos son más rápidas que un cometa."),
            L("J07", "VORTICE", "Y he traído un amigo: el Garfio Ladrón. Quien le dé un manotazo le roba 10 monedas al que más tenga. Adivina a quién se lo voy a robar…"),
        };

        public static List<Linea> ManotazoBebida() => new List<Linea>
        {
            L("S01", "VORTICE", "¡Una ronda para el nuevo! Grog de nebulosa, cortesía de la casa. Bebe, bebe…"),
            L("S02", "PROTA", "Hip… ¿por qué hay… ocho botones?", true),
        };

        public static List<Linea> ManotazoUltima() => new List<Linea>
        {
            L("S05", "VORTICE", "Última partida. Y yo también juego… a mi manera."),
        };

        public static List<Linea> ManotazoGanado() => new List<Linea>
        {
            L("W01", "VORTICE", "Imposible… ¿Un novato borracho me ha ganado en mi propia mesa?"),
            L("W02", "TRIPULANTE", "Vale, vale. Nadie juega así sin ser de la tripulación. Bienvenido a bordo."),
            L("W03", "NARRADOR", "Había mentido para entrar. Y había ganado para quedarse. Fin del capítulo uno."),
        };

        public static List<Linea> ManotazoPerdido() => new List<Linea>
        {
            L("X01", "VORTICE", "Ja. Ni de la tripulación ni de nada. Esas manos son de turista."),
            L("X02", "TRIPULANTE", "Siéntate otra vez cuando aprendas… si te dejan."),
        };

        // frases cortas del capitán durante la partida (sin parar el juego)
        public const string CapBomba = "VÓRTICE: «Ups… se me cayó una bomba. Justo en tu mano.»";
        public const string CapLadron = "VÓRTICE: «Esas monedas pesan mucho para ti. Ya te las guardo yo.»";
        public const string CapHumo = "VÓRTICE: «¿Te molesta el humo? Es un puro de nebulosa. Carísimo.»";

        /// <summary>Voces del tutorial de la mesa (el texto exacto en pantalla cambia según tus cartas).</summary>
        public static List<Linea> TutorVoces() => new List<Linea>
        {
            L("TUT1", "TRIPULANTE", "Te toca. Si tienes cartas del valor que se pide, tócalas y pulsa jugar: las botas boca abajo y dices cuántas son. Eso es decir la verdad."),
            L("TUT2", "TRIPULANTE", "Te toca, y no tienes del valor que se pide. Igual tienes que botar cartas: elige una, pulsa jugar y di que es de ese valor. Eso es mentir, y nadie lo sabe... salvo que te acusen."),
            L("TUT3", "TRIPULANTE", "Tu rival botó cartas y dijo lo que eran. Si las tiene, dice la verdad; si no, está mintiendo, igual que puedes hacer tú. ¿Le crees? Pulsa pasar. ¿Crees que miente? Pulsa mentiroso."),
            L("TUT4", "TRIPULANTE", "Se levantan las cartas: era mentira. Quien mintió pierde uno de credibilidad y se lleva la pila."),
            L("TUT5", "TRIPULANTE", "Se levantan las cartas: era verdad. Quien acusó pierde uno de credibilidad y se lleva la pila."),
            L("TUT6", "TRIPULANTE", "Recuerda: gana quien se quede sin cartas primero."),
        };

        /// <summary>
        /// Lo que dicen los porteros en el acertijo de las puertas. Depende del sorteo (quién miente, qué puerta es la buena),
        /// así que cada portero tiene grabadas todas sus respuestas posibles.
        /// </summary>
        /// <summary>Antes de la persecución en la guarida: el león quiere jugar con su comida.</summary>
        public static List<Linea> LeonJuega() => new List<Linea>
        {
            L("LJ1", "NARRADOR", "El león no tiene prisa. Antes de comer… le gusta jugar con su comida."),
        };

        public static List<Linea> PorterosPuertas()
        {
            var l = new List<Linea>();
            foreach (var q in new[] { "PORTERO_ROJO", "PORTERO_AZUL" })
            {
                l.Add(L(IdPortero(q, 1), q, "La de la izquierda."));
                l.Add(L(IdPortero(q, 2), q, "La de la derecha."));
                l.Add(L(IdPortero(q, 3), q, "Sí. Siempre."));
                l.Add(L(IdPortero(q, 4), q, "No. Nunca."));
                l.Add(L(IdPortero(q, 5), q, "Ya tienes tu respuesta. Elige puerta… y no hay vuelta atrás."));
                l.Add(L(IdPortero(q, 7), q, "Sí."));
                l.Add(L(IdPortero(q, 8), q, "No."));
                l.Add(L(IdPortero(q, 9), q, "El de rojo."));
                l.Add(L(IdPortero(q, 10), q, "El de azul."));
                for (int i = 0; i < 3; i++) l.Add(L(IdPortero(q, 11 + i), q, LogicaPorteros.FraseNoSirve(i)));
            }
            l.Add(L(IdPortero("PORTERO_ROJO", 6), "PORTERO_ROJO", "¿Sin preguntar nada? Valiente… o muy tonto."));
            return l;
        }

        public static string IdPortero(string quien, int n) => "PP" + (quien == "PORTERO_ROJO" ? "R" : "Z") + n;

        public static IEnumerable<List<Linea>> Escenas()
        {
            yield return IntroPuerto(); yield return IntroGrog(); yield return IntroBarca();
            yield return LlegadaBarco(); yield return GuardiaYPolizon(); yield return JuegaOMuere(); yield return UltimoAviso(); yield return SeAcaboElMinuto(); yield return IntentaHuir(); yield return GuardiaPide(); yield return GuardiaVerdad(); yield return GuardiaAviso();
            yield return GuardiaCapitan(); yield return GuardiaDispara(); yield return GuardiaOro(); yield return GuardiaMapa();
            yield return GuardiaBoleto(); yield return GuardiaSinBoletoOtraVez();
            yield return VorticeSaluda(); yield return ReglasDeLaCasa(); yield return AntesNivel1(); yield return AntesNivel2(); yield return AntesNivel3(); yield return PerdioSinBoleto(); yield return MesaGanada();
            yield return EligeOro(); yield return EligeMapa(); yield return EligeBoleto();
            yield return PrecipicioInicio(); yield return AbismoInicio(); yield return AcertijoReglas(); yield return AcertijoPista1(); yield return AcertijoPista2(); yield return PuertaFalsa(); yield return LeonGatito(); yield return PuertaVerdadera(); yield return Tripulante(); yield return AntesNivel1(); yield return AntesNivel2(); yield return AntesNivel3(); yield return Pasillo(); yield return Caida(); yield return PrecipicioFinal(); yield return ManotazoLlegada(); yield return ManotazoReglasCortas(); yield return ManotazoRonda2(); yield return ManotazoRonda3(); yield return ManotazoRonda4(); yield return ManotazoBebida(); yield return ManotazoUltima(); yield return ManotazoGanado(); yield return ManotazoPerdido(); yield return Muerte();
        }
    }
}
