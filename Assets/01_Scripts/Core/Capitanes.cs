using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    public enum Modo { Historia, Arcade, Entrenamiento, Multijugador }

    /// <summary>Cómo ataca cada capitán al ganar un duelo de «¡Mentiroso!».</summary>
    public enum Ataque { Pistola, Ectoplasma, Trabuco, Latigo, Acido, Cuchillas }

    /// <summary>Gesto involuntario («tic») que delata a un capitán cuando miente… casi siempre.</summary>
    public enum Tic { Ninguno, OjosParpadean, GolpeaMesa, Tentaculos, MiraAOtroLado }

    /// <summary>Ficha de un personaje: aspecto, comodín, forma de atacar y forma de mentir.</summary>
    public class CapitanDef
    {
        public string Id;
        public string Nombre;
        public Color Color;
        public Ability? Comodin;
        public Ataque Ataque;
        public Tic Tic;

        [Header("Forma de mentir")]
        public float Farol;          // prob. de colar una carta falsa aunque tenga válidas
        public int CartasAlMentir;   // cuántas cartas suelta cuando no tiene ninguna válida
        public bool Imita;           // copia el número de cartas que jugaste tú
        public float Sospecha;       // multiplicador de acusación
        public float Calculo;        // 0..1: cuánto cuenta cartas
        public float TicMentira;     // prob. de delatarse al mentir
        public float TicVerdad;      // prob. de un tic falso diciendo la verdad

        public string Estilo;        // una línea, se muestra en la selección
        public string Capitulo;      // intro breve del modo Historia
        public string[] Burlas;

        public bool EsGrumete => Id == "grumete";
    }

    public static class Capitanes
    {
        public static readonly CapitanDef Grumete = new CapitanDef
        {
            Id = "grumete", Nombre = "Grumete", Color = new Color(0.95f, 0.85f, 0.6f),
            Comodin = null, Ataque = Ataque.Pistola, Tic = Tic.Ninguno,
            Farol = 0.15f, CartasAlMentir = 1, Sospecha = 1f, Calculo = 0.4f,
            Estilo = "Sin comodín. Gana duelos para conseguir más.",
            Burlas = new string[0],
        };

        public static readonly CapitanDef[] Lista =
        {
            new CapitanDef
            {
                Id = "espectral", Nombre = "Capitán Espectral", Color = new Color(0.45f, 0.9f, 1f),
                Comodin = Ability.Radar, Ataque = Ataque.Ectoplasma, Tic = Tic.OjosParpadean,
                Farol = 0.12f, CartasAlMentir = 1, Sospecha = 0.85f, Calculo = 0.7f,
                TicMentira = 0.8f, TicVerdad = 0.1f,
                Estilo = "Murciélago de las linternas de almas. Miente poco y en frío; sus ojos brillan al mentir.",
                Capitulo = "Un barco fantasma bloquea la ruta. Su capitán, un murciélago que guarda almas en linternas, solo deja pasar a quien le gane a las cartas.",
                Burlas = new[] { "Los muertos no mienten…", "Veo tu alma, grumete.", "Otra mano para la eternidad." },
            },
            new CapitanDef
            {
                Id = "bruto", Nombre = "Pirata Rape", Color = new Color(1f, 0.38f, 0.3f),
                Comodin = Ability.Sabotaje, Ataque = Ataque.Trabuco, Tic = Tic.GolpeaMesa,
                Farol = 0.4f, CartasAlMentir = 3, Sospecha = 1.35f, Calculo = 0.2f,
                TicMentira = 0.85f, TicVerdad = 0.2f,
                Estilo = "Pez abisal con arpón. Miente a lo grande y acusa sin pensar. Golpea la mesa.",
                Capitulo = "En la fosa abisal manda un bruto que juega a gritos. Si pierdes, te hunde con el ancla.",
                Burlas = new[] { "¡JA! ¡Mentiroso tú!", "¡Cuatro reyes, y qué!", "¡Más pólvora!" },
            },
            new CapitanDef
            {
                Id = "navegante", Nombre = "Navegante Tentacular", Color = new Color(0.78f, 0.45f, 1f),
                Comodin = Ability.Intercambio, Ataque = Ataque.Latigo, Tic = Tic.Tentaculos,
                Farol = 0.05f, CartasAlMentir = 1, Sospecha = 1.05f, Calculo = 1f,
                TicMentira = 0.7f, TicVerdad = 0.15f,
                Estilo = "Medusa con brújula. Cuenta cada carta y solo miente si no hay otra. Sus tentáculos se agitan.",
                Capitulo = "La medusa navegante conoce cada estrella y cada carta. Para cruzar su estrecho, engáñala.",
                Burlas = new[] { "Ya van seis jotas…", "Las cuentas no fallan.", "Predecible." },
            },
            new CapitanDef
            {
                Id = "corsario", Nombre = "Corsario Mantis", Color = new Color(0.85f, 0.75f, 0.35f),
                Comodin = Ability.Escudo, Ataque = Ataque.Cuchillas, Tic = Tic.MiraAOtroLado,
                Farol = 0.3f, CartasAlMentir = 2, Imita = true, Sospecha = 1.1f, Calculo = 0.5f,
                TicMentira = 0.65f, TicVerdad = 0.25f,
                Estilo = "Mantis de cuatro sables. Imita tus jugadas. Aparta la mirada cuando miente.",
                Capitulo = "La mantis corsaria copia cada movimiento de su presa. Guarda la llave del tesoro.",
                Burlas = new[] { "Clic, clic…", "Te copio, y ganaré.", "Cuatro sables, una mentira." },
            },
        };

        // ───────────── Personajes de la Historia (no jugables) ─────────────

        /// <summary>Contramaestre Maw: tu mano derecha… y el traidor del Acto 3.</summary>
        public static readonly CapitanDef Maw = new CapitanDef
        {
            Id = "maw", Nombre = "Contramaestre Maw", Color = new Color(0.55f, 0.85f, 0.45f),
            Ataque = Ataque.Trabuco, Tic = Tic.MiraAOtroLado,
            Farol = 0.35f, CartasAlMentir = 2, Sospecha = 1.1f, Calculo = 0.6f,
            TicMentira = 0.55f, TicVerdad = 0.08f,
            Estilo = "Mutante enorme y leal… eso dice él.",
            Burlas = new[] { "Confía en Maw, capitán.", "Maw no olvida.", "Je." },
        };

        /// <summary>El Pirata Fantasma de la Isla del Tesoro.</summary>
        public static readonly CapitanDef Fantasma = new CapitanDef
        {
            Id = "fantasma", Nombre = "Pirata Fantasma", Color = new Color(0.55f, 1f, 0.75f),
            Ataque = Ataque.Ectoplasma, Tic = Tic.OjosParpadean,
            Farol = 0.5f, CartasAlMentir = 2, Sospecha = 1.2f, Calculo = 0.5f,
            TicMentira = 0.5f, TicVerdad = 0.1f,
            Estilo = "Murió mintiendo y sigue haciéndolo.",
            Burlas = new[] { "Los muertos no tienen prisa…", "Uuuuh.", "Cava, mortal, cava." },
        };

        /// <summary>El Almirante Vex: juez implacable.</summary>
        public static readonly CapitanDef Almirante = new CapitanDef
        {
            Id = "almirante", Nombre = "Almirante Vex", Color = new Color(0.6f, 0.75f, 1f),
            Ataque = Ataque.Pistola, Tic = Tic.Ninguno, Sospecha = 1.4f, Calculo = 1f,
            Estilo = "La ley del mar con peluca.",
            Burlas = new[] { "Orden en la sala.", "Culpable hasta que se demuestre lo contrario." },
        };

        public static CapitanDef Buscar(string id)
        {
            if (id == Maw.Id) return Maw;
            if (id == Fantasma.Id) return Fantasma;
            if (id == Almirante.Id) return Almirante;
            if (id == Grumete.Id) return Grumete;
            foreach (var c in Lista) if (c.Id == id) return c;
            var f = Reparto.Buscar(id);
            if (f != null && f.Def != null) return f.Def;
            return Grumete;
        }

        /// <summary>Personaje principal: el Pirata Rape (primero y elegido por defecto).</summary>
        public static CapitanDef Principal => Lista[1];

        /// <summary>Todos los personajes jugables, en orden de la pantalla de selección (el principal primero).</summary>
        public static IEnumerable<CapitanDef> Todos()
        {
            yield return Principal;
            foreach (var c in Lista) if (c != Principal) yield return c;
            yield return Grumete;
        }
    }

    /// <summary>Descripción de la partida que se va a jugar (sobrevive a recargar la escena).</summary>
    /// <summary>Ajustes de una mesa concreta (la aventura los usa para sus 3 niveles de Apuestas).</summary>
    public class AjusteMesa
    {
        public int Nivel = 1;
        public int CartasPorJugador = 7;
        public bool SinJokers = true;          // baraja de 52, sin jokers
        public int CargasJugador = 1;          // comodines de un solo uso del protagonista
        public int[] CredibilidadRivales;      // por orden de rival (null = la de las reglas)
        public bool Tutorial;                  // nivel 1: el tripulante va explicando
        public float AcusarEntreBots = 0.3f;   // los rivales se acusan entre ellos poco
        public int CartasTotales;              // > 0: se reparte solo este número de cartas entre todos (desafío de 4 partidas)
        public int Partida;                    // desafío de la mesa: 1..4 (0 = fuera del desafío)
    }

    public class Partida
    {
        public Modo Modo;
        public CapitanDef Jugador = Capitanes.Grumete;
        public List<CapitanDef> Rivales = new List<CapitanDef>();
        public int Humanos = 1;
        public List<CapitanDef> Escalera = new List<CapitanDef>(); // Arcade / Historia
        public int Etapa;                                          // índice en la escalera
        public bool Final;                                         // Historia: capítulo final contra todos

        public bool EsCampana => Modo == Modo.Arcade || Modo == Modo.Historia;
    }

    /// <summary>Desbloqueos guardados en el equipo (PlayerPrefs).</summary>
    public static class Progreso
    {
        const string Pref = "LUM_desbloqueado_";

        public static bool Desbloqueado(CapitanDef c) => c.EsGrumete || c == Capitanes.Principal || PlayerPrefs.GetInt(Pref + c.Id, 0) == 1;

        /// <summary>Devuelve true si es un desbloqueo nuevo.</summary>
        public static bool Desbloquear(CapitanDef c)
        {
            if (Desbloqueado(c)) return false;
            PlayerPrefs.SetInt(Pref + c.Id, 1);
            PlayerPrefs.Save();
            return true;
        }

        public static CapitanDef Elegido
        {
            get
            {
                // una sola vez: el Pirata Rape pasa a ser el personaje elegido por defecto
                if (!PlayerPrefs.HasKey("LUM_principal_rape"))
                {
                    PlayerPrefs.SetInt("LUM_principal_rape", 1);
                    PlayerPrefs.SetString("LUM_personaje", Capitanes.Principal.Id);
                    PlayerPrefs.Save();
                }
                var c = Capitanes.Buscar(PlayerPrefs.GetString("LUM_personaje", Capitanes.Principal.Id));
                return Desbloqueado(c) ? c : Capitanes.Principal;
            }
            set { PlayerPrefs.SetString("LUM_personaje", value.Id); PlayerPrefs.Save(); }
        }

        public static int MejorArcade
        {
            get => PlayerPrefs.GetInt("LUM_mejor_arcade", 0);
            set { if (value > MejorArcade) { PlayerPrefs.SetInt("LUM_mejor_arcade", value); PlayerPrefs.Save(); } }
        }

        public static List<Ability> ComodinesDesbloqueados()
        {
            var l = new List<Ability>();
            foreach (var c in Capitanes.Lista)
                if (Desbloqueado(c) && c.Comodin.HasValue) l.Add(c.Comodin.Value);
            return l;
        }
    }
}
