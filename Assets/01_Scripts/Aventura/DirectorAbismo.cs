using System.Collections.Generic;
using System.Collections;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Escena 5 · El Abismo, en 3D (cámara detrás y movimiento libre, como en el barco): pinchos,
    /// slimes explosivos y brutos que empujan (cada vez más difícil). Al final, el acertijo de las dos puertas:
    /// uno de los porteros siempre dice la verdad y el otro siempre miente; una sola pregunta.
    /// </summary>
    public class DirectorAbismo : DirectorSaltos
    {
        Vector3 control;
        float controlYaw = 90f;
        int controlN;
        Transform sombra;
        readonly List<Transform> controles = new List<Transform>();
        bool terminado, muriendo, enAcertijo;
        PersonajeEspacio rojo, azul;


        IEnumerator Start()
        {
            HUD.Negro(1f);
            HUD.MostrarCredibilidad = true;
            if (RecursosAventura.I != null) Musica(RecursosAventura.I.MusicaPrecipicio);
            var d0 = Aventura.D;
            string inicio = d0.ControlPrecipicio > 0 && GameObject.Find("Marca_Control_" + d0.ControlPrecipicio) != null ? "Control_" + d0.ControlPrecipicio : "Inicio";
            CrearProta(inicio, true);
            controlYaw = Yaw(inicio);
            controlN = d0.ControlPrecipicio > 0 && inicio != "Inicio" ? d0.ControlPrecipicio : 0;
            Prota.transform.rotation = Quaternion.Euler(0, controlYaw, 0);
            control = Prota.transform.position;
            // tercera persona pensada para saltar: algo más lejos y más alta, y se coloca sola detrás al avanzar
            Cam.Distancia = 6.6f;
            Cam.Inclinacion = 24f;
            Cam.AutoDetras = true;
            Cam.Seguir(Prota.transform, controlYaw);
            Cam.transform.position = Prota.transform.position - Prota.transform.forward * 6f + Vector3.up * 3.4f;
            Jugador.SaltoVariable = true;
            CrearSombra();
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith("Marca_Control_")) controles.Add(t);

            // bichos en sus marcas: Marca_Bicho_<id>_<n> (y «_V» si vuela)
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("Marca_Bicho_")) continue;
                var partes = t.name.Split('_');
                string id = partes.Length > 2 ? partes[2] : "babosa";
                var pe = Reparto.Crear(id, t.position, 90f);
                var e = pe.gameObject.AddComponent<EnemigoPatrulla>();
                e.Volador = id == "volador";
                e.Eje = t.right;
                e.Rango = t.localScale.x > 1.01f ? t.localScale.x : 2.2f;
                var f = Reparto.Buscar(id);
                e.Alto = f != null ? f.Altura : 1f;
                e.Velocidad = id == "ojete" ? 2.2f : 1.4f;
            }
            // slimes explosivos (Marca_Slime_n) y brutos de empuje (Marca_Bruto_n, escala X = patrulla)
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name.StartsWith("Marca_Slime_"))
                    Reparto.Crear("babosa", t.position, 270f).gameObject.AddComponent<SlimeExplosivo>();
                else if (t.name.StartsWith("Marca_Bruto_"))
                {
                    var b = Reparto.Crear(Reparto.Bruto.Id, t.position, 270f).gameObject.AddComponent<Empujador>();
                    b.Rango = t.localScale.x > 1.01f ? t.localScale.x : 1.5f;
                    b.Eje = t.right;
                }
            }
            rojo = Reparto.Crear(Reparto.Porteros[0].Id, P("PorteroRojo"), Yaw("PorteroRojo"));
            azul = Reparto.Crear(Reparto.Porteros[1].Id, P("PorteroAzul"), Yaw("PorteroAzul"));
            Cartel("PuertaIzq", "⬅  IZQUIERDA", new Color(0.9f, 0.85f, 0.7f));
            Cartel("PuertaDer", "DERECHA  ➡", new Color(0.9f, 0.85f, 0.7f));
            Cartel("Inscripcion", "«Lo que uno diría, el otro lo torcería»", new Color(1f, 0.8f, 0.4f));

            yield return HUD.Fundido(0f, 1f);
            HUD.Objetivo("Cruza el Abismo hasta el cuarto del capitán");
            if (inicio == "Inicio")
            {
                Jugador.Bloqueado = true;
                yield return Decir(GuionAventura.AbismoInicio());
                HUD.Toast("RATÓN: cámara · WASD: moverse · ESPACIO: saltar · SHIFT: correr · CLIC: disparar · Pisa o dispara a los slimes antes de que revienten", null, 7f);
                Jugador.Bloqueado = false;
            }
        }

        void Update()
        {
            if (Jugador == null || terminado || muriendo) return;
            var p = Prota.transform.position;
            // puntos de control (en 3D: hay que pisar la baliza; solo cuentan hacia delante)
            foreach (var t in controles)
            {
                int n;
                if (!int.TryParse(t.name.Substring(t.name.LastIndexOf('_') + 1), out n) || n <= controlN) continue;
                var dd = p - t.position; float alto = dd.y; dd.y = 0;
                if (dd.magnitude < 2.6f && Mathf.Abs(alto) < 2.5f)
                {
                    controlN = n; control = t.position; controlYaw = t.eulerAngles.y;
                    Aventura.D.ControlPrecipicio = n; Aventura.Guardar();
                    HUD.Toast("Punto de control", new Color(0.6f, 1f, 0.7f), 1.5f);
                    Sonido.Fx("recoger_1", 0.7f, 0.8f);
                }
            }
            if (p.x < 250f && (p.y < control.y - 10f || p.y < P("Inicio").y - 14f)) Herido(p, true);
            if (!enAcertijo && p.x > P("Acertijo").x) StartCoroutine(Acertijo());
        }


        public override void Herido(Vector3 desde, bool caida = false)
        {
            if (muriendo) return;
            var d = Aventura.D;
            d.Vidas--;
            Sonido.Fx("dolor_1", 0.9f);
            if (d.Vidas <= 0) { StartCoroutine(MorirPlataformas(caida)); return; }
            if (caida) { Reaparecer(); HUD.Toast("¡Al vacío! −1 ♥", new Color(1f, 0.5f, 0.5f), 1.5f); }
            else Jugador.Golpeado(desde);
        }

        IEnumerator MorirPlataformas(bool caida)
        {
            muriendo = true;
            Jugador.Bloqueado = true;
            // última oportunidad: arriesgar credibilidad
            var vive = new bool[1];
            yield return UltimaOportunidad.Jugar(HUD, "La voz del vacío", false, vive);
            if (vive[0])
            {
                Aventura.D.Vidas = 1;
                Aventura.Guardar();
                Reaparecer();
                Jugador.Bloqueado = false;
                muriendo = false;
                yield break;
            }
            Prota.Una("Death");
            yield return new WaitForSeconds(1f);
            yield return HUD.Muerte(caida ? "El vacío no devuelve a nadie… salvo a los que reintentan." : "Los bichos del vacío no se creen tus mentiras.", () =>
            {
                Aventura.D.Vidas = Aventura.MaxVidas;
                Aventura.D.Credibilidad = Aventura.MaxCredibilidad;
                Aventura.D.Muertes++;
                Aventura.Guardar();
                Aventura.Ir(Aventura.EscAbismo);
            }, caida ? "HAS CAÍDO AL VACÍO" : "TE HAN ATRAPADO");
        }

        /// <summary>Pruebas: te deja a la entrada de la plaza de las puertas.</summary>
        public void ProbarPlaza() { Jugador.Teletransportar(P("Acertijo") + new Vector3(0.6f, 0.1f, 0f), 90f); }
        /// <summary>Pruebas: intenta abrir una puerta (pide confirmación).</summary>
        public void ProbarPuerta(int i) { StartCoroutine(Abrir(i)); }
        public void ProbarPregunta(int i) { StartCoroutine(Preguntar(i)); }

        /// <summary>Pruebas: te lleva al siguiente punto de control.</summary>
        public void ProbarSiguienteControl()
        {
            Transform sig = null; int n = 99;
            foreach (var t in controles)
            {
                int k;
                if (int.TryParse(t.name.Substring(t.name.LastIndexOf('_') + 1), out k) && k > controlN && k < n) { n = k; sig = t; }
            }
            if (sig == null) return;
            controlN = n; control = sig.position; controlYaw = sig.eulerAngles.y;
            Reaparecer();
        }

        /// <summary>Vuelve al último punto de control mirando hacia delante, con la cámara detrás.</summary>
        void Reaparecer()
        {
            Jugador.Teletransportar(control + Vector3.up * 0.5f, controlYaw);
            Cam.Seguir(Prota.transform, controlYaw);
        }

        /// <summary>Sombra redonda bajo los pies: en 3D es lo que te dice dónde vas a caer.</summary>
        void CrearSombra()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "SombraJugador";
            Destroy(go.GetComponent<Collider>());
            go.layer = 2;
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float r = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                    tex.SetPixel(x, y, new Color(0, 0, 0, Mathf.Clamp01(1f - r) * Mathf.Clamp01(1f - r) * 0.85f));
                }
            tex.Apply();
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
            var m = new Material(sh);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sombra = go.transform;
        }

        void LateUpdate()
        {
            if (sombra == null || Prota == null) return;
            var origen = Prota.transform.position + Vector3.up * 0.3f;
            RaycastHit hit;
            bool ok = Physics.Raycast(origen, Vector3.down, out hit, 25f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            sombra.gameObject.SetActive(ok && !terminado && Prota.transform.position.x < 250f);
            if (!ok) return;
            float h = Mathf.Max(0f, Prota.transform.position.y - hit.point.y);
            sombra.position = hit.point + hit.normal * 0.03f;
            sombra.rotation = Quaternion.LookRotation(-hit.normal);
            sombra.localScale = Vector3.one * Mathf.Lerp(1.05f, 0.45f, Mathf.Clamp01(h / 8f));
        }

        void Cartel(string marca, string texto, Color c)
        {
            var go = GameObject.Find("Marca_" + marca);
            if (go == null) return;
            var it = go.AddComponent<Interactuable>();
            it.Icono = texto; it.Radio = 0f; it.AlturaCartel = 0f; it.ColorCartel = c; it.AlUsar = null;
        }

        static string Puerta(int p) => p == 0 ? "La de la izquierda." : "La de la derecha.";

        /// <summary>
        /// El acertijo. Se sortea quién es sincero y qué puerta es la buena; todo lo que dicen es coherente.
        /// Solución: preguntar a cualquiera «¿qué puerta me señalaría tu compañero?» y escoger la otra.
        /// </summary>
        // ── El acertijo en 3D: caminas por la plaza, hablas con UN portero ([E]) y abres la puerta que quieras ([E]).
        int sincero, buena;
        bool yaPregunto, ocupado;
        readonly List<Interactuable> usables = new List<Interactuable>();

        IEnumerator Acertijo()
        {
            enAcertijo = true;
            ocupado = true;
            var d = Aventura.D;
            Jugador.Bloqueado = true;
            HUD.Aviso(null);
            // si saltaba al llegar, espera a tocar suelo y endereza al personaje
            var ccJ = Prota.GetComponent<CharacterController>();
            for (float t = 0; t < 1.5f && ccJ != null && !ccJ.isGrounded; t += Time.deltaTime) yield return null;
            Prota.transform.rotation = Quaternion.Euler(0f, Prota.transform.eulerAngles.y, 0f);
            Prota.Desbloquear();
            Prota.Bucle("Idle");
            sincero = Random.Range(0, 2);    // 0 = rojo, 1 = azul
            buena = Random.Range(0, 2);      // 0 = izquierda, 1 = derecha
            Debug.Log("[Aventura] Acertijo: sincero=" + (sincero == 0 ? "rojo" : "azul") + " · puerta buena=" + (buena == 0 ? "izquierda" : "derecha"));

            // plano en 3/4 de la plaza: el pirata en primer término, la fachada, los porteros y las dos puertas
            Cam.Plano(P("CamAcertijo"), P("MiraAcertijo"), false, 1.6f);
            // entra caminando a la plaza (con su paso normal) y se planta delante de los porteros
            yield return CaminarHasta(new Vector3(148.6f, 0f, -3.2f), 4.5f);
            Prota.Bucle("Idle");
            yield return Prota.Girar(P("MiraAcertijo"));
            rojo.Una("Wave"); azul.Una("Wave");
            yield return Decir(GuionAventura.AcertijoReglas());
            if (d.FallosAcertijo >= 1) yield return Decir(GuionAventura.AcertijoPista1());
            if (d.FallosAcertijo >= 2) yield return Decir(GuionAventura.AcertijoPista2());

            // ahora mandas tú
            Usable(rojo.gameObject, "Hacer tu única pregunta al portero rojo", 1.7f, () => StartCoroutine(Preguntar(0)));
            Usable(azul.gameObject, "Hacer tu única pregunta al portero azul", 1.7f, () => StartCoroutine(Preguntar(1)));
            Usable(Marca("PuertaIzqSuelo").gameObject, "Abrir la puerta de la izquierda", 1.5f, () => StartCoroutine(Abrir(0)));
            Usable(Marca("PuertaDerSuelo").gameObject, "Abrir la puerta de la derecha", 1.5f, () => StartCoroutine(Abrir(1)));
            Cam.Seguir(Prota.transform, 0f);
            HUD.Objetivo("Acércate a un portero y pregúntale [E] · luego abre una puerta [E]");
            HUD.Toast("Solo UNA pregunta. Piénsala bien.", new Color(1f, 0.85f, 0.5f), 3f);
            Jugador.Bloqueado = false;
            ocupado = false;
        }

        void Usable(GameObject go, string texto, float radio, System.Action alUsar)
        {
            var it = go.AddComponent<Interactuable>();
            it.Texto = texto; it.Radio = radio; it.AlUsar = alUsar;
            usables.Add(it);
        }

        void ApagarPorteros()
        {
            foreach (var it in usables) if (it != null && (it.gameObject == rojo.gameObject || it.gameObject == azul.gameObject)) it.Activo = false;
        }

        IEnumerator Preguntar(int preguntado)
        {
            if (ocupado || yaPregunto) yield break;
            ocupado = true;
            Jugador.Bloqueado = true;
            HUD.Aviso(null);
            var pe = preguntado == 0 ? rojo : azul;
            var quien = preguntado == 0 ? "PORTERO_ROJO" : "PORTERO_AZUL";
            var otro = preguntado == 0 ? "PORTERO_AZUL" : "PORTERO_ROJO";
            Prota.Bucle("Idle");
            yield return Prota.Girar(pe.transform.position);
            StartCoroutine(pe.Girar(Prota.transform.position));
            PlanoHombro(Prota, pe, 0.7f, false);
            string color = preguntado == 0 ? "ROJO" : "AZUL";
            // escribes lo que quieras; el portero lo entiende y contesta según sea sincero o mentiroso.
            // Si lo que preguntas no tiene que ver con las puertas, te lo dice y puedes preguntar otra cosa (no gasta tu pregunta).
            while (true)
            {
                var escrito = new string[1];
                yield return HUD.Escribir("¿Qué le preguntas al portero " + color + "?",
                    "Escribe lo que quieras. Solo tienes UNA pregunta sobre las puertas: piénsala bien.", escrito);
                if (escrito[0] == null)
                {
                    Cam.Seguir(Prota.transform, Prota.transform.eulerAngles.y);
                    Jugador.Bloqueado = false;
                    ocupado = false;
                    yield break;
                }
                var res = LogicaPorteros.Responder(escrito[0], preguntado, sincero, buena, Random.Range(0, 3));
                Debug.Log("[Aventura] Pregunta al portero " + color.ToLower() + ": «" + escrito[0] + "» → " + res.Interpretacion + " → " + res.Texto);
                pe.Una(res.Gesto);
                yield return Decir(new List<Linea>
                {
                    new Linea("PROTA", "«" + escrito[0] + "»", false),
                    new Linea(GuionAventura.IdPortero(quien, res.Voz), quien, res.Texto, false),
                });
                if (res.Entendida) break;
            }
            yield return Decir(new List<Linea>
            {
                new Linea(GuionAventura.IdPortero(otro, 5), otro, "Ya tienes tu respuesta. Elige puerta… y no hay vuelta atrás.", false),
            });
            yaPregunto = true;
            ApagarPorteros();
            HUD.Objetivo("Abre la puerta que creas buena [E]");
            Cam.Seguir(Prota.transform, 0f);
            Jugador.Bloqueado = false;
            ocupado = false;
        }

        IEnumerator Abrir(int elegida)
        {
            if (ocupado) yield break;
            ocupado = true;
            Jugador.Bloqueado = true;
            HUD.Aviso(null);
            var r = new int[1];
            yield return HUD.Elegir(elegida == 0 ? "¿Abres la puerta de la IZQUIERDA?" : "¿Abres la puerta de la DERECHA?",
                new[] { "Sí, la abro", "*Todavía no" }, r);
            if (r[0] == 1) { Jugador.Bloqueado = false; ocupado = false; yield break; }
            foreach (var it in usables) if (it != null) it.Activo = false;
            var d = Aventura.D;
            if (!yaPregunto)
                yield return Decir(new List<Linea> { new Linea(GuionAventura.IdPortero("PORTERO_ROJO", 6), "PORTERO_ROJO", "¿Sin preguntar nada? Valiente… o muy tonto.", false) });
            rojo.Una("Yes"); azul.Una("Yes");

            // la puerta se abre de verdad (gira sobre su bisagra) y el pirata entra caminando con su propio paso
            var suelo = P(elegida == 0 ? "PuertaIzqSuelo" : "PuertaDerSuelo");
            Cam.Seguir(Prota.transform, 0f);
            var bisagra = GameObject.Find("Bisagra_" + elegida);
            Sonido.Fx("crujido_1", 0.9f, 0.8f);
            StartCoroutine(GirarPuerta(bisagra != null ? bisagra.transform : null));
            yield return CaminarHasta(new Vector3(suelo.x, 0, suelo.z), 4f);      // delante del escalón, centrado
            yield return CaminarHasta(new Vector3(suelo.x, 0, suelo.z + 4.2f), 2.2f, true); // cruza el umbral hacia la oscuridad

            // sin preguntar no hay suerte que valga: siempre sale el león.
            // Si preguntaste, manda la puerta que elegiste (y si descubriste quién miente).
            if (yaPregunto && elegida == buena)
            {
                ControlJugador.Piloto = false; Jugador.Bloqueado = true;
                yield return Decir(GuionAventura.PuertaVerdadera());
                yield return HUD.Fundido(1f, 0.5f);
                d.Paso = PasoAventura.Manotazo;
                d.ControlPrecipicio = 0;
                Aventura.Guardar();
                Aventura.Ir(Aventura.EscManotazo);
                yield break;
            }
            yield return HUD.Fundido(1f, 0.6f);
            ControlJugador.Piloto = false; Jugador.Bloqueado = true;
            yield return PuertaFalsa();
        }

        IEnumerator GirarPuerta(Transform bisagra)
        {
            if (bisagra == null) yield break;
            Sonido.Fx3D("puerta_crujido", bisagra.position, 0.9f, 0.9f, 30f);
            var ini = bisagra.rotation; var fin = ini * Quaternion.Euler(0, -105f, 0);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.9f)
            {
                bisagra.rotation = Quaternion.Slerp(ini, fin, 1f - (1f - t) * (1f - t));
                yield return null;
            }
            bisagra.rotation = fin;
        }

        /// <summary>
        /// Camina hasta un punto con el control normal del jugador (animación de andar, física, escalones):
        /// se simula que pulsas las teclas, así no se arrastra ni atraviesa nada.
        /// </summary>
        IEnumerator CaminarHasta(Vector3 destino, float maxSeg, bool seguir = false)
        {
            Jugador.Bloqueado = false;
            ControlJugador.Piloto = true;
            float t = 0f;
            while (t < maxSeg)
            {
                var dd = destino - Prota.transform.position; dd.y = 0;
                if (dd.magnitude < 0.25f && !seguir) break;
                var cam = Camera.main.transform;
                Vector3 fw = cam.forward, rt = cam.right; fw.y = 0; rt.y = 0; fw.Normalize(); rt.Normalize();
                var dir = dd.normalized;
                float lento = Mathf.Clamp01(dd.magnitude / 0.8f) * 0.6f + 0.4f;
                ControlJugador.PilotoMov = new Vector2(Vector3.Dot(dir, rt), Vector3.Dot(dir, fw)) * lento;
                t += Time.deltaTime;
                yield return null;
            }
            ControlJugador.PilotoMov = Vector2.zero;
            if (!seguir) { ControlJugador.Piloto = false; Jugador.Bloqueado = true; }
        }

        /// <summary>Camina hacia un punto pero se rinde a los pocos segundos (por si algo le corta el paso).</summary>
        IEnumerator IrConLimite(Vector3 destino, float velocidad, float maxSeg)
        {
            var co = StartCoroutine(Prota.IrA(destino, velocidad));
            float t = 0f;
            while (t < maxSeg && (destino - Prota.transform.position).sqrMagnitude > 0.03f) { t += Time.deltaTime; yield return null; }
            StopCoroutine(co);
            Prota.Bucle("Idle");
        }

        /// <summary>Para probar desde el editor: salta directo a la sala del león.</summary>
        public void ProbarLeon()
        {
            StopAllCoroutines();
            DialogoUI.Cancelar();
            HUD.Aviso(null);
            ControlJugador.Piloto = false;
            Jugador.Bloqueado = true;
            StartCoroutine(PuertaFalsa());
        }

        IEnumerator PuertaFalsa()
        {
            enAcertijo = true;   // ya estás en la guarida: que no se vuelva a lanzar el acertijo
            var d = Aventura.D;
            var guarida = GuaridaLeon.Crear();
            Jugador.Teletransportar(P("CuartoProta"), 90f);
            var leon = LeonGigante.Crear(P("CuartoBestia") + Vector3.right * 4f, 270f);
            leon.Mirar = Prota.transform;
            Cam.Plano(P("CuartoCam"), Prota.Cabeza, true, 3f);
            var foco = new GameObject("LuzProta").AddComponent<Light>();
            foco.type = LightType.Point; foco.color = new Color(1f, 0.85f, 0.7f); foco.range = 9f; foco.intensity = 6f;
            foco.transform.position = Prota.Cabeza + new Vector3(0.5f, 1.2f, -2.5f);
            yield return HUD.Fundido(0f, 0.8f);
            yield return Decir(GuionAventura.PuertaFalsa());

            // ── desde aquí ya puedes caminar por la guarida (WASD, Shift corre) mientras el león sale de la oscuridad
            Jugador.Bloqueado = false;
            ControlJugador.Piloto = false;
            HUD.Objetivo("Explora la guarida… [WASD] moverse · [Shift] correr");
            bool camLibre = true;
            IEnumerator SeguirCam() { while (camLibre) { CamaraGuarida(leon); yield return null; } }
            StartCoroutine(SeguirCam());
            for (float t = 0; t < 2.5f; t += Time.deltaTime) yield return null;

            // dos ojos amarillos en la oscuridad… y un gruñido
            Sonido.Fx("leon_grunido", 1f);
            HUD.Toast("¿Qué fue eso…?", new Color(1f, 0.85f, 0.6f), 2f);
            yield return new WaitForSeconds(1.3f);
            var luz = new GameObject("LuzLeon").AddComponent<Light>();
            luz.type = LightType.Point; luz.color = new Color(1f, 0.35f, 0.15f); luz.range = 16f; luz.intensity = 0f;
            luz.transform.position = P("CuartoBestia") + new Vector3(-2f, 5f, -3f);
            StartCoroutine(SubirLuz(luz, 9f, 1.5f));

            // el león sale de la oscuridad caminando hacia donde estés
            leon.Acechando = true;
            for (float t = 0; t < 6f; t += Time.deltaTime)
            {
                var dl = Prota.transform.position - leon.transform.position; dl.y = 0;
                if (dl.magnitude < 7f) break;
                leon.Paso(Prota.transform.position, 2.4f, GuaridaLeon.Min + new Vector2(2.4f, 0.6f), GuaridaLeon.Max - new Vector2(2.4f, 0.6f));
                yield return null;
            }
            leon.Detener();
            leon.Acechando = false;

            // ¡RUGIDO! (puedes seguir moviéndote)
            yield return leon.Encarar(Prota.transform.position, 0.3f);
            StartCoroutine(Temblor(1.8f, 0.18f));
            yield return leon.Rugir(1.9f);
            yield return Decir(GuionAventura.LeonGatito());
            yield return Decir(GuionAventura.LeonJuega());
            camLibre = false;

            // ── el león juega contigo: puedes moverte (y correr), pero no hay salida
            leon.Excitado = true;
            DialogoUI.Cancelar();
            Jugador.Bloqueado = false;
            ControlJugador.Piloto = false;
            HUD.Objetivo("¡Huye del león! [WASD] moverse · [Shift] correr");
            HUD.Toast("¡CORRE!", new Color(1f, 0.45f, 0.3f), 2f);
            var minL = GuaridaLeon.Min + new Vector2(2.4f, 0.6f);
            var maxL = GuaridaLeon.Max - new Vector2(2.4f, 0.6f);
            int golpes = 0;
            float tiempo = 0f;
            const int juegos = 3;
            while (golpes < juegos)
            {
                // acecha y persigue (cada vez más rápido)
                leon.Acechando = true;
                float persecucion = 0f;
                while (true)
                {
                    CamaraGuarida(leon);
                    var pj = Prota.transform.position;
                    var dl = pj - leon.transform.position; dl.y = 0;
                    if (dl.magnitude < 3.1f) break;
                    persecucion += Time.deltaTime; tiempo += Time.deltaTime;
                    float vel = Mathf.Min(2.6f + golpes * 0.9f + persecucion * 0.45f, 7.5f);
                    leon.Acechando = vel < 4.5f;
                    leon.Paso(pj, vel, minL, maxL);
                    yield return null;
                }
                leon.Detener();
                leon.Acechando = false;
                yield return leon.Encarar(Prota.transform.position, 0.2f);
                // ¡ZARPAZO! te lanza por los aires
                bool golpeado = false;
                var co = StartCoroutine(leon.Zarpazo(() =>
                {
                    golpeado = true;
                    var dir = Prota.transform.position - leon.transform.position; dir.y = 0;
                    dir = (dir.normalized + (-leon.transform.right) * 0.8f).normalized;
                    StartCoroutine(Volar(dir * 12f + Vector3.up * 10f));
                }));
                while (!golpeado) { CamaraGuarida(leon); yield return null; }
                golpes++;
                d.Vidas = Mathf.Max(1, d.Vidas - 1);
                // mientras vuelas y te levantas, él juega
                for (float t = 0; t < 0.6f; t += Time.deltaTime) { CamaraGuarida(leon); yield return null; }
                if (golpes < juegos)
                {
                    var j = StartCoroutine(leon.Juguetear(1.4f));
                    for (float t = 0; t < 1.4f; t += Time.deltaTime) { CamaraGuarida(leon); yield return null; }
                }
                while (volando) { CamaraGuarida(leon); yield return null; }
            }

            // ── se cansa de jugar: se agazapa, menea las ancas… y salta
            Jugador.Bloqueado = true;
            HUD.Objetivo("");
            yield return leon.Encarar(Prota.transform.position, 0.25f);
            Prota.Desbloquear();
            yield return Prota.Girar(leon.CabezaPos);
            Prota.Una("No");
            PlanoMuerte(leon, true);
            yield return leon.Menear(1.3f);
            PlanoMuerte(leon, false);
            // el salto, a cámara lenta justo al final (¡ÑAC!)
            StartCoroutine(CamaraLentaMordisco());
            yield return leon.SaltarYMorder(Prota.Cabeza, 2.4f);
            Time.timeScale = 1f;
            yield return ExplotarProta();
            yield return new WaitForSeconds(0.6f);
            leon.Mirar = null;
            leon.Excitado = false;
            Sonido.Fx("leon_ronroneo", 0.9f);
            yield return leon.Relamerse();
            yield return new WaitForSeconds(0.4f);

            d.FallosAcertijo++;
            d.Muertes++;
            Aventura.Guardar();
            yield return HUD.Muerte(yaPregunto
                ? "Esa puerta no llevaba al cuarto del capitán. Uno de los porteros mintió… y no descubriste quién."
                : "Abriste sin preguntar. Sin una pregunta, la puerta SIEMPRE lleva al león: pregunta y descubre quién miente.", () =>
            {
                Aventura.D.Vidas = Aventura.MaxVidas;
                Aventura.Guardar();
                Aventura.Ir(Aventura.EscAbismo);
            }, "TE DEVORÓ EL LEÓN");
        }

        /// <summary>
        /// Plano de la muerte: de lado, perpendicular a la línea pirata–león (por el lado abierto de la cueva),
        /// para que se vean los dos enteros y el cuerpo del león no tape nada.
        /// </summary>
        void PlanoMuerte(LeonGigante leon, bool corte)
        {
            // por encima del hombro del pirata: él en primer plano y el león saltando hacia la cámara
            var a = Prota.transform.position; var b = leon.transform.position;
            var eje = b - a; eje.y = 0;
            if (eje.sqrMagnitude < 0.01f) eje = Vector3.right;
            var dir = eje.normalized;
            var lado = Vector3.Cross(Vector3.up, dir);
            if (lado.z > 0f) lado = -lado;                       // hacia el lado abierto de la cueva
            var pos = a - dir * 7f + lado * 4f + Vector3.up * 3.4f;
            pos.x = Mathf.Clamp(pos.x, 281.2f, 318.8f);
            pos.z = Mathf.Clamp(pos.z, -14f, 7.2f);
            Cam.Plano(pos, Vector3.Lerp(Prota.Cabeza, leon.CabezaPos, 0.5f) + Vector3.down * 0.4f, corte, 3f);
        }

        IEnumerator CamaraLentaMordisco()
        {
            // Menear ya terminó: el león se agazapa 0.3 s y salta 0.5 s; la última parte del salto va lenta
            yield return new WaitForSeconds(0.45f);
            Time.timeScale = 0.35f;
            for (float t = 0; t < 0.9f && Time.timeScale < 1f; t += Time.unscaledDeltaTime) yield return null;
            Time.timeScale = 1f;
        }

        /// <summary>Plano general de la guarida desde el lado abierto, siguiendo al pirata y al león.</summary>
        void CamaraGuarida(LeonGigante leon)
        {
            var a = Prota.transform.position; var b = leon.transform.position;
            var medio = Vector3.Lerp(a, b, 0.4f);
            float dist = Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z));
            Cam.Plano(new Vector3(Mathf.Clamp(medio.x, 286f, 314f), 14f + dist * 0.2f, medio.z - 11f - dist * 0.2f), new Vector3(medio.x, 5.6f, medio.z), false, 3.2f);
        }

        bool volando;

        /// <summary>El zarpazo te hace volar dando vueltas; caes de golpe y te levantas aturdido.</summary>
        IEnumerator Volar(Vector3 impulso)
        {
            volando = true;
            Sonido.Fx("leon_golpe", 1f);
            Sonido.Fx("muerte_jugador", 0.35f, 1.3f);
            StartCoroutine(Temblor(0.35f, 0.25f));
            Jugador.Bloqueado = true;
            Jugador.Empujar(impulso);
            var modelo = Prota.Anim != null ? Prota.Anim.transform : null;
            var rotIni = modelo != null ? modelo.localRotation : Quaternion.identity;
            float giro = 0f;
            yield return null;
            yield return null;
            float t = 0f;
            while (t < 2.5f)
            {
                t += Time.deltaTime;
                giro += Time.deltaTime * 900f;
                if (modelo != null) modelo.localRotation = rotIni * Quaternion.Euler(giro, 0, giro * 0.3f);
                if (t > 0.15f && Jugador.EnSuelo) break;
                yield return null;
            }
            if (modelo != null) modelo.localRotation = rotIni;
            // ¡PLAF!
            Sonido.Fx("cuerpo_cae", 1f);
            StartCoroutine(Temblor(0.25f, 0.15f));
            Prota.Desbloquear();
            Prota.Una("HitReact");
            HUD.Toast(new[] { "¡Ay!", "¡Uf…!", "¡Me va a comer!" }[Random.Range(0, 3)], new Color(1f, 0.6f, 0.5f), 1.2f);
            yield return new WaitForSeconds(0.7f);
            Jugador.Bloqueado = false;
            volando = false;
        }

        IEnumerator SubirLuz(Light l, float hasta, float dur)
        {
            for (float t = 0; t < dur; t += Time.deltaTime) { l.intensity = Mathf.Lerp(0f, hasta, t / dur); yield return null; }
            l.intensity = hasta;
        }

        /// <summary>El mordisco del león hace estallar al protagonista en pedazos (y doblones).</summary>
        IEnumerator ExplotarProta()
        {
            var centro = Prota.transform.position + Vector3.up * 0.9f;
            float suelo = Prota.transform.position.y;
            Sonido.Fx("explosion_grande", 1f);
            Sonido.Fx("muerte_jugador", 0.8f);
            SlimeExplosivo.Estallido(centro, 2.6f);
            StartCoroutine(Temblor(0.9f, 0.45f));
            foreach (var r in Prota.GetComponentsInChildren<Renderer>()) r.enabled = false;

            var destello = new GameObject("Destello").AddComponent<Light>();
            destello.type = LightType.Point; destello.color = new Color(1f, 0.7f, 0.3f); destello.range = 22f;
            destello.transform.position = centro;

            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material M(Color c, float e) { var m = new Material(sh); m.SetColor("_BaseColor", c); m.color = c; if (e > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * e); } return m; }
            var colores = new[] { M(Reparto.Prota.Color, 0.3f), M(new Color(0.92f, 0.92f, 0.95f), 0f), M(new Color(0.15f, 0.12f, 0.1f), 0f), M(new Color(1f, 0.75f, 0.15f), 0.8f), M(new Color(1f, 0.45f, 0.1f), 2.5f) };
            var piezas = new List<Transform>();
            var vel = new List<Vector3>();
            var giro = new List<Vector3>();
            for (int k = 0; k < 46; k++)
            {
                int tipo = k % colores.Length;
                var go = GameObject.CreatePrimitive(tipo == 3 ? PrimitiveType.Cylinder : k % 3 == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>());
                go.GetComponent<Renderer>().sharedMaterial = colores[tipo];
                go.transform.position = centro + Random.insideUnitSphere * 0.4f;
                go.transform.localScale = tipo == 3 ? new Vector3(0.22f, 0.02f, 0.22f) : Vector3.one * Random.Range(0.1f, 0.3f);
                go.transform.rotation = Random.rotation;
                piezas.Add(go.transform);
                var v = Random.insideUnitSphere; v.y = Mathf.Abs(v.y) + 0.4f;
                vel.Add(v.normalized * Random.Range(5f, 12f));
                giro.Add(Random.insideUnitSphere * 720f);
            }
            for (float t = 0; t < 2.2f; t += Time.deltaTime)
            {
                destello.intensity = Mathf.Lerp(40f, 0f, t / 0.5f);
                for (int k = 0; k < piezas.Count; k++)
                {
                    vel[k] += Vector3.down * 18f * Time.deltaTime;
                    var p = piezas[k].position + vel[k] * Time.deltaTime;
                    if (p.y < suelo + 0.05f) { p.y = suelo + 0.05f; vel[k] = new Vector3(vel[k].x * 0.55f, -vel[k].y * 0.35f, vel[k].z * 0.55f); giro[k] *= 0.6f; }
                    piezas[k].position = p;
                    piezas[k].Rotate(giro[k] * Time.deltaTime);
                }
                yield return null;
            }
            Destroy(destello.gameObject);
        }
    }
}
