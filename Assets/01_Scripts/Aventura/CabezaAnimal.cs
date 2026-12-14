using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Rediseño de los personajes animales (astronautas y mechs): esconde la cabeza original del modelo
    /// encogiendo su hueso y pone encima una cabeza esculpida y texturizada según la especie
    /// (abeja, flamenco, panda rojo o rana), con ojos que parpadean, boca que se mueve al hablar,
    /// y extras propios (antenas y alas de abeja, pico que se abre, orejas y cola anillada del panda).
    /// Mantiene el esqueleto y las animaciones originales. Hace un retrato nuevo para los diálogos.
    /// </summary>
    public class CabezaAnimal : MonoBehaviour
    {
        public string Especie = "abeja";   // abeja | flamenco | panda | rana
        public bool EsMech;

        Transform hueso, raiz, cab, boca, parpados, orejaI, orejaD;
        readonly List<Transform> antenas = new List<Transform>();
        readonly List<Transform> alas = new List<Transform>();
        readonly List<Transform> cola = new List<Transform>();
        Quaternion giroRel; Vector3 desplRel; float ancho = 0.4f;
        float proxParpadeo = 2f, parpadeo, proxOreja = 3f, oreja;
        PersonajeEspacio pe;
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Texture2D> texturas = new Dictionary<string, Texture2D>();

        public static string EspecieDe(string modelo)
        {
            if (string.IsNullOrEmpty(modelo)) return null;
            if (modelo.Contains("Bee")) return "abeja";
            if (modelo.Contains("Flamingo")) return "flamenco";
            if (modelo.Contains("RedPanda")) return "panda";
            if (modelo.Contains("Frog")) return "rana";
            return null;
        }

        float Factor => Especie switch { "abeja" => 1.3f, "flamenco" => 1.2f, "panda" => 1.22f, _ => 1.25f } * (EsMech ? 0.85f : 1f);

        float Subir => Especie switch { "abeja" => 0.2f, "flamenco" => 0.1f, "panda" => 0.1f, _ => 0.22f } * (EsMech ? 0.85f : 1f);

        void Start()
        {
            pe = GetComponent<PersonajeEspacio>();
            var anim = GetComponentInChildren<Animator>();
            hueso = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            if (hueso == null) hueso = Buscar(transform, "Head");
            if (hueso == null) { Debug.LogWarning("[Animal] Sin hueso de cabeza en " + name); enabled = false; return; }

            var smrs = GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds todo = new Bounds(transform.position, Vector3.zero);
            foreach (var r in GetComponentsInChildren<Renderer>()) todo.Encapsulate(r.bounds);
            float alto = Mathf.Max(0.5f, todo.size.y);
            var punta = Buscar(hueso, "Head_end");
            float largo = punta != null ? Vector3.Distance(hueso.position, punta.position) : 0f;
            Vector3 centro;
            if (largo > alto * 0.04f) { centro = Vector3.Lerp(hueso.position, punta.position, EsMech ? 0.5f : 0.62f); ancho = largo * 1.15f; }
            else { centro = hueso.position + transform.up * alto * 0.1f; ancho = alto * (EsMech ? 0.18f : 0.42f); }
            if (EsMech && largo < alto * 0.1f) centro += transform.up * alto * 0.08f + transform.forward * alto * 0.02f;   // piloto hundido en la cabina (abeja): asoma la cabeza
            ancho = EsMech ? Mathf.Clamp(ancho, alto * 0.1f, alto * 0.3f) : Mathf.Clamp(ancho, alto * 0.25f, alto * 0.6f);

            raiz = new GameObject("CabezaAnimal").transform;
            raiz.SetParent(transform, true);
            giroRel = Quaternion.Inverse(hueso.rotation) * transform.rotation;
            desplRel = Quaternion.Inverse(hueso.rotation) * (centro - hueso.position);
            Seguir();
            Construir();
            Debug.Log("[Animal] " + Especie + (EsMech ? " (mech)" : "") + " largo=" + largo + " alto=" + alto + " ancho=" + ancho);

            // accesorios de la cabeza (sombrero, pluma…) pasan a la cabeza nueva, un poco más arriba
            var huesos = new HashSet<Transform>();
            foreach (var smr in smrs) foreach (var h in smr.bones) if (h != null) huesos.Add(h);
            var hijos = new List<Transform>();
            foreach (Transform h in hueso) if (!huesos.Contains(h)) hijos.Add(h);
            foreach (var h in hijos) { h.SetParent(raiz, true); h.position += raiz.up * ancho * Subir; }
            foreach (var h in hijos) if (h.name == "Panuelo" || h.name == "Nudo") h.gameObject.SetActive(false);

            if (!EsMech)
            {
                var cadera = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Hips) : null;
                if (cadera == null) cadera = Buscar(transform, "Hips") ?? Buscar(transform, "Abdomen");
                var torso = Buscar(transform, "Torso") ?? Buscar(transform, "Chest");
                if (Especie == "panda" && cadera != null) ConstruirCola(cadera);
                if (Especie == "abeja" && torso != null) ConstruirAlas(torso);
            }
            StartCoroutine(RetratoLuego());
        }

        static Transform Buscar(Transform t, string nombre)
        {
            if (t.name == nombre) return t;
            foreach (Transform h in t) { var r = Buscar(h, nombre); if (r != null) return r; }
            return null;
        }

        // ───────── materiales y piezas ─────────

        static Material Mat(Color c, float suave = 0.3f, float brillo = 0f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.color = c; m.SetFloat("_Smoothness", suave);
            if (brillo > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * brillo); }
            return m;
        }

        static Texture2D Tex(string n)
        {
            if (texturas.TryGetValue(n, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>("Aventura/Animales/" + n);
            texturas[n] = t; return t;
        }

        static Material Textura(string nombre, float suave, float bump, Color reserva)
        {
            var m = Mat(Color.white, suave);
            var t = Tex(nombre);
            if (t != null) { m.SetTexture("_BaseMap", t); m.mainTexture = t; }
            else m.SetColor("_BaseColor", reserva);
            var n = Tex(nombre + "_normal");
            if (n != null) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", bump); }
            return m;
        }

        static Material Transparente(Color c, float suave)
        {
            var m = Mat(c, suave);
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            return m;
        }

        static Mesh Malla(string n)
        {
            if (cache.TryGetValue(n, out var m) && m != null) return m;
            var go = Resources.Load<GameObject>("Aventura/Animales/" + n);
            var mf = go != null ? go.GetComponentInChildren<MeshFilter>() : null;
            m = mf != null ? mf.sharedMesh : null;
            cache[n] = m;
            return m;
        }

        static Transform Pieza(string n, Transform padre, Material mat, Vector3 pos, Vector3 esc, Vector3 rot)
        {
            var mesh = Malla(n);
            GameObject go;
            if (mesh != null) { go = new GameObject(n); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>(); }
            else { go = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(go.GetComponent<Collider>()); esc *= 0.8f; }
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos; go.transform.localScale = esc; go.transform.localRotation = Quaternion.Euler(rot);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        static Transform Prim(PrimitiveType t, Transform padre, Vector3 pos, Vector3 esc, Material m, Vector3? rot = null)
        {
            var go = GameObject.CreatePrimitive(t);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos; go.transform.localScale = esc;
            go.transform.localRotation = Quaternion.Euler(rot ?? Vector3.zero);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        Transform Nodo(string n, Transform padre, Vector3 pos, Vector3? rot = null)
        {
            var t = new GameObject(n).transform;
            t.SetParent(padre, false); t.localPosition = pos; t.localRotation = Quaternion.Euler(rot ?? Vector3.zero);
            return t;
        }

        // ojo cartoon: globo, iris, pupila y brillo
        void Ojo(Transform padre, Vector3 pos, float tam, float giroY, Color iris, bool pupilaHorizontal = false)
        {
            var o = Nodo("Ojo", padre, pos, new Vector3(0, giroY, 0));
            Prim(PrimitiveType.Sphere, o, Vector3.zero, new Vector3(1f, 1f, 0.8f) * tam, Mat(new Color(0.97f, 0.96f, 0.92f), 0.9f));
            Prim(PrimitiveType.Sphere, o, new Vector3(0, 0, 0.3f * tam), new Vector3(0.68f, 0.68f, 0.3f) * tam, Mat(iris, 0.9f, 0.1f));
            Prim(PrimitiveType.Sphere, o, new Vector3(0, 0, 0.42f * tam), pupilaHorizontal ? new Vector3(0.5f, 0.22f, 0.12f) * tam : new Vector3(0.36f, 0.36f, 0.12f) * tam, Mat(new Color(0.02f, 0.02f, 0.02f), 0.95f));
            Prim(PrimitiveType.Sphere, o, new Vector3(0.14f * tam, 0.16f * tam, 0.46f * tam), Vector3.one * 0.14f * tam, Mat(Color.white, 0.9f, 1.4f));
        }

        void Parpados(Material m, params Vector4[] ojos)   // xyz = posición, w = tamaño
        {
            parpados = Nodo("Parpados", cab, Vector3.zero);
            foreach (var o in ojos)
                Prim(PrimitiveType.Sphere, parpados, new Vector3(o.x, o.y + o.w * 0.28f, o.z + o.w * 0.06f), new Vector3(1.08f, 0.4f, 0.95f) * o.w, m);
            parpados.gameObject.SetActive(false);
        }

        void Boca(Vector3 pos, Vector3 tam)
        {
            boca = Nodo("Boca", cab, pos);
            Prim(PrimitiveType.Sphere, boca, Vector3.zero, tam, Mat(new Color(0.3f, 0.05f, 0.08f), 0.3f));
            Prim(PrimitiveType.Sphere, boca, new Vector3(0, -tam.y * 0.2f, tam.z * 0.15f), new Vector3(tam.x * 0.55f, tam.y * 0.4f, tam.z * 0.7f), Mat(new Color(0.95f, 0.5f, 0.55f), 0.5f));
            boca.localScale = new Vector3(1f, 0.05f, 1f);
        }

        void Construir()
        {
            cab = new GameObject("Cabeza_" + Especie).transform;
            cab.SetParent(raiz, false);
            cab.localScale = Vector3.one * ancho / transform.lossyScale.x * Factor;

            switch (Especie)
            {
                case "abeja":
                {
                    var pelo = Textura("pelo_abeja", 0.15f, 0.9f, new Color(0.98f, 0.78f, 0.12f));
                    Pieza("abeja_cabeza", cab, pelo, Vector3.zero, Vector3.one, Vector3.zero);
                    // ojos compuestos grandes a los lados, negros brillantes con reflejos
                    var compuesto = Mat(new Color(0.07f, 0.05f, 0.04f), 0.92f);
                    for (int s = 0; s < 2; s++)
                    {
                        float sx = s == 0 ? 1f : -1f;
                        var o = Pieza("abeja_ojo", cab, compuesto, new Vector3(0.33f * sx, 0.06f, 0.2f), Vector3.one, new Vector3(0, 38f * sx, -8f * sx));
                        Prim(PrimitiveType.Sphere, o, new Vector3(0.04f * sx, 0.1f, 0.1f), new Vector3(0.05f, 0.07f, 0.02f), Mat(Color.white, 0.9f, 1.3f));
                        Prim(PrimitiveType.Sphere, o, new Vector3(0.02f * sx, -0.06f, 0.11f), new Vector3(0.025f, 0.025f, 0.01f), Mat(Color.white, 0.9f, 1f));
                    }
                    Parpados(pelo, new Vector4(0.33f, 0.06f, 0.2f, 0.32f), new Vector4(-0.33f, 0.06f, 0.2f, 0.32f));
                    parpados.GetChild(0).localScale = new Vector3(0.3f, 0.14f, 0.26f); parpados.GetChild(1).localScale = new Vector3(0.3f, 0.14f, 0.26f);
                    // antenas con bolita, se mueven al andar
                    var negro = Mat(new Color(0.08f, 0.06f, 0.05f), 0.5f);
                    for (int s = 0; s < 2; s++)
                    {
                        float sx = s == 0 ? 1f : -1f;
                        var a = Nodo("Antena", cab, new Vector3(0.11f * sx, 0.36f, 0.2f), new Vector3(-25f, 0, -22f * sx));
                        Prim(PrimitiveType.Capsule, a, new Vector3(0, 0.14f, 0), new Vector3(0.035f, 0.14f, 0.035f), negro);
                        var b = Nodo("Punta", a, new Vector3(0, 0.27f, 0), new Vector3(40f, 0, 0));
                        Prim(PrimitiveType.Capsule, b, new Vector3(0, 0.1f, 0), new Vector3(0.03f, 0.1f, 0.03f), negro);
                        Prim(PrimitiveType.Sphere, b, new Vector3(0, 0.21f, 0), Vector3.one * 0.075f, negro);
                        antenas.Add(a);
                    }
                    Boca(new Vector3(0, -0.25f, 0.36f), new Vector3(0.13f, 0.08f, 0.06f));
                    // mejillas sonrosadas
                    for (int s = 0; s < 2; s++)
                        Prim(PrimitiveType.Sphere, cab, new Vector3(0.2f * (s == 0 ? 1 : -1), -0.16f, 0.33f), new Vector3(0.09f, 0.05f, 0.03f), Mat(new Color(1f, 0.55f, 0.35f), 0.3f));
                    break;
                }
                case "flamenco":
                {
                    var plumas = Textura("plumas_flamenco", 0.2f, 0.6f, new Color(0.96f, 0.5f, 0.62f));
                    Pieza("flamenco_cabeza", cab, plumas, Vector3.zero, Vector3.one, Vector3.zero);
                    var picoM = Mat(new Color(1f, 0.78f, 0.74f), 0.45f);
                    var puntaM = Mat(new Color(0.08f, 0.06f, 0.06f), 0.6f);
                    Pieza("flamenco_pico", cab, picoM, Vector3.zero, Vector3.one, Vector3.zero);
                    Pieza("flamenco_punta", cab, puntaM, Vector3.zero, Vector3.one, Vector3.zero);
                    // pico de abajo: bisagra cerca de la cara, se abre al hablar
                    boca = Nodo("PicoAbajo", cab, new Vector3(0, -0.08f, 0.26f));
                    Pieza("flamenco_pico", boca, picoM, new Vector3(0, 0.0f, -0.26f), new Vector3(0.85f, 0.55f, 0.92f), Vector3.zero);
                    Pieza("flamenco_punta", boca, puntaM, new Vector3(0, 0.0f, -0.26f), new Vector3(0.82f, 0.5f, 0.9f), Vector3.zero);
                    // ojos amarillos a los lados
                    Ojo(cab, new Vector3(0.25f, 0.1f, 0.2f), 0.13f, 55f, new Color(1f, 0.82f, 0.2f));
                    Ojo(cab, new Vector3(-0.25f, 0.1f, 0.2f), 0.13f, -55f, new Color(1f, 0.82f, 0.2f));
                    Parpados(plumas, new Vector4(0.25f, 0.1f, 0.2f, 0.14f), new Vector4(-0.25f, 0.1f, 0.2f, 0.14f));
                    // copete de plumas
                    var copete = Mat(new Color(0.98f, 0.42f, 0.56f), 0.2f);
                    for (int i = 0; i < 3; i++)
                        Prim(PrimitiveType.Capsule, cab, new Vector3((i - 1) * 0.05f, 0.42f, -0.02f - i * 0.03f), new Vector3(0.05f, 0.12f, 0.05f), copete, new Vector3(-30f - i * 15f, 0, (i - 1) * 18f));
                    break;
                }
                case "panda":
                {
                    var pelo = Textura("pelo_panda", 0.15f, 0.8f, new Color(0.74f, 0.28f, 0.1f));
                    Pieza("panda_cabeza", cab, pelo, Vector3.zero, Vector3.one, Vector3.zero);
                    var negro = Mat(new Color(0.04f, 0.03f, 0.03f), 0.9f);
                    for (int s = 0; s < 2; s++)
                    {
                        float sx = s == 0 ? 1f : -1f;
                        var o = Nodo("Ojo", cab, new Vector3(0.16f * sx, 0.04f, 0.32f), new Vector3(0, 14f * sx, 0));
                        Prim(PrimitiveType.Sphere, o, Vector3.zero, new Vector3(0.12f, 0.12f, 0.08f), negro);
                        Prim(PrimitiveType.Sphere, o, new Vector3(0.022f * sx, 0.03f, 0.035f), Vector3.one * 0.032f, Mat(Color.white, 0.9f, 1.4f));
                    }
                    Parpados(pelo, new Vector4(0.16f, 0.04f, 0.33f, 0.13f), new Vector4(-0.16f, 0.04f, 0.33f, 0.13f));
                    Prim(PrimitiveType.Sphere, cab, new Vector3(0, -0.06f, 0.43f), new Vector3(0.1f, 0.06f, 0.06f), negro);   // nariz
                    var labio = Mat(new Color(0.15f, 0.06f, 0.04f), 0.4f);
                    Prim(PrimitiveType.Capsule, cab, new Vector3(0, -0.105f, 0.43f), new Vector3(0.016f, 0.03f, 0.016f), labio);
                    Boca(new Vector3(0, -0.15f, 0.4f), new Vector3(0.1f, 0.06f, 0.05f));
                    // orejas redondas: óxido con el borde de dentro blanco
                    var fuera = Mat(new Color(0.55f, 0.2f, 0.07f), 0.15f);
                    var dentro = Mat(new Color(0.97f, 0.95f, 0.9f), 0.15f);
                    for (int s = 0; s < 2; s++)
                    {
                        float sx = s == 0 ? 1f : -1f;
                        var o = Nodo("Oreja", cab, new Vector3(0.3f * sx, 0.3f, -0.02f), new Vector3(-6f, 0, -28f * sx));
                        Pieza("panda_oreja", o, fuera, Vector3.zero, Vector3.one, Vector3.zero);
                        Pieza("panda_oreja", o, dentro, new Vector3(0, 0.025f, 0.03f), new Vector3(0.78f, 0.75f, 0.6f), Vector3.zero);
                        Pieza("panda_oreja", o, fuera, new Vector3(0, 0.02f, 0.045f), new Vector3(0.5f, 0.5f, 0.4f), Vector3.zero);
                        if (s == 0) orejaI = o; else orejaD = o;
                    }
                    break;
                }
                default:   // rana
                {
                    var piel = Textura("piel_rana", 0.55f, 0.5f, new Color(0.36f, 0.68f, 0.2f));
                    Pieza("rana_cabeza", cab, piel, Vector3.zero, Vector3.one, Vector3.zero);
                    Ojo(cab, new Vector3(0.22f, 0.27f, 0.22f), 0.21f, 14f, new Color(0.95f, 0.72f, 0.12f), true);
                    Ojo(cab, new Vector3(-0.22f, 0.27f, 0.22f), 0.21f, -14f, new Color(0.95f, 0.72f, 0.12f), true);
                    Parpados(piel, new Vector4(0.22f, 0.27f, 0.22f, 0.23f), new Vector4(-0.22f, 0.27f, 0.22f, 0.23f));
                    Boca(new Vector3(0, -0.1f, 0.4f), new Vector3(0.42f, 0.1f, 0.1f));
                    for (int s = 0; s < 2; s++)
                        Prim(PrimitiveType.Sphere, cab, new Vector3(0.3f * (s == 0 ? 1 : -1), -0.02f, 0.35f), new Vector3(0.1f, 0.06f, 0.03f), Mat(new Color(0.95f, 0.5f, 0.45f), 0.3f));
                    break;
                }
            }
            foreach (var r in cab.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        void ConstruirCola(Transform cadera)
        {
            var rojo = Mat(new Color(0.72f, 0.27f, 0.09f), 0.15f);
            var claro = Mat(new Color(0.93f, 0.6f, 0.33f), 0.15f);
            var oscuro = Mat(new Color(0.3f, 0.1f, 0.04f), 0.15f);
            float esc = ancho / transform.lossyScale.x;
            var colaBase = new GameObject("Cola").transform;
            colaBase.SetParent(cadera, false);
            colaBase.localScale = Vector3.one * (transform.lossyScale.x / Mathf.Max(0.0001f, cadera.lossyScale.x));
            colaBase.position = cadera.position - transform.forward * 0.4f * esc - transform.up * 0.08f * esc;
            colaBase.rotation = Quaternion.LookRotation(-transform.forward + transform.up * 0.3f, transform.up);
            var padre = colaBase; int n = 8;
            for (int i = 0; i < n; i++)
            {
                var seg = Nodo("Seg" + i, padre, i == 0 ? Vector3.zero : Vector3.forward * 0.14f * esc);
                float g = Mathf.Lerp(0.2f, 0.16f, i / (float)(n - 1)) * esc;
                if (i == n - 1) g *= 0.8f;
                Prim(PrimitiveType.Sphere, seg, Vector3.forward * 0.07f * esc, new Vector3(g, g, 0.2f * esc), i == n - 1 ? oscuro : (i % 2 == 0 ? rojo : claro));
                cola.Add(seg); padre = seg;
            }
        }

        void ConstruirAlas(Transform torso)
        {
            var mat = Transparente(new Color(0.85f, 0.95f, 1f, 0.35f), 0.95f);
            float esc = ancho / transform.lossyScale.x;
            var b = new GameObject("Alas").transform;
            b.SetParent(torso, false);
            b.localScale = Vector3.one * (transform.lossyScale.x / Mathf.Max(0.0001f, torso.lossyScale.x));
            b.position = torso.position - transform.forward * 0.45f * ancho + transform.up * 0.25f * ancho;
            b.rotation = transform.rotation;
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? 1f : -1f;
                var a = Nodo("Ala", b, new Vector3(0.08f * sx * esc, 0, 0), new Vector3(0, 0, -50f * sx));
                Pieza("abeja_ala", a, mat, Vector3.zero, Vector3.one * esc * 0.9f, new Vector3(0, 25f * sx, 0));
                Pieza("abeja_ala", a, mat, new Vector3(0, -0.12f * esc, 0), Vector3.one * esc * 0.6f, new Vector3(0, 25f * sx, -35f * sx));
                alas.Add(a);
            }
        }

        // ───────── cada fotograma ─────────

        void Seguir() => raiz.SetPositionAndRotation(hueso.position + hueso.rotation * desplRel, hueso.rotation * giroRel);

        void LateUpdate()
        {
            if (hueso == null || raiz == null) return;
            hueso.localScale = Vector3.one * 0.001f;
            Seguir();
            float t = Time.time, dt = Time.deltaTime;

            proxParpadeo -= dt;
            if (proxParpadeo <= 0f) { parpadeo = 0.13f; proxParpadeo = Random.Range(2f, 5.5f); }
            parpadeo = Mathf.Max(0f, parpadeo - dt);
            if (parpados != null) parpados.gameObject.SetActive(parpadeo > 0f);

            bool habla = pe != null && DialogoUI.Activo && Time.unscaledTime < DialogoUI.HablaHasta &&
                         ((DialogoUI.Hablando == "PROTA" && Reparto.Prota != null && Reparto.Prota.Id == pe.Id) || DialogoUI.Hablando == pe.Id.ToUpper());
            float abre = habla ? 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 13f)) * (0.6f + 0.4f * Mathf.Sin(t * 3.3f)) : 0f;
            if (boca != null)
            {
                if (Especie == "flamenco")
                    boca.localRotation = Quaternion.Slerp(boca.localRotation, Quaternion.Euler(abre * 16f, 0, 0), dt * 18f);
                else
                {
                    var e = boca.localScale;
                    float y = Mathf.Lerp(e.y, Mathf.Max(0.05f, abre), dt * 18f);
                    boca.localScale = new Vector3(1f, y, 1f);
                    boca.gameObject.SetActive(y > 0.1f);
                }
            }

            for (int i = 0; i < antenas.Count; i++)
            {
                float sx = i == 0 ? 1f : -1f;
                antenas[i].localRotation = Quaternion.Euler(-25f + Mathf.Sin(t * 2.3f + i) * 7f, 0, -22f * sx + Mathf.Sin(t * 1.7f + i * 2f) * 6f);
            }
            for (int i = 0; i < alas.Count; i++)
            {
                float sx = i == 0 ? 1f : -1f;
                float aleteo = Mathf.Sin(t * (habla ? 60f : 9f)) * (habla ? 12f : 8f);
                alas[i].localRotation = Quaternion.Euler(0, aleteo * sx, -50f * sx);
            }

            proxOreja -= dt;
            if (proxOreja <= 0f) { oreja = 1f; proxOreja = Random.Range(3f, 7f); }
            oreja = Mathf.MoveTowards(oreja, 0f, dt * 2.2f);
            float tic = Mathf.Sin(oreja * Mathf.PI) * 14f;
            if (orejaI != null) orejaI.localRotation = Quaternion.Euler(-6f - tic * 0.3f, -tic, -28f);
            if (orejaD != null) orejaD.localRotation = Quaternion.Euler(-6f, Mathf.Sin(t * 0.7f) * 3f, 28f);

            for (int i = 0; i < cola.Count; i++)
            {
                float a = Mathf.Sin(t * 1.4f - i * 0.5f) * (4f + i * 1.6f);
                float baja = i == 0 ? 0f : 6f + Mathf.Sin(t * 0.9f - i * 0.4f) * 3f;   // cola gruesa que cuelga un poco
                cola[i].localRotation = Quaternion.Euler(baja, a, 0);
            }
        }

        // ───────── retrato para los diálogos ─────────

        IEnumerator RetratoLuego()
        {
            yield return null; yield return null;
            if (pe == null || string.IsNullOrEmpty(pe.Id)) yield break;
            var sp = HacerRetrato();
            Reparto.RetratoExtra[pe.Id] = sp;
#if UNITY_EDITOR
            try { System.IO.File.WriteAllBytes(Application.dataPath + "/../Logs/retrato_" + pe.Id + ".png", sp.texture.EncodeToPNG()); } catch { }
#endif
        }

        Sprite HacerRetrato()
        {
            const int capa = 28, an = 512, al = 640;
            var rends = GetComponentsInChildren<Renderer>();
            var capas = new int[rends.Length]; var activos = new bool[rends.Length];
            for (int i = 0; i < rends.Length; i++) { capas[i] = rends[i].gameObject.layer; activos[i] = rends[i].enabled; rends[i].gameObject.layer = capa; if (rends[i].transform.IsChildOf(raiz)) rends[i].enabled = true; }
            if (parpados != null) parpados.gameObject.SetActive(false);
            var camGo = new GameObject("CamRetratoAnimal");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false; cam.cullingMask = 1 << capa;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Especie switch
            {
                "abeja" => new Color(0.32f, 0.24f, 0.1f), "flamenco" => new Color(0.16f, 0.3f, 0.36f),
                "panda" => new Color(0.18f, 0.28f, 0.2f), _ => new Color(0.28f, 0.2f, 0.32f)
            };
            cam.fieldOfView = 24f; cam.nearClipPlane = 0.02f; cam.farClipPlane = 60f;
            var cara = raiz.position;
            float d = ancho * Factor * 5.6f;
            var dir = (transform.forward + transform.right * 0.2f).normalized;
            camGo.transform.position = cara + dir * d - transform.up * ancho * 0.1f;
            camGo.transform.LookAt(cara - transform.up * ancho * 0.08f);
            var luz = new GameObject("LuzRetratoAnimal").AddComponent<Light>();
            luz.type = LightType.Directional; luz.intensity = 1.2f; luz.color = new Color(1f, 0.95f, 0.88f); luz.cullingMask = 1 << capa;
            luz.transform.rotation = Quaternion.LookRotation(cara - camGo.transform.position - transform.up * ancho * 2f);
            var rt = new RenderTexture(an, al, 24);
            cam.targetTexture = rt; cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(an, al, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, an, al), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); Destroy(rt);
            Destroy(camGo); Destroy(luz.gameObject);
            for (int i = 0; i < rends.Length; i++) { rends[i].gameObject.layer = capas[i]; rends[i].enabled = activos[i]; }
            return Sprite.Create(tex, new Rect(0, 0, an, al), new Vector2(0.5f, 0.5f));
        }
    }
}
