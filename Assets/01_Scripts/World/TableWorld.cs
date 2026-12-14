using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace LUM
{
    /// <summary>
    /// Mundo 3D en primera persona: instancia los prefabs, mueve la cámara con el ratón,
    /// coloca las cartas, y reproduce ataques, tics y celebraciones.
    /// </summary>
    public class TableWorld : MonoBehaviour
    {
        [Header("Prefabs de sistema")]
        public GameObject CamaraPrefab;
        public GameObject PostProcesoPrefab;
        [Tooltip("Material del filtro retro (pixelado + tramado). Vacío = imagen normal.")]
        public Material MaterialRetro;
        [Tooltip("Líneas verticales del pixelado (más bajo = más pixelado)")]
        public int ResolucionRetro = 300;

        [Header("Prefabs del mundo")]
        public GameObject EscenarioPrefab;
        public GameObject NavePrefab;
        /// <summary>Escenarios por acto (índice = enum Escenario). Vacío o null = camarote.</summary>
        public GameObject[] Escenarios = new GameObject[0];
        /// <summary>Escenario que se montará en la próxima carga de la escena.</summary>
        public static Escenario Pedido = Escenario.Camarote;
        public GameObject MesaPrefab;
        public GameObject TesoroPrefab;
        [Tooltip("Silla del capitán que se coloca detrás de cada asiento")]
        public GameObject SillaPrefab;

        [Header("Prefabs de juego")]
        [Tooltip("Capitanes (modelos de ChatGPT).")]
        public PirateView[] PersonajesPrefabs;
        public PirateView PirataPrefab;
        public CardView CartaPrefab;
        public MazoArte Arte;

        [Header("Prefabs de efectos")]
        public GameObject AnilloTurnoPrefab;
        public GameObject RayoPrefab;
        public GameObject ConfetiPrefab;
        public GameObject LuzPulsoPrefab;

        public Camera Cam { get; private set; }

        [Header("Medidas de la mesa (las ajusta el generador)")]
        public float AlturaMesa = 1.125f;
        public float RadioAsientos = 4.1f;
        public float AlturaManoBots = 1.75f;
        public Vector3 PosMazoFuera = new Vector3(-1.95f, 0f, 1.25f);

        [Header("Primera persona")]
        public float AlturaOjos = 3.3f;
        public float DistanciaOjos = 3.35f;
        [Tooltip("Grados que gira la vista a izquierda/derecha con el ratón")]
        public float MiradaHorizontal = 62f;
        public float MiradaVertical = 24f;

        float TableY => AlturaMesa;
        Vector3 StockPos => new Vector3(PosMazoFuera.x, TableY, PosMazoFuera.z);

        // La mano se dibuja muy cerca de la cámara para que no atraviese la mesa
        const float HandDist = 1.05f;
        const float HandScale = 0.62f * HandDist / 2.3f;

        class Seat
        {
            public Vector3 Pos, Inward;
            public PirateView View;
            public Quaternion BaseRot;
            public Vector3? AimAt;
            public float Recoil;
            public bool Dead;
            public float DeadT;
            public Tic TicKind;
            public float TicT;
            public Light TicLight;
        }

        GameManager gm;
        readonly Dictionary<Card, CardView> views = new Dictionary<Card, CardView>();
        readonly List<Seat> seats = new List<Seat>();
        Transform worldRoot, cardsRoot;
        GameObject activeRing;
        Renderer activeRingRenderer;
        Light activeLight, chestLight;
        CardView hovered;
        // Arrastrar una carta hacia adelante la juega
        CardView dragView;
        Vector2 dragStart;
        float dragAmount;
        const float UmbralJugar = 0.13f; // fracción de la altura de la pantalla
        PantallaRetro retro;
        int viewer = -1;
        float yaw, pitch, yawVel, pitchVel;
        float shakeT, shakeAmp;

        void Awake()
        {
            gm = GetComponent<GameManager>();
        }

        // ───────────────────────── Construcción ─────────────────────────

        /// <summary>Minijuegos 3D: hay asientos y personajes, pero no cartas.</summary>
        public bool ModoMinijuego { get; private set; }
        public Transform Raiz => worldRoot;

        /// <summary>Sienta a los jugadores de un minijuego alrededor de la mesa (0 = tú).</summary>
        public void SentarMinijuego(List<Pirate> ps)
        {
            ModoMinijuego = true;
            BuildTable(ps, new List<Card>());
            SetViewer(0);
        }

        /// <summary>Menú principal en 3D: todos los piratas sentados y visibles (sin vista en primera persona).</summary>
        public void SentarMenu(List<Pirate> ps)
        {
            ModoMinijuego = true;
            BuildTable(ps, new List<Card>());
            SetViewer(-1);
        }

        /// <summary>Caja que ocupa el cuerpo del pirata del asiento i (para encuadrarlo con la cámara).</summary>
        public Bounds LimitesPersonaje(int i)
        {
            var b = new Bounds(PosAsiento(i) + Vector3.up * (AlturaMesa + 0.4f), Vector3.one);
            if (i < 0 || i >= seats.Count || seats[i].View == null) return b;
            bool primero = true;
            foreach (var r in seats[i].View.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r.bounds.size.magnitude > 8f) continue;
                if (primero) { b = r.bounds; primero = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>Vuelve al modo normal de cartas (al salir del menú 3D hacia una partida en la misma escena).</summary>
        public void SalirMenu()
        {
            ModoMinijuego = false;
            var c = Cam != null ? Cam.GetComponent<CamaraMenu>() : null;
            if (c != null) Destroy(c);
            enabled = true;
        }

        /// <summary>Posición del asiento i en el mundo (para colocar piezas delante de cada uno).</summary>
        public Vector3 PosAsiento(int i) => i >= 0 && i < seats.Count ? seats[i].Pos : Vector3.forward * RadioAsientos;

        public void BuildEnvironment()
        {
            worldRoot = new GameObject("Mundo").transform;
            cardsRoot = new GameObject("Cartas").transform;

            foreach (var prefab in new[] { EscenarioPrefab, NavePrefab, MesaPrefab, TesoroPrefab, AnilloTurnoPrefab, ConfetiPrefab, PirataPrefab != null ? PirataPrefab.gameObject : null })
                Kit.FixEmission(prefab);
            // personajes de la aventura espacial (robots de la mesa): se añaden desde Resources
            var extra = Resources.LoadAll<PirateView>("Aventura/Mesa");
            if (extra != null && extra.Length > 0)
            {
                var lista = new List<PirateView>(PersonajesPrefabs ?? new PirateView[0]);
                foreach (var pv in extra) if (!lista.Contains(pv)) lista.Add(pv);
                PersonajesPrefabs = lista.ToArray();
            }
            if (PersonajesPrefabs != null)
                foreach (var pv in PersonajesPrefabs) if (pv != null) Kit.FixEmission(pv.gameObject);

            var camGO = Instantiate(CamaraPrefab);
            camGO.name = "Main Camera";
            Cam = camGO.GetComponent<Camera>();
            Cam.fieldOfView = 56f;
            Cam.nearClipPlane = 0.03f;
            if (MaterialRetro != null) retro = PantallaRetro.Crear(Cam, MaterialRetro, ResolucionRetro);

            Instantiate(PostProcesoPrefab, worldRoot);
            int ie = (int)Pedido;
            var esc = Pedido != Escenario.Camarote && Escenarios != null && ie < Escenarios.Length ? Escenarios[ie] : null;
            if (esc != null) Instantiate(esc, worldRoot);
            else
            {
                if (EscenarioPrefab != null) Instantiate(EscenarioPrefab, worldRoot);
                if (NavePrefab != null) Instantiate(NavePrefab, worldRoot);
            }
            Instantiate(MesaPrefab, worldRoot);
            var tesoro = Instantiate(TesoroPrefab, worldRoot);
            chestLight = tesoro.GetComponentInChildren<Light>();

            activeRing = Instantiate(AnilloTurnoPrefab, worldRoot);
            activeRingRenderer = activeRing.GetComponentInChildren<Renderer>();
            activeLight = activeRing.GetComponentInChildren<Light>();
            activeRing.SetActive(false);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.26f, 0.24f);

            // Lámpara sobre la mesa (como en un garito): ilumina cartas y caras
            var lampara = new GameObject("LamparaMesa").AddComponent<Light>();
            lampara.transform.SetParent(worldRoot, false);
            lampara.transform.position = new Vector3(0, TableY + 3.4f, 0);
            lampara.transform.rotation = Quaternion.Euler(90, 0, 0);
            lampara.type = LightType.Spot;
            lampara.spotAngle = 120f;
            lampara.innerSpotAngle = 60f;
            lampara.range = 12f;
            lampara.intensity = 9f;
            lampara.color = new Color(1f, 0.78f, 0.55f);
            lampara.shadows = LightShadows.Soft;
            lampara.shadowStrength = 0.9f;
            lampara.shadowNormalBias = 0.2f;

            // Reflejos reales en el latón, el oro y el tapete (se calcula una vez al empezar)
            var sonda = new GameObject("SondaReflejos").AddComponent<ReflectionProbe>();
            sonda.transform.SetParent(worldRoot, false);
            sonda.transform.position = new Vector3(0, TableY + 1.4f, 0);
            sonda.mode = ReflectionProbeMode.Realtime;
            sonda.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            sonda.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            sonda.size = new Vector3(22f, 10f, 20f);
            sonda.resolution = 256;
            sonda.hdr = true;
            sonda.boxProjection = true;
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            foreach (var amb in worldRoot.GetComponentsInChildren<AmbienteEscenario>()) amb.Aplicar(lampara);
            UpdateCamera(true);
        }

        public int IndicePersonaje(CapitanDef d)
        {
            if (PersonajesPrefabs == null || d == null) return -1;
            for (int k = 0; k < PersonajesPrefabs.Length; k++)
                if (PersonajesPrefabs[k] != null && PersonajesPrefabs[k].Nombre == d.Nombre) return k;
            return -1;
        }

        public void BuildTable(List<Pirate> pirates, List<Card> deck)
        {
            int n = pirates.Count;
            for (int i = 0; i < n; i++)
            {
                float ang = (-90f + i * 360f / n) * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Cos(ang) * RadioAsientos, 0f, Mathf.Sin(ang) * RadioAsientos);
                var seat = new Seat { Pos = pos, Inward = (-pos).normalized };
                if (SillaPrefab != null)
                {
                    var silla = Instantiate(SillaPrefab, worldRoot);
                    silla.name = "Silla " + pirates[i].Name;
                    silla.transform.position = pos.normalized * (RadioAsientos + 0.95f);
                    silla.transform.rotation = Quaternion.LookRotation(seat.Inward);
                }
                // En una partida de un jugador el humano no tiene cuerpo: lo vemos con sus ojos.
                bool necesitaCuerpo = !pirates[i].IsHuman || gm.Multijugador;
                if (necesitaCuerpo)
                {
                    var prefab = PirataPrefab;
                    int pj = pirates[i].Personaje;
                    if (PersonajesPrefabs != null && pj >= 0 && pj < PersonajesPrefabs.Length && PersonajesPrefabs[pj] != null)
                        prefab = PersonajesPrefabs[pj];
                    var pv = Instantiate(prefab, worldRoot);
                    pv.name = "Pirata " + pirates[i].Name;
                    pv.transform.position = pos;
                    pv.transform.rotation = Quaternion.LookRotation(seat.Inward);
                    pv.ApplyColors(pirates[i].Color, pirates[i].Skin);
                    if (pv.HeartsRoot) pv.HeartsRoot.gameObject.SetActive(false);
                    if (pv.CoinsRoot) pv.CoinsRoot.gameObject.SetActive(false);
                    seat.View = pv;
                    seat.BaseRot = pv.transform.rotation;

                    var lgo = new GameObject("LuzTic");
                    lgo.transform.SetParent(pv.Head != null ? pv.Head : pv.transform, false);
                    lgo.transform.localPosition = new Vector3(0, 0, 0.35f);
                    seat.TicLight = lgo.AddComponent<Light>();
                    seat.TicLight.type = LightType.Point;
                    seat.TicLight.range = 2.5f;
                    seat.TicLight.intensity = 0f;
                    seat.TicLight.color = pirates[i].Color;
                    seat.TicLight.shadows = LightShadows.None;
                }
                seats.Add(seat);
            }

            for (int i = 0; i < deck.Count; i++)
            {
                var v = Instantiate(CartaPrefab, cardsRoot);
                v.Setup(deck[i], Arte != null ? Arte.Face(deck[i]) : CardArt.Face(deck[i]));
                v.TargetPos = new Vector3(0, TableY + i * 0.004f, 0);
                v.TargetRot = Quaternion.LookRotation(Vector3.forward, Vector3.down);
                v.TargetScale = 1f;
                v.Snap();
                views[deck[i]] = v;
            }
        }

        /// <summary>Cambia los ojos con los que se ve la mesa (multijugador local).</summary>
        public void SetViewer(int i)
        {
            viewer = i;
            for (int k = 0; k < seats.Count; k++)
                if (seats[k].View != null) seats[k].View.gameObject.SetActive(k != i);
            yaw = pitch = 0f;
            UpdateCamera(true);
        }

        public void DealAnimation(List<Card> dealt)
        {
            for (int i = 0; i < dealt.Count; i++)
                views[dealt[i]].StartTime = Time.time + 0.3f + i * 0.07f;
        }

        bool EsVista(int i) => i == viewer || i < 0 || i >= seats.Count || seats[i].View == null;

        public Vector3 HudAnchor(int i)
        {
            if (i < 0 || i >= seats.Count) return Vector3.zero;
            var v = seats[i].View;
            if (v != null && v.HeartsRoot != null)
            {
                // los modelos muy altos (Pirata Rape) no deben sacar el nombre de la pantalla
                var pos = v.HeartsRoot.position - Vector3.up * 0.25f;
                pos.y = Mathf.Min(pos.y, TableY + 1.75f);
                return pos;
            }
            if (v != null && v.Head != null) return v.Head.position + Vector3.up * 0.9f;
            return seats[i].Pos + Vector3.up * 3.95f;
        }

        /// <summary>Posición en pantalla (píxeles de la pantalla real) de un punto del mundo.</summary>
        public Vector3 WorldToScreen(Vector3 w)
        {
            var p = Cam.WorldToScreenPoint(w);
            return retro != null ? retro.RTToScreen(p) : p;
        }

        public Ray ScreenRay(Vector2 screen)
        {
            if (retro != null) screen = retro.ScreenToRT(screen);
            return Cam.ScreenPointToRay(screen);
        }

        Vector3 HumanTarget() => Cam.transform.position + Cam.transform.forward * 1.6f - Cam.transform.up * 0.3f;
        Vector3 HumanMuzzle() => Cam.transform.position + Cam.transform.forward * 0.9f + Cam.transform.right * 0.45f - Cam.transform.up * 0.45f;
        Vector3 MuzzlePos(int i) => !EsVista(i) && seats[i].View.Muzzle != null ? seats[i].View.Muzzle.position : HumanMuzzle();
        Vector3 TargetPos(int i)
        {
            if (EsVista(i)) return HumanTarget();
            var v = seats[i].View;
            return v.Head != null ? v.Head.position - Vector3.up * 0.35f : seats[i].Pos + Vector3.up * 2.5f;
        }

        // ───────────────────────── Efectos ─────────────────────────

        public void SetActiveSeat(int i)
        {
            if (i < 0 || i >= seats.Count) return;
            var s = seats[i];
            bool vista = EsVista(i);
            activeRing.SetActive(!vista);
            if (vista) return;
            var c = gm.Pirates[i].Color;
            activeRing.transform.position = s.Pos + Vector3.up * 0.02f;
            activeRing.transform.rotation = Quaternion.LookRotation(s.Inward);
            activeRingRenderer.material.SetColor("_EmissionColor", c * 2.5f);
            activeLight.color = c;
        }

        public void KillPirate(int i)
        {
            var s = seats[i];
            s.Dead = true;
            var anim = s.View != null ? s.View.GetComponent<AnimadorPersonaje>() : null;
            if (anim != null) anim.enabled = false;
            if (!EsVista(i)) s.View.SetDead();
            else
            {
                shakeT = 0.6f;
                shakeAmp = 0.12f;
                gm.UI.Flash(new Color(0.6f, 0f, 0f, 0.7f));
            }
        }

        /// <summary>El capitán hace su gesto involuntario.</summary>
        public void Tic(int i, Tic kind)
        {
            if (EsVista(i) || kind == LUM.Tic.Ninguno) return;
            seats[i].TicKind = kind;
            seats[i].TicT = 1.3f;
            if (kind == LUM.Tic.GolpeaMesa) Anim(i)?.Golpe();
            if (kind == LUM.Tic.GolpeaMesa) StartCoroutine(Golpes());
        }

        IEnumerator Golpes()
        {
            for (int k = 0; k < 2; k++)
            {
                gm.Audio.Thump();
                shakeT = Mathf.Max(shakeT, 0.15f);
                shakeAmp = 0.03f;
                yield return new WaitForSeconds(0.28f);
            }
        }

        public void Pulse(int i, Color c) => StartCoroutine(PulseRoutine(i, c));

        IEnumerator PulseRoutine(int i, Color c)
        {
            if (EsVista(i))
            {
                gm.UI.Flash(new Color(c.r, c.g, c.b, 0.35f));
                yield break;
            }
            var go = Instantiate(LuzPulsoPrefab, TargetPos(i) + Vector3.up * 0.8f, Quaternion.identity, worldRoot);
            var l = go.GetComponent<Light>();
            l.color = c;
            float t = 0;
            while (t < 1f)
            {
                t += Time.deltaTime;
                l.intensity = Mathf.Sin(t * Mathf.PI) * 6f;
                yield return null;
            }
            Destroy(go);
        }

        // ───────────────────────── Ataques ─────────────────────────

        /// <summary>El ganador del duelo ataca al perdedor con su estilo propio.</summary>
        public IEnumerator Atacar(int shooter, int victim, Ataque estilo, Color color)
        {
            var target = TargetPos(victim);
            if (!EsVista(shooter)) seats[shooter].AimAt = target;
            Anim(shooter)?.Atacar();
            yield return new WaitForSeconds(0.55f);
            var from = MuzzlePos(shooter);
            gm.Audio.Attack(estilo);

            switch (estilo)
            {
                case Ataque.Ectoplasma:
                    yield return Rayo(from, target, new Color(0.35f, 1f, 0.95f), 1.4f, 0.75f);
                    break;
                case Ataque.Trabuco:
                    for (int k = 0; k < 3; k++)
                        StartCoroutine(Rayo(from, target + Random.insideUnitSphere * 0.35f, new Color(1f, 0.5f, 0.15f), 0.6f, 0.35f));
                    shakeT = 0.5f; shakeAmp = 0.12f;
                    yield return new WaitForSeconds(0.35f);
                    break;
                case Ataque.Latigo:
                    yield return Latigo(from, target, color);
                    break;
                case Ataque.Cuchillas:
                    // cuatro tajos rápidos de sable
                    for (int k = 0; k < 4; k++)
                    {
                        var off = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.3f, 0.4f), 0);
                        StartCoroutine(Rayo(from + off, target - off * 0.6f, new Color(0.95f, 0.92f, 0.8f), 0.25f, 0.18f));
                        yield return new WaitForSeconds(0.09f);
                    }
                    break;
                case Ataque.Acido:
                    yield return Proyectil(from, target, new Color(0.45f, 1f, 0.2f));
                    break;
                default:
                    yield return Rayo(from, target, new Color(1f, 0.62f, 0.25f), 0.45f, 0.35f);
                    break;
            }

            if (EsVista(victim))
            {
                gm.UI.Flash(estilo == Ataque.Acido ? new Color(0.3f, 1f, 0.1f, 0.5f) : new Color(1f, 0.1f, 0.1f, 0.55f));
                shakeT = Mathf.Max(shakeT, 0.4f);
                shakeAmp = Mathf.Max(shakeAmp, 0.09f);
            }
            else { seats[victim].Recoil = 1f; Anim(victim)?.Golpe(); }
            gm.Audio.Hit(!EsVista(victim));
            yield return new WaitForSeconds(0.45f);
            if (!EsVista(shooter)) seats[shooter].AimAt = null;
        }

        IEnumerator Rayo(Vector3 from, Vector3 to, Color c, float ancho, float dur)
        {
            var rayo = Instantiate(RayoPrefab, worldRoot);
            var lr = rayo.GetComponent<LineRenderer>();
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            lr.material.SetColor("_BaseColor", c * 5f);
            lr.widthMultiplier *= ancho;
            var lights = rayo.GetComponentsInChildren<Light>();
            var impact = lights.Length > 0 ? lights[0] : null;
            var muzzle = lights.Length > 1 ? lights[1] : null;
            if (impact) { impact.transform.position = to; impact.color = c; }
            if (muzzle) { muzzle.transform.position = from; muzzle.color = c; }
            float t = 0, w0 = lr.widthMultiplier;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = 1f - t / dur;
                lr.widthMultiplier = w0 * k;
                if (impact) impact.intensity = 10f * k;
                if (muzzle) muzzle.intensity = 6f * k;
                yield return null;
            }
            Destroy(rayo);
        }

        Material EfectoMat(Color c)
        {
            var src = RayoPrefab.GetComponent<LineRenderer>().sharedMaterial;
            var m = new Material(src);
            m.SetColor("_BaseColor", c);
            return m;
        }

        IEnumerator Latigo(Vector3 from, Vector3 to, Color c)
        {
            var go = new GameObject("Tentaculo");
            go.transform.SetParent(worldRoot, false);
            var lr = go.AddComponent<LineRenderer>();
            const int n = 24;
            lr.positionCount = n;
            lr.material = EfectoMat(new Color(c.r * 1.5f, c.g * 0.6f, c.b * 1.8f));
            lr.widthCurve = AnimationCurve.Linear(0, 0.16f, 1, 0.03f);
            var side = Vector3.Cross((to - from).normalized, Vector3.up).normalized;
            float t = 0;
            const float ida = 0.28f, vuelta = 0.35f;
            while (t < ida + vuelta)
            {
                t += Time.deltaTime;
                float reach = t < ida ? Mathf.SmoothStep(0, 1, t / ida) : 1f - Mathf.SmoothStep(0, 1, (t - ida) / vuelta);
                for (int i = 0; i < n; i++)
                {
                    float u = i / (n - 1f) * reach;
                    var p = Vector3.Lerp(from, to, u);
                    p += side * Mathf.Sin(u * 14f - t * 25f) * 0.18f * (1f - u * 0.6f);
                    p += Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.4f;
                    lr.SetPosition(i, p);
                }
                yield return null;
            }
            Destroy(lr.material);
            Destroy(go);
        }

        IEnumerator Proyectil(Vector3 from, Vector3 to, Color c)
        {
            var bola = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(bola.GetComponent<Collider>());
            bola.transform.SetParent(worldRoot, false);
            bola.transform.localScale = Vector3.one * 0.22f;
            var r = bola.GetComponent<Renderer>();
            r.sharedMaterial = EfectoMat(c * 3f);
            r.shadowCastingMode = ShadowCastingMode.Off;
            var l = bola.AddComponent<Light>();
            l.color = c;
            l.range = 3f;
            l.intensity = 4f;
            float t = 0;
            const float dur = 0.5f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                bola.transform.position = Vector3.Lerp(from, to, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 1.1f;
                bola.transform.localScale = Vector3.one * (0.22f + Mathf.Sin(t * 30f) * 0.03f);
                yield return null;
            }
            Destroy(r.sharedMaterial);
            Destroy(bola);
        }

        public void Celebrate(int i, Color c)
        {
            Anim(i)?.Celebrar();
            StartCoroutine(CelebrateRoutine(i, c));
        }

        AnimadorPersonaje Anim(int i)
        {
            if (i < 0 || i >= seats.Count || EsVista(i) || seats[i].View == null) return null;
            var v = seats[i].View;
            var a = v.GetComponent<AnimadorPersonaje>();
            if (a == null) a = v.gameObject.AddComponent<AnimadorPersonaje>();
            return a;
        }

        /// <summary>El capitán habla (anuncia su jugada, acusa o se burla).</summary>
        public void Hablar(int i) => Anim(i)?.Hablar();

        IEnumerator CelebrateRoutine(int i, Color c)
        {
            var center = !EsVista(i) ? seats[i].Pos + Vector3.up * 3f : Cam.transform.position + Cam.transform.forward * 2.5f;
            for (int k = 0; k < 90; k++)
            {
                var go = Instantiate(ConfetiPrefab, center + Random.insideUnitSphere * 0.4f, Random.rotation, worldRoot);
                if (k % 3 == 0)
                {
                    var m = go.GetComponent<Renderer>().material;
                    m.SetColor("_BaseColor", c);
                    m.SetColor("_EmissionColor", c * 2f);
                }
                var rb = go.GetComponent<Rigidbody>();
                rb.AddForce(new Vector3(Random.Range(-3f, 3f), Random.Range(4f, 8f), Random.Range(-3f, 3f)), ForceMode.VelocityChange);
                rb.AddTorque(Random.insideUnitSphere * 10f, ForceMode.VelocityChange);
                Destroy(go, 8f);
            }
            float t = 0;
            while (t < 4f)
            {
                t += Time.deltaTime;
                if (chestLight) chestLight.intensity = 3f + Mathf.Abs(Mathf.Sin(t * 6f)) * 8f;
                yield return null;
            }
            if (chestLight) chestLight.intensity = 5f;
        }

        // ───────────────────────── Actualización ─────────────────────────

        void Update()
        {
            if (Cam == null) return;
            UpdateCamera(false);
            if (seats.Count == 0) return;
            if (!ModoMinijuego)
            {
                HandleInput();
                LayoutCards();
            }
            AnimateSeats();
        }

        /// <summary>Ojos del jugador: la vista sigue al ratón (izquierda/derecha y arriba/abajo).</summary>
        void UpdateCamera(bool snap)
        {
            Vector3 seatDir;
            if (viewer >= 0 && viewer < seats.Count) seatDir = -seats[viewer].Inward;
            else seatDir = Vector3.back;
            var basePos = seatDir * DistanciaOjos + Vector3.up * AlturaOjos;
            var baseRot = Quaternion.LookRotation(new Vector3(0, TableY + 0.15f, 0) - basePos);

            float ty = 0f, tp = 0f;
            var mouse = Mouse.current;
            bool libre = (gm.UI == null || !gm.UI.Bloqueando) && dragView == null;
            if (mouse != null && Application.isFocused && libre)
            {
                var m = mouse.position.ReadValue();
                float nx = Mathf.Clamp01(m.x / Mathf.Max(1, Screen.width)) * 2f - 1f;
                float ny = Mathf.Clamp01(m.y / Mathf.Max(1, Screen.height)) * 2f - 1f;
                nx = Mathf.Sign(nx) * Mathf.Max(0f, Mathf.Abs(nx) - 0.1f) / 0.9f;
                ny = Mathf.Sign(ny) * Mathf.Max(0f, Mathf.Abs(ny) - 0.15f) / 0.85f;
                float sens = Perfil.D.SensibilidadRaton;
                ty = nx * MiradaHorizontal * sens;
                tp = -ny * MiradaVertical * sens;
                if (ny < 0) tp *= 0.45f; // mirar hacia la mano casi no inclina la vista
                if (ModoMinijuego) { ty *= 0.18f; tp *= 0.18f; }   // en minijuegos la vista apenas se mueve: así se puede pulsar en la mesa
            }
            if (dragView != null) { ty = yaw; tp = pitch; } // mientras arrastras, la vista se queda quieta
            if (snap) { yaw = ty; pitch = tp; yawVel = pitchVel = 0f; }
            else
            {
                yaw = Mathf.SmoothDamp(yaw, ty, ref yawVel, 0.22f);
                pitch = Mathf.SmoothDamp(pitch, tp, ref pitchVel, 0.22f);
            }

            var pos = basePos + Vector3.up * Mathf.Sin(Time.time * 1.1f) * 0.012f;
            if (shakeT > 0f)
            {
                shakeT -= Time.deltaTime;
                pos += Random.insideUnitSphere * shakeAmp * Mathf.Clamp01(shakeT * 3f);
            }
            Cam.transform.position = pos;
            Cam.transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * baseRot * Quaternion.AngleAxis(pitch, Vector3.right);
        }

        void HandleInput()
        {
            hovered = null;
            var me = gm.Viewer;
            var mouse = Mouse.current;
            if (me == null || mouse == null || gm.Phase != Phase.HumanChoose || gm.UI.Bloqueando)
            {
                dragView = null;
                dragAmount = 0f;
                return;
            }
            var pos = mouse.position.ReadValue();

            // Arrastre en curso: clic = seleccionar, deslizar hacia adelante = jugar
            if (dragView != null)
            {
                float h = Mathf.Max(1, Screen.height);
                float dy = (pos.y - dragStart.y) / h;
                dragAmount = Mathf.Max(0f, dy);
                if (!mouse.leftButton.isPressed)
                {
                    var card = dragView.Card;
                    bool fueClic = (pos - dragStart).magnitude / h < 0.025f;
                    dragView = null;
                    dragAmount = 0f;
                    if (dy >= UmbralJugar && me.Hand.Contains(card)) gm.JugarArrastrando(card);
                    else if (fueClic) gm.ToggleSelect(card);
                }
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            var ray = ScreenRay(pos);
            if (Physics.Raycast(ray, out var hit, 40f))
            {
                var v = hit.collider.GetComponentInParent<CardView>();
                if (v != null && me.Hand.Contains(v.Card))
                {
                    hovered = v;
                    if (mouse.leftButton.wasPressedThisFrame)
                    {
                        dragView = v;
                        dragStart = pos;
                        dragAmount = 0f;
                    }
                }
            }
            if (mouse.rightButton.wasPressedThisFrame) gm.HumanPlaySelected();
        }

        /// <summary>¿Esta carta se está arrastrando (sola o con el grupo seleccionado)?</summary>
        bool Arrastrada(Card c)
        {
            if (dragView == null) return false;
            if (c == dragView.Card) return true;
            return gm.Selected.Contains(dragView.Card) && gm.Selected.Contains(c);
        }

        void LayoutCards()
        {
            foreach (var p in gm.Pirates)
            {
                if (p.Index == viewer) LayoutHumanHand(p);
                else LayoutBotHand(p);
            }
            LayoutPile();
            LayoutStock();
            foreach (var c in gm.Discard)
                if (views.TryGetValue(c, out var v) && v.gameObject.activeSelf) v.gameObject.SetActive(false);
        }

        void LayoutHumanHand(Pirate p)
        {
            int n = p.Hand.Count;
            if (n == 0) return;
            var ct = Cam.transform;
            const float k = HandDist / 2.3f;
            float halfH = HandDist * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfW = halfH * Cam.aspect;
            float cardW = CardView.Width * HandScale;
            float cardL = CardView.Length * HandScale;
            float maxSpan = Mathf.Min(halfW * 1.4f, 3.9f * k);
            float spacing = n > 1 ? Mathf.Min(cardW * 1.02f, (maxSpan - cardW) / (n - 1)) : 0f;
            float start = -spacing * (n - 1) / 2f;
            var faceRot = Quaternion.LookRotation(ct.up, -ct.forward);
            bool canAct = gm.Phase == Phase.HumanChoose;

            for (int i = 0; i < n; i++)
            {
                var c = p.Hand[i];
                if (!views.TryGetValue(c, out var v)) continue;
                float x = start + i * spacing;
                float y = -halfH + cardL * 0.74f - Mathf.Abs(x) * 0.08f;
                bool sel = gm.Selected.Contains(c);
                float z = HandDist - i * 0.002f;
                if (sel) y += 0.12f * k * 2f;
                else if (canAct && v == hovered) y += 0.05f * k * 2f;
                if (Arrastrada(c))
                {
                    // la carta sube y se aleja hacia la mesa mientras la deslizas
                    float a = Mathf.Clamp01(dragAmount / UmbralJugar);
                    y += a * halfH * 0.55f;
                    z += a * 0.35f;
                    x *= 1f - a * 0.4f;
                    sel = true;
                }
                float ang = n > 1 ? Mathf.Lerp(9f, -9f, i / (float)(n - 1)) : 0f;
                v.TargetPos = ct.TransformPoint(new Vector3(x, y, z));
                v.TargetRot = Quaternion.AngleAxis(ang, -ct.forward) * faceRot;
                v.TargetScale = HandScale;
                v.Speed = 14f;
                v.SetHighlight(sel);
            }
        }

        void LayoutBotHand(Pirate p)
        {
            int n = p.Hand.Count;
            if (n == 0 || p.Index >= seats.Count) return;
            var s = seats[p.Index];
            var tangent = Vector3.Cross(Vector3.up, s.Inward).normalized;
            var center = s.Pos + s.Inward * 0.75f + Vector3.up * AlturaManoBots;
            float spacing = Mathf.Min(0.13f, 1.3f / Mathf.Max(1, n));
            float start = -spacing * (n - 1) / 2f;
            var baseRot = Quaternion.LookRotation(Vector3.up, -s.Inward);
            for (int i = 0; i < n; i++)
            {
                if (!views.TryGetValue(p.Hand[i], out var v)) continue;
                float x = start + i * spacing;
                float ang = n > 1 ? Mathf.Lerp(-18f, 18f, i / (float)(n - 1)) : 0f;
                v.TargetPos = center + tangent * x - Vector3.up * Mathf.Abs(x) * 0.12f + s.Inward * (i * 0.004f);
                v.TargetRot = Quaternion.AngleAxis(ang, s.Inward) * Quaternion.AngleAxis(-12f, tangent) * baseRot;
                v.TargetScale = 0.75f;
                v.Speed = 7f; // las cartas vuelan hacia el personaje
                v.SetHighlight(false);
            }
        }

        void LayoutPile()
        {
            var pile = gm.Pile;
            var faceCam = Quaternion.LookRotation(Cam.transform.up, -Cam.transform.forward);
            var toViewer = viewer >= 0 && viewer < seats.Count ? -seats[viewer].Inward : Vector3.back;
            var right = Vector3.Cross(Vector3.up, toViewer).normalized * -1f;
            int m = gm.LastPlay.Count;
            for (int i = 0; i < pile.Count; i++)
            {
                var c = pile[i];
                if (!views.TryGetValue(c, out var v)) continue;
                v.SetHighlight(false);
                int k = gm.LastPlay.IndexOf(c);
                if (gm.LastPlayRevealed && k >= 0)
                {
                    v.TargetPos = toViewer * 1.1f + right * ((k - (m - 1) / 2f) * 0.5f) + Vector3.up * (TableY + 0.3f);
                    v.TargetRot = faceCam;
                    v.TargetScale = 0.8f;
                    v.Speed = 7f;
                }
                else
                {
                    float a = Kit.Hash(c.Id, 1) * 360f * Mathf.Deg2Rad;
                    float ox = (Kit.Hash(c.Id, 2) - 0.5f) * 0.5f;
                    float oz = (Kit.Hash(c.Id, 3) - 0.5f) * 0.5f;
                    v.TargetPos = new Vector3(ox, TableY + i * 0.004f, oz);
                    v.TargetRot = Quaternion.LookRotation(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), Vector3.down);
                    v.TargetScale = 1f;
                    v.Speed = 8f;
                }
            }
        }

        void LayoutStock()
        {
            var stock = gm.Stock;
            var rot = Quaternion.LookRotation(new Vector3(0.35f, 0, 1f), Vector3.down);
            for (int i = 0; i < stock.Count; i++)
            {
                if (!views.TryGetValue(stock[i], out var v)) continue;
                v.TargetPos = StockPos + Vector3.up * (i * 0.004f);
                v.TargetRot = rot;
                v.TargetScale = 0.9f;
                v.Speed = 6f;
            }
        }

        void AnimateSeats()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < seats.Count; i++)
            {
                var s = seats[i];
                var v = s.View;
                if (v == null || !v.gameObject.activeSelf) continue;

                Quaternion yawRot = s.BaseRot;
                if (s.AimAt.HasValue)
                {
                    var d = s.AimAt.Value - s.Pos;
                    d.y = 0;
                    if (d.sqrMagnitude > 0.01f) yawRot = Quaternion.LookRotation(d);
                }

                // Tic: el gesto que delata al mentiroso
                float tic = 0f;
                if (s.TicT > 0f)
                {
                    s.TicT -= dt;
                    tic = Mathf.Clamp01(s.TicT / 1.3f);
                }
                Vector3 ticPos = Vector3.zero;
                float ticRoll = 0f;
                if (s.TicLight != null) s.TicLight.intensity = 0f;
                if (tic > 0f)
                {
                    switch (s.TicKind)
                    {
                        case LUM.Tic.MiraAOtroLado:
                            yawRot *= Quaternion.Euler(0, 42f * Mathf.Sin(tic * Mathf.PI), 0);
                            break;
                        case LUM.Tic.GolpeaMesa:
                            ticPos.y = -Mathf.Abs(Mathf.Sin((1f - tic) * Mathf.PI * 3.5f)) * 0.18f;
                            break;
                        case LUM.Tic.Tentaculos:
                            ticRoll = Mathf.Sin(Time.time * 28f) * 9f * tic;
                            ticPos.x = Mathf.Sin(Time.time * 19f) * 0.06f * tic;
                            break;
                        case LUM.Tic.OjosParpadean:
                            if (s.TicLight != null) s.TicLight.intensity = (Mathf.PerlinNoise(Time.time * 20f, i) > 0.45f ? 7f : 0f) * tic;
                            break;
                    }
                }

                v.transform.rotation = Quaternion.Slerp(v.transform.rotation, yawRot, dt * 8f);
                s.Recoil = Mathf.MoveTowards(s.Recoil, 0f, dt * 2.5f);
                v.Body.localPosition = new Vector3(0, Mathf.Sin(Time.time * 1.6f + i) * 0.02f, -s.Recoil * 0.35f) + ticPos;

                if (s.Dead)
                {
                    s.DeadT = Mathf.MoveTowards(s.DeadT, 1f, dt * 1.5f);
                    v.Body.localRotation = Quaternion.Euler(-78f * Mathf.SmoothStep(0, 1, s.DeadT), 0, 0);
                    continue;
                }
                v.Body.localRotation = Quaternion.Euler(-s.Recoil * 25f, 0, Mathf.Sin(Time.time * 0.9f + i * 2f) * 2f + ticRoll);
            }
        }
    }
}
