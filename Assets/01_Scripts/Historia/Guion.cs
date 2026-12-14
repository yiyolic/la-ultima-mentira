using System.Collections.Generic;

namespace LUM
{
    /// <summary>
    /// El drama de la Historia: escenas antes de cada minijuego, inicio y final de cada acto.
    /// Arco: llegas sin nada a Puerto Calavera, Maw se une a ti, consigues el mapa,
    /// alguien te traiciona en alta mar… y en la isla descubres que fue Maw, al servicio del Almirante.
    /// </summary>
    public static class Guion
    {
        static Linea N(string t, bool i = false) => new Linea("NARRADOR", t, i);
        static Linea L(string q, string t, bool i = false) => new Linea(q, t, i);

        public static List<Linea> IntroActo(int acto)
        {
            switch (acto)
            {
                case 1: return new List<Linea>
                {
                    N("ACTO I · EL PUERTO"),
                    N("Puerto Calavera. Lluvia, ron barato y deudas. Llegas sin barco, sin oro… con una sola habilidad."),
                    L("TU", "Dicen que aquí está el mapa de la Última Mentira. El tesoro que nadie ha encontrado."),
                    L("MAW", "Je. Todos lo buscan, forastero. Y todos acaban en el fondo del puerto."),
                    L("TU", "¿Y tú quién eres?"),
                    L("MAW", "Maw. Cargo barriles. Si ganas en las mesas de esta taberna… quizá cargue los tuyos."),
                };
                case 2: return new List<Linea>
                {
                    N("ACTO II · LA TRAVESÍA"),
                    N("Tienes barco, tripulación y el mapa. Pero en alta mar el viento cambia… y también las lealtades."),
                    L("NAVEGANTE", "Tres semanas hasta la Isla del Tesoro, capitán. Si las estrellas no mienten."),
                    L("MAW", "Las estrellas no. Los hombres sí. Yo vigilaré el mapa esta noche."),
                    L("TU", "Gracias, Maw. Eres el único en quien confío."),
                    N("Maw sonríe. Demasiado."),
                };
                case 3: return new List<Linea>
                {
                    N("ACTO III · LA ISLA DEL TESORO"),
                    N("El mapa desapareció en plena travesía. Llegas a la isla guiado solo por la memoria… y por la rabia."),
                    L("TU", "Alguien de mi tripulación me ha traicionado. Y lo voy a encontrar."),
                    L("MAW", "Capitán… la isla está maldita. Quizá deberíamos volver."),
                    L("TU", "¿Volver? ¿Ahora? ¿Por qué tienes tanta prisa, Maw?"),
                    L("MAW", "…Por nada. Por nada, capitán."),
                };
            }
            return null;
        }

        public static List<Linea> FinActo(int acto)
        {
            switch (acto)
            {
                case 1: return new List<Linea>
                {
                    L("MANTIS", "Ganaste la subasta… y el mapa. Clic, clic. Me uno a tu tripulación, capitán."),
                    L("MAW", "Tenemos barco. Tenemos mapa. Mañana zarpamos."),
                    N("Esa noche, alguien escribe una carta al Almirante. La firma está manchada de grasa de barril.", true),
                };
                case 2: return new List<Linea>
                {
                    L("GRUMETE", "¡Capitán! ¡El mapa! ¡Ha desaparecido!", true),
                    L("TU", "Lo vigilaba Maw… ¿dónde estabas, Maw?"),
                    L("MAW", "Dormía, capitán. Como todos. Habrá sido el grumete."),
                    L("NAVEGANTE", "Puedo guiarte a la isla sin mapa. Pero cuídate las espaldas."),
                };
                case 3: return new List<Linea>
                {
                    L("MAW", "Sí. Fui yo. El Almirante me prometió la mitad del tesoro.", true),
                    L("TU", "Confié en ti desde la primera mano de cartas."),
                    L("MAW", "Por eso fue tan fácil, capitán. La mejor mentira es la que te cuenta un amigo."),
                    N("La tripulación arroja a Maw al mar. El cofre de la Última Mentira se abre ante ti."),
                    N("Dentro no hay oro. Solo un espejo… y una nota: «El mayor tesoro es saber cuándo te mienten»."),
                    L("TU", "…Je. Entonces soy el pirata más rico de los siete mares."),
                    N("FIN. Gracias por jugar a La Última Mentira."),
                };
            }
            return null;
        }

        /// <summary>Escena antes del primer combate de cada minijuego (índice = Orden - 1).</summary>
        public static List<Linea> Antes(int orden)
        {
            switch (orden)
            {
                // ── Acto 1 ──
                case 1: return new List<Linea>
                {
                    N("Taberna «El Ancla Rota». Humo, velas y una mesa donde se juega al mentiroso."),
                    L("RIVAL", "¿Un forastero? Siéntate. Aquí se apuesta la dignidad… y la bolsa."),
                    L("TU", "Repartid. Hoy esta taberna va a aprender mi nombre."),
                };
                case 2: return new List<Linea>
                {
                    L("MAW", "Ese trilero del muelle nunca pierde. Dicen que la perla ni siquiera está bajo las conchas."),
                    L("RIVAL", "¡Sigue la perla, sigue la perla! Un doblón y te hago rico."),
                    L("TU", "Mira sus manos, Maw. Yo miraré sus mentiras."),
                };
                case 3: return new List<Linea>
                {
                    N("Para reclutar tripulación hay que beber con ella. Y farolear sin que se note."),
                    L("RIVAL", "El ron más fuerte se lleva el bote. ¿Aguantas, o te retiras como un grumete?"),
                    L("GRUMETE", "Yo me retiraría…"),
                };
                case 4: return new List<Linea>
                {
                    L("RIVAL", "Mi barco contra tu bolsa. A los dados. Y si gritas mentiroso, más te vale tener razón."),
                    L("MAW", "Ese barco es perfecto, capitán. Gánalo."),
                };
                case 5: return new List<Linea>
                {
                    N("Isla del Mercado. Todos cambian algo. Todos mienten sobre lo que vale."),
                    L("RIVAL", "Esta seda vale una fortuna. Palabra de pirata. Bueno… casi."),
                };
                case 6: return new List<Linea>
                {
                    N("La subasta del mapa de la Última Mentira. Los cofres se abren al final."),
                    L("ESPECTRAL", "Pujaré por las almas… y por el mapa. Ten cuidado con lo que dicen los demás."),
                    L("RIVAL", "Ese cofre está vacío, te lo aseguro. Jejeje."),
                };
                // ── Acto 2 ──
                case 7: return new List<Linea>
                {
                    L("NAVEGANTE", "Dos capitanes te venden la ruta. Uno de los mapas es falso, lo huelo."),
                    L("MAW", "Compra el primero. Es más barato."),
                    L("TU", "Lo barato, Maw, suele salir carísimo."),
                };
                case 8: return new List<Linea>
                {
                    N("Puerto de la Corona. La guardia del Almirante revisa cada barco."),
                    L("RIVAL", "¿Qué llevas en esas bodegas, capitán?"),
                    L("MAW", "Déjame hablar a mí… digo, como quieras."),
                };
                case 9: return new List<Linea>
                {
                    L("GRUMETE", "¡Botellas en el agua! ¡Muchas! ¡Con mensajes!"),
                    L("NAVEGANTE", "Algunas las tiran otros buscadores para despistarnos. Lee con cabeza."),
                };
                case 10: return new List<Linea>
                {
                    N("Una tormenta. Olas como montañas. La brújula gira como loca.", true),
                    L("MAW", "¡El norte está a babor, capitán! ¡Hazme caso!"),
                    L("NAVEGANTE", "Maw… la brújula dice otra cosa."),
                };
                case 11: return new List<Linea>
                {
                    L("MANTIS", "Atrapé a un espía en la bodega. Clic, clic. Hará el favor de hablar."),
                    L("RIVAL", "No sé nada… no vi nada… no conozco a ningún Maw."),
                    L("TU", "¿Maw? Nadie ha dicho ese nombre."),
                };
                case 12: return new List<Linea>
                {
                    N("Esa noche desaparece el mapa. Cada tripulante tiene una versión."),
                    L("MAW", "Fue el grumete, capitán. Lo vi rondar el camarote."),
                    L("GRUMETE", "¡Mentira! ¡Yo estaba en la cocina!"),
                };
                // ── Acto 3 ──
                case 13: return new List<Linea>
                {
                    N("La Isla del Tesoro. Niebla verde y un silencio que muerde."),
                    L("FANTASMA", "Uuuuh… otro buscador. Te diré dónde cavar… o quizá no."),
                    L("TU", "Los muertos también mienten, ¿eh?"),
                    L("FANTASMA", "Solo una vez, mortal. Solo una vez."),
                };
                case 14: return new List<Linea>
                {
                    L("RIVAL", "Encontramos parte del botín. A partes iguales… ¿verdad, socio?"),
                    L("MAW", "No te fíes de nadie, capitán. Excepto de Maw, claro."),
                };
                case 15: return new List<Linea>
                {
                    L("RIVAL", "El que cave primero se lo queda. Lo decidiremos con el cañón."),
                    L("TU", "Carga. Y dime cuántas balas… si te atreves a decir la verdad."),
                };
                case 16: return new List<Linea>
                {
                    N("Soldados del Almirante te rodean en la playa. Alguien les dijo dónde estabas.", true),
                    L("ALMIRANTE", "Capitán pirata: queda acusado de robo, contrabando y mentir. Sobre todo de mentir."),
                    L("TU", "¿Quién le dio mi rumbo, Almirante?"),
                    L("ALMIRANTE", "Un amigo suyo. Uno muy grande. Que comience el juicio."),
                };
                case 17: return new List<Linea>
                {
                    N("Escapas del juicio en una balsa con tus últimos aliados. No caben todos."),
                    L("RIVAL", "Juremos lealtad. Y que caiga el que mienta."),
                };
                case 18: return new List<Linea>
                {
                    N("El barco, de noche. Alguien sabotea la nave mientras todos duermen.", true),
                    L("MAW", "La tripulación se amotina, capitán. Dicen que el traidor eres tú."),
                    L("TU", "Entonces descubriré quién es el de verdad. Antes de que tome mi barco."),
                };
            }
            return null;
        }

        /// <summary>Frase antes del jefe de cada minijuego.</summary>
        public static List<Linea> AntesJefe(int orden) => new List<Linea>
        {
            L("RIVAL", orden == 18 ? "Se acabaron las mentiras, capitán." : "¿Crees que has ganado? Ahora juego en serio."),
            L("TU", "Tres victorias seguidas. Ni una menos."),
        };
    }
}
