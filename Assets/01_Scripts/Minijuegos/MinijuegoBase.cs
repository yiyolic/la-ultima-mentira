using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using URandom = UnityEngine.Random;

namespace LUM
{
    /// <summary>
    /// Base de los minijuegos de interfaz: arma la pantalla (rival, mesa, mensajes, botones)
    /// y da ayudas para pedir decisiones, mostrar tics y terminar la partida.
    /// Cada minijuego solo escribe su lógica en <see cref="Jugar"/>.
    /// </summary>
    public abstract class MinijuegoBase : MonoBehaviour, IMinijuego
    {
        public abstract string Id { get; }
        public bool EnCurso { get; private set; }
        public event Action<ResultadoMinijuego> OnResultado;

        /// <summary>Reglas en 2-3 líneas (la explicación de 10 segundos).</summary>
        protected abstract string Reglas { get; }
        /// <summary>El bucle de la partida. Debe acabar llamando a Fin(...).</summary>
        protected abstract IEnumerator Jugar();
        /// <summary>Pista para la habilidad «Pista del loro». null = sin pista ahora.</summary>
        protected virtual string Pista() => null;
        /// <summary>¿Admite 2 jugadores humanos en el mismo equipo?</summary>
        public virtual bool SoportaMultijugador => false;

        protected MinijuegoConfig Config;
        protected ContextoMinijuego Ctx;
        protected CapitanDef R;                 // rival principal
        protected int D;                        // 1..3 combates · 4 = jefe
        protected bool Jefe => Ctx != null && Ctx.EsJefe;
        protected bool MP => Ctx != null && Ctx.Modo == Modo.Multijugador;
        protected string NombreJ => MP ? "Jugador 1" : "Tú";
        protected string NombreR => MP ? "Jugador 2" : R.Nombre;
        protected AudioKit Audio => GameManager.I != null ? GameManager.I.Audio : null;

        // Interfaz
        protected Canvas Lienzo;
        protected RectTransform Mesa;
        Text titulo, estado, marcador, mensaje, bocadillo, nombreRival;
        RectTransform botones, rivalPanel, cortina;
        Button pistaBtn;
        bool pistaUsada;

        // Elección
        protected int Eleccion;
        bool elegido;
        float creadoEn;   // evita dobles clics: ignora pulsaciones justo al aparecer los botones

        // ───────────── IMinijuego ─────────────

        public void Iniciar(MinijuegoConfig config, ContextoMinijuego ctx)
        {
            Config = config;
            Ctx = ctx ?? new ContextoMinijuego();
            R = Ctx.Rivales.Count > 0 ? Ctx.Rivales[0] : Capitanes.Lista[0];
            D = Ctx.EsJefe ? 4 : Mathf.Clamp(Ctx.Dificultad, 1, 3);
            EnCurso = true;
            Sentar();
            ConstruirUI();
            StartCoroutine(Arranque());
        }

        public void Turno() { }

        public void Terminar()
        {
            EnCurso = false;
            StopAllCoroutines();
            if (Lienzo != null) Destroy(Lienzo.gameObject);
            if (Mesa3D != null) Destroy(Mesa3D.gameObject);
        }

        // ───────────── 3D: rivales sentados y piezas sobre la mesa ─────────────

        /// <summary>true = el minijuego se juega con objetos 3D (sin panel de mesa en pantalla).</summary>
        protected virtual bool En3D => false;
        protected TableWorld World => GameManager.I != null ? GameManager.I.World : null;
        protected Transform Mesa3D;
        protected readonly List<CapitanDef> Sentados = new List<CapitanDef>();

        /// <summary>Sienta al rival (o rivales) en 3D al otro lado de la mesa, como en las cartas.</summary>
        void Sentar()
        {
            var w = World;
            if (w == null) return;
            var ps = new List<Pirate>();
            var yo = Ctx.Jugador ?? Progreso.Elegido;
            ps.Add(new Pirate { Index = 0, Name = NombreJ, IsHuman = true, Def = yo, Color = yo.Color, Personaje = w.IndicePersonaje(yo) });
            Sentados.Clear();
            Sentados.Add(yo);
            var rivales = Ctx.Rivales.Count > 0 ? Ctx.Rivales : new List<CapitanDef> { R };
            for (int i = 0; i < rivales.Count && i < 3; i++)
            {
                var d = rivales[i];
                ps.Add(new Pirate { Index = i + 1, Name = d.Nombre, IsHuman = false, Def = d, Color = d.Color, Personaje = w.IndicePersonaje(d) });
                Sentados.Add(d);
            }
            w.SentarMinijuego(ps);
            Mesa3D = new GameObject("Mesa3D_" + Id).transform;
            Mesa3D.position = new Vector3(0f, w.AlturaMesa + 0.005f, 0f);
            // eje local Z: del jugador hacia el rival; X: a la derecha del jugador
            var haciaRival = -w.PosAsiento(0); haciaRival.y = 0f;
            if (haciaRival.sqrMagnitude > 0.01f) Mesa3D.rotation = Quaternion.LookRotation(haciaRival.normalized, Vector3.up);
        }

        protected int AsientoDe(CapitanDef c) { int i = Sentados.IndexOf(c); return i < 0 ? 1 : i; }

        /// <summary>Pieza primitiva sobre la mesa (posición local: y = 0 es el tapete).</summary>
        protected GameObject Pieza(PrimitiveType t, Vector3 pos, Vector3 esc, Color c, float suave = 0.45f, float metal = 0f, bool clic = false)
        {
            var go = Kit.Prim(t, Mesa3D, pos, esc, Kit.Lit(c, suave, metal), default, clic, true);
            return go;
        }

        /// <summary>Texto 3D (por ejemplo, el número de un dado o la apuesta flotando sobre la mesa).</summary>
        protected TextMesh Texto3D(Transform padre, string texto, Vector3 posLocal, float tam, Color c, bool tumbado = false)
        {
            var go = new GameObject("Texto3D");
            go.transform.SetParent(padre != null ? padre : Mesa3D, false);
            go.transform.localPosition = posLocal;
            if (tumbado) go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.font = UIKit.Fuente;
            tm.fontSize = 96;
            tm.characterSize = tam / 10f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = c;
            tm.text = texto;
            go.GetComponent<MeshRenderer>().sharedMaterial = UIKit.Fuente.material;
            return tm;
        }

        /// <summary>Hace que un objeto 3D se pueda pulsar con el ratón: cuenta como Elegir(valor).</summary>
        protected ClicMundo Clicable(GameObject go, int valor, Func<bool> activo = null)
        {
            if (go.GetComponent<Collider>() == null) go.AddComponent<BoxCollider>();
            var c = go.GetComponent<ClicMundo>();
            if (c == null) c = go.AddComponent<ClicMundo>();
            c.Valor = valor;
            c.Activo = activo;
            c.AlPulsar = Elegir;
            return c;
        }

        /// <summary>Pila de doblones 3D (se rehace con la cantidad).</summary>
        protected void Doblones(ref Transform pila, Vector3 posLocal, int cantidad)
        {
            if (Mesa3D == null) return;
            if (pila != null) Destroy(pila.gameObject);
            pila = new GameObject("Doblones").transform;
            pila.SetParent(Mesa3D, false);
            pila.localPosition = posLocal;
            var oro = Kit.Lit(new Color(1f, 0.78f, 0.25f), 0.8f, 0.9f);
            int n = Mathf.Clamp(cantidad, 0, 40);
            for (int i = 0; i < n; i++)
            {
                int col = i / 10, alt = i % 10;
                Kit.Prim(PrimitiveType.Cylinder, pila, new Vector3((col % 2) * 0.16f - 0.08f, 0.007f + alt * 0.015f, (col / 2) * 0.16f),
                    new Vector3(0.14f, 0.007f, 0.14f), oro, new Vector3(0, URandom.Range(0f, 360f), 0));
            }
        }

        /// <summary>Mira hacia la cámara (para textos flotantes).</summary>
        protected void MirarCamara(Transform t)
        {
            var w = World;
            if (w == null || w.Cam == null) return;
            t.rotation = Quaternion.LookRotation(t.position - w.Cam.transform.position);
        }

        IEnumerator Arranque()
        {
            var prog = Perfil.De(Id);
            if (!prog.IntroVista || Jefe)
            {
                Mensaje("");
                MesaTexto("<size=46><color=#ffcc66>" + Config.Nombre.ToUpper() + "</color></size>\n\n" + Reglas +
                          (Jefe ? "\n\n<color=#ff8a70>JEFE: más listo, miente mejor y no perdona.</color>" : ""), 30);
                yield return Opciones("", "¡A JUGAR!");
                prog.IntroVista = true;
                Perfil.Guardar();
                UIKit.Vaciar(Mesa);
            }
            yield return Jugar();
        }

        // ───────────── Fin ─────────────

        /// <summary>Termina la partida. Consejo: frase corta al perder.</summary>
        protected void Fin(bool victoria, MotivoDerrota motivo = MotivoDerrota.Otro, string consejo = null, int resto = 0, string ganadorMP = null)
        {
            if (!EnCurso) return;
            EnCurso = false;
            VaciarBotones();
            if (Audio != null) Audio.Win(victoria || MP);
            Estado(victoria ? "<color=#ffcc66>¡VICTORIA!</color>" : "<color=#ff7a66>DERROTA</color>");
            OnResultado?.Invoke(new ResultadoMinijuego
            {
                MinijuegoId = Id,
                Victoria = victoria,
                Puntos = victoria ? Puntuacion.Victoria(Ctx.Dificultad, Jefe, Mathf.Clamp(resto, 0, 5)) : Puntuacion.Derrota,
                Motivo = victoria ? MotivoDerrota.Ninguno : motivo,
                Detalle = MP ? ganadorMP : consejo,
            });
        }

        // ───────────── Construcción de la pantalla ─────────────

        void ConstruirUI()
        {
            Lienzo = UIKit.Lienzo("UI_Minijuego_" + Id, 5);
            var raiz = (RectTransform)Lienzo.transform;
            // el mundo 3D se ve detrás: solo un degradado suave abajo para leer los botones
            var fondo = UIKit.Caja(raiz, new Color(0, 0, 0, 0.35f), "FondoInferior");
            fondo.sprite = null;
            fondo.raycastTarget = false;
            UIKit.Anclar(fondo.rectTransform, 0, 0, 1, 0.31f);

            // Cabecera
            var cab = UIKit.Caja(raiz, UIKit.Panel, "Cabecera");
            UIKit.Anclar(cab.rectTransform, 0.01f, 0.88f, 0.86f, 0.985f);
            titulo = UIKit.Texto(cab.transform, Config.Nombre.ToUpper() + "  <size=22>" + Subtitulo() + "</size>", 34, TextAnchor.MiddleLeft, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(titulo.rectTransform, 0.02f, 0, 0.55f, 1);
            estado = UIKit.Texto(cab.transform, "", 28, TextAnchor.MiddleCenter);
            UIKit.Anclar(estado.rectTransform, 0.42f, 0, 0.62f, 1);
            marcador = UIKit.Texto(cab.transform, "", 24, TextAnchor.MiddleRight, UIKit.Papel, FontStyle.Bold);
            UIKit.Anclar(marcador.rectTransform, 0.62f, 0, 0.99f, 1);

            // Bocadillo del rival (el rival está sentado en 3D enfrente)
            rivalPanel = UIKit.Caja(raiz, new Color(0.95f, 0.9f, 0.8f, 0.92f), "Bocadillo").rectTransform;
            UIKit.Anclar(rivalPanel, 0.64f, 0.58f, 0.97f, 0.74f);   // al lado del rival, sin taparlo
            nombreRival = UIKit.Texto(rivalPanel, MP ? "JUGADOR 2" : R.Nombre.ToUpper(), 20, TextAnchor.UpperLeft, MP ? UIKit.Tinta : R.Color * 0.7f, FontStyle.Bold);
            nombreRival.GetComponent<Shadow>().enabled = false;
            UIKit.Anclar(nombreRival.rectTransform, 0.03f, 0.62f, 0.97f, 0.97f);
            bocadillo = UIKit.Texto(rivalPanel, "", 24, TextAnchor.MiddleCenter, UIKit.Tinta);
            bocadillo.GetComponent<Shadow>().enabled = false;
            UIKit.Anclar(bocadillo.rectTransform, 0.02f, 0.02f, 0.98f, 0.7f);
            rivalPanel.gameObject.SetActive(false);

            // Mesa en pantalla: solo para los minijuegos que aún no son 3D (pergamino translúcido)
            var mesaImg = UIKit.Caja(raiz, new Color(0.05f, 0.04f, 0.03f, 0.82f), "Mesa");
            Mesa = mesaImg.rectTransform;
            UIKit.Anclar(Mesa, 0.17f, 0.31f, 0.83f, 0.73f);
            mesaImg.enabled = !En3D;

            // Mensaje
            mensaje = UIKit.Texto(raiz, "", 30, TextAnchor.MiddleCenter, UIKit.Papel);
            UIKit.Anclar(mensaje.rectTransform, 0.225f, 0.2f, 0.99f, 0.3f);

            // Botones
            var fila = UIKit.Fila(raiz, 16, "Botones");
            botones = (RectTransform)fila.transform;
            UIKit.Anclar(botones, 0.03f, 0.03f, 0.97f, 0.18f);

            // Pista
            if (Perfil.Tiene(Habilidad.Pista) && !MP)
            {
                pistaBtn = UIKit.Boton(raiz, "PISTA", UIKit.Verde, UsarPista, 22);
                UIKit.Fijar(pistaBtn.GetComponent<RectTransform>(), 0.93f, 0.25f, 210, 64);
                UIKit.Anclar(mensaje.rectTransform, 0.225f, 0.2f, 0.86f, 0.3f);
            }
        }

        string Subtitulo()
        {
            if (Ctx.Modo == Modo.Multijugador) return "· 2 jugadores";
            if (Perfil.Maestro) return (Jefe ? "· JEFE" : "") + " · <color=#9fe6c8>CONTROL MAESTRO</color>";
            if (Jefe) return "· JEFE";
            return Ctx.Modo == Modo.Arcade ? "· Arcade" : "· Combate " + Ctx.Dificultad + "/3";
        }

        void UsarPista()
        {
            if (pistaUsada) return;
            var p = Pista();
            if (string.IsNullOrEmpty(p)) { Mensaje("<color=#9fe6c8>El loro no sabe nada todavía…</color>"); return; }
            pistaUsada = true;
            pistaBtn.interactable = false;
            Mensaje("<color=#9fe6c8>Loro: «" + p + "»</color>");
        }

        // ───────────── Ayudas de texto ─────────────

        protected void Mensaje(string s) { if (mensaje != null) mensaje.text = s; }
        protected void Estado(string s) { if (estado != null) estado.text = s; }
        protected void Marcador(string s) { if (marcador != null) marcador.text = s; }
        protected void Dice(string s)
        {
            if (bocadillo == null) return;
            bocadillo.text = s;
            rivalPanel.gameObject.SetActive(!string.IsNullOrEmpty(s));
            if (!string.IsNullOrEmpty(s) && World != null) World.Hablar(1);
        }

        protected Text MesaTexto(string s, int tam = 30, float x0 = 0.03f, float y0 = 0.03f, float x1 = 0.97f, float y1 = 0.97f)
        {
            var t = UIKit.Texto(Mesa, s, tam, TextAnchor.MiddleCenter);
            UIKit.Anclar(t.rectTransform, x0, y0, x1, y1);
            return t;
        }

        /// <summary>Ficha con texto (carta, dado, cofre…).</summary>
        protected Image Ficha(Transform padre, string texto, Color fondo, float w, float h, int tam = 40, Color? colorTexto = null)
        {
            var img = UIKit.Caja(padre, fondo, "Ficha");
            UIKit.Tam(img, w, h);
            img.rectTransform.sizeDelta = new Vector2(w, h);
            var t = UIKit.Texto(img.transform, texto, tam, TextAnchor.MiddleCenter, colorTexto ?? UIKit.Tinta, FontStyle.Bold);
            t.GetComponent<Shadow>().enabled = false;
            UIKit.Anclar(t.rectTransform, 0, 0, 1, 1, 4);
            return img;
        }

        protected HorizontalLayoutGroup FilaMesa(float y0, float y1, float espacio = 18)
        {
            var f = UIKit.Fila(Mesa, espacio);
            UIKit.Anclar((RectTransform)f.transform, 0.02f, y0, 0.98f, y1);
            return f;
        }

        // ───────────── Decisiones ─────────────

        protected void VaciarBotones() { if (botones != null) UIKit.Vaciar(botones); }

        /// <summary>Muestra botones abajo y espera. Eleccion = índice pulsado (o -1 si se acaba el tiempo).</summary>
        protected IEnumerator Opciones(string msg, params string[] ops) => OpcionesT(msg, 0f, ops);

        protected IEnumerator OpcionesT(string msg, float segundos, params string[] ops)
        {
            if (msg != null) Mensaje(msg);
            VaciarBotones();
            elegido = false;
            Eleccion = -1;
            creadoEn = Time.unscaledTime;
            float w = Mathf.Min(360f, (1800f - 16f * ops.Length) / Mathf.Max(1, ops.Length));
            for (int i = 0; i < ops.Length; i++)
            {
                int idx = i;
                string label = ops[i];
                Color c = UIKit.Madera;
                if (label.StartsWith("!")) { label = label.Substring(1); c = UIKit.Peligro; }
                else if (label.StartsWith("*")) { label = label.Substring(1); c = UIKit.Oro; }
                var b = UIKit.Boton(botones, label, c, () => Elegir(idx), ops.Length > 6 ? 22 : 26);
                UIKit.Tam(b, w, 96);
            }
            yield return EsperarEleccion(segundos);
            VaciarBotones();
        }

        /// <summary>Espera a que se pulse un botón de opciones o un botón de la mesa.</summary>
        protected IEnumerator EsperarEleccion(float segundos = 0f)
        {
            float t = segundos;
            while (!elegido)
            {
                if (segundos > 0)
                {
                    t -= Time.deltaTime;
                    Estado("<color=" + (t < 5 ? "#ff7a66" : "#ffffff") + ">Tiempo: " + Mathf.CeilToInt(Mathf.Max(0, t)) + " s</color>");
                    if (t <= 0) { Eleccion = -1; break; }
                }
                yield return null;
            }
            elegido = false;
        }

        protected void Elegir(int valor)
        {
            if (elegido || Time.unscaledTime - creadoEn < 0.35f) return;
            Eleccion = valor;
            elegido = true;
        }

        /// <summary>Botón dentro de la mesa que cuenta como elección.</summary>
        protected Button BotonMesa(Transform padre, string label, Color c, int valor, float w, float h, int tam = 28)
        {
            creadoEn = Time.unscaledTime;
            var b = UIKit.Boton(padre, label, c, () => Elegir(valor), tam);
            UIKit.Tam(b, w, h);
            ((RectTransform)b.transform).sizeDelta = new Vector2(w, h);
            return b;
        }

        protected IEnumerator Pausa(float s) { yield return new WaitForSeconds(s); }

        /// <summary>El rival "piensa" un poco antes de decidir.</summary>
        protected IEnumerator Piensa()
        {
            Mensaje("<i>" + NombreR + " piensa…</i>");
            yield return new WaitForSeconds(URandom.Range(0.6f, 1.3f));
        }

        /// <summary>Multijugador: tapa la pantalla para pasar el equipo al otro jugador.</summary>
        protected IEnumerator PasarA(string nombre)
        {
            if (!MP) yield break;
            var c = UIKit.Caja(Lienzo.transform, new Color(0.02f, 0.01f, 0.01f, 1f), "Cortina");
            cortina = c.rectTransform;
            UIKit.Anclar(cortina, 0, 0, 1, 1);
            var t = UIKit.Texto(cortina, "PASA EL EQUIPO A\n<color=#ffcc66>" + nombre.ToUpper() + "</color>", 60, TextAnchor.MiddleCenter);
            UIKit.Anclar(t.rectTransform, 0, 0.35f, 1, 0.85f);
            bool listo = false;
            var b = UIKit.Boton(cortina, "ESTOY LISTO", UIKit.Oro, () => listo = true, 30);
            UIKit.Fijar(b.GetComponent<RectTransform>(), 0.5f, 0.2f, 420, 100);
            while (!listo) yield return null;
            Destroy(cortina.gameObject);
        }

        // ───────────── Mentiras y tics ─────────────

        /// <summary>¿Se le nota al rival? Muestra su tic en el bocadillo si sale.</summary>
        protected bool Tic(bool mintiendo, CapitanDef quien = null)
        {
            if (MP) return false;
            if (quien == null) quien = R;
            if (quien.Tic == LUM.Tic.Ninguno) return false;
            float p = mintiendo ? quien.TicMentira : quien.TicVerdad;
            p *= 1.3f - 0.2f * D;
            if (Perfil.Tiene(Habilidad.OjoHalcon)) p *= 1.5f;
            if (URandom.value >= Mathf.Clamp01(p)) return false;
            Dice((bocadillo != null ? bocadillo.text + "\n" : "") + "<color=#2c7a5c><i>(" + (quien != R ? quien.Nombre + ": " : "") + GameManager.NombreTic(quien.Tic) + ")</i></color>");
            if (World != null && Sentados.Contains(quien)) World.Tic(AsientoDe(quien), quien.Tic);
            return true;
        }

        /// <summary>Probabilidad de que el rival pille tu mentira (ajustada por dificultad y habilidades).</summary>
        protected float Pilla(float baseProb)
        {
            float p = baseProb * (0.75f + 0.15f * D) * Mathf.Lerp(0.8f, 1.25f, Mathf.InverseLerp(0.6f, 1.6f, R.Sospecha));
            if (Perfil.Tiene(Habilidad.CaraDePiedra)) p *= 0.75f;
            return Mathf.Clamp01(p);
        }

        /// <summary>Probabilidad de que el rival mienta (farol) según su carácter y la dificultad.</summary>
        protected float Farol(float baseProb) => Mathf.Clamp01(baseProb * (0.7f + R.Farol) * (0.85f + 0.1f * D));

        /// <summary>Control maestro activado (modo de prueba con vidas extra).</summary>
        protected bool Maestro => !MP && Perfil.Maestro;
        protected int VidasExtra => (!MP && Perfil.Tiene(Habilidad.SieteVidas) ? 1 : 0) + (Maestro ? Perfil.VidasMaestro : 0);
        /// <summary>Fallos de más permitidos en los minijuegos por rondas.</summary>
        protected int FallosExtra => Maestro ? Perfil.VidasMaestro : 0;

        protected static string Corazones(int n, int max) =>
            "<color=#ff6a5a>" + Mathf.Max(0, n) + "</color>/" + max;

        protected static T Azar<T>(IList<T> l) => l[URandom.Range(0, l.Count)];

        protected static void Barajar<T>(IList<T> l)
        {
            for (int i = l.Count - 1; i > 0; i--) { int j = URandom.Range(0, i + 1); (l[i], l[j]) = (l[j], l[i]); }
        }
    }
}
