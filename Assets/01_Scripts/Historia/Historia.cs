using System.Collections.Generic;
using System.Linq;

namespace LUM
{
    /// <summary>
    /// Modo Historia: 3 actos, 18 minijuegos. Cada minijuego tiene 3 combates y un jefe.
    /// Regla: combate ganado → avanzas; combate perdido → retrocedes uno.
    /// Jefe: 3 victorias seguidas; si pierdes, la racha vuelve a 0.
    /// </summary>
    public static class Historia
    {
        public const int Combates = 3;
        public const int VictoriasJefe = 3;

        public static bool Completada => Perfil.D.HistoriaIdx >= CatalogoMinijuegos.Todos.Count;
        public static MinijuegoConfig Actual => Completada ? null : CatalogoMinijuegos.Todos[Perfil.D.HistoriaIdx];
        public static bool EnJefe => Perfil.D.Combate >= Combates;
        public static int ActoActual => Actual != null ? Actual.Acto : 3;

        // ───────────── Trama ─────────────

        public static readonly string[] IntroActo =
        {
            "",
            "Llegas a Puerto Calavera con los bolsillos vacíos y una sola habilidad: mentir mejor que nadie. Para conseguir barco y tripulación tendrás que ganarte un nombre en las tabernas.",
            "Ya tienes barco y un mapa del tesoro de la Última Mentira. Pero todos los capitanes del mar lo buscan, y en alta mar nadie dice la verdad.",
            "Alguien de tu tripulación te traicionó y te robó el mapa. En la Isla del Tesoro descubrirás quién fue. La venganza también se gana mintiendo.",
        };

        public static readonly string[] FinActo =
        {
            "",
            "Ganaste la subasta: el mapa del tesoro y tu primer barco son tuyos. El Corsario Mantis se une a tu causa.",
            "En plena travesía, una noche desaparece el mapa. Uno de los tuyos te ha traicionado… La Navegante se ofrece a guiarte hasta la isla.",
            "El motín terminó. El traidor confesó y el tesoro de la Última Mentira es tuyo. Ahora eres la leyenda de los siete mares.",
        };

        /// <summary>Una línea de trama antes de cada minijuego (índice = Orden - 1).</summary>
        public static readonly string[] Escena =
        {
            "En la taberna «El Ancla Rota» se juega al mentiroso. Si ganas, la gente empezará a hablar de ti.",
            "Un estafador del puerto apuesta a que no encuentras su perla. Dicen que nunca pierde.",
            "La tripulación que quieres reclutar solo respeta a quien aguanta un farol con ron en la mano.",
            "Para conseguir tu primer barco tendrás que ganárselo a los dados a un viejo capitán.",
            "En la isla del mercado todos cambian cosas… y todos exageran lo que valen.",
            "Se subasta el mapa de la Última Mentira. Los demás pujadores farolean para que pagues de más.",
            "Dos capitanes te venden la ruta al tesoro. Uno de los mapas es falso.",
            "La guardia del puerto revisa cada barco. Tienes que pasar el mapa sin que lo encuentren.",
            "El mar trae botellas con mensajes. Algunas son trampas de otros buscadores de tesoros.",
            "Una tormenta te desvía. Alguien de la tripulación miente sobre la brújula.",
            "Atrapas a un espía a bordo. Tiene que contarte quién lo envió… y miente.",
            "El mapa ha desaparecido. Cada tripulante da su versión. El ladrón está entre ellos.",
            "En la Isla del Tesoro te recibe un pirata fantasma que solo dice verdades a medias.",
            "Recuperas parte del botín y debes repartirlo con un aliado. ¿Confías en él?",
            "Un capitán rival te reta a la ruleta del cañón por el derecho a cavar primero.",
            "El almirante te detiene y te juzga. Tu coartada tiene que aguantar.",
            "Los últimos aliados juran lealtad… pero alguien romperá su palabra.",
            "Final: la tripulación se amotina. Descubre al traidor antes de que tome el barco.",
        };

        // ───────────── Rivales ─────────────

        static List<CapitanDef> Rivales(CapitanDef jugador) =>
            Capitanes.Lista.Where(c => c != jugador).ToList();

        /// <summary>Rival del combate actual: rota por minijuego; el jefe es siempre el más duro del acto.</summary>
        public static CapitanDef RivalDe(MinijuegoConfig m, int combate, CapitanDef jugador)
        {
            var r = Rivales(jugador);
            if (r.Count == 0) return Capitanes.Grumete;
            if (combate >= Combates) return r[(m.Acto + 1) % r.Count];
            return r[(m.Orden + combate) % r.Count];
        }

        public static ContextoMinijuego ContextoActual(CapitanDef jugador)
        {
            var m = Actual;
            if (m == null) return null;
            return Contexto(m, Perfil.D.Combate, jugador, Modo.Historia);
        }

        public static ContextoMinijuego Contexto(MinijuegoConfig m, int combate, CapitanDef jugador, Modo modo)
        {
            bool jefe = combate >= Combates;
            var ctx = new ContextoMinijuego
            {
                Modo = modo,
                Jugador = jugador,
                Dificultad = jefe ? 3 : combate + 1,
                EsJefe = jefe,
            };
            ctx.Rivales.Add(RivalDe(m, combate, jugador));
            // las cartas con más jugadores en combates altos
            if (m.Id == "cartas" && (jefe || combate >= 2))
                foreach (var c in Rivales(jugador)) if (!ctx.Rivales.Contains(c) && ctx.Rivales.Count < (jefe ? 3 : 2)) ctx.Rivales.Add(c);
            return ctx;
        }

        public static string Etiqueta()
        {
            if (Completada) return "Historia completada";
            var d = Perfil.D;
            return "Acto " + ActoActual + " · " + Actual.Nombre + " · " +
                   (EnJefe ? "JEFE (" + d.RachaJefe + "/" + VictoriasJefe + " seguidas)" : "Combate " + (d.Combate + 1) + "/" + Combates);
        }

        // ───────────── Avance ─────────────

        public struct Avance
        {
            public string Texto;
            public bool MinijuegoSuperado;
            public bool ActoTerminado;
            public int Acto;
        }

        public static Avance Aplicar(ResultadoMinijuego r, List<string> novedades)
        {
            var d = Perfil.D;
            var a = new Avance();
            var m = Actual;
            if (m == null || r.MinijuegoId != m.Id) { a.Texto = ""; return a; }
            a.Acto = m.Acto;
            if (!r.Victoria && Perfil.Maestro)
            {
                a.Texto = "Control maestro: esta derrota no te hace retroceder.";
                return a;
            }

            if (!EnJefe)
            {
                if (r.Victoria)
                {
                    d.Combate++;
                    a.Texto = EnJefe ? "¡Combates superados! Ahora, el JEFE: gánale 3 veces seguidas." : "Avanzas al combate " + (d.Combate + 1) + " de " + Combates + ".";
                    if (EnJefe) { d.RachaJefe = 0; d.JefeSinPerder = true; }
                }
                else if (d.Combate > 0)
                {
                    d.Combate--;
                    a.Texto = "Retrocedes al combate " + (d.Combate + 1) + ".";
                }
                else a.Texto = "Sigues en el combate 1.";
            }
            else
            {
                if (r.Victoria)
                {
                    d.RachaJefe++;
                    if (d.RachaJefe >= VictoriasJefe)
                    {
                        a.MinijuegoSuperado = true;
                        Perfil.De(m.Id).Superado = true;
                        if (d.JefeSinPerder) { var t = Trofeos.Dar("jefelimpio"); if (t != null) novedades.Add(t); }
                        novedades.Add("Minijuego desbloqueado en Arcade y Multijugador: " + m.Nombre);
                        d.HistoriaIdx++;
                        d.Combate = 0;
                        d.RachaJefe = 0;
                        var sig = Actual;
                        if (sig == null || sig.Acto != m.Acto)
                        {
                            a.ActoTerminado = true;
                            var t = Trofeos.Dar("acto" + m.Acto);
                            if (t != null) novedades.Add(t);
                            var cap = CapitanDelActo(m.Acto);
                            if (cap != null && Progreso.Desbloquear(cap)) novedades.Add("Nuevo capitán: " + cap.Nombre);
                        }
                        a.Texto = "¡Jefe vencido! " + m.Nombre + " superado.";
                    }
                    else a.Texto = "Jefe: " + d.RachaJefe + " de " + VictoriasJefe + " victorias seguidas.";
                }
                else
                {
                    d.RachaJefe = 0;
                    d.JefeSinPerder = false;
                    a.Texto = "El jefe te venció: la racha vuelve a 0.";
                }
            }
            Perfil.Guardar();
            return a;
        }

        static CapitanDef CapitanDelActo(int acto)
        {
            string id = acto == 1 ? "corsario" : acto == 2 ? "navegante" : "espectral";
            return Capitanes.Lista.FirstOrDefault(c => c.Id == id);
        }
    }
}
