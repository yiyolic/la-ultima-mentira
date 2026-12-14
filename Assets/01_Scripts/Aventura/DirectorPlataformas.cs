using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LUM
{
    /// <summary>
    /// Escena 4 · El precipicio bajo el barco: plataformas de lado, bichos del vacío, doblones y la puerta que baja al Abismo.
    /// </summary>
    public class DirectorPlataformas : DirectorSaltos
    {
        Vector3 control;
        bool terminado, muriendo;


        IEnumerator Start()
        {
            HUD.Negro(1f);
            HUD.MostrarCredibilidad = true;
            if (RecursosAventura.I != null) Musica(RecursosAventura.I.MusicaPrecipicio);
            CrearProta("Inicio", true, ControlJugador.Modo.Lateral);
            control = Prota.transform.position;
            Cam.Lateral(Prota.transform);
            Cam.transform.position = Prota.transform.position + new Vector3(3f, 1.7f, -15f);

            // bichos en sus marcas: Marca_Bicho_<id>_<n> (y «_V» si vuela)
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("Marca_Bicho_")) continue;
                var partes = t.name.Split('_');
                string id = partes.Length > 2 ? partes[2] : "babosa";
                var pe = Reparto.Crear(id, t.position, 90f);
                var e = pe.gameObject.AddComponent<EnemigoPatrulla>();
                e.Volador = id == "volador";
                e.Rango = t.localScale.x > 1.01f ? t.localScale.x : 2.2f;
                var f = Reparto.Buscar(id);
                e.Alto = f != null ? f.Altura : 1f;
                e.Velocidad = id == "ojete" ? 2.2f : 1.4f;
            }

            // el precipicio ahora es más largo, con bichos nuevos, y una barra de avance arriba
            Ampliar();
            BichosNuevos();
            Decorar();
            CrearBarraAvance();

            yield return HUD.Fundido(0f, 1f);
            Jugador.Bloqueado = true;
            yield return Decir(GuionAventura.PrecipicioInicio());
            HUD.Objetivo("Cruza el precipicio y encuentra la salida");
            HUD.Toast("A / D: moverse · ESPACIO: saltar · J, F o clic: disparar · W: apuntar arriba\n<size=24>Pisa a los bichos o dispárales. Ojo: el erizo tiene pinchos, el ojo del poste dispara un rayo (sáltalo) y el de los cuernos embiste</size>", null, 8f);
            Jugador.Bloqueado = false;
        }

        void Update()
        {
            ActualizarBarra();
            if (Jugador == null || terminado || muriendo) return;
            var p = Prota.transform.position;
            // puntos de control
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith("Marca_Control") && Mathf.Abs(p.x - t.position.x) < 1.2f && t.position.x > control.x - 0.1f && Mathf.Abs(p.y - t.position.y) < 3f)
                {
                    if (Vector3.Distance(control, t.position) > 0.5f) HUD.Toast("Punto de control", new Color(0.6f, 1f, 0.7f), 1.5f);
                    control = t.position;
                }
            if (p.y < P("Inicio").y - 14f) Herido(p, true);
            Persecucion(p);
            var meta = GameObject.Find("Marca_Meta");
            if (meta != null && Vector3.Distance(p, meta.transform.position) < 1.6f) StartCoroutine(Final());
        }


        // ───────── el precipicio se alarga (x 112 → 202) ─────────

        static readonly (float x0, float x1, float y)[] Tramos =
        {
            (115.5f, 121f, 6f), (124f, 135f, 6f), (146f, 151f, 7.5f), (154f, 165f, 7f),
            (168f, 171f, 9f), (174f, 177f, 10.5f), (180.5f, 183.5f, 9f), (187f, 202f, 8f),
        };
        float inicioX, metaX;
        readonly List<float> controlesX = new List<float>();

        GameObject Buscar(string empieza, System.Func<Transform, bool> filtro = null)
        {
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith(empieza) && (filtro == null || filtro(t))) return t.gameObject;
            return null;
        }

        void Ampliar()
        {
            var plataforma = Buscar("P12");
            var roca = Buscar("Rock_Large_", t => t.position.x > 95f && t.position.x < 113f && t.position.y < 5f);
            var doblon = Buscar("Doblon");
            var movil = Buscar("PlataformaMovil1");
            var soporte = Buscar("MetalSupport");
            var corazon = Buscar("Corazon");
            var arbol = Buscar("Tree_Light_1");
            var raiz = new GameObject("Ampliacion").transform;

            foreach (var (x0, x1, y) in Tramos)
            {
                float w = x1 - x0, cx = (x0 + x1) * 0.5f;
                GameObject pl;
                if (plataforma != null) pl = Instantiate(plataforma, raiz);
                else { pl = GameObject.CreatePrimitive(PrimitiveType.Cube); pl.transform.SetParent(raiz, true); }
                pl.name = "PExtra";
                pl.transform.position = new Vector3(cx, y - 0.35f, 0);
                pl.transform.localScale = new Vector3(w, 0.7f, 2.2f);
                // rocas colgando debajo, como el resto del camino
                if (roca != null)
                {
                    int piezas = Mathf.Max(1, Mathf.RoundToInt(w / 3.5f));
                    for (int k = 0; k < piezas; k++)
                    {
                        float x = x0 + (k + 0.5f) * w / piezas;
                        var r = Instantiate(roca, raiz);
                        r.transform.position = new Vector3(x, y - 3f, roca.transform.position.z);
                        r.transform.rotation = roca.transform.rotation * Quaternion.Euler(0, x * 31f, 0);
                        var rs = r.GetComponentsInChildren<Renderer>();
                        if (rs.Length > 0)
                        {
                            var b = rs[0].bounds; foreach (var rr in rs) b.Encapsulate(rr.bounds);
                            r.transform.position += Vector3.up * ((y - 0.6f) - b.max.y);
                        }
                    }
                }
                // doblones encima
                if (doblon != null)
                    for (float x = x0 + 1f; x < x1 - 0.5f; x += 2.5f)
                    {
                        var m = Instantiate(doblon, raiz);
                        m.transform.position = new Vector3(x, y + 1.2f, 0);
                    }
            }
            // plataforma móvil sobre el hueco grande
            if (movil != null)
            {
                var m2 = Instantiate(movil, raiz);
                m2.transform.position = new Vector3(137.5f, 6.65f, 0);
            }
            else
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c.transform.position = new Vector3(140f, 6.65f, 0); c.transform.localScale = new Vector3(8f, 0.7f, 2.2f);
            }
            // un corazón de premio y árboles de luz
            if (corazon != null) Instantiate(corazon, raiz).transform.position = new Vector3(176f, 11.1f, 0);
            if (arbol != null)
                foreach (var x in new[] { 128f, 160f, 195f })
                {
                    var a = Instantiate(arbol, raiz);
                    float y = x < 150 ? 6f : x < 170 ? 7f : 8f;
                    a.transform.position = new Vector3(x, y, 1.2f);
                }
            // luz por el camino nuevo
            for (float x = 118f; x <= 202f; x += 14f)
            {
                var l = new GameObject("LuzCamino").AddComponent<Light>();
                l.transform.SetParent(raiz, false);
                l.transform.position = new Vector3(x, 13f, -4f);
                l.type = LightType.Point; l.color = new Color(0.65f, 0.6f, 1f); l.range = 18f; l.intensity = 3f;
            }
            // dos puntos de control más
            foreach (var c in new[] { new Vector3(125f, 6.1f, 0), new Vector3(155.5f, 7.1f, 0), new Vector3(188f, 8.1f, 0) })
            {
                var m = new GameObject("Marca_Control_Extra").transform;
                m.SetParent(raiz, false);
                m.position = c;
                if (soporte != null) Instantiate(soporte, raiz).transform.position = new Vector3(c.x, c.y - 0.1f, 1.4f);
                var l = new GameObject("LuzControl").AddComponent<Light>();
                l.transform.SetParent(raiz, false);
                l.transform.position = c + new Vector3(0, 2.7f, 1.4f);
                l.type = LightType.Point; l.color = new Color(0.5f, 1f, 0.6f); l.range = 6f; l.intensity = 2.5f;
            }
            // la puerta del final se va al nuevo final
            var meta = GameObject.Find("Marca_Meta");
            var nuevaMeta = new Vector3(199f, 8.2f, 0);
            if (meta != null)
            {
                var desplazar = nuevaMeta - meta.transform.position;
                var viejo = meta.transform.position;
                var mover = new List<Transform>();
                foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                {
                    bool puerta = t.name.StartsWith("House_Door") && Vector3.Distance(t.position, viejo) < 4f && (t.parent == null || !t.parent.name.StartsWith("House_Door"));
                    bool luzPuerta = t.GetComponent<Light>() != null && Vector3.Distance(t.position, viejo + new Vector3(0, 2.3f, -1.5f)) < 1.5f;
                    if (puerta || luzPuerta) mover.Add(t);
                }
                foreach (var t in mover) t.position += desplazar;
                meta.transform.position = nuevaMeta;
            }
            inicioX = P("Inicio").x;
            metaX = nuevaMeta.x;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith("Marca_Control")) controlesX.Add(t.position.x);
            controlesX.Sort();
        }

        void BichosNuevos()
        {
            var verde = new Color(0.55f, 1f, 0.45f);
            var rojo = new Color(1f, 0.35f, 0.3f);
            var naranja = new Color(1f, 0.6f, 0.25f);
            var morado = new Color(0.75f, 0.45f, 1f);
            var gris = new Color(0.75f, 0.8f, 0.9f);
            // en el tramo de siempre
            EnemigoBase.Crear<Escupidor>("ojete", new Vector3(47.3f, 3f, 0), verde, 1.05f);
            var b1 = EnemigoBase.Crear<Bombardero>("volador", new Vector3(39f, 6.8f, 0), naranja, 1.2f); b1.Desde = 34f; b1.Hasta = 44f;
            EnemigoBase.Crear<ErizoSaltarin>("babosa", new Vector3(100f, 5f, 0), morado, 1.15f).Rango = 3f;
            var c1 = EnemigoBase.Crear<CentinelaLaser>("ojete", new Vector3(111.3f, 5.4f, 0), gris, 0.85f); c1.Direccion = -1f; c1.Largo = 9f;
            // en el tramo nuevo
            EnemigoBase.Crear<Escupidor>("ojete", new Vector3(120f, 6f, 0), verde, 1.05f);
            EnemigoBase.Crear<Embestidor>("babosa", new Vector3(130f, 6f, 0), rojo, 1.5f).Rango = 4f;
            EnemigoBase.Crear<ErizoSaltarin>("babosa", new Vector3(148.5f, 7.5f, 0), morado, 1.15f).Rango = 2f;
            var c2 = EnemigoBase.Crear<CentinelaLaser>("ojete", new Vector3(164.4f, 7.4f, 0), gris, 0.85f); c2.Direccion = -1f; c2.Largo = 10f;
            var b2 = EnemigoBase.Crear<Bombardero>("volador", new Vector3(158f, 12.3f, 0), naranja, 1.2f); b2.Desde = 153f; b2.Hasta = 166f;
            EnemigoBase.Crear<Escupidor>("ojete", new Vector3(176.3f, 10.5f, 0), verde, 1.05f);
            EnemigoBase.Crear<Embestidor>("babosa", new Vector3(193f, 8f, 0), rojo, 1.5f).Rango = 5f;
            var b3 = EnemigoBase.Crear<Bombardero>("volador", new Vector3(192f, 13f, 0), naranja, 1.2f); b3.Desde = 187f; b3.Hasta = 199f;
            // y unos cuantos de los de siempre en lo nuevo
            foreach (var (id, x, y, rango) in new[] { ("babosa", 133f, 6f, 1.5f), ("ojete", 157f, 7f, 2f), ("volador", 172.5f, 11f, 1.2f), ("ojete", 182f, 9f, 1.2f) })
            {
                var pe = Reparto.Crear(id, new Vector3(x, y, 0), 90f);
                var e = pe.gameObject.AddComponent<EnemigoPatrulla>();
                e.Volador = id == "volador";
                e.Rango = rango;
                var f = Reparto.Buscar(id);
                e.Alto = f != null ? f.Altura : 1f;
                e.Velocidad = id == "ojete" ? 2.2f : 1.4f;
            }
        }

        // ───────── barra de avance (arriba) ─────────

        RectTransform barraRelleno, barraMarca, barraGusano;
        Text barraTexto;

        void CrearBarraAvance()
        {
            var lienzo = UIKit.Lienzo("UI_Avance", 6);
            var raiz = (RectTransform)lienzo.transform;
            var fondo = UIKit.Caja(raiz, new Color(0.05f, 0.03f, 0.08f, 0.85f), "Avance");
            fondo.raycastTarget = false;
            UIKit.Anclar(fondo.rectTransform, 0.3f, 0.835f, 0.78f, 0.865f);
            var marco = UIKit.Caja(fondo.transform, new Color(0.2f, 0.15f, 0.3f, 1f), "Pista");
            marco.raycastTarget = false;
            UIKit.Anclar(marco.rectTransform, 0, 0, 1, 1, 4);
            var rel = UIKit.Caja(marco.transform, UIKit.Oro, "Relleno");
            rel.raycastTarget = false;
            barraRelleno = rel.rectTransform;
            barraRelleno.anchorMin = new Vector2(0, 0); barraRelleno.anchorMax = new Vector2(0, 1);
            barraRelleno.offsetMin = barraRelleno.offsetMax = Vector2.zero;
            // puntos de control (marcas verdes)
            float largo = Mathf.Max(1f, metaX - inicioX);
            foreach (var cx in controlesX)
            {
                float k = Mathf.Clamp01((cx - inicioX) / largo);
                var m = UIKit.Caja(marco.transform, new Color(0.45f, 1f, 0.55f), "Control");
                m.raycastTarget = false;
                m.rectTransform.anchorMin = new Vector2(k, -0.4f); m.rectTransform.anchorMax = new Vector2(k, 1.4f);
                m.rectTransform.sizeDelta = new Vector2(5, 0);
            }
            // la puerta al final
            var fin = UIKit.Texto(fondo.transform, "SALIDA", 18, TextAnchor.MiddleLeft, UIKit.OroTexto, FontStyle.Bold);
            fin.rectTransform.anchorMin = new Vector2(1, 0); fin.rectTransform.anchorMax = new Vector2(1, 1);
            fin.rectTransform.offsetMin = new Vector2(8, 0); fin.rectTransform.offsetMax = new Vector2(90, 0);
            // el pirata (su retrato) avanza por la barra
            var marca = UIKit.Caja(marco.transform, Reparto.Prota.Color, "Pirata");
            marca.raycastTarget = false;
            barraMarca = marca.rectTransform;
            barraMarca.anchorMin = barraMarca.anchorMax = new Vector2(0, 0.5f);
            barraMarca.sizeDelta = new Vector2(34, 34);
            var ret = Reparto.Retrato(Reparto.Prota.Id);
            if (ret != null)
            {
                var im = UIKit.Caja(marca.transform, Color.white, "Retrato");
                im.sprite = ret; im.type = Image.Type.Simple; im.preserveAspect = true; im.raycastTarget = false;
                UIKit.Anclar(im.rectTransform, 0, 0, 1, 1, 2);
            }
            var g = UIKit.Caja(marco.transform, new Color(1f, 0.25f, 0.3f), "Gusano");
            g.raycastTarget = false;
            barraGusano = g.rectTransform;
            barraGusano.anchorMin = barraGusano.anchorMax = new Vector2(0, 0.5f);
            barraGusano.sizeDelta = new Vector2(22, 22);
            g.gameObject.SetActive(false);
            barraTexto = UIKit.Texto(fondo.transform, "", 18, TextAnchor.MiddleRight, UIKit.Papel, FontStyle.Bold);
            barraTexto.rectTransform.anchorMin = new Vector2(0, 0); barraTexto.rectTransform.anchorMax = new Vector2(0, 1);
            barraTexto.rectTransform.offsetMin = new Vector2(-70, 0); barraTexto.rectTransform.offsetMax = new Vector2(-8, 0);
        }

        float avanceMax;
        void ActualizarBarra()
        {
            if (barraRelleno == null || Prota == null) return;
            float k = Mathf.Clamp01((Prota.transform.position.x - inicioX) / Mathf.Max(1f, metaX - inicioX));
            avanceMax = Mathf.Max(avanceMax * 0.999f, k);
            barraRelleno.anchorMax = new Vector2(k, 1);
            barraMarca.anchorMin = barraMarca.anchorMax = new Vector2(k, 0.5f);
            barraTexto.text = Mathf.RoundToInt(k * 100f) + "%";
            bool hayGusano = gusano != null && gusano.Activo;
            barraGusano.gameObject.SetActive(hayGusano);
            if (hayGusano)
            {
                float kg = Mathf.Clamp01((gusano.X - inicioX) / Mathf.Max(1f, metaX - inicioX));
                barraGusano.anchorMin = barraGusano.anchorMax = new Vector2(kg, 0.5f);
                barraGusano.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 10f) * 0.15f);
            }
            barraRelleno.parent.parent.gameObject.SetActive(!DialogoUI.Activo);
        }

        // ───────── la persecución del Gusano del Vacío (a mitad del camino) ─────────

        const float PersecucionDesde = 97f, PersecucionHasta = 146f;
        GusanoVacio gusano;
        bool persecucionHecha, saliendo;

        void Persecucion(Vector3 p)
        {
            if (persecucionHecha || saliendo) return;
            if (gusano == null && p.x > PersecucionDesde && p.x < PersecucionHasta - 5f) StartCoroutine(EmpiezaPersecucion(p));
            else if (gusano != null && gusano.Activo && p.x >= PersecucionHasta)
            {
                persecucionHecha = true;
                HUD.Toast("¡ESCAPASTE DEL GUSANO!", new Color(0.6f, 1f, 0.7f), 2.5f);
                HUD.Objetivo("Cruza el precipicio y encuentra la salida");
                Aventura.D.Doblones += 25;
                Puntos(p, "+25");
                StartCoroutine(gusano.Hundirse());
            }
        }

        IEnumerator EmpiezaPersecucion(Vector3 p)
        {
            saliendo = true;
            gusano = GusanoVacio.Crear(new Vector3(p.x - 20f, p.y - 16f, 0));
            gusano.Activo = false;
            gusano.AlAtrapar = () => StartCoroutine(Atrapado());
            StartCoroutine(Temblor(1.6f, 0.25f));
            HUD.Toast("¡ALGO SALE DEL VACÍO! ¡CORRE!", new Color(1f, 0.45f, 0.4f), 3f);
            yield return gusano.Emerger(new Vector3(p.x - 15f, p.y + 2f, 0), 1.6f);
            HUD.Objetivo("¡Huye del Gusano del Vacío! [Shift] corre más");
            gusano.Activo = true;
            saliendo = false;
        }

        void RecolocarGusano()
        {
            if (gusano == null || !gusano.Activo || persecucionHecha) return;
            var p = Prota.transform.position;
            if (p.x < PersecucionDesde) { Destroy(gusano.gameObject); gusano = null; return; }   // volvió a antes: empieza de nuevo al pasar
            gusano.Recolocar(new Vector3(p.x - 15f, p.y + 2f, 0));
        }

        /// <summary>El gusano te alcanzó: te atrapa y te lanza al vacío. Muerte en el acto.</summary>
        IEnumerator Atrapado()
        {
            if (muriendo || terminado) yield break;
            muriendo = true;
            Jugador.Bloqueado = true;
            HUD.Objetivo("");
            Sonido.Fx("muerte_jugador", 0.9f);
            yield return gusano.Atrapar(Prota.transform);
            yield return HUD.Muerte("El Gusano del Vacío te alcanzó y te lanzó al abismo. ¡Corre sin parar (Shift) y no te entretengas con los bichos!", () =>
            {
                Aventura.D.Vidas = Aventura.MaxVidas;
                Aventura.D.Credibilidad = Aventura.MaxCredibilidad;
                Aventura.D.Muertes++;
                Aventura.Guardar();
                Aventura.Ir(Aventura.EscPrecipicio);
            }, "TE LANZÓ AL VACÍO");
        }

        // ───────── decorado: bordes que brillan, cristales, faroles, meteoros y niebla ─────────

        void Decorar()
        {
            var raiz = new GameObject("Decorado").transform;
            var colores = new[] { new Color(0.35f, 0.9f, 1f), new Color(0.85f, 0.45f, 1f), new Color(0.45f, 1f, 0.7f) };
            var rnd = new System.Random(42);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Material Brilla(Color c, float k)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                m.SetColor("_BaseColor", c); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * k);
                return m;
            }
            int n = 0;
            foreach (var bc in FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
            {
                var t = bc.transform;
                if (!(t.name.StartsWith("P") && (t.name.Length <= 3 || t.name == "PExtra"))) continue;
                var b = bc.bounds;
                if (b.size.y > 1.5f || b.size.x < 1.5f) continue;
                var col = colores[n++ % colores.Length];
                var mb = Brilla(col, 2.5f);
                // borde de neón en el canto delantero (marca bien dónde acaba la plataforma)
                var borde = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(borde.GetComponent<Collider>());
                borde.transform.SetParent(raiz, false);
                borde.transform.position = new Vector3(b.center.x, b.max.y + 0.04f, b.min.z - 0.02f);
                borde.transform.localScale = new Vector3(b.size.x, 0.07f, 0.06f);
                borde.GetComponent<Renderer>().sharedMaterial = mb;
                borde.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Vestir(raiz, b, col, rnd, n);
            }
            // faroles flotantes sobre los huecos (marcan el camino de los saltos)
            for (float x = 9f; x < 200f; x += R(9f, 14f))
            {
                var f = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(f.GetComponent<Collider>());
                f.name = "Farol";
                f.transform.SetParent(raiz, false);
                f.transform.position = new Vector3(x, 8f + (x > 110f ? 5f : x / 25f), 2.5f);
                f.transform.localScale = Vector3.one * 0.35f;
                var c = colores[Mathf.Abs((int)x) % colores.Length];
                f.GetComponent<Renderer>().sharedMaterial = Brilla(c, 3f);
                var l = f.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = 5f; l.intensity = 1.5f;
                f.AddComponent<Flotar2D>().Fase = x;
            }
            // meteoros que cruzan el fondo de vez en cuando
            raiz.gameObject.AddComponent<Meteoros>();
            // un poco de niebla violeta para dar profundidad
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.06f, 0.03f, 0.1f);
            RenderSettings.fogDensity = 0.005f;
            // más luz general: ambiente violeta-azulado y una "luna" suave de frente para ver bien las caras de las plataformas
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.22f, 0.2f, 0.32f);
            var luna = new GameObject("LuzLuna").AddComponent<Light>();
            luna.transform.SetParent(raiz, false);
            luna.type = LightType.Directional;
            luna.transform.rotation = Quaternion.Euler(35f, 20f, 0f);
            luna.color = new Color(0.75f, 0.72f, 1f);
            luna.intensity = 0.55f;
            luna.shadows = LightShadows.Soft;
            // restos del barco flotando en el vacío (cajas, barriles, tablones, un mástil roto con la vela rasgada…)
            Restos(raiz, rnd);
        }

        // ───────── piezas del decorado ─────────

        static Material MatLit(Color c, float suave = 0.25f, float brillo = 0f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.color = c; m.SetFloat("_Smoothness", suave);
            if (brillo > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * brillo); }
            return m;
        }

        static Transform Pieza(PrimitiveType t, Transform padre, Vector3 pos, Vector3 esc, Material m, Vector3? rot = null, bool sombra = true)
        {
            var go = GameObject.CreatePrimitive(t);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot ?? Vector3.zero);
            go.transform.localScale = esc;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = sombra ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        Material[] losas, maderas, metal, cristalM;
        Material cuerda, vela, faroLuz;

        /// <summary>
        /// "Viste" una plataforma: losas de piedra encima, un friso de metal con remaches en el canto,
        /// cristales tallados (diamantes, sin el blanco quemado de antes), raíces y estalactitas colgando debajo,
        /// una luz de color que ilumina las rocas desde abajo y, en algunas, un farol de pirata en un poste.
        /// </summary>
        void Vestir(Transform raiz, Bounds b, Color col, System.Random rnd, int n)
        {
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            if (losas == null)
            {
                losas = new[] { MatLit(new Color(0.34f, 0.32f, 0.44f), 0.35f), MatLit(new Color(0.29f, 0.27f, 0.38f), 0.3f), MatLit(new Color(0.38f, 0.35f, 0.5f), 0.4f) };
                maderas = new[] { MatLit(new Color(0.42f, 0.27f, 0.15f), 0.15f), MatLit(new Color(0.33f, 0.2f, 0.11f), 0.1f) };
                metal = new[] { MatLit(new Color(0.25f, 0.25f, 0.3f), 0.7f), MatLit(new Color(0.7f, 0.55f, 0.25f), 0.8f) };
                cristalM = new[] { MatLit(new Color(0.2f, 0.75f, 1f), 0.9f, 0.7f), MatLit(new Color(0.75f, 0.3f, 1f), 0.9f, 0.7f), MatLit(new Color(0.3f, 1f, 0.6f), 0.9f, 0.7f) };
                cuerda = MatLit(new Color(0.5f, 0.4f, 0.25f), 0.05f);
                vela = MatLit(new Color(0.42f, 0.36f, 0.3f), 0.02f);
                faroLuz = MatLit(new Color(1f, 0.7f, 0.35f), 0.5f, 3f);
            }
            var pl = new GameObject("Vestido").transform;
            pl.SetParent(raiz, false);
            float top = b.max.y;

            // losas encima (pasillo de piedra con juntas)
            for (float x = b.min.x + 0.05f; x < b.max.x - 0.1f;)
            {
                float w = Mathf.Min(R(0.8f, 1.4f), b.max.x - 0.05f - x);
                if (w < 0.25f) break;
                Pieza(PrimitiveType.Cube, pl, new Vector3(x + w * 0.5f, top + 0.025f, b.center.z), new Vector3(w - 0.06f, 0.05f, b.size.z - 0.12f), losas[rnd.Next(losas.Length)]);
                x += w;
            }
            // friso de metal en el canto delantero, con remaches dorados
            Pieza(PrimitiveType.Cube, pl, new Vector3(b.center.x, top - 0.22f, b.min.z - 0.04f), new Vector3(b.size.x, 0.26f, 0.05f), metal[0]);
            for (float x = b.min.x + 0.4f; x < b.max.x - 0.2f; x += 0.9f)
                Pieza(PrimitiveType.Sphere, pl, new Vector3(x, top - 0.22f, b.min.z - 0.08f), Vector3.one * 0.07f, metal[1], null, false);

            // cristales tallados al fondo (diamantes en grupo, color fuerte pero sin quemarse)
            int cr = Mathf.Max(1, Mathf.RoundToInt(b.size.x / 6f));
            for (int i = 0; i < cr; i++)
            {
                var g = new GameObject("Cristales").transform;
                g.SetParent(pl, false);
                g.position = new Vector3(R(b.min.x + 0.6f, b.max.x - 0.6f), top, b.max.z - 0.3f);
                var mc = cristalM[(n + i) % cristalM.Length];
                for (int k = 0; k < 4; k++)
                {
                    float h = R(0.35f, 0.85f);
                    var c = Pieza(PrimitiveType.Cube, g, new Vector3(R(-0.35f, 0.35f), h * 0.45f, R(-0.15f, 0.15f)), new Vector3(0.16f, h, 0.16f), mc, new Vector3(R(-20, 20), 45f, R(-20, 20)));
                    Pieza(PrimitiveType.Cube, c, new Vector3(0, 0.5f, 0), new Vector3(0.7f, 0.15f, 0.7f), mc, new Vector3(45, 0, 45), false);
                }
                var l = new GameObject("LuzCristal").AddComponent<Light>();
                l.transform.SetParent(g, false); l.transform.localPosition = new Vector3(0, 0.7f, -0.7f);
                l.type = LightType.Point; l.color = col; l.range = 3.5f; l.intensity = 1.2f;
            }

            // debajo: luz de color que sube por las rocas, raíces colgando y estalactitas de cristal
            var lb = new GameObject("LuzBajo").AddComponent<Light>();
            lb.transform.SetParent(pl, false);
            lb.transform.position = new Vector3(b.center.x, b.min.y - 2.2f, b.min.z - 1.2f);
            lb.type = LightType.Point; lb.color = col; lb.range = Mathf.Clamp(b.size.x * 0.7f, 4f, 9f); lb.intensity = 1.8f;
            int raices = Mathf.Max(2, Mathf.RoundToInt(b.size.x / 2f));
            for (int i = 0; i < raices; i++)
            {
                float x = R(b.min.x + 0.3f, b.max.x - 0.3f);
                float largo = R(0.8f, 2.2f);
                var raizT = Pieza(PrimitiveType.Capsule, pl, new Vector3(x, b.min.y - largo * 0.5f, b.min.z + R(0.1f, 0.5f)), new Vector3(0.06f, largo * 0.5f, 0.06f), cuerda, new Vector3(0, 0, R(-8, 8)), false);
                if (rnd.NextDouble() < 0.5) Pieza(PrimitiveType.Sphere, pl, new Vector3(x, b.min.y - largo, raizT.localPosition.z), Vector3.one * 0.14f, cristalM[i % cristalM.Length], null, false);
            }

            // farol de pirata en un poste (en una de cada dos plataformas)
            if (n % 2 == 0 && b.size.x > 3f)
            {
                float x = b.min.x + 0.5f;
                var poste = new GameObject("Farol").transform;
                poste.SetParent(pl, false);
                poste.position = new Vector3(x, top, b.max.z - 0.25f);
                Pieza(PrimitiveType.Cylinder, poste, new Vector3(0, 1.1f, 0), new Vector3(0.1f, 1.1f, 0.1f), maderas[0]);
                Pieza(PrimitiveType.Cube, poste, new Vector3(0.25f, 2.15f, 0), new Vector3(0.6f, 0.07f, 0.07f), maderas[1]);
                var colgante = new GameObject("Colgante").transform;
                colgante.SetParent(poste, false); colgante.localPosition = new Vector3(0.5f, 2.1f, 0);
                Pieza(PrimitiveType.Cylinder, colgante, new Vector3(0, -0.18f, 0), new Vector3(0.02f, 0.15f, 0.02f), metal[0], null, false);
                Pieza(PrimitiveType.Cube, colgante, new Vector3(0, -0.5f, 0), new Vector3(0.24f, 0.32f, 0.24f), metal[0]);
                Pieza(PrimitiveType.Sphere, colgante, new Vector3(0, -0.5f, 0), new Vector3(0.18f, 0.24f, 0.18f), faroLuz, null, false);
                var lf = new GameObject("LuzFarol").AddComponent<Light>();
                lf.transform.SetParent(colgante, false); lf.transform.localPosition = new Vector3(0, -0.5f, -0.5f);
                lf.type = LightType.Point; lf.color = new Color(1f, 0.65f, 0.3f); lf.range = 6f; lf.intensity = 2.2f;
                colgante.gameObject.AddComponent<Balancear>();
            }
        }

        /// <summary>Restos del barco hundido flotando por el vacío, a varias profundidades (delante y detrás del camino).</summary>
        void Restos(Transform raiz, System.Random rnd)
        {
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            var hierroM = MatLit(new Color(0.18f, 0.18f, 0.2f), 0.6f);
            for (float x = 4f; x < 205f; x += R(5f, 9f))
            {
                bool lejos = rnd.NextDouble() < 0.7;
                var pos = new Vector3(x, R(-3f, 14f), lejos ? R(5f, 16f) : R(-4.5f, -3f));
                if (!lejos) pos.y = R(-6f, -2.5f) + (x > 112f ? 4f : x / 30f);   // los de delante, por debajo del camino (no tapan)
                var t = new GameObject("Resto").transform;
                t.SetParent(raiz, false);
                t.position = pos;
                int tipo = rnd.Next(6);
                switch (tipo)
                {
                    case 0: // caja
                        Pieza(PrimitiveType.Cube, t, Vector3.zero, Vector3.one * 0.9f, maderas[0]);
                        foreach (var e in new[] { -1f, 1f }) Pieza(PrimitiveType.Cube, t, new Vector3(0, e * 0.35f, -0.46f), new Vector3(0.92f, 0.12f, 0.04f), maderas[1]);
                        Pieza(PrimitiveType.Cube, t, new Vector3(0, 0, -0.46f), new Vector3(0.12f, 0.92f, 0.04f), maderas[1], new Vector3(0, 0, 45));
                        break;
                    case 1: // barril
                        Pieza(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.7f, 0.5f, 0.7f), maderas[0]);
                        foreach (var e in new[] { -0.3f, 0.3f }) Pieza(PrimitiveType.Cylinder, t, new Vector3(0, e, 0), new Vector3(0.74f, 0.04f, 0.74f), hierroM);
                        break;
                    case 2: // tablones atados
                        for (int k = 0; k < 4; k++) Pieza(PrimitiveType.Cube, t, new Vector3(0, k * 0.16f, 0), new Vector3(2.2f + R(-0.4f, 0.4f), 0.1f, 0.3f), maderas[k % 2], new Vector3(0, R(-10, 10), R(-4, 4)));
                        break;
                    case 3: // mástil roto con la vela rasgada
                        Pieza(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.22f, 2.2f, 0.22f), maderas[1], new Vector3(0, 0, 70));
                        Pieza(PrimitiveType.Cylinder, t, new Vector3(-0.4f, 0.6f, 0), new Vector3(0.1f, 1f, 0.1f), maderas[1], new Vector3(0, 0, -20));
                        // vela rasgada: tres jirones de distinto tamaño
                        Pieza(PrimitiveType.Cube, t, new Vector3(-0.55f, 1.35f, 0.05f), new Vector3(0.7f, 1.1f, 0.02f), vela, new Vector3(0, 10, -12));
                        Pieza(PrimitiveType.Cube, t, new Vector3(0.05f, 1.15f, 0.06f), new Vector3(0.5f, 0.8f, 0.02f), vela, new Vector3(0, 14, -24));
                        Pieza(PrimitiveType.Cube, t, new Vector3(0.45f, 1.45f, 0.04f), new Vector3(0.35f, 0.5f, 0.02f), vela, new Vector3(0, 6, 8));
                        break;
                    case 4: // cañón
                        Pieza(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.35f, 0.8f, 0.35f), hierroM, new Vector3(0, 0, 80));
                        Pieza(PrimitiveType.Sphere, t, new Vector3(-0.75f, 0.13f, 0), Vector3.one * 0.42f, hierroM);
                        break;
                    default: // cofre
                        Pieza(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.9f, 0.55f, 0.6f), maderas[0]);
                        Pieza(PrimitiveType.Cylinder, t, new Vector3(0, 0.28f, 0), new Vector3(0.6f, 0.45f, 0.6f), maderas[1], new Vector3(90, 90, 0));
                        Pieza(PrimitiveType.Cube, t, new Vector3(0, 0.05f, -0.31f), new Vector3(0.14f, 0.18f, 0.04f), metal[1]);
                        break;
                }
                t.localScale = Vector3.one * (lejos ? R(1.2f, 2.2f) : R(0.8f, 1.2f));
                var d = t.gameObject.AddComponent<Deriva>();
                d.Giro = new Vector3(R(-12, 12), R(-15, 15), R(-12, 12));
                d.Fase = x;
            }
        }

        public override void Herido(Vector3 desde, bool caida = false)
        {
            if (muriendo) return;
            var d = Aventura.D;
            d.Vidas--;
            Sonido.Fx("dolor_1", 0.9f);
            if (d.Vidas <= 0) { StartCoroutine(MorirPlataformas(caida)); return; }
            if (caida) { Jugador.Teletransportar(control + Vector3.up * 0.5f, 90f); HUD.Toast("¡Al vacío! −1 ♥", new Color(1f, 0.5f, 0.5f), 1.5f); RecolocarGusano(); }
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
                Jugador.Teletransportar(control + Vector3.up * 0.5f, 90f);
                RecolocarGusano();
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
                Aventura.Ir(Aventura.EscPrecipicio);
            }, caida ? "HAS CAÍDO AL VACÍO" : "TE HAN ATRAPADO");
        }

        IEnumerator Final()
        {
            terminado = true;
            Jugador.Bloqueado = true;
            Prota.Una("Wave");
            yield return Decir(GuionAventura.PrecipicioFinal());
            yield return HUD.Fundido(1f, 1.2f);
            HUD.Objetivo("");
            // escena 5: el Abismo (en 3D)
            var d = Aventura.D;
            d.Paso = PasoAventura.Abismo;
            d.ControlPrecipicio = 0;
            d.Vidas = Aventura.MaxVidas;
            Aventura.Guardar();
            Aventura.Ir(Aventura.EscAbismo);
        }
    }

    /// <summary>Sube y baja despacio (faroles del precipicio).</summary>
    public class Flotar2D : MonoBehaviour
    {
        public float Fase; Vector3 base0;
        void Start() { base0 = transform.position; }
        void Update() { transform.position = base0 + Vector3.up * Mathf.Sin(Time.time * 1.3f + Fase) * 0.35f; }
    }

    /// <summary>Meteoros con estela que cruzan el fondo del espacio de vez en cuando.</summary>
    public class Meteoros : MonoBehaviour
    {
        float prox = 2f;
        void Update()
        {
            prox -= Time.deltaTime;
            if (prox > 0f || Camera.main == null) return;
            prox = Random.Range(2.5f, 6f);
            var cam = Camera.main.transform.position;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = new Vector3(cam.x + Random.Range(-10f, 30f), cam.y + Random.Range(12f, 22f), Random.Range(35f, 70f));
            go.transform.localScale = Vector3.one * Random.Range(0.3f, 0.7f);
            var c = Random.value < 0.5f ? new Color(1f, 0.7f, 0.4f) : new Color(0.6f, 0.8f, 1f);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 6f);
            go.GetComponent<Renderer>().sharedMaterial = m;
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.6f; tr.widthMultiplier = go.transform.localScale.x; tr.material = m;
            tr.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
            go.AddComponent<Meteoro>().Vel = new Vector3(Random.Range(-28f, -16f), Random.Range(-14f, -8f), 0);
        }
    }

    public class Meteoro : MonoBehaviour
    {
        public Vector3 Vel; float vida = 2.5f;
        void Update() { transform.position += Vel * Time.deltaTime; vida -= Time.deltaTime; if (vida <= 0f) Destroy(gameObject); }
    }

    /// <summary>Restos que flotan: suben y bajan y giran despacio.</summary>
    public class Deriva : MonoBehaviour
    {
        public Vector3 Giro; public float Fase; Vector3 base0;
        void Start() { base0 = transform.position; }
        void Update()
        {
            transform.position = base0 + new Vector3(Mathf.Sin(Time.time * 0.3f + Fase) * 0.3f, Mathf.Sin(Time.time * 0.6f + Fase) * 0.4f, 0);
            transform.Rotate(Giro * Time.deltaTime, Space.World);
        }
    }

    /// <summary>Un farol colgando que se balancea.</summary>
    public class Balancear : MonoBehaviour
    {
        float f;
        void Start() { f = Random.value * 10f; }
        void Update() { transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 1.6f + f) * 8f); }
    }
}
