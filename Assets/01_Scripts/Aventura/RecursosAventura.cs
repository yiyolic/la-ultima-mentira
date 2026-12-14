using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LUM
{
    /// <summary>
    /// Recursos compartidos de la aventura (fuente, marco de diálogo, sonidos, iconos).
    /// Vive en Resources/Aventura/Recursos.prefab: lo crea el menú del editor.
    /// </summary>
    public class RecursosAventura : MonoBehaviour
    {
        public Font Fuente;
        public Sprite Marco;
        public Sprite IconoCartas, IconoBoleto, IconoOro, IconoMapa;
        public AudioClip[] Sonidos;
        public AudioClip MusicaPuerto, MusicaBarco, MusicaPrecipicio;

        static RecursosAventura inst;
        static bool buscado;
        public static RecursosAventura I
        {
            get
            {
                if (inst == null && !buscado)
                {
                    buscado = true;
                    var pf = Resources.Load<GameObject>("Aventura/Recursos");
                    if (pf != null) inst = pf.GetComponent<RecursosAventura>();
                }
                return inst;
            }
        }

        Dictionary<string, AudioClip> mapa;
        public AudioClip Clip(string nombre)
        {
            if (Sonidos == null) return null;
            if (mapa == null)
            {
                mapa = new Dictionary<string, AudioClip>();
                foreach (var c in Sonidos) if (c != null) mapa[c.name] = c;
            }
            AudioClip r;
            return mapa.TryGetValue(nombre, out r) ? r : null;
        }
    }

    /// <summary>
    /// Sonidos, música y voces de la aventura.
    ///  · Efectos con varias fuentes a la vez (no se cortan entre sí), con un poco de variación de tono y volumen
    ///    para que no suenen repetidos; si existen variantes nombre_1, nombre_2… se elige una al azar.
    ///  · Efectos en 3D (pasos y golpes de otros personajes suenan desde donde están).
    ///  · Música propia de cada escena (Resources/Audio/musica_*) con fundido cruzado, y un ambiente de fondo
    ///    (espacio, taberna, abismo, chimenea). La música baja sola mientras alguien habla.
    ///  · Eco según el lugar (cuarto cerrado, cueva del abismo, aire libre).
    ///  · Pasos según el suelo, salto y aterrizaje, y «voz» de pitidos al escribirse el diálogo.
    /// Las voces grabadas se buscan en Resources/Voces/&lt;id&gt;.
    /// </summary>
    public static class Sonido
    {
        static AudioSource voz, ambiente;
        static readonly AudioSource[] musica = new AudioSource[2];
        static int musicaActual;
        static readonly List<AudioSource> pool = new List<AudioSource>();
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, AudioClip[]> variantes = new Dictionary<string, AudioClip[]>();
        static GameObject raiz;
        static float volMusica = 0.35f;
        public static float VolumenMusica = 1f, VolumenAmbiente = 1f;
        /// <summary>Ajustes del jugador (pausa › Ajustes de sonido): sonido de fondo y voces.</summary>
        public static float VolumenFondo = 1f, VolumenVoces = 1f;

        public static void AplicarVolumenes()
        {
            VolumenFondo = Mathf.Clamp01(Perfil.D.VolumenFondo);
            VolumenVoces = Mathf.Clamp01(Perfil.D.VolumenVoces);
            if (voz != null) voz.volume = VolumenVoces;
        }
        static AudioReverbPreset eco = AudioReverbPreset.Off;

        static GameObject Raiz()
        {
            if (raiz == null)
            {
                raiz = new GameObject("Sonido");
                Object.DontDestroyOnLoad(raiz);
                raiz.AddComponent<Motor>();
            }
            return raiz;
        }

        static AudioSource Nueva(string nombre, bool en3D = false)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(Raiz().transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = en3D ? 1f : 0f;
            s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 2f; s.maxDistance = 22f;
            s.dopplerLevel = 0f;
            return s;
        }

        // ───────── clips ─────────

        public static AudioClip Clip(string nombre)
        {
            if (string.IsNullOrEmpty(nombre)) return null;
            if (cache.TryGetValue(nombre, out var c)) return c;
            var r = RecursosAventura.I;
            c = r != null ? r.Clip(nombre) : null;
            if (c == null) c = Resources.Load<AudioClip>("Audio/" + nombre);
            cache[nombre] = c;
            return c;
        }

        /// <summary>El clip, o una de sus variantes (nombre_1, nombre_2…) al azar.</summary>
        static AudioClip Elegir(string nombre)
        {
            if (!variantes.TryGetValue(nombre, out var vs))
            {
                var l = new List<AudioClip>();
                var solo = Clip(nombre);
                if (solo != null) l.Add(solo);
                for (int i = 1; i <= 8; i++) { var v = Clip(nombre + "_" + i); if (v != null) l.Add(v); else if (i > 1) break; }
                vs = l.ToArray();
                variantes[nombre] = vs;
            }
            return vs.Length == 0 ? null : vs[Random.Range(0, vs.Length)];
        }

        static AudioSource Libre(bool en3D)
        {
            foreach (var s in pool) if (s != null && !s.isPlaying && (s.spatialBlend > 0.5f) == en3D) return s;
            if (pool.Count < 24)
            {
                var s = Nueva("Fx" + pool.Count, en3D);
                var rv = s.gameObject.AddComponent<AudioReverbFilter>(); rv.reverbPreset = eco;
                pool.Add(s);
                return s;
            }
            // todas ocupadas: se reutiliza la que lleva más tiempo sonando
            AudioSource vieja = null; float max = -1;
            foreach (var s in pool) if (s != null && (s.spatialBlend > 0.5f) == en3D && s.time > max) { max = s.time; vieja = s; }
            return vieja;
        }

        // ───────── efectos ─────────

        public static void Fx(string nombre, float vol = 0.8f, float tono = 1f)
        {
            var c = Elegir(nombre);
            if (c == null) return;
            var s = Libre(false);
            if (s == null) return;
            s.clip = c;
            s.pitch = tono * (tono == 1f ? Random.Range(0.96f, 1.04f) : 1f);
            s.volume = vol * Random.Range(0.92f, 1f);
            s.Play();
        }

        /// <summary>Efecto que suena desde un punto del mundo.</summary>
        public static void Fx3D(string nombre, Vector3 pos, float vol = 0.8f, float tono = 1f, float alcance = 22f)
        {
            var c = Elegir(nombre);
            if (c == null) return;
            var s = Libre(true);
            if (s == null) return;
            s.transform.position = pos;
            s.maxDistance = alcance;
            s.clip = c;
            s.pitch = tono * Random.Range(0.95f, 1.05f);
            s.volume = vol * Random.Range(0.9f, 1f);
            s.Play();
        }

        // pitidos de «voz» mientras se escribe el diálogo: cada personaje con su tono
        static float proxPitido;
        public static void Pitido(string quien)
        {
            if (Time.unscaledTime < proxPitido) return;
            proxPitido = Time.unscaledTime + 0.075f;
            if (string.IsNullOrEmpty(quien) || quien == "NARRADOR") return;
            int h = 0; foreach (var ch in quien) h = h * 31 + ch;
            float baseTono = 0.72f + (Mathf.Abs(h) % 9) * 0.075f;
            if (quien == "VORTICE" || quien == "BESTIA" || quien.StartsWith("GUARD") || quien.StartsWith("PORTERO") || quien == "GROG") baseTono *= 0.7f;
            Fx("blip_voz", 0.22f * VolumenVoces, baseTono * Random.Range(0.94f, 1.08f));
        }

        // ───────── voces ─────────

        /// <summary>
        /// Reproduce la voz de una línea si existe (Resources/Voces/id). Las líneas del protagonista buscan primero
        /// la versión del pirata elegido (id_finn, id_barbara…). Devuelve su duración o 0. Sólo suena una voz a la vez.
        /// </summary>
        public static float Voz(string id, string quien = null)
        {
            if (voz == null) voz = Nueva("Voz");
            voz.Stop();
            if (string.IsNullOrEmpty(id)) return 0f;
            AudioClip c = null;
            if (quien == "PROTA" && Reparto.Prota != null) c = Resources.Load<AudioClip>("Voces/" + id + "_" + Reparto.Prota.Id);
            if (c == null) c = Resources.Load<AudioClip>("Voces/" + id);
            if (c == null) return 0f;
            float tono = TonoVoz(quien);
            voz.clip = c;
            voz.pitch = tono;
            voz.volume = VolumenVoces;
            voz.priority = 0;
            voz.bypassReverbZones = true; voz.bypassEffects = true;
            voz.Play();
            return c.length / tono;
        }

        /// <summary>Un toque de tono para distinguir más a cada personaje (las voces base las da el generador).</summary>
        static float TonoVoz(string quien)
        {
            switch (quien)
            {
                case "VORTICE": return 0.88f;
                case "GROG": return 0.93f;
                case "GUARDIA": case "PORTERO_ROJO": case "BESTIA": return 0.9f;
                case "PORTERO_AZUL": return 0.97f;
                case "TRIPULANTE": return 1.04f;
                case "POLIZON": return 1.08f;
                default: return 1f;
            }
        }

        /// <summary>Código estable de una línea sin Id (para su archivo de voz): mismo texto → mismo código.</summary>
        public static string IdDeTexto(string quien, string texto)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in (quien ?? "") + "|" + (texto ?? "")) { h ^= ch; h *= 16777619; }
                return "T" + h.ToString("x8");
            }
        }

        public static bool HayVoz => voz != null && voz.isPlaying;

        public static void CallarVoz() { if (voz != null) voz.Stop(); }

        // ───────── música y ambiente ─────────

        static string Escena => SceneManager.GetActiveScene().name;

        static string PistaDe(string escena)
        {
            if (escena == Aventura.EscInicio) return "musica_inicio";
            if (escena == Aventura.EscIntro) return "musica_puerto";
            if (escena == Aventura.EscBarco || escena == Aventura.EscMesa) return "musica_barco";
            if (escena == Aventura.EscAbismo || escena == Aventura.EscPrecipicio) return "musica_abismo";
            if (escena == Aventura.EscManotazo) return "musica_manotazo";
            return null;
        }

        static string AmbienteDe(string escena)
        {
            if (escena == Aventura.EscInicio || escena == Aventura.EscIntro) return "amb_espacio";
            if (escena == Aventura.EscBarco || escena == Aventura.EscMesa) return "amb_taberna";
            if (escena == Aventura.EscAbismo || escena == Aventura.EscPrecipicio) return "amb_abismo";
            if (escena == Aventura.EscManotazo) return "amb_chimenea";
            return null;
        }

        static AudioReverbPreset EcoDe(string escena)
        {
            if (escena == Aventura.EscBarco || escena == Aventura.EscMesa) return AudioReverbPreset.Room;
            if (escena == Aventura.EscManotazo) return AudioReverbPreset.Livingroom;
            if (escena == Aventura.EscAbismo) return AudioReverbPreset.Cave;
            return AudioReverbPreset.Off;
        }

        /// <summary>Pone la música de la escena (la propia de la escena manda sobre la que pida el director).</summary>
        public static void Musica(AudioClip c, float vol = 0.35f)
        {
            var propia = Clip(PistaDe(Escena));
            if (propia != null) c = propia;
            volMusica = vol;
            Raiz();
            for (int i = 0; i < 2; i++) if (musica[i] == null) { musica[i] = Nueva("Musica" + i); musica[i].loop = true; musica[i].volume = 0f; }
            var act = musica[musicaActual];
            if (c != null && act.clip == c && act.isPlaying) return;
            musicaActual = 1 - musicaActual;
            var nueva = musica[musicaActual];
            nueva.clip = c;
            if (c != null) { nueva.volume = 0f; nueva.Play(); } else nueva.Stop();
            Ambiente(AmbienteDe(Escena));
        }

        static void Ambiente(string nombre)
        {
            var c = Clip(nombre);
            if (ambiente == null) { ambiente = Nueva("Ambiente"); ambiente.loop = true; }
            if (ambiente.clip == c && ambiente.isPlaying) return;
            ambiente.clip = c; ambiente.volume = 0f;
            if (c != null) ambiente.Play(); else ambiente.Stop();
        }

        static void AlCargar(Scene s, LoadSceneMode m)
        {
            eco = EcoDe(s.name);
            foreach (var p in pool) if (p != null) { var rv = p.GetComponent<AudioReverbFilter>(); if (rv != null) rv.reverbPreset = eco; }
            if (PistaDe(s.name) != null) Musica(null, volMusica);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            AplicarVolumenes();
            SceneManager.sceneLoaded += AlCargar;
            AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        /// <summary>Fundidos de la música, bajar la música cuando alguien habla, y pasos para los personajes.</summary>
        class Motor : MonoBehaviour
        {
            float buscar, duck = 1f, listaHasta;
            // por cada fuente de sonido ajena: x = su volumen normal, y = el factor que le aplicamos ahora
            readonly Dictionary<AudioSource, Vector2> estado = new Dictionary<AudioSource, Vector2>();
            AudioSource[] ajenas = new AudioSource[0];

            /// <summary>
            /// El resto de sonidos de la escena (los de la mesa, efectos…): bajan mientras alguien habla,
            /// y los que suenan en bucle (música, lluvia…) siguen además el volumen de fondo de los ajustes.
            /// </summary>
            void AgacharResto()
            {
                if (Time.unscaledTime > listaHasta)
                {
                    listaHasta = Time.unscaledTime + 0.5f;
                    var raizT = Raiz().transform;
                    ajenas = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude)
                        .Where(a => a != null && !a.transform.IsChildOf(raizT)).ToArray();
                    foreach (var k in estado.Keys.Where(k => k == null).ToList()) estado.Remove(k);
                }
                foreach (var a in ajenas)
                {
                    if (a == null) continue;
                    float f = duck * (a.loop ? VolumenFondo : 1f);
                    if (!estado.TryGetValue(a, out var e)) e = new Vector2(a.volume, 1f);
                    // si su propio código cambió el volumen, ése es su nuevo volumen normal
                    else if (Mathf.Abs(a.volume - e.x * e.y) > 0.002f) e.x = e.y > 0.01f ? a.volume / e.y : a.volume;
                    if (Mathf.Abs(f - e.y) > 0.0005f) { a.volume = e.x * f; e.y = f; }
                    estado[a] = e;
                }
            }

            void Update()
            {
                float dt = Time.unscaledDeltaTime;
                bool habla = HayVoz || (DialogoUI.Activo && Time.unscaledTime < DialogoUI.HablaHasta);
                float objetivo = volMusica * VolumenMusica * VolumenFondo * (habla ? 0.22f : 1f);
                // todo lo demás que suena en la escena (música y lluvia de la mesa, efectos…) también baja mientras alguien habla
                duck = Mathf.MoveTowards(duck, habla ? 0.3f : 1f, dt * (habla ? 3f : 0.8f));
                AgacharResto();
                for (int i = 0; i < 2; i++)
                {
                    var s = musica[i]; if (s == null) continue;
                    float meta = i == musicaActual && s.clip != null ? objetivo : 0f;
                    s.volume = Mathf.MoveTowards(s.volume, meta, dt * (meta > s.volume ? 0.25f : 0.35f));
                    if (i != musicaActual && s.volume <= 0.001f && s.isPlaying) s.Stop();
                }
                if (ambiente != null && ambiente.clip != null)
                    ambiente.volume = Mathf.MoveTowards(ambiente.volume, 0.5f * VolumenAmbiente * VolumenFondo * (habla ? 0.3f : 1f), dt * 0.6f);

                // pasos: a cada personaje de la aventura se le pone su componente
                if (Time.unscaledTime > buscar)
                {
                    buscar = Time.unscaledTime + 1f;
                    foreach (var pe in Object.FindObjectsByType<PersonajeEspacio>(FindObjectsInactive.Exclude))
                        if (pe.GetComponent<Pasos>() == null) pe.gameObject.AddComponent<Pasos>();
                }
            }
        }
    }

    /// <summary>Pasos según el suelo (madera, piedra, metal, arena), salto y aterrizaje.
    /// El protagonista suena en primer plano; los demás, en 3D desde donde están.</summary>
    public class Pasos : MonoBehaviour
    {
        ControlJugador cj;
        Vector3 ultima; float recorrido, alto = 1.8f; bool enSueloAntes = true; float velYAntes, enfriar;

        void Start()
        {
            cj = GetComponent<ControlJugador>();
            ultima = transform.position;
            var b = new Bounds(transform.position, Vector3.zero);
            foreach (var r in GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            alto = Mathf.Clamp(b.size.y, 0.8f, 4f);
        }

        string Suelo()
        {
            string esc = SceneManager.GetActiveScene().name;
            string porDefecto = esc == Aventura.EscBarco || esc == Aventura.EscMesa || esc == Aventura.EscManotazo ? "madera"
                              : esc == Aventura.EscAbismo ? "piedra" : "arena";
            if (Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out var hit, 1.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                var r = hit.collider.GetComponent<Renderer>();
                string n = (hit.collider.name + " " + (r != null && r.sharedMaterial != null ? r.sharedMaterial.name + " " + (r.sharedMaterial.mainTexture != null ? r.sharedMaterial.mainTexture.name : "") : "")).ToLowerInvariant();
                if (n.Contains("wood") || n.Contains("plank") || n.Contains("madera") || n.Contains("tabla") || n.Contains("muelle") || n.Contains("timber")) return "madera";
                if (n.Contains("metal") || n.Contains("atlas") || n.Contains("remodelado_metal") || n.Contains("plataforma")) return "metal";
                if (n.Contains("stone") || n.Contains("rock") || n.Contains("brick") || n.Contains("piedra") || n.Contains("roca") || n.Contains("tiles")) return "piedra";
                if (n.Contains("sand") || n.Contains("dirt") || n.Contains("grass") || n.Contains("ground") || n.Contains("dunas")) return "arena";
            }
            return porDefecto;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var p = transform.position;
            var d = p - ultima; ultima = p;
            float vy = d.y / dt; d.y = 0;
            float v = d.magnitude / dt;
            bool suelo = cj != null ? cj.EnSuelo : Mathf.Abs(vy) < 1.5f;
            bool yo = cj != null;
            enfriar -= dt;

            if (yo)
            {
                if (enSueloAntes && !suelo && cj.VelY > 2f) Sonido.Fx("salto", 0.35f);
                if (!enSueloAntes && suelo && velYAntes < -5f && enfriar <= 0f) { Sonido.Fx("aterrizaje", Mathf.Clamp01(-velYAntes / 16f) * 0.7f + 0.15f); recorrido = 0f; enfriar = 0.2f; }
                velYAntes = cj.VelY;
            }
            enSueloAntes = suelo;
            if (!suelo || v < 0.4f || v > 30f) { recorrido = Mathf.Min(recorrido, 0.3f); return; }

            recorrido += v * dt;
            float zancada = alto * (v > 4f ? 0.55f : 0.42f);
            if (recorrido < zancada) return;
            recorrido = 0f;
            string clip = "paso_" + Suelo();
            float vol = Mathf.Lerp(0.12f, 0.26f, Mathf.InverseLerp(1f, 7f, v)) * Mathf.Clamp(alto / 1.8f, 0.7f, 1.6f);
            float tono = Mathf.Clamp(1.8f / alto, 0.6f, 1.3f);
            if (yo) Sonido.Fx(clip, vol, tono * Random.Range(0.94f, 1.06f));
            else Sonido.Fx3D(clip, p, vol * 1.4f, tono, 14f);
        }
    }
}
