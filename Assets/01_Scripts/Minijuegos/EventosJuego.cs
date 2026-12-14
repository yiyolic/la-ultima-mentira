using System;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Bus de eventos entre la lógica (Claude) y lo visual (Codex).
    /// La parte visual se suscribe en OnEnable y se desuscribe en OnDisable;
    /// nunca llama a la lógica directamente.
    /// </summary>
    public static class EventosJuego
    {
        /// <summary>Arranca un minijuego.</summary>
        public static event Action<MinijuegoConfig, ContextoMinijuego> MinijuegoIniciado;
        /// <summary>Un jugador anuncia su jugada. (índice jugador, cantidad, ¿es mentira?) — la mentira solo la debe usar la IA/depuración, nunca mostrarse.</summary>
        public static event Action<int, int, bool> MentiraAnunciada;
        /// <summary>(índice acusador, índice acusado)</summary>
        public static event Action<int, int> Acusacion;
        /// <summary>Se revelan las cartas. (índice acusado, ¿era mentira?)</summary>
        public static event Action<int, bool> Revelacion;
        /// <summary>El capitán hace su gesto involuntario. (índice jugador, tic)</summary>
        public static event Action<int, Tic> TicDelator;
        /// <summary>Fin de partida de cualquier minijuego.</summary>
        public static event Action<ResultadoMinijuego> Resultado;

        public static void PublicarInicio(MinijuegoConfig c, ContextoMinijuego ctx) => Lanzar(MinijuegoIniciado, h => h(c, ctx));
        public static void PublicarAnuncio(int jugador, int cantidad, bool mentira) => Lanzar(MentiraAnunciada, h => h(jugador, cantidad, mentira));
        public static void PublicarAcusacion(int acusador, int acusado) => Lanzar(Acusacion, h => h(acusador, acusado));
        public static void PublicarRevelacion(int acusado, bool eraMentira) => Lanzar(Revelacion, h => h(acusado, eraMentira));
        public static void PublicarTic(int jugador, Tic tic) => Lanzar(TicDelator, h => h(jugador, tic));
        public static void PublicarResultado(ResultadoMinijuego r)
        {
            Debug.Log("[Mentiroso] Resultado " + r);
            Lanzar(Resultado, h => h(r));
        }

        /// <summary>Un suscriptor que falla no puede romper la partida.</summary>
        static void Lanzar<T>(T evento, Action<T> invocar) where T : class
        {
            var del = evento as Delegate;
            if (del == null) return;
            foreach (var d in del.GetInvocationList())
            {
                try { invocar(d as T); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }
    }
}
