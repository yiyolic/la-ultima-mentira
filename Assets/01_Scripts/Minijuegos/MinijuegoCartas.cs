using System;
using System.Linq;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Adaptador: el juego de cartas del mentiroso (GameManager) visto como un IMinijuego.
    /// GameManager sigue llevando su propio bucle; este componente solo traduce entrada y salida.
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public class MinijuegoCartas : MonoBehaviour, IMinijuego
    {
        public string Id => "cartas";
        public bool EnCurso { get; private set; }
        public event Action<ResultadoMinijuego> OnResultado;

        GameManager gm;
        ContextoMinijuego ctx;

        void Awake() => gm = GetComponent<GameManager>();

        public void Iniciar(MinijuegoConfig config, ContextoMinijuego contexto)
        {
            ctx = contexto;
            gm.FinExterno = contexto.Partida == null;
            var partida = contexto.Partida ?? APartida(contexto);
            EnCurso = true;
            gm.PartidaTerminada -= AlTerminarPartida;
            gm.PartidaTerminada += AlTerminarPartida;
            gm.ArrancarCartas(partida);
        }

        public void Turno() { /* el GameLoop de GameManager lleva los turnos */ }

        public void Terminar()
        {
            EnCurso = false;
            if (gm != null) gm.PartidaTerminada -= AlTerminarPartida;
        }

        void AlTerminarPartida(bool victoria, MotivoDerrota motivo, string detalle)
        {
            if (!EnCurso) return;
            EnCurso = false;
            gm.PartidaTerminada -= AlTerminarPartida;

            int credito = gm.Viewer != null ? Mathf.Max(0, gm.Viewer.Credibility) : 0;
            int dificultad = ctx != null ? ctx.Dificultad : 1;
            bool jefe = ctx != null && ctx.EsJefe;
            OnResultado?.Invoke(new ResultadoMinijuego
            {
                MinijuegoId = Id,
                Victoria = victoria,
                Puntos = victoria ? Puntuacion.Victoria(dificultad, jefe, credito) : Puntuacion.Derrota,
                Motivo = victoria ? MotivoDerrota.Ninguno : motivo,
                Detalle = ctx != null && ctx.Modo == Modo.Multijugador && gm.Winner != null ? gm.Winner.Name + " gana" : detalle,
            });
        }

        /// <summary>Traduce un contexto genérico a la Partida que entiende GameManager.</summary>
        static Partida APartida(ContextoMinijuego c)
        {
            if (c.Modo == Modo.Multijugador) return GameManager.NuevoMultijugador(Mathf.Max(2, c.Humanos));
            var p = new Partida { Modo = c.Modo == Modo.Historia ? Modo.Arcade : c.Modo, Jugador = c.Jugador ?? Capitanes.Principal, Humanos = 1 };
            p.Rivales.AddRange(c.Rivales.Count > 0
                ? c.Rivales
                : Capitanes.Todos().Where(d => d != p.Jugador && !d.EsGrumete).Take(Mathf.Clamp(c.Dificultad, 1, 3)));
            // la dificultad de GameManager sale de Etapa / Escalera.Count
            for (int i = 0; i < 3; i++) p.Escalera.Add(p.Rivales[0]);
            p.Etapa = Mathf.Clamp(c.Dificultad - 1, 0, 2);
            p.Final = c.EsJefe;
            return p;
        }
    }
}
