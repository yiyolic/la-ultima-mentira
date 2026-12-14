using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Gordo Vórtice hecho a mano: un capitán pirata enorme y barrigón, sentado en su trono, con bicornio,
    /// parche, puro humeante y anillos de oro. Mallas esculpidas (Resources/Aventura/Capitan) y animación
    /// procedural: respira con la barriga, parpadea con desgana, echa humo del puro, te sigue con la mirada,
    /// mueve la boca cuando habla y hace gestos (saludar, reírse, negar, dar un manotazo, encajar un golpe).
    /// Se "viste" encima del PersonajeEspacio del capitán: los gestos que le piden (Una("Wave")…) llegan aquí.
    /// </summary>
    public class CapitanGigante : MonoBehaviour
    {
        /// <summary>Punto de la cara (para encuadrarlo con la cámara).</summary>
        public Vector3 Cara => cabeza != null ? cabeza.TransformPoint(new Vector3(0, 0.5f, 0.3f)) : transform.position + Vector3.up * 3f;

        /// <summary>Hacia dónde mira (normalmente la cámara: te mira a ti).</summary>
        public Transform Mirar;

        Transform cuerpo, cuello, cabeza, mandibula, sombrero, pluma, puroPunta, ojoVivo, parpado;
        readonly Transform[] hombro = new Transform[2], codo = new Transform[2], mano = new Transform[2];
        readonly Vector3[] hombroIdle = new Vector3[2], codoIdle = new Vector3[2];
        readonly Vector3[] hombroExtra = new Vector3[2], codoExtra = new Vector3[2];
        Vector3 cuerpoExtra, cabezaExtra;
        Light brasaLuz; Material brasaMat; Transform copa;
        float proximoTrago = 7f, ultimoGesto = -10f, ultimaRisa = -10f;
        float risa, bocaExtra, sorpresa, proximoParpadeo = 2f, parpadeo, proximaCalada = 2.5f;
        Material humoBase;
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        static readonly Color Casaca = new Color(0.36f, 0.12f, 0.55f);
        static readonly Color CasacaOscura = new Color(0.22f, 0.07f, 0.34f);
        static readonly Color Piel = new Color(0.36f, 0.6f, 0.28f);
        static readonly Color Negro = new Color(0.07f, 0.06f, 0.08f);
        static readonly Color Oro = new Color(1f, 0.74f, 0.22f);

        /// <summary>Pone el capitán gigante sobre un personaje (escondiendo el modelo original) y lo sienta en el trono.</summary>
        public static CapitanGigante Vestir(PersonajeEspacio pe, Vector3 posLocal, float escala = 0.85f)
        {
            foreach (var r in pe.GetComponentsInChildren<Renderer>()) r.enabled = false;
            var go = new GameObject("CapitanGigante");
            go.transform.SetParent(pe.transform, false);
            go.transform.localPosition = posLocal;
            go.transform.localScale = Vector3.one * escala;
            var c = go.AddComponent<CapitanGigante>();
            c.IdRetrato = pe.Id;
            c.Construir();
            pe.AlGesto += c.Gesto;
            return c;
        }

        // ───────── construcción ─────────

        static Material Mat(Color c, float brillo = 0f, float suave = 0.25f, float metal = 0f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.color = c;
            m.SetFloat("_Smoothness", suave);
            m.SetFloat("_Metallic", metal);
            if (brillo > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * brillo); }
            return m;
        }

        /// <summary>Piel de salamandra: negra brillante y húmeda con manchas amarillas, granulosa (mapa de normales) y con poros.</summary>
        static Material PielSalamandra()
        {
            var m = Mat(Color.white, 0f, 0.74f);
            var tex = Resources.Load<Texture2D>("Aventura/Capitan/piel_salamandra");
            var nor = Resources.Load<Texture2D>("Aventura/Capitan/piel_salamandra_normal");
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.mainTexture = tex; m.SetTextureScale("_BaseMap", new Vector2(1.2f, 0.65f)); }
            else m.SetColor("_BaseColor", new Color(0.08f, 0.07f, 0.06f));
            if (nor != null)
            {
                m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_BumpMap", nor);
                m.SetFloat("_BumpScale", 0.6f);
            }
            m.SetFloat("_EnvironmentReflections", 1f);
            m.SetFloat("_SpecularHighlights", 1f);
            return m;
        }

        static Mesh Malla(string n)
        {
            if (cache.TryGetValue(n, out var m) && m != null) return m;
            var go = Resources.Load<GameObject>("Aventura/Capitan/" + n);
            var mf = go != null ? go.GetComponentInChildren<MeshFilter>() : null;
            m = mf != null ? mf.sharedMesh : null;
            cache[n] = m;
            return m;
        }

        static Transform Vacio(string n, Transform padre, Vector3 pos, Vector3? rot = null)
        {
            var t = new GameObject(n).transform;
            t.SetParent(padre, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(rot ?? Vector3.zero);
            return t;
        }

        /// <summary>Malla esculpida; si falta, una primitiva de reserva para que nunca quede vacío.</summary>
        static Transform Pieza(string n, Transform padre, Material mat, PrimitiveType reserva, Vector3 posReserva, Vector3 escReserva)
        {
            var mesh = Malla(n);
            GameObject go;
            if (mesh != null)
            {
                go = new GameObject(n);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>();
                go.transform.SetParent(padre, false);
            }
            else
            {
                go = GameObject.CreatePrimitive(reserva);
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(padre, false);
                go.transform.localPosition = posReserva;
                go.transform.localScale = escReserva;
            }
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        static Transform Prim(PrimitiveType t, Transform padre, Vector3 pos, Vector3 esc, Material m, Vector3? rot = null)
        {
            var go = GameObject.CreatePrimitive(t);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = esc;
            go.transform.localRotation = Quaternion.Euler(rot ?? Vector3.zero);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        void Construir()
        {
            var casaca = Mat(Casaca, 0f, 0.35f);
            var casacaOsc = Mat(CasacaOscura, 0f, 0.3f);
            var piel = PielSalamandra();
            var negro = Mat(Negro, 0f, 0.4f);
            var oro = Mat(Oro, 0.25f, 0.8f, 0.9f);
            var cuero = Mat(new Color(0.3f, 0.16f, 0.08f), 0f, 0.3f);
            var blanco = Mat(new Color(0.96f, 0.94f, 0.86f), 0f, 0.7f);
            var plumaM = Mat(new Color(0.8f, 0.3f, 1f), 0.35f, 0.3f);
            var puroM = Mat(new Color(0.4f, 0.22f, 0.1f), 0f, 0.2f);
            brasaMat = Mat(new Color(1f, 0.4f, 0.1f), 3f);
            var bocaM = Mat(new Color(0.25f, 0.05f, 0.08f), 0f, 0.5f);

            // cuerpo con su casaca, botones dorados, cinturón y charreteras
            cuerpo = Vacio("Cuerpo", transform, Vector3.zero);
            Pieza("cap_cuerpo", cuerpo, casaca, PrimitiveType.Sphere, new Vector3(0, 0.7f, 0.15f), new Vector3(1.7f, 1.7f, 1.6f));
            var chalecoM = Mat(new Color(0.85f, 0.66f, 0.32f), 0f, 0.45f);
            Pieza("cap_chaleco", cuerpo, chalecoM, PrimitiveType.Cube, new Vector3(0, 0.7f, 0.9f), new Vector3(0.5f, 1.1f, 0.1f));
            Pieza("cap_solapas", cuerpo, oro, PrimitiveType.Cube, new Vector3(0, 0.7f, 0.95f), new Vector3(0.02f, 0.02f, 0.02f));
            foreach (var b in new[] { new Vector3(0, 1.08f, 0.83f), new Vector3(0, 0.86f, 0.98f), new Vector3(0, 0.64f, 1.06f), new Vector3(0, 0.45f, 1.06f) })
                Prim(PrimitiveType.Sphere, cuerpo, b, new Vector3(0.11f, 0.11f, 0.06f), oro);
            Prim(PrimitiveType.Cylinder, cuerpo, new Vector3(0, 0.28f, 0.2f), new Vector3(1.68f, 0.07f, 1.6f), cuero);
            Prim(PrimitiveType.Cube, cuerpo, new Vector3(0, 0.28f, 0.98f), new Vector3(0.3f, 0.2f, 0.06f), oro);
            Prim(PrimitiveType.Cube, cuerpo, new Vector3(0, 0.28f, 1.0f), new Vector3(0.16f, 0.09f, 0.04f), cuero);
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? 1f : -1f;
                Prim(PrimitiveType.Sphere, cuerpo, new Vector3(0.82f * sx, 1.56f, -0.02f), new Vector3(0.56f, 0.14f, 0.5f), oro);
                for (int k = 0; k < 5; k++)   // flecos de la charretera
                    Prim(PrimitiveType.Cylinder, cuerpo, new Vector3(sx * (1.0f + 0.02f * k), 1.42f, -0.18f + k * 0.09f), new Vector3(0.035f, 0.1f, 0.035f), oro);
            }

            // cabeza: cabezón de anfibio, ojo vivo, parche, boca que se abre, puro y bicornio con pluma
            cuello = Vacio("Cuello", cuerpo, new Vector3(0, 1.45f, 0.05f));
            cabeza = Vacio("Cabeza", cuello, Vector3.zero);
            cabeza.localScale = Vector3.one * 1.25f;
            Pieza("cap_cabeza", cabeza, piel, PrimitiveType.Sphere, new Vector3(0, 0.5f, 0.05f), new Vector3(1.2f, 1f, 1.1f));
            Prim(PrimitiveType.Sphere, cabeza, new Vector3(0, 0.23f, 0.38f), new Vector3(0.86f, 0.16f, 0.5f), bocaM);   // el interior de la boca
            mandibula = Vacio("Mandibula", cabeza, new Vector3(0, 0.27f, 0.2f), new Vector3(8, 0, 0));
            Pieza("cap_mandibula", mandibula, piel, PrimitiveType.Sphere, new Vector3(0, -0.06f, 0.2f), new Vector3(0.78f, 0.2f, 0.46f));
            // ojo vivo (derecha del capitán = -x) y parche en el otro
            ojoVivo = Vacio("Ojo", cabeza, new Vector3(-0.3f, 0.78f, 0.45f));
            Prim(PrimitiveType.Sphere, ojoVivo, Vector3.zero, new Vector3(0.23f, 0.23f, 0.19f), Mat(new Color(0.32f, 0.2f, 0.07f), 0.1f, 0.95f));
            Prim(PrimitiveType.Sphere, ojoVivo, new Vector3(0, 0, 0.086f), new Vector3(0.045f, 0.15f, 0.04f), negro);   // pupila de rendija
            Prim(PrimitiveType.Sphere, ojoVivo, new Vector3(0.025f, 0.03f, 0.105f), new Vector3(0.03f, 0.03f, 0.015f), Mat(Color.white, 1.5f));
            parpado = Prim(PrimitiveType.Sphere, ojoVivo, new Vector3(0, 0.07f, 0.005f), new Vector3(0.245f, 0.1f, 0.2f), piel);
            var mate = Mat(new Color(0.03f, 0.02f, 0.03f), 0f, 0.05f);
            Prim(PrimitiveType.Cylinder, cabeza, new Vector3(0.3f, 0.78f, 0.5f), new Vector3(0.27f, 0.02f, 0.27f), Mat(new Color(0.35f, 0.2f, 0.1f), 0f, 0.2f), new Vector3(80, 0, 0));   // parche de cuero
            Prim(PrimitiveType.Sphere, cabeza, new Vector3(0.3f, 0.79f, 0.52f), new Vector3(0.07f, 0.06f, 0.02f), Mat(Color.white, 0.3f));   // calavera pintada en el parche
            Prim(PrimitiveType.Cube, cabeza, new Vector3(0f, 0.85f, 0.32f), new Vector3(1.26f, 0.035f, 0.04f), Mat(new Color(0.3f, 0.17f, 0.08f), 0f, 0.2f), new Vector3(0, 0, -10));   // correa del parche
            Prim(PrimitiveType.Sphere, cabeza, new Vector3(0.6f, 0.42f, -0.06f), new Vector3(0.09f, 0.13f, 0.03f), oro);                 // aro de oro
            Pieza("cap_bigote", Vacio("Bigote", cabeza, new Vector3(0, 0.38f, 0.74f)), Mat(new Color(0.55f, 0.5f, 0.6f), 0f, 0.35f), PrimitiveType.Capsule, Vector3.zero, new Vector3(0.8f, 0.06f, 0.06f));
            Prim(PrimitiveType.Cube, cabeza, new Vector3(-0.13f, 0.27f, 0.67f), new Vector3(0.07f, 0.08f, 0.04f), oro);                 // diente de oro
            Prim(PrimitiveType.Cube, cabeza, new Vector3(0.05f, 0.27f, 0.69f), new Vector3(0.065f, 0.07f, 0.04f), blanco);
            // puro en la comisura, con brasa que se aviva y luz
            var puro = Vacio("Puro", cabeza, new Vector3(0.24f, 0.27f, 0.6f), new Vector3(10, 28, 0));
            Prim(PrimitiveType.Cylinder, puro, new Vector3(0, 0, 0.24f), new Vector3(0.085f, 0.24f, 0.085f), puroM, new Vector3(90, 0, 0));
            Prim(PrimitiveType.Cylinder, puro, new Vector3(0, 0, 0.12f), new Vector3(0.092f, 0.025f, 0.092f), oro, new Vector3(90, 0, 0));
            puroPunta = Prim(PrimitiveType.Sphere, puro, new Vector3(0, 0, 0.49f), new Vector3(0.085f, 0.085f, 0.05f), brasaMat);
            brasaLuz = new GameObject("Brasa").AddComponent<Light>();
            brasaLuz.transform.SetParent(puroPunta, false);
            brasaLuz.type = LightType.Point; brasaLuz.color = new Color(1f, 0.45f, 0.15f); brasaLuz.range = 1.2f; brasaLuz.intensity = 1.2f;
            // bicornio con galón dorado, calavera y pluma
            sombrero = Vacio("Sombrero", cabeza, new Vector3(0, 0.84f, -0.06f), new Vector3(-8, 0, 0));
            Pieza("cap_sombrero", sombrero, negro, PrimitiveType.Cylinder, new Vector3(0, 0.2f, 0), new Vector3(1.8f, 0.2f, 0.5f));
            Prim(PrimitiveType.Cylinder, sombrero, new Vector3(0, 0.1f, 0), new Vector3(0.88f, 0.03f, 0.86f), oro);
            Prim(PrimitiveType.Sphere, sombrero, new Vector3(0, 0.42f, 0.19f), new Vector3(0.18f, 0.16f, 0.05f), blanco);       // calavera
            Prim(PrimitiveType.Sphere, sombrero, new Vector3(-0.045f, 0.43f, 0.215f), new Vector3(0.045f, 0.05f, 0.02f), negro);
            Prim(PrimitiveType.Sphere, sombrero, new Vector3(0.045f, 0.43f, 0.215f), new Vector3(0.045f, 0.05f, 0.02f), negro);
            pluma = Vacio("Pluma", sombrero, new Vector3(0.32f, 0.32f, 0.05f), new Vector3(0, 0, -15));
            Pieza("cap_pluma", pluma, plumaM, PrimitiveType.Capsule, new Vector3(0, 0.4f, -0.4f), new Vector3(0.1f, 0.5f, 0.1f));

            // brazos gordos con mangas de casaca, puños dorados y manos con anillos
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? 1f : -1f;   // 0 = izquierda del capitán (+x), 1 = derecha (-x)
                hombroIdle[s] = new Vector3(-38f, -6f * sx, 10f * sx);
                codoIdle[s] = new Vector3(-62f, -28f * sx, 0f);
                hombro[s] = Vacio("Hombro" + s, cuerpo, new Vector3(0.93f * sx, 1.3f, 0f), hombroIdle[s]);
                Pieza("cap_brazo_sup", hombro[s], casaca, PrimitiveType.Capsule, new Vector3(0, -0.31f, 0), new Vector3(0.5f, 0.4f, 0.5f));
                codo[s] = Vacio("Codo" + s, hombro[s], new Vector3(0, -0.62f, 0), codoIdle[s]);
                Pieza("cap_brazo_inf", codo[s], casaca, PrimitiveType.Capsule, new Vector3(0, -0.27f, 0), new Vector3(0.4f, 0.35f, 0.4f));
                Prim(PrimitiveType.Cylinder, codo[s], new Vector3(0, -0.48f, 0), new Vector3(0.4f, 0.1f, 0.4f), oro);
                mano[s] = Vacio("Mano" + s, codo[s], new Vector3(0, -0.56f, 0));
                var m = Pieza("cap_mano", mano[s], piel, PrimitiveType.Sphere, new Vector3(0, -0.18f, 0), new Vector3(0.4f, 0.4f, 0.3f));
                if (s == 1) m.localScale = new Vector3(-1, 1, 1);
                if (s == 0)
                {
                    // la copa de grog de la casa, siempre a mano
                    copa = Vacio("Copa", mano[s], new Vector3(0.02f, -0.3f, 0.18f), new Vector3(90, 0, 0));
                    Prim(PrimitiveType.Cylinder, copa, new Vector3(0, -0.12f, 0), new Vector3(0.16f, 0.015f, 0.16f), oro);
                    Prim(PrimitiveType.Cylinder, copa, new Vector3(0, -0.04f, 0), new Vector3(0.04f, 0.08f, 0.04f), oro);
                    Prim(PrimitiveType.Sphere, copa, new Vector3(0, 0.1f, 0), new Vector3(0.24f, 0.22f, 0.24f), oro);
                    Prim(PrimitiveType.Cylinder, copa, new Vector3(0, 0.17f, 0), new Vector3(0.2f, 0.005f, 0.2f), Mat(new Color(0.4f, 0.85f, 0.3f), 1.4f));   // grog verde brillante
                }
                Prim(PrimitiveType.Cylinder, mano[s], new Vector3(0.04f * sx, -0.3f, 0.09f), new Vector3(0.13f, 0.025f, 0.13f), oro);   // anillos
                Prim(PrimitiveType.Sphere, mano[s], new Vector3(0.04f * sx, -0.3f, 0.15f), new Vector3(0.06f, 0.06f, 0.06f), Mat(new Color(0.8f, 0.1f, 0.2f), 0.8f, 0.9f));
                Prim(PrimitiveType.Cylinder, mano[s], new Vector3(-0.12f * sx, -0.3f, 0.08f), new Vector3(0.12f, 0.022f, 0.12f), oro);
                // piernas sentadas: muslo hacia delante, bota hacia abajo
                var muslo = Vacio("Muslo" + s, transform, new Vector3(0.42f * sx, 0.02f, 0.1f), new Vector3(0, 8f * sx, 0));
                Pieza("cap_muslo", muslo, casacaOsc, PrimitiveType.Capsule, new Vector3(0, 0, 0.31f), new Vector3(0.6f, 0.45f, 0.6f));
                var rodilla = Vacio("Rodilla" + s, muslo, new Vector3(0, 0, 0.62f));
                Pieza("cap_bota", rodilla, negro, PrimitiveType.Capsule, new Vector3(0, -0.4f, 0), new Vector3(0.45f, 0.45f, 0.45f));
                Prim(PrimitiveType.Cube, rodilla, new Vector3(0, -0.6f, 0.2f), new Vector3(0.2f, 0.12f, 0.03f), oro);   // hebilla
            }

            foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            humoBase = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            humoBase.SetFloat("_Surface", 1f);
            humoBase.SetOverrideTag("RenderType", "Transparent");
            humoBase.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            humoBase.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            humoBase.SetInt("_ZWrite", 0);
            humoBase.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            humoBase.renderQueue = 3000;
        }

        /// <summary>Id del personaje al que viste (para ponerle su retrato en los diálogos).</summary>
        public string IdRetrato;

        void Start()
        {
            if (!string.IsNullOrEmpty(IdRetrato)) Reparto.RetratoExtra[IdRetrato] = HacerRetrato();
        }

        /// <summary>Saca una foto del capitán (de cara, solo él, fondo morado) para el retrato del cuadro de diálogo.</summary>
        Sprite HacerRetrato()
        {
            const int capa = 31, ancho = 512, alto = 640;
            var rends = GetComponentsInChildren<Renderer>();
            var capas = new int[rends.Length];
            for (int i = 0; i < rends.Length; i++) { capas[i] = rends[i].gameObject.layer; rends[i].gameObject.layer = capa; }
            var camGo = new GameObject("CamRetrato");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.cullingMask = 1 << capa;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.2f, 0.13f, 0.32f, 1f);
            cam.fieldOfView = 26f;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 50f;
            float esc = transform.lossyScale.x;
            var cara = Cara;
            camGo.transform.position = cara + transform.forward * 5.8f * esc + Vector3.up * 0.55f * esc + transform.right * 0.7f * esc;
            camGo.transform.LookAt(cara + Vector3.up * 0.3f * esc);   // cara entera con el sombrero
            // una luz suave de frente solo para la foto
            var luz = new GameObject("LuzRetrato").AddComponent<Light>();
            luz.type = LightType.Directional; luz.intensity = 1.1f; luz.color = new Color(1f, 0.92f, 0.85f);
            luz.cullingMask = 1 << capa;
            luz.transform.rotation = Quaternion.LookRotation(cara - camGo.transform.position + Vector3.down * 2f);
            var rt = new RenderTexture(ancho, alto, 24);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            rt.Release(); Destroy(rt);
            Destroy(camGo); Destroy(luz.gameObject);
            for (int i = 0; i < rends.Length; i++) rends[i].gameObject.layer = capas[i];
            return Sprite.Create(tex, new Rect(0, 0, ancho, alto), new Vector2(0.5f, 0.5f));
        }

        // ───────── cada fotograma ─────────

        void Update()
        {
            if (cuerpo == null) return;
            float t = Time.time, dt = Time.deltaTime;

            // respira con la barriga; al reír, la barriga bota
            float resp = Mathf.Sin(t * 1.5f);
            float bote = risa > 0f ? Mathf.Abs(Mathf.Sin(t * 17f)) * risa : 0f;
            cuerpo.localScale = new Vector3(1f + resp * 0.012f + bote * 0.03f, 1f + resp * 0.01f - bote * 0.02f, 1f + resp * 0.02f + bote * 0.03f);
            cuerpo.localPosition = Vector3.up * bote * 0.05f;
            cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, Quaternion.Euler(cuerpoExtra + new Vector3(Mathf.Sin(t * 0.7f) * 1.5f, 0, Mathf.Sin(t * 0.5f) * 1.2f)), dt * 6f);

            // la cabeza te sigue (dentro de un límite) + lo que añadan los gestos
            Quaternion mirada = Quaternion.identity;
            if (Mirar != null)
            {
                var d = cuello.parent.InverseTransformDirection(Mirar.position - cuello.position);
                float yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -45f, 45f);
                float pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -10f, 25f);
                mirada = Quaternion.Euler(pitch, yaw, 0);
            }
            var cab = mirada * Quaternion.Euler(cabezaExtra + new Vector3(Mathf.Sin(t * 0.9f) * 2f - risa * 12f, Mathf.Sin(t * 0.6f) * 3f, Mathf.Sin(t * 0.8f) * 2.5f));
            cuello.localRotation = Quaternion.Slerp(cuello.localRotation, cab, dt * 5f);

            // la boca: habla cuando le toca en el diálogo; al reír, se abre a carcajadas
            bool habla = DialogoUI.Activo && DialogoUI.Hablando == "VORTICE" && Time.unscaledTime < DialogoUI.HablaHasta;
            float boca = 0.04f + bocaExtra;
            if (habla) boca += 0.25f + 0.5f * Mathf.Abs(Mathf.Sin(t * 12f)) * (0.6f + 0.4f * Mathf.Sin(t * 3.1f));
            if (risa > 0f) boca += 0.6f * risa * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(t * 17f)));
            mandibula.localRotation = Quaternion.Slerp(mandibula.localRotation, Quaternion.Euler(8f + Mathf.Clamp01(boca) * 30f, 0, 0), dt * 18f);

            // párpado perezoso (medio cerrado: mira con desdén) y parpadeos
            proximoParpadeo -= dt;
            if (proximoParpadeo <= 0f) { parpadeo = 0.16f; proximoParpadeo = Random.Range(2.2f, 5f); }
            parpadeo = Mathf.Max(0f, parpadeo - dt);
            float cierre = parpadeo > 0f ? 1f : Mathf.Lerp(0.42f, 0f, sorpresa);
            parpado.localScale = new Vector3(0.245f, Mathf.Lerp(0.02f, 0.235f, cierre), 0.2f);
            parpado.localPosition = new Vector3(0, Mathf.Lerp(0.11f, 0f, cierre), 0.005f);
            sorpresa = Mathf.MoveTowards(sorpresa, 0f, dt * 0.8f);

            // pluma que se mece, brasa del puro que late, caladas con humo
            pluma.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.3f) * 6f, 0, -15f + Mathf.Sin(t * 1.7f) * 5f);
            proximaCalada -= dt;
            float aviva = 0f;
            if (proximaCalada < 0.6f) aviva = Mathf.Sin(Mathf.Clamp01(1f - proximaCalada / 0.6f) * Mathf.PI);
            if (proximaCalada <= 0f) { proximaCalada = Random.Range(3f, 5.5f); StartCoroutine(Humo()); }
            float brillo = 1.6f + Mathf.Sin(t * 5f) * 0.3f + aviva * 3f;
            brasaMat.SetColor("_EmissionColor", new Color(1f, 0.4f, 0.1f) * brillo);
            brasaLuz.intensity = 0.8f + aviva * 2.5f;

            // brazos: postura de reposo (manos sobre la barriga, tamborileando) + gestos
            for (int s = 0; s < 2; s++)
            {
                float tambor = Mathf.Sin(t * 6f + s * 1.7f) * (s == 0 ? 2f : 1.5f);
                hombro[s].localRotation = Quaternion.Slerp(hombro[s].localRotation, Quaternion.Euler(hombroIdle[s] + hombroExtra[s]), dt * 10f);
                codo[s].localRotation = Quaternion.Slerp(codo[s].localRotation, Quaternion.Euler(codoIdle[s] + codoExtra[s] + new Vector3(tambor, 0, 0)), dt * 10f);
            }
            risa = Mathf.MoveTowards(risa, 0f, dt * 0.7f);
            proximoTrago -= dt;
            if (proximoTrago <= 0f) { proximoTrago = Random.Range(9f, 15f); if (Time.time - ultimoGesto > 3f && !habla) { ultimoGesto = Time.time; gestoActual = StartCoroutine(Trago(false)); } }
        }

        IEnumerator Humo()
        {
            var nubes = new List<Transform>(); var mats = new List<Material>(); var vel = new List<Vector3>(); var nacio = new List<float>();
            for (float t = 0; t < 2.6f; t += Time.deltaTime)
            {
                if (t < 0.8f && Random.value < 0.22f)
                {
                    var n = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(n.GetComponent<Collider>());
                    var m = new Material(humoBase);
                    n.GetComponent<Renderer>().sharedMaterial = m;
                    n.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    // la mitad sale de la punta del puro, la otra de la boca (la calada)
                    bool deBoca = t > 0.35f;
                    n.transform.position = deBoca ? mandibula.position + cabeza.forward * 0.6f * transform.lossyScale.x : puroPunta.position;
                    n.transform.localScale = Vector3.one * 0.08f;
                    nubes.Add(n.transform); mats.Add(m); nacio.Add(t);
                    vel.Add((Vector3.up * 0.45f + cabeza.forward * (deBoca ? 0.35f : 0.05f) + cabeza.right * 0.15f + Random.insideUnitSphere * 0.1f));
                }
                for (int i = 0; i < nubes.Count; i++)
                {
                    float e = t - nacio[i];
                    nubes[i].position += vel[i] * Time.deltaTime;
                    nubes[i].localScale = Vector3.one * (0.05f + e * 0.16f) * transform.lossyScale.x;
                    var c = new Color(0.75f, 0.74f, 0.78f, Mathf.Clamp01(0.16f * (1f - e / 1.7f)));
                    mats[i].SetColor("_BaseColor", c);
                }
                yield return null;
            }
            foreach (var n in nubes) if (n != null) Destroy(n.gameObject);
        }

        // ───────── gestos ─────────

        Coroutine gestoActual;

        public void Gesto(string n)
        {
            if (!isActiveAndEnabled) return;
            if (gestoActual != null) StopCoroutine(gestoActual);
            ultimoGesto = Time.time;
            hombroExtra[0] = hombroExtra[1] = codoExtra[0] = codoExtra[1] = Vector3.zero;
            cuerpoExtra = cabezaExtra = Vector3.zero; bocaExtra = 0f;
            switch (n)
            {
                case "Wave": case "Hello": case "Dance": gestoActual = StartCoroutine(Saludar()); break;
                case "Yes": gestoActual = StartCoroutine(Asentir()); break;
                case "No": gestoActual = StartCoroutine(Negar()); break;
                case "Punch": case "Shoot": gestoActual = StartCoroutine(Manotazo()); break;
                case "HitReact": case "HitRecieve_1": gestoActual = StartCoroutine(Encajar()); break;
                case "Death": gestoActual = StartCoroutine(Desplomarse()); break;
                case "Brindis": gestoActual = StartCoroutine(Trago(true)); break;
                default: gestoActual = StartCoroutine(Reir(0.8f)); break;
            }
        }

        /// <summary>Se lleva la copa a la boca (o la levanta para brindar: «¡invita la casa!»).</summary>
        IEnumerator Trago(bool brindis)
        {
            // sube el brazo izquierdo con la copa
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.5f)
            {
                hombroExtra[0] = Vector3.Lerp(Vector3.zero, brindis ? new Vector3(-110f, 0, 20f) : new Vector3(-55f, 25f, -10f), t);
                codoExtra[0] = Vector3.Lerp(Vector3.zero, brindis ? new Vector3(30f, 0, 0) : new Vector3(-40f, 35f, 0), t);
                yield return null;
            }
            if (brindis) { risa = 0.9f; Sonido.Fx("risa_capitan", 0.9f, 1f); yield return new WaitForSeconds(1.1f); }
            else
            {
                cabezaExtra = new Vector3(-18f, 0, 0); bocaExtra = 0.35f;   // trago largo
                yield return new WaitForSeconds(0.9f);
                cabezaExtra = Vector3.zero; bocaExtra = 0f;
                sorpresa = 0.6f;                                           // «¡aah!»
            }
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.5f)
            {
                hombroExtra[0] = Vector3.Lerp(hombroExtra[0], Vector3.zero, t);
                codoExtra[0] = Vector3.Lerp(codoExtra[0], Vector3.zero, t);
                yield return null;
            }
            hombroExtra[0] = codoExtra[0] = Vector3.zero;
            gestoActual = null;
        }

        /// <summary>Carcajada: la barriga bota, echa la cabeza atrás y abre la boca.</summary>
        public IEnumerator Reir(float dur)
        {
            risa = 1f;
            if (Time.time - ultimaRisa > 4f) { ultimaRisa = Time.time; Sonido.Fx("risa_capitan", 0.85f, Random.Range(0.92f, 1.06f)); }
            for (float t = 0; t < dur; t += Time.deltaTime) { risa = Mathf.Max(risa, 0.8f); yield return null; }
        }

        IEnumerator Saludar()
        {
            // levanta la mano derecha y la menea, riéndose
            risa = 0.9f;
            for (float t = 0; t < 1.5f; t += Time.deltaTime)
            {
                hombroExtra[1] = new Vector3(-95f, 0, -25f);
                codoExtra[1] = new Vector3(40f + Mathf.Sin(t * 12f) * 22f, 28f, 0);
                yield return null;
            }
            hombroExtra[1] = codoExtra[1] = Vector3.zero;
        }

        IEnumerator Asentir()
        {
            risa = 0.6f;
            for (float t = 0; t < 0.9f; t += Time.deltaTime) { cabezaExtra = new Vector3(Mathf.Sin(t * 14f) * 12f, 0, 0); yield return null; }
            cabezaExtra = Vector3.zero;
        }

        IEnumerator Negar()
        {
            // niega con la cabeza y con el dedo, burlón
            for (float t = 0; t < 1.1f; t += Time.deltaTime)
            {
                cabezaExtra = new Vector3(0, Mathf.Sin(t * 13f) * 14f, 0);
                hombroExtra[1] = new Vector3(-50f, 0, -10f);
                codoExtra[1] = new Vector3(-30f, 20f, Mathf.Sin(t * 16f) * 20f);
                yield return null;
            }
            cabezaExtra = hombroExtra[1] = codoExtra[1] = Vector3.zero;
        }

        IEnumerator Manotazo()
        {
            // se echa hacia delante y lanza el brazo derecho contra la mesa
            for (float t = 0; t < 0.12f; t += Time.deltaTime) { cuerpoExtra = new Vector3(14f * t / 0.12f, 0, 0); hombroExtra[1] = new Vector3(-80f * t / 0.12f, 0, 0); codoExtra[1] = new Vector3(55f * t / 0.12f, 20f, 0); yield return null; }
            bocaExtra = 0.4f;
            yield return new WaitForSeconds(0.22f);
            bocaExtra = 0f;
            for (float t = 0; t < 0.3f; t += Time.deltaTime)
            {
                float k = 1f - t / 0.3f;
                cuerpoExtra = new Vector3(14f * k, 0, 0); hombroExtra[1] = new Vector3(-80f * k, 0, 0); codoExtra[1] = new Vector3(55f * k, 20f * k, 0);
                yield return null;
            }
            cuerpoExtra = hombroExtra[1] = codoExtra[1] = Vector3.zero;
            if (Random.value < 0.5f) StartCoroutine(Reir(0.6f));
        }

        IEnumerator Encajar()
        {
            sorpresa = 1f;
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                float k = Mathf.Sin(Mathf.Clamp01(t / 0.6f) * Mathf.PI);
                cuerpoExtra = new Vector3(-10f * k, 0, Mathf.Sin(t * 30f) * 3f * k);
                cabezaExtra = new Vector3(-16f * k, 0, 0);
                bocaExtra = 0.5f * k;
                yield return null;
            }
            cuerpoExtra = cabezaExtra = Vector3.zero; bocaExtra = 0f;
        }

        IEnumerator Desplomarse()
        {
            for (float t = 0; t < 1f; t += Time.deltaTime) { cuerpoExtra = new Vector3(-12f * t, 0, 8f * t); cabezaExtra = new Vector3(20f * t, 0, 15f * t); yield return null; }
        }
    }
}
