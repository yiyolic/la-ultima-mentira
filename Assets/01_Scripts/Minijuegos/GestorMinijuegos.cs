using System;
using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Carga y descarga minijuegos. Cada minijuego se registra con su Id y una fábrica
    /// que lo añade como componente. El juego de cartas ya viene registrado.
    /// </summary>
    public class GestorMinijuegos : MonoBehaviour
    {
        public static GestorMinijuegos I { get; private set; }

        static readonly Dictionary<string, Func<GameObject, IMinijuego>> fabricas =
            new Dictionary<string, Func<GameObject, IMinijuego>>
            {
                { "cartas", go => { var m = go.GetComponent<MinijuegoCartas>(); return m != null ? m : go.AddComponent<MinijuegoCartas>(); } },
                { "perla", Nuevo<MJPerla> },
                { "ron", Nuevo<MJRon> },
                { "dados", Nuevo<MJDados> },
                { "trueque", Nuevo<MJTrueque> },
                { "subasta", Nuevo<MJSubasta> },
                { "mapa", Nuevo<MJMapa> },
                { "contrabando", Nuevo<MJContrabando> },
                { "botella", Nuevo<MJBotella> },
                { "tormenta", Nuevo<MJTormenta> },
                { "interrogatorio", Nuevo<MJInterrogatorio> },
                { "testigo", Nuevo<MJTestigo> },
                { "fantasma", Nuevo<MJFantasma> },
                { "botin", Nuevo<MJBotin> },
                { "canon", Nuevo<MJCanon> },
                { "juicio", Nuevo<MJJuicio> },
                { "juramento", Nuevo<MJJuramento> },
                { "motin", Nuevo<MJMotin> },
            };

        static IMinijuego Nuevo<T>(GameObject go) where T : MinijuegoBase
        {
            var viejo = go.GetComponent<T>();
            if (viejo != null) Destroy(viejo);
            return go.AddComponent<T>();
        }

        /// <summary>Minijuegos con modo para varios jugadores en el mismo equipo.</summary>
        public static readonly HashSet<string> MultijugadorIds = new HashSet<string> { "cartas", "dados", "contrabando", "canon" };
        public static int MaxJugadores(string id) => id == "cartas" || id == "dados" ? 4 : 2;
        public static string JugadoresTexto(string id) => "2 a " + MaxJugadores(id) + " jugadores";

        public static void Registrar(string id, Func<GameObject, IMinijuego> fabrica) => fabricas[id] = fabrica;
        public static bool EstaDisponible(string id) => fabricas.ContainsKey(id);

        public IMinijuego Actual { get; private set; }
        public MinijuegoConfig ConfigActual { get; private set; }
        public ContextoMinijuego ContextoActual { get; private set; }

        /// <summary>Se dispara al acabar el minijuego actual (además de EventosJuego.Resultado).</summary>
        public event Action<ResultadoMinijuego> Terminado;

        void Awake() => I = this;
        void OnDestroy() { if (I == this) I = null; }

        public IMinijuego Cargar(string id, ContextoMinijuego ctx) => Cargar(CatalogoMinijuegos.Buscar(id), ctx);

        public IMinijuego Cargar(MinijuegoConfig config, ContextoMinijuego ctx)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (!fabricas.TryGetValue(config.Id, out var fabrica))
            {
                Debug.LogWarning($"[Mentiroso] El minijuego «{config.Nombre}» todavía no está programado.");
                return null;
            }

            Descargar();
            ConfigActual = config;
            ContextoActual = ctx ?? new ContextoMinijuego();
            Actual = fabrica(gameObject);
            Actual.OnResultado += AlTerminar;
            EventosJuego.PublicarInicio(config, ContextoActual);
            Actual.Iniciar(config, ContextoActual);
            return Actual;
        }

        public void Descargar()
        {
            if (Actual == null) return;
            Actual.OnResultado -= AlTerminar;
            if (Actual.EnCurso) Actual.Terminar();
            Actual = null;
        }

        void AlTerminar(ResultadoMinijuego r)
        {
            if (string.IsNullOrEmpty(r.MinijuegoId) && ConfigActual != null) r.MinijuegoId = ConfigActual.Id;
            EventosJuego.PublicarResultado(r);
            Terminado?.Invoke(r);
        }
    }
}
