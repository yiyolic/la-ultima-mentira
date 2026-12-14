using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LUM
{
    public enum PasoAventura { Inicio, Intro, BarcoLlegada, BuscaBoleto, Premio, ConBoleto, Precipicio, FinPrologo, Abismo, Manotazo, FinCapitulo }
    public enum Premio { Ninguno, Boleto, Oro, Mapa }

    /// <summary>Partida guardada de la aventura (va aparte del perfil de las cartas).</summary>
    [Serializable]
    public class DatosAventura
    {
        public string Protagonista = "finn";
        public PasoAventura Paso = PasoAventura.Inicio;
        public Premio Premio = Premio.Ninguno;
        public int Doblones;
        public int Vidas = 3;
        public int Credibilidad = 3;
        public int Muertes;
        public bool HablóConGuardia;
        public bool GanóMesa;
        public bool ResultadoPendiente;   // vuelve de la mesa de cartas y hay que contarlo
        public bool UltimaVictoria;
        public bool ReaparecerEnMesa;
        public bool ManotazoVisto;      // ya te explicaron el Manotazo
        public int NivelMesa = 1;          // (antiguo) Apuestas por niveles
        public int PartidaMesa = 1;        // desafío de la mesa: partida 1..4 en la que estás
        public bool TutorialMesaVisto;     // la explicación de la mesa ya se dio (no se repite)
        public int NivelAnterior = 1;      // para contar subidas y bajadas al volver
        public int FallosAcertijo;         // veces que eligió la puerta falsa
        public bool HabloTripulante;
        public int ControlPrecipicio;      // último punto de control del Paso del Vacío     // tras morir por no jugar o perder: vuelves junto a la mesa
    }

    /// <summary>
    /// La aventura: intro de película → barco → mesa del mentiroso → premio → precipicio.
    /// Guarda el avance y lleva de una escena a otra.
    /// </summary>
    public static class Aventura
    {
        public const string EscInicio = "Aventura_Inicio";
        public const string EscIntro = "Aventura_Intro";
        public const string EscBarco = "Aventura_Barco";
        public const string EscMesa = "Aventura_Mesa";
        public const string EscPrecipicio = "Aventura_Precipicio";
        public const string EscAbismo = "Aventura_Abismo";
        public const string EscManotazo = "Aventura_Manotazo";
        public const string EscCartasClasico = "LaUltimaMentira";

        public const int MaxCredibilidad = 3;
        /// <summary>3 vidas, o 3 + 5 con el control maestro.</summary>
        public static int MaxVidas => 3 + (Perfil.Maestro ? Perfil.VidasMaestro : 0);
        const string Clave = "LUM_Aventura_v1";

        static DatosAventura d;
        public static DatosAventura D { get { if (d == null) Cargar(); return d; } }

        public static bool HayPartida => PlayerPrefs.HasKey(Clave) && D.Paso > PasoAventura.Inicio;

        static void Cargar()
        {
            try { d = PlayerPrefs.HasKey(Clave) ? JsonUtility.FromJson<DatosAventura>(PlayerPrefs.GetString(Clave)) : null; }
            catch { d = null; }
            if (d == null) d = new DatosAventura();
        }

        public static void Guardar()
        {
            PlayerPrefs.SetString(Clave, JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }

        public static void Nueva(string protagonista)
        {
            d = new DatosAventura { Protagonista = protagonista, Paso = PasoAventura.Intro, Doblones = 40 };
            Guardar();
            Ir(EscIntro);
        }

        /// <summary>Continuar desde donde lo dejaste.</summary>
        public static void Continuar()
        {
            switch (D.Paso)
            {
                case PasoAventura.Intro: Ir(EscIntro); break;
                case PasoAventura.Precipicio: Ir(EscPrecipicio); break;
                case PasoAventura.Abismo: Ir(EscAbismo); break;
                case PasoAventura.Manotazo:
                case PasoAventura.FinCapitulo: Ir(EscManotazo); break;
                default: Ir(EscBarco); break;
            }
        }

        public static void Ir(string escena)
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(escena)) SceneManager.LoadScene(escena);
            else Debug.LogWarning("[Aventura] La escena " + escena + " no está en Build Settings. Usa «La Última Mentira/Aventura: generar escenas».");
        }

        public static void Menu() => Ir(EscInicio);

        // ───────── Mesa de cartas ─────────

        /// <summary>La mesa de Apuestas del barco: el desafío de cuatro partidas (ver <see cref="DesafioMesa"/>).</summary>
        public static void JugarMesa()
        {
            DesafioMesa.Entrar();
        }

        /// <summary>Lo llama Flujo al acabar la partida de cartas de la aventura.</summary>
        public static void VolverDeMesa(bool victoria)
        {
            D.ResultadoPendiente = true;
            D.UltimaVictoria = victoria;
            if (victoria) D.GanóMesa = true;
            Guardar();
            Ir(EscBarco);
        }
    }

    /// <summary>
    /// Desafío de la mesa de Apuestas: cuatro partidas seguidas, todos contra todos.
    ///   Partida 1:  6 cartas · tú y 1 rival (tutorial, sólo la primera vez)
    ///   Partida 2: 12 cartas · tú y 2 rivales
    ///   Partida 3: 23 cartas · tú y 3 rivales
    ///   Partida 4: mazo completo (52) · tú y 3 rivales
    /// Ganas: subes a la siguiente (ganar la 4 completa el desafío). Pierdes: bajas una (en la 1 la repites).
    /// Cada partida se juega recargando la escena de la mesa: no queda nada de la anterior (cartas, turnos, acciones).
    /// </summary>
    public static class DesafioMesa
    {
        public const int Total = 4;
        static readonly int[] Cartas = { 6, 12, 23, 52 };
        static readonly int[] Rivales = { 1, 2, 3, 3 };

        public static int Actual => Mathf.Clamp(Aventura.D.PartidaMesa, 1, Total);
        /// <summary>true en la partida que lleva la explicación (sólo la primera vez de todas).</summary>
        public static bool EsTutorial { get; private set; }
        /// <summary>Texto del cambio de partida para enseñarlo al empezar la siguiente (null = ninguno).</summary>
        public static string Aviso;

        /// <summary>Desde el barco: empieza (o retoma) el desafío en la partida guardada.</summary>
        public static void Entrar()
        {
            Aviso = null;
            Lanzar();
        }

        static void Lanzar()
        {
            var d = Aventura.D;
            int n = Actual;
            d.PartidaMesa = n;
            EsTutorial = n == 1 && !d.TutorialMesaVisto;
            if (EsTutorial) d.TutorialMesaVisto = true;   // se marca ya: si pierde, no se repite

            var prota = Reparto.Prota;
            var ctx = new ContextoMinijuego { Modo = Modo.Arcade, Jugador = prota.Def, Dificultad = Mathf.Clamp(n, 1, 3) };
            // el tripulante que explica es siempre el rival de la primera partida (y se sienta en todas)
            var lista = Reparto.RivalesMesa(3);
            var tutor = Reparto.Tripulante != null ? Reparto.Tripulante.Def : null;
            if (tutor != null && lista.Remove(tutor)) lista.Insert(0, tutor);
            ctx.Rivales.AddRange(lista.GetRange(0, Mathf.Min(Rivales[n - 1], lista.Count)));
            GameManager.Ajuste = new AjusteMesa
            {
                Nivel = n,
                Partida = n,
                CartasTotales = Cartas[n - 1],
                CartasPorJugador = Mathf.CeilToInt(Cartas[n - 1] / (float)(Rivales[n - 1] + 1)),
                SinJokers = true,
                CargasJugador = 1,
                Tutorial = EsTutorial,
                AcusarEntreBots = 1f,   // todos contra todos: los rivales también se acusan entre ellos
            };
            Flujo.Pendiente = new Lanzamiento { Origen = Origen.Aventura, MinijuegoId = "cartas", Ctx = ctx };
            GameManager.Pendiente = null;
            Aventura.Guardar();
            Aventura.Ir(Aventura.EscMesa);
        }

        /// <summary>Resultado de la partida: devuelve el título y el texto del cambio, y deja apuntada la siguiente.</summary>
        public static (string titulo, string detalle, bool completado) Resolver(bool victoria)
        {
            var d = Aventura.D;
            int n = Actual;
            string titulo = (victoria ? "¡GANASTE LA PARTIDA " : "PERDISTE LA PARTIDA ") + n + " DE " + Total + "!";
            if (victoria && n == Total)
            {
                d.PartidaMesa = 1;
                Aventura.Guardar();
                return ("¡DESAFÍO COMPLETADO!", "Ganaste las cuatro partidas de la mesa de Apuestas.", true);
            }
            int sig = victoria ? n + 1 : Mathf.Max(1, n - 1);
            d.PartidaMesa = sig;
            Aventura.Guardar();
            string detalle;
            if (victoria) detalle = "Pasas a la Partida " + sig + " de " + Total + ": " + Descripcion(sig) + ".";
            else if (n == 1) detalle = "Vuelves a intentar la Partida 1 de " + Total + ": " + Descripcion(1) + ".";
            else detalle = "Vuelves a la Partida " + sig + " de " + Total + ": " + Descripcion(sig) + ".";
            Aviso = "Partida " + sig + " de " + Total;
            return (titulo, detalle, false);
        }

        public static string Descripcion(int n)
        {
            n = Mathf.Clamp(n, 1, Total);
            string cartas = n == Total ? "mazo completo" : Cartas[n - 1] + " cartas";
            int r = Rivales[n - 1];
            return cartas + ", tú y " + r + (r == 1 ? " rival" : " rivales");
        }

        /// <summary>Siguiente partida (escena recargada, todo desde cero).</summary>
        public static void Siguiente() => Lanzar();
    }
}
