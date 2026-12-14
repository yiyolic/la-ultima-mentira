using System;
using System.Collections.Generic;

namespace LUM
{
    /// <summary>Por qué perdió el jugador. Lo usan los consejos cortos al perder (Fase 2).</summary>
    public enum MotivoDerrota
    {
        Ninguno,
        AcusoVerdad,        // gritó «¡Mentiroso!» y el rival decía la verdad
        PilladoMintiendo,   // le pillaron un farol
        FarolGrande,        // le pillaron mintiendo con muchas cartas a la vez
        NoAcuso,            // dejó pasar una mentira clave
        SinCredibilidad,    // se quedó sin credibilidad por acumulación
        Tiempo,             // se le acabó el tiempo
        Otro
    }

    /// <summary>Resultado de una partida de cualquier minijuego.</summary>
    public struct ResultadoMinijuego
    {
        public string MinijuegoId;
        public bool Victoria;
        public int Puntos;
        public MotivoDerrota Motivo;
        public string Detalle;      // texto libre opcional (p. ej. «golpea la mesa cuando miente»)

        public override string ToString() =>
            $"{MinijuegoId}: {(Victoria ? "VICTORIA" : "DERROTA")} +{Puntos} pts ({Motivo})";
    }

    /// <summary>Datos con los que arranca un minijuego.</summary>
    public class ContextoMinijuego
    {
        public Modo Modo = Modo.Historia;
        public CapitanDef Jugador = Capitanes.Principal;
        public List<CapitanDef> Rivales = new List<CapitanDef>();
        public int Humanos = 1;
        /// <summary>1 a 3 (los tres combates de cada minijuego).</summary>
        public int Dificultad = 1;
        /// <summary>El cuarto combate del minijuego: el jefe.</summary>
        public bool EsJefe;
        /// <summary>Solo para el juego de cartas: la partida original, si viene del flujo antiguo.</summary>
        public Partida Partida;
    }

    /// <summary>
    /// Contrato común de todos los minijuegos de mentir.
    /// La lógica vive en el minijuego; lo visual solo escucha <see cref="EventosJuego"/>.
    /// </summary>
    public interface IMinijuego
    {
        string Id { get; }
        bool EnCurso { get; }

        /// <summary>Prepara y arranca la partida.</summary>
        void Iniciar(MinijuegoConfig config, ContextoMinijuego contexto);

        /// <summary>Avanza un turno. Los minijuegos que llevan su propio bucle (cartas) lo ignoran.</summary>
        void Turno();

        /// <summary>Corta la partida y libera recursos. No emite resultado.</summary>
        void Terminar();

        /// <summary>Se dispara una sola vez al acabar la partida.</summary>
        event Action<ResultadoMinijuego> OnResultado;
    }

    /// <summary>Reglas de puntos comunes: perder suma poco, ganar suma más.</summary>
    public static class Puntuacion
    {
        public const int Derrota = 20;

        public static int Victoria(int dificultad, bool jefe, int credibilidadRestante = 0) =>
            100 + 50 * (UnityEngine.Mathf.Clamp(dificultad, 1, 3) - 1) + (jefe ? 150 : 0) + 20 * credibilidadRestante;
    }
}
