using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using URandom = UnityEngine.Random;

namespace LUM
{
    /// <summary>Reglas y flujo de la partida. Vive en el prefab «Juego».</summary>
    [RequireComponent(typeof(TableWorld), typeof(AudioKit))]
    public class GameManager : MonoBehaviour
    {
        [Header("Prefab de interfaz (04_Prefabs/UI)")]
        public GameUI UIPrefab;

        public static GameManager I { get; private set; }

        /// <summary>Partida que arranca al recargar la escena (siguiente capitán, revancha…).</summary>
        public static Partida Pendiente;
        /// <summary>Ajuste de la próxima mesa (aventura). Se consume al arrancar la partida.</summary>
        public static AjusteMesa Ajuste;
        public AjusteMesa AjusteActual { get; private set; }
        int cartasPorJugador = Rules.CardsPerPlayer;
        int pistasTutorial;

        public readonly List<Pirate> Pirates = new List<Pirate>();
        public readonly List<Card> Pile = new List<Card>();
        public readonly List<Card> LastPlay = new List<Card>();
        public readonly List<Card> Discard = new List<Card>();
        public readonly List<Card> Stock = new List<Card>(); // cartas no repartidas, fuera de juego
        public readonly HashSet<Card> Selected = new HashSet<Card>();
        public List<Card> Deck = new List<Card>();

        public Partida Config { get; private set; }
        public int CurrentRank = 1;
        public Pirate Current;
        public Phase Phase = Phase.Menu;
        public bool LastPlayRevealed;
        public bool AbilityUsedThisTurn;
        public int TurnCount;
        public Pirate Winner;

        /// <summary>El humano por cuyos ojos se ve la mesa (en multijugador cambia según el turno).</summary>
        public Pirate Viewer { get; private set; }
        public Pirate Human => Viewer;
        public bool Multijugador => Config != null && Config.Modo == Modo.Multijugador;
        public IEnumerable<Card> Reveladas => Discard;

        public TableWorld World { get; private set; }
        public GameUI UI { get; private set; }
        public AudioKit Audio { get; private set; }

        bool gameOver;
        List<Card> pendingPlay;
        int ultimaJugadaHumana;

        static readonly Color[] JugadorColores =
        {
            new Color(0.95f, 0.85f, 0.6f), new Color(0.45f, 0.9f, 1f), new Color(1f, 0.45f, 0.4f), new Color(0.5f, 1f, 0.5f),
        };

        /// <summary>Ritmo de juego arcade: todas las esperas se acortan (1 = lento, 0.6 = rápido).</summary>
        public const float Ritmo = 0.6f;
        static WaitForSeconds Esperar(float s) => new WaitForSeconds(s * Ritmo);

        void Awake()
        {
            I = this;
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            Audio = GetComponent<AudioKit>();
            World = GetComponent<TableWorld>();
            if (UIPrefab != null) UI = Instantiate(UIPrefab);
            else
            {
                UI = new GameObject("UI_Juego").AddComponent<GameUI>();
                UI.Build(null, null, null);
            }
            UI.name = "UI_Juego";
            Gestor = GetComponent<GestorMinijuegos>();
            if (Gestor == null) Gestor = gameObject.AddComponent<GestorMinijuegos>();
        }

        /// <summary>Depuración: cargar solo este escenario en la próxima recarga.</summary>
        public static Escenario? VerEscenario;

        void Start()
        {
            if (VerEscenario.HasValue)
            {
                // depuración: solo el escenario, sin menús
                TableWorld.Pedido = VerEscenario.Value;
                VerEscenario = null;
                World.BuildEnvironment();
                UI.Init(this);
                UI.OcultarHUD();
                World.enabled = false;
                World.Cam.gameObject.AddComponent<CamaraPanoramica>();
                return;
            }
            var ie = InicioEscena.Actual;
            Flujo.EnAventura = Flujo.Pendiente != null && Flujo.Pendiente.Origen == Origen.Aventura;
            TableWorld.Pedido = Flujo.EnAventura && ie != null ? ie.Escenario
                : Flujo.Pendiente != null && CatalogoMinijuegos.Buscar(Flujo.Pendiente.MinijuegoId) != null
                ? CatalogoMinijuegos.Buscar(Flujo.Pendiente.MinijuegoId).Escenario
                : ie != null ? ie.Escenario : Escenario.Camarote;
            World.BuildEnvironment();
            UI.Init(this);
            // Play directo en una escena de acto: selector de sus minijuegos
            if (Flujo.Pendiente == null && Pendiente == null && ie != null && ie.Acto > 0)
            {
                Escenas.MostrarSelector(this, ie);
                return;
            }
            if (Flujo.Pendiente != null)
            {
                var l = Flujo.Pendiente;
                Flujo.Pendiente = null;
                Pendiente = null;
                Flujo.Iniciar(this, l);
                return;
            }
            var p = Pendiente;
            Pendiente = null;
            if (p == null) UI.ShowMainMenu();
            else if (p.Modo == Modo.Historia) UI.ShowCapitulo(p, () => Comenzar(p));
            else if (p.Modo == Modo.Arcade) UI.ShowRivalArcade(p, () => Comenzar(p));
            else Comenzar(p);
        }

        // ───────────────────────── Modos ─────────────────────────

        public static Partida NuevaHistoria(CapitanDef jugador)
        {
            var p = new Partida { Modo = Modo.Historia, Jugador = jugador };
            p.Escalera.AddRange(Capitanes.Lista.Where(c => c != jugador));
            p.Rivales.Add(p.Escalera[0]);
            return p;
        }

        public static Partida NuevoArcade(CapitanDef jugador)
        {
            var p = new Partida { Modo = Modo.Arcade, Jugador = jugador };
            // el primer rival del Arcade siempre es el Pirata Rape (Pirata_BrutoAbisal); el resto, al azar
            var resto = Capitanes.Lista.Where(c => c != jugador && c != Capitanes.Principal).ToList();
            Rules.Shuffle(resto);
            p.Escalera.Add(Capitanes.Principal);
            p.Escalera.AddRange(resto);
            p.Rivales.Add(p.Escalera[0]);
            return p;
        }

        public static Partida NuevoEntrenamiento(CapitanDef jugador, int rivales)
        {
            var p = new Partida { Modo = Modo.Entrenamiento, Jugador = jugador };
            var pool = Capitanes.Lista.Where(c => c != jugador).ToList();
            Rules.Shuffle(pool);
            p.Rivales.AddRange(pool.Take(Mathf.Clamp(rivales, 1, 3)));
            return p;
        }

        public static Partida NuevoMultijugador(int humanos) =>
            new Partida { Modo = Modo.Multijugador, Humanos = Mathf.Clamp(humanos, 2, 4) };

        /// <summary>Siguiente etapa de Arcade/Historia (null si se terminó la escalera).</summary>
        Partida SiguienteEtapa()
        {
            var c = Config;
            if (c.Final) return null;
            int next = c.Etapa + 1;
            var p = new Partida { Modo = c.Modo, Jugador = c.Jugador, Etapa = next };
            p.Escalera.AddRange(c.Escalera);
            if (next < c.Escalera.Count) p.Rivales.Add(c.Escalera[next]);
            else if (c.Modo == Modo.Historia)
            {
                p.Final = true; // capítulo final: contra los tres últimos capitanes a la vez
                p.Rivales.AddRange(c.Escalera.Skip(Mathf.Max(0, c.Escalera.Count - 3)));
            }
            else return null;
            return p;
        }

        Partida Repetir()
        {
            var c = Config;
            var p = new Partida { Modo = c.Modo, Jugador = c.Jugador, Humanos = c.Humanos, Etapa = c.Etapa, Final = c.Final };
            p.Escalera.AddRange(c.Escalera);
            if (c.Modo == Modo.Entrenamiento)
            {
                var pool = Capitanes.Lista.Where(x => x != c.Jugador).ToList();
                Rules.Shuffle(pool);
                p.Rivales.AddRange(pool.Take(c.Rivales.Count));
            }
            else p.Rivales.AddRange(c.Rivales);
            return p;
        }

        public void Recargar(Partida siguiente)
        {
            Pendiente = siguiente;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void IrAlMenu()
        {
            Pendiente = null;
            if (Flujo.EnAventura) { Flujo.EnAventura = false; LUM.Aventura.Ir(LUM.Aventura.EscBarco); return; }
            Escenas.Cargar(Escenas.Menu);
        }
        public void Restart() => IrAlMenu();

        float Dificultad => Config != null && Config.EsCampana
            ? Mathf.Clamp01((Config.Etapa + (Config.Final ? 1 : 0)) / Mathf.Max(1f, Config.Escalera.Count))
            : 0.3f;

        // ───────────────────────── Inicio ─────────────────────────

        /// <summary>Entrada pública: arranca el juego de cartas a través del gestor de minijuegos.</summary>
        public void Comenzar(Partida cfg)
        {
            var ctx = new ContextoMinijuego
            {
                Partida = cfg, Modo = cfg.Modo, Jugador = cfg.Jugador, Humanos = cfg.Humanos,
                Rivales = new List<CapitanDef>(cfg.Rivales),
                Dificultad = Mathf.Clamp(cfg.Etapa + 1, 1, 3),
                EsJefe = cfg.Final,
            };
            Gestor.Cargar("cartas", ctx);
        }

        public GestorMinijuegos Gestor { get; private set; }

        /// <summary>(victoria, motivo de la derrota, detalle) — lo escucha MinijuegoCartas.</summary>
        public event Action<bool, MotivoDerrota, string> PartidaTerminada;
        MotivoDerrota motivoDerrota = MotivoDerrota.SinCredibilidad;
        /// <summary>true = la pantalla de fin la pone Flujo (Historia/Arcade nuevos), no GameManager.</summary>
        public bool FinExterno;
        string detalleDerrota;

        /// <summary>Arranque real de la partida de cartas. Lo llama MinijuegoCartas.Iniciar.</summary>
        public void ArrancarCartas(Partida cfg)
        {
            Config = cfg;
            AjusteActual = Ajuste;
            Ajuste = null;
            pistasTutorial = 0;
            cartasPorJugador = AjusteActual != null ? AjusteActual.CartasPorJugador : Rules.CardsPerPlayer;
            motivoDerrota = MotivoDerrota.SinCredibilidad;
            detalleDerrota = null;
            Pirates.Clear();
            if (cfg.Modo == Modo.Multijugador)
            {
                var comodines = Progreso.ComodinesDesbloqueados();
                for (int i = 0; i < cfg.Humanos; i++)
                    Pirates.Add(new Pirate
                    {
                        Index = i, Name = "Jugador " + (i + 1), IsHuman = true, Color = JugadorColores[i],
                        Def = Capitanes.Grumete,
                        Comodin = comodines.Count > 0 ? comodines[i % comodines.Count] : (Ability?)null,
                    });
            }
            else
            {
                Pirates.Add(new Pirate
                {
                    Index = 0, Name = "Tú", IsHuman = true, Def = cfg.Jugador, Color = cfg.Jugador.Color,
                    Comodin = cfg.Jugador.Comodin,
                    Credibility = Rules.StartCredibility + (Perfil.Maestro ? Perfil.VidasMaestro : 0),
                });
                foreach (var d in cfg.Rivales)
                    Pirates.Add(new Pirate
                    {
                        Index = Pirates.Count, Name = d.Nombre, IsHuman = false, Def = d, Color = d.Color,
                        Comodin = d.Comodin, Personaje = World.IndicePersonaje(d),
                    });
            }
            Viewer = Pirates[0];
            if (AjusteActual != null && cfg.Modo != Modo.Multijugador)
            {
                // comodines de un solo uso para el protagonista y credibilidad propia de cada rival
                if (Pirates[0].Comodin.HasValue) Pirates[0].Cargas = AjusteActual.CargasJugador;
                if (AjusteActual.CredibilidadRivales != null)
                    for (int i = 1; i < Pirates.Count && i - 1 < AjusteActual.CredibilidadRivales.Length; i++)
                        Pirates[i].Credibility = AjusteActual.CredibilidadRivales[i - 1];
            }

            Deck = Rules.BuildDeck();
            if (AjusteActual != null && AjusteActual.SinJokers) Deck.RemoveAll(c => c.IsJoker);
            Rules.Shuffle(Deck);
            if (AjusteActual != null && AjusteActual.CartasTotales > 0 && AjusteActual.CartasTotales < Deck.Count)
            {
                Deck = MazoReducido(Deck, AjusteActual.CartasTotales);
                cartasPorJugador = Mathf.CeilToInt(Deck.Count / (float)Pirates.Count);
            }
            // los valores que se piden van sólo por los que hay en el mazo repartido:
            // si las cartas llegan hasta el 6, después del 6 vuelve al as (nunca pide 7 u 8)
            valoresEnJuego.Clear();
            valoresEnJuego.AddRange(Deck.Where(c => !c.IsJoker).Select(c => c.Rank).Distinct().OrderBy(r => r));
            if (valoresEnJuego.Count == 0) valoresEnJuego.Add(1);
            CurrentRank = valoresEnJuego[0];
            Log("Valores en juego: " + string.Join(", ", valoresEnJuego.Select(Rules.RankSymbol)));
            World.BuildTable(Pirates, Deck);
            World.SetViewer(Viewer.Index);

            int players = Pirates.Count;
            int dealtCount = Mathf.Min(Deck.Count, cartasPorJugador * players);
            var dealt = Deck.GetRange(0, dealtCount);
            for (int i = 0; i < dealt.Count; i++) Pirates[i % players].Hand.Add(dealt[i]);
            Stock.Clear();
            Stock.AddRange(Deck.GetRange(dealtCount, Deck.Count - dealtCount));
            foreach (var p in Pirates) p.SortHand();
            Audio.Shuffle();
            World.DealAnimation(dealt);

            UI.SetupPirates(Pirates);
            Log("Partida: " + cfg.Modo + " · " + players + " piratas");
            StartCoroutine(GameLoop());
        }

        public void Log(string s) => Debug.Log("[Mentiroso] " + s);

        readonly List<int> valoresEnJuego = new List<int>();

        /// <summary>El siguiente valor que se pide, dando la vuelta sólo por los valores que hay en el mazo.</summary>
        int SiguienteValor(int actual)
        {
            if (valoresEnJuego.Count == 0) return Rules.NextRank(actual);
            int i = valoresEnJuego.IndexOf(actual);
            return valoresEnJuego[(i + 1) % valoresEnJuego.Count];
        }

        /// <summary>Pruebas: termina la partida en curso como victoria o derrota del protagonista.</summary>
        public void ForzarFin(bool victoria)
        {
            if (gameOver || Viewer == null) return;
            StopAllCoroutines();
            if (victoria) EndGame(Viewer); else Derrota();
        }

        /// <summary>
        /// Mazo de pocas cartas para las primeras partidas del desafío: se reparten entre los primeros valores
        /// (A, 2, 3…) para que haya jugadas de verdad y no solo mentiras. Todas se reparten.
        /// </summary>
        static List<Card> MazoReducido(List<Card> completo, int n)
        {
            int valores = Mathf.Clamp(Mathf.CeilToInt(n / 2f), 3, 13);
            var r = new List<Card>();
            var usados = new HashSet<Card>();
            for (int i = 0; r.Count < n && i < n * 4; i++)
            {
                int rango = 1 + i % valores;
                var c = completo.FirstOrDefault(x => !x.IsJoker && x.Rank == rango && !usados.Contains(x));
                if (c == null) continue;
                usados.Add(c); r.Add(c);
            }
            foreach (var c in completo) { if (r.Count >= n) break; if (!usados.Contains(c)) { usados.Add(c); r.Add(c); } }
            Rules.Shuffle(r);
            return r;
        }

        public List<Pirate> Rivals(Pirate p) => Pirates.Where(x => x != p && x.Alive).ToList();

        int NextAlive(int t)
        {
            for (int k = 1; k <= Pirates.Count; k++)
            {
                int i = (t + k) % Pirates.Count;
                if (Pirates[i].Alive) return i;
            }
            return t;
        }

        // ───────────────────────── Bucle ─────────────────────────

        IEnumerator GameLoop()
        {
            Phase = Phase.Dealing;
            yield return Esperar(0.6f + cartasPorJugador * Pirates.Count * 0.07f + 0.6f);
            int t = 0;
            while (!gameOver)
            {
                var p = Pirates[t];
                if (p.Alive)
                {
                    Current = p;
                    World.SetActiveSeat(p.Index);
                    if (p.Hand.Count == 0)
                    {
                        EndGame(p);
                        yield break;
                    }
                    if (p.SkipNext)
                    {
                        p.SkipNext = false;
                        UI.Banner(p == Viewer ? "SABOTEADO" : p.Name + " pierde el turno");
                        yield return Esperar(1.6f);
                    }
                    else yield return PlayTurn(p);
                }
                if (gameOver) break;
                t = NextAlive(t);
            }
        }

        IEnumerator PlayTurn(Pirate p)
        {
            TurnCount++;
            AbilityUsedThisTurn = false;
            pendingPlay = null;
            if (p.IsHuman)
            {
                yield return CambiarVista(p);
                yield return HumanTurn();
            }
            else yield return BotTurn(p);

            var played = pendingPlay;
            foreach (var c in played) p.Hand.Remove(c);
            Pile.AddRange(played);
            LastPlay.Clear();
            LastPlay.AddRange(played);
            Audio.PlaceCards(played.Count);
            if (p.IsHuman) ultimaJugadaHumana = played.Count;

            bool lie = played.Any(c => !c.IsValidFor(CurrentRank));
            UI.Anuncio(p, Rules.Announce(played.Count, CurrentRank));
            EventosJuego.PublicarAnuncio(p.Index, played.Count, lie);
            World.Hablar(p.Index);

            // El tic delata al capitán… casi siempre.
            if (!p.IsHuman && p.Def.Tic != Tic.Ninguno)
            {
                float mult = Config.EsCampana ? 1f - 0.12f * Config.Etapa : 1f;
                float prob = (lie ? p.Def.TicMentira : p.Def.TicVerdad) * mult;
                if (URandom.value < prob)
                {
                    World.Tic(p.Index, p.Def.Tic);
                    EventosJuego.PublicarTic(p.Index, p.Def.Tic);
                    if (Config.Modo == Modo.Entrenamiento) UI.Pista(p, NombreTic(p.Def.Tic));
                }
            }

            // Los comodines llegan con los jokers
            int jokers = played.Count(c => c.IsJoker);
            if (jokers > 0 && p.Comodin.HasValue)
            {
                p.Cargas += jokers;
                if (p == Viewer)
                {
                    Audio.Coin();
                    UI.Banner("+" + jokers + " " + Rules.AbilityNames[(int)p.Comodin.Value].ToUpper());
                }
            }
            yield return Esperar(1.0f);

            bool lastCard = p.Hand.Count == 0;
            Pirate accuser = null;
            yield return AccusationWindow(p, played.Count, lastCard, a => accuser = a);

            if (accuser != null)
            {
                yield return Resolve(p, accuser, played);
                if (gameOver) yield break;
            }

            if (lastCard && p.Alive && p.Hand.Count == 0)
            {
                EndGame(p);
                yield break;
            }
            CheckLastStanding();
            if (gameOver) yield break;

            CurrentRank = SiguienteValor(CurrentRank);
            Current = null;
        }

        /// <summary>Nivel 1 de la aventura: el tripulante explica mientras juegas (momento 0 = tu turno, 1 = puedes acusar).</summary>
        /// <summary>
        /// Partida 1 del desafío (sólo la primera vez): el tripulante explica cada paso mirando tus cartas.
        /// momento 0 = tu turno · 1 = otro acaba de botar cartas (¿le crees?) · 2 = se levantan las cartas.
        /// </summary>
        void PistaTutorial(int momento, Pirate jugador = null, int cuantas = 0, bool mentira = false, Pirate acusador = null)
        {
            if (AjusteActual == null || !AjusteActual.Tutorial || Pirates.Count < 2 || Viewer == null) return;
            var tutor = Pirates[1];
            string plural = Rules.RankPlural(CurrentRank).ToUpper();
            string uno = Rules.Announce(1, CurrentRank).ToUpper();
            bool primeras = pistasTutorial < 4;   // al principio, explicación completa; luego, recordatorio corto
            string s = null;
            if (momento == 0)
            {
                int tengo = Viewer.Hand.Count(c => c.IsValidFor(CurrentRank));
                if (tengo > 0)
                    s = primeras
                        ? "Te toca. Ahora se juegan " + plural + " y tú tienes " + tengo + ". Tócalos y pulsa JUGAR: los botas boca abajo y dices «" + Rules.Announce(tengo, CurrentRank) + "». Eso es decir la VERDAD."
                        : "Toca " + plural + ": tienes " + tengo + ". Bótalos y di la verdad… o mezcla otra carta si te atreves.";
                else
                    s = primeras
                        ? "Te toca. Se juegan " + plural + " y no tienes ninguno. Igual tienes que botar cartas: elige 1 (la que quieras) y pulsa JUGAR. Dirás que es " + uno + ". Eso es MENTIR, y nadie lo sabe… salvo que te acusen."
                        : "Toca " + plural + " y no tienes: bota otra carta y di que es " + uno.ToLower() + ". Es mentir.";
                if (pistasTutorial == 6) s += "\nGANA quien se quede sin cartas primero.";
            }
            else if (momento == 1 && jugador != null)
            {
                string dijo = "«" + Rules.Announce(cuantas, CurrentRank) + "»";
                s = primeras
                    ? jugador.Name + " botó " + cuantas + (cuantas == 1 ? " carta" : " cartas") + " y dijo " + dijo + ". Si las tiene, dice la verdad; si no, botó otras y está MINTIENDO, igual que puedes hacer tú. ¿Le crees? Pulsa PASAR. ¿Crees que miente? Pulsa ¡MENTIROSO!"
                    : jugador.Name + " dijo " + dijo + ". ¿Verdad o mentira? PASAR o ¡MENTIROSO!";
            }
            else if (momento == 2 && jugador != null && acusador != null)
            {
                var pierde = mentira ? jugador : acusador;
                s = "Se levantan las cartas: " + (mentira ? "era MENTIRA." : "era VERDAD.") + " " +
                    (pierde == Viewer ? "Pierdes" : pierde.Name + " pierde") + " 1 de credibilidad y " + (pierde == Viewer ? "te llevas" : "se lleva") + " la pila de cartas.";
            }
            // voz del tutor (sólo en la explicación completa; los recordatorios cortos van en texto)
            string voz = null;
            if (momento == 0 && primeras) voz = Viewer.Hand.Any(c => c.IsValidFor(CurrentRank)) ? "TUT1" : "TUT2";
            else if (momento == 0 && pistasTutorial == 6) voz = "TUT6";
            else if (momento == 1 && primeras) voz = "TUT3";
            else if (momento == 2 && pistasTutorial < 8) voz = mentira ? "TUT4" : "TUT5";
            pistasTutorial++;
            if (s != null) UI.Tutor(tutor, s, 14f);
            if (voz != null) Sonido.Voz(voz, "TRIPULANTE");
        }

        public static string NombreTic(Tic t)
        {
            switch (t)
            {
                case Tic.OjosParpadean: return "sus ojos parpadean";
                case Tic.GolpeaMesa: return "golpea la mesa";
                case Tic.Tentaculos: return "agita los tentáculos";
                case Tic.MiraAOtroLado: return "aparta la mirada";
                default: return "";
            }
        }

        /// <summary>Multijugador local: pide pasar el equipo al siguiente jugador.</summary>
        IEnumerator CambiarVista(Pirate q)
        {
            if (!Multijugador || Viewer == q) yield break;
            var prev = Phase;
            Phase = Phase.Busy;
            bool listo = false;
            UI.ShowPaseDispositivo(q, () => listo = true);
            while (!listo) yield return null;
            Viewer = q;
            World.SetViewer(q.Index);
            Phase = prev;
        }

        // ───────────────────────── Humano ─────────────────────────

        IEnumerator HumanTurn()
        {
            Selected.Clear();
            Phase = Phase.HumanChoose;
            PistaTutorial(0);
            while (pendingPlay == null) yield return null;
            Phase = Phase.Busy;
            Selected.Clear();
        }

        public void ToggleSelect(Card c)
        {
            if (Phase != Phase.HumanChoose || UI.Bloqueando || !Viewer.Hand.Contains(c)) return;
            if (Selected.Contains(c)) Selected.Remove(c);
            else if (Selected.Count < Rules.MaxCardsPerPlay) Selected.Add(c);
            else UI.Banner("Máximo 4");
            Audio.Select();
        }

        public void HumanPlaySelected()
        {
            if (Phase != Phase.HumanChoose || UI.Bloqueando || Selected.Count < 1 || Selected.Count > Rules.MaxCardsPerPlay) return;
            pendingPlay = Viewer.Hand.Where(c => Selected.Contains(c)).ToList();
        }

        /// <summary>Deslizar una carta hacia adelante: se juega junto con las demás seleccionadas.</summary>
        public void JugarArrastrando(Card c)
        {
            if (Phase != Phase.HumanChoose || UI.Bloqueando || !Viewer.Hand.Contains(c)) return;
            var set = new HashSet<Card>(Selected) { c };
            if (set.Count > Rules.MaxCardsPerPlay)
            {
                UI.Banner("Máximo 4");
                return;
            }
            pendingPlay = Viewer.Hand.Where(set.Contains).ToList();
        }

        public bool CanUseComodin(Pirate p)
        {
            if (p == null || !p.Alive || !p.Comodin.HasValue || p.Cargas <= 0) return false;
            if (p == Current && AbilityUsedThisTurn) return false;
            switch (p.Comodin.Value)
            {
                case Ability.Intercambio: return Pile.Count > 0 && p.Hand.Count > 0;
                case Ability.Escudo: return !p.Escudo;
                default: return Rivals(p).Count > 0;
            }
        }

        public void HumanAbility()
        {
            var h = Viewer;
            if (Phase != Phase.HumanChoose || UI.Bloqueando || !CanUseComodin(h)) return;
            var rivals = Rivals(h);
            switch (h.Comodin.Value)
            {
                case Ability.Radar:
                    UI.ChooseRival("RADAR", rivals, t => { UseRadar(h, t); UI.ShowRadar(t); });
                    break;
                case Ability.Sabotaje:
                    UI.ChooseRival("SABOTAJE", rivals, t => UseSabotage(h, t));
                    break;
                case Ability.Intercambio:
                    if (Selected.Count != 1) { UI.Banner("Elige 1 carta"); return; }
                    var give = Selected.First();
                    UI.ChoosePileCard(Pile.ToList(), give, take => { UseSwap(h, give, take); Selected.Clear(); });
                    break;
                case Ability.Escudo:
                    UseEscudo(h);
                    break;
            }
        }

        // ───────────────────────── Comodines ─────────────────────────

        void Gastar(Pirate user, Ability a)
        {
            user.Cargas = Mathf.Max(0, user.Cargas - 1);
            if (user == Current) AbilityUsedThisTurn = true;
            switch (a)
            {
                case Ability.Radar: Audio.Radar(); break;
                case Ability.Sabotaje: Audio.Sabotage(); break;
                case Ability.Escudo: Audio.Coin(); break;
                default: Audio.Swap(); break;
            }
            if (user != Viewer) UI.Banner(user.Name + ": " + Rules.AbilityNames[(int)a].ToUpper());
        }

        public void UseRadar(Pirate user, Pirate target)
        {
            Gastar(user, Ability.Radar);
            user.RadarIntel[target.Index] = new List<Card>(target.Hand);
            World.Pulse(target.Index, new Color(0.3f, 1f, 1f));
        }

        public void UseSabotage(Pirate user, Pirate target)
        {
            Gastar(user, Ability.Sabotaje);
            target.SkipNext = true;
            World.Pulse(target.Index, new Color(1f, 0.55f, 0.1f));
        }

        public void UseEscudo(Pirate user)
        {
            Gastar(user, Ability.Escudo);
            user.Escudo = true;
            World.Pulse(user.Index, new Color(0.4f, 1f, 0.45f));
        }

        public void UseSwap(Pirate user, Card give, Card take)
        {
            if (!user.Hand.Contains(give) || !Pile.Contains(take)) return;
            Gastar(user, Ability.Intercambio);
            int idx = Pile.IndexOf(take);
            user.Hand.Remove(give);
            Pile[idx] = give;
            LastPlay.Remove(take);
            user.Hand.Add(take);
            user.SortHand();
        }

        // ───────────────────────── Bots ─────────────────────────

        IEnumerator BotTurn(Pirate b)
        {
            yield return Esperar(URandom.Range(0.8f, 1.4f));
            if (BotBrain.TryAbility(b, this)) yield return Esperar(1.2f);
            pendingPlay = BotBrain.ChoosePlay(b, CurrentRank, ultimaJugadaHumana);
            yield return Esperar(0.3f);
        }

        // ───────────────────────── Acusaciones ─────────────────────────

        IEnumerator AccusationWindow(Pirate player, int count, bool lastCard, Action<Pirate> result)
        {
            if (Multijugador)
            {
                // Multijugador local: decide solo el siguiente jugador (como en el bar)
                var q = Pirates[NextAlive(player.Index)];
                if (q == player) yield break;
                yield return CambiarVista(q);
                bool si = false;
                yield return PreguntarHumano(q, player, count, lastCard, v => si = v);
                if (si) result(q);
                yield break;
            }

            var order = new List<Pirate>();
            for (int k = 1; k < Pirates.Count; k++)
            {
                var q = Pirates[(player.Index + k) % Pirates.Count];
                if (q.CanAccuse) order.Add(q);
            }
            if (order.Count == 0) yield break;

            var human = order.FirstOrDefault(q => q.IsHuman);
            if (human != null)
            {
                PistaTutorial(1, player, count);
                bool si = false;
                yield return PreguntarHumano(human, player, count, lastCard, v => si = v);
                if (si) { result(human); yield break; }
            }

            yield return Esperar(0.5f);
            foreach (var q in order)
            {
                if (q.IsHuman) continue;
                // entre rivales casi no se acusan: van a por el protagonista
                if (!player.IsHuman && AjusteActual != null && URandom.value > AjusteActual.AcusarEntreBots) continue;
                if (BotBrain.ShouldAccuse(q, player, count, CurrentRank, lastCard, this, Dificultad))
                {
                    result(q);
                    yield break;
                }
            }
        }

        IEnumerator PreguntarHumano(Pirate human, Pirate player, int count, bool lastCard, Action<bool> answer)
        {
            int decision = -1;
            float t0 = Time.time;
            UI.ShowAccusePrompt(player, count, CurrentRank, lastCard, yes => decision = yes ? 1 : 0);
            while (decision < 0)
            {
                float left = Rules.AccuseSeconds - (Time.time - t0);
                UI.UpdateAccuseTimer(left / Rules.AccuseSeconds);
                if (left <= 0f) decision = 0;
                yield return null;
            }
            UI.HideAccusePrompt();
            answer(decision == 1);
        }

        IEnumerator Resolve(Pirate player, Pirate accuser, List<Card> played)
        {
            Audio.Accuse();
            UI.Banner(accuser == Viewer ? "¡MENTIROSO!" : accuser.Name + ": ¡MENTIROSO!");
            World.Hablar(accuser.Index);
            EventosJuego.PublicarAcusacion(accuser.Index, player.Index);
            yield return Esperar(0.9f);

            LastPlayRevealed = true;
            Audio.Reveal();
            yield return Esperar(1.8f);

            bool lie = played.Any(c => !c.IsValidFor(CurrentRank));
            PistaTutorial(2, player, played.Count, lie, accuser);
            Pirate shooter = lie ? accuser : player;
            Pirate victim = lie ? player : accuser;
            EventosJuego.PublicarRevelacion(player.Index, lie);
            if (victim == Viewer && !Multijugador)
            {
                if (victim == accuser) { motivoDerrota = MotivoDerrota.AcusoVerdad; detalleDerrota = player.Name; }
                else { motivoDerrota = played.Count >= 3 ? MotivoDerrota.FarolGrande : MotivoDerrota.PilladoMintiendo; detalleDerrota = played.Count.ToString(); }
            }
            UI.Banner(lie ? "¡MENTIRA!" : "¡VERDAD!");
            if (!shooter.IsHuman && shooter.Def.Burlas != null && shooter.Def.Burlas.Length > 0 && URandom.value < 0.7f)
            {
                UI.Dialogo(shooter, shooter.Def.Burlas[URandom.Range(0, shooter.Def.Burlas.Length)]);
                World.Hablar(shooter.Index);
            }
            yield return Esperar(0.8f);

            yield return World.Atacar(shooter.Index, victim.Index, shooter.Def.Ataque, shooter.Color);
            if (victim.Escudo)
            {
                victim.Escudo = false;
                UI.Banner("¡ESCUDO!");
            }
            else victim.Credibility = Mathf.Max(0, victim.Credibility - 1);
            if (!shooter.IsHuman && URandom.value < 0.5f) Audio.Laugh();
            yield return Esperar(0.5f);

            // Las cartas de la pila vuelan al perdedor
            LastPlayRevealed = false;
            victim.Hand.AddRange(Pile);
            Pile.Clear();
            LastPlay.Clear();
            victim.SortHand();
            foreach (var q in Pirates) q.RadarIntel.Remove(victim.Index);
            Audio.Collect();
            yield return Esperar(1.1f);

            if (victim.Credibility <= 0) yield return Eliminate(victim);
        }

        IEnumerator Eliminate(Pirate victim)
        {
            victim.Eliminated = true;
            Discard.AddRange(victim.Hand);
            victim.Hand.Clear();
            victim.SkipNext = false;
            World.KillPirate(victim.Index);
            Audio.Death(!victim.IsHuman);
            UI.Banner(victim == Viewer ? "SIN CREDIBILIDAD" : victim.Name + " cae");
            yield return Esperar(1.5f);

            if (!Multijugador && victim.IsHuman)
            {
                Derrota();
                yield break;
            }
            CheckLastStanding();
        }

        void CheckLastStanding()
        {
            if (gameOver) return;
            var alive = Pirates.Where(p => p.Alive).ToList();
            if (alive.Count == 1) EndGame(alive[0]);
        }

        void Derrota()
        {
            if (gameOver) return;
            gameOver = true;
            Phase = Phase.GameOver;
            Audio.Win(false);
            var rival = Pirates.FirstOrDefault(p => !p.IsHuman && p.Alive);
            PartidaTerminada?.Invoke(false, motivoDerrota, detalleDerrota);
            if (FinExterno) return;
            UI.ShowDerrota(Config, rival, () => Recargar(Repetir()), IrAlMenu);
        }

        void EndGame(Pirate winner)
        {
            if (gameOver) return;
            if (!Multijugador && !winner.IsHuman)
            {
                Winner = winner;
                World.Celebrate(winner.Index, winner.Color);
                Derrota();
                return;
            }
            gameOver = true;
            Winner = winner;
            Phase = Phase.GameOver;
            Current = null;
            World.Celebrate(winner.Index, winner.Color);
            Audio.Win(true);
            PartidaTerminada?.Invoke(true, MotivoDerrota.Ninguno, null);
            if (FinExterno) return;

            switch (Config.Modo)
            {
                case Modo.Arcade:
                case Modo.Historia:
                {
                    var nuevos = Config.Rivales.Where(Progreso.Desbloquear).ToList();
                    if (Config.Modo == Modo.Arcade) Progreso.MejorArcade = Config.Etapa + 1;
                    var sig = SiguienteEtapa();
                    UI.ShowVictoriaCampana(Config, nuevos, sig != null,
                        () => Recargar(sig), IrAlMenu);
                    break;
                }
                case Modo.Entrenamiento:
                    UI.ShowFin("¡GANASTE!", () => Recargar(Repetir()), IrAlMenu);
                    break;
                default:
                    UI.ShowFin(winner.Name.ToUpper() + " GANA", () => Recargar(Repetir()), IrAlMenu);
                    break;
            }
        }
    }
}
