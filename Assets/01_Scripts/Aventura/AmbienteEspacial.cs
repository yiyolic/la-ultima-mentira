using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LUM
{
    /// <summary>
    /// Remodelación del ambiente de las escenas al aire libre (Inicio, Puerto Chatarra y el Abismo):
    ///  · cielo de nebulosa con vía láctea (en vez del negro plano),
    ///  · suelo con dunas suaves y bordes que se rompen en acantilados hacia el vacío,
    ///  · cordillera de rocas en el horizonte y asteroides flotando que giran despacio,
    ///  · en el puerto, el muelle pasa a ser de tablones de verdad, con vigas, pilotes que cuelgan al vacío y barandilla de cuerda.
    /// No cambia colisiones ni caminos: el suelo jugable sigue igual de plano donde se camina.
    /// </summary>
    public static class AmbienteEspacial
    {
        static Material cielo, roca, rocaOscura;
        static readonly List<Mesh> asteroides = new List<Mesh>();

        public static void Aplicar()
        {
            string esc = SceneManager.GetActiveScene().name;
            bool inicio = esc == Aventura.EscInicio, puerto = esc == Aventura.EscIntro, abismo = esc == Aventura.EscAbismo;
            if (!inicio && !puerto && !abismo) return;
            if (GameObject.Find("AmbienteEspacial") != null) return;
            var raiz = new GameObject("AmbienteEspacial").transform;

            Cielo(inicio ? new Color(0.95f, 0.85f, 1f) : puerto ? new Color(0.85f, 0.8f, 1f) : new Color(1f, 0.75f, 0.95f), abismo ? 1.15f : 1f);
            var rnd = new System.Random(esc.Length * 31 + 7);

            // planetas lejanos: la niebla los dejaba como discos negros; ahora están pintados en el cielo
            var ojo = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                bool planeta = r.name.StartsWith("Planet") || (r.transform.parent != null && r.transform.parent.name.StartsWith("Planet"));
                if (planeta && (r.bounds.center - ojo).magnitude > 150f) r.enabled = false;
            }

            // suelos: dunas y acantilados en los bordes
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (r.name == "Suelo" && r.GetComponent<MeshFilter>() != null) Dunas(r, raiz, puerto ? 0.12f : 0.35f, rnd);

            if (inicio) Cordillera(raiz, Vector3.zero, 95f, 150f, 11f, 60, rnd);
            // el puerto está al borde del vacío: sin cordillera, sólo asteroides
            if (abismo) Cordillera(raiz, new Vector3(60, -60, 0), 170f, 240f, 40f, 40, rnd);

            // asteroides
            var c = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            if (inicio) Asteroides(raiz, new Vector3(0, 60, 110), new Vector3(200, 40, 70), 22, 2f, 8f, rnd);
            if (puerto) { Asteroides(raiz, new Vector3(0, -48, 55), new Vector3(110, 26, 70), 30, 1.2f, 7f, rnd); Asteroides(raiz, new Vector3(0, 50, 80), new Vector3(160, 30, 60), 16, 3f, 12f, rnd); }
            if (abismo)
            {
                // lejos del camino: muy abajo, y una franja alta al fondo
                Asteroides(raiz, new Vector3(110, -75, 40), new Vector3(260, 40, 140), 34, 2f, 10f, rnd);
                Asteroides(raiz, new Vector3(110, 55, 95), new Vector3(260, 40, 50), 14, 5f, 14f, rnd);
                // la guarida del león es oscura: allí no se ve el cielo
                raiz.gameObject.AddComponent<ZonaOscura>().DesdeX = 240f;
            }

            if (puerto)
            {
                var muelle = GameObject.Find("Muelle");
                if (muelle != null) Muelle(muelle.transform, raiz, rnd);
            }
        }

        // ───────── cielo ─────────

        static void Cielo(Color tinte, float exposicion)
        {
            var tex = Resources.Load<Texture2D>("Remodelacion/cielo_nebulosa");
            var sh = Shader.Find("Skybox/Panoramic");
            if (tex == null || sh == null) return;
            if (cielo == null) cielo = new Material(sh);
            cielo.SetTexture("_MainTex", tex);
            cielo.SetColor("_Tint", tinte);
            cielo.SetFloat("_Exposure", exposicion * 1.25f);
            cielo.SetFloat("_Rotation", 40f);
            if (cielo.HasProperty("_Mapping")) cielo.SetFloat("_Mapping", 1f);
            if (cielo.HasProperty("_ImageType")) cielo.SetFloat("_ImageType", 0f);
            RenderSettings.skybox = cielo;
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (!cam.orthographic && cam.targetTexture == null) cam.clearFlags = CameraClearFlags.Skybox;
        }

        // ───────── materiales ─────────

        static Material Roca(bool oscura)
        {
            if (oscura && rocaOscura != null) return rocaOscura;
            if (!oscura && roca != null) return roca;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var c = oscura ? new Color(0.24f, 0.2f, 0.3f) : new Color(0.55f, 0.48f, 0.62f);
            m.SetColor("_BaseColor", c); m.color = c;
            var t = Resources.Load<Texture2D>("Remodelacion/roca"); var n = Resources.Load<Texture2D>("Remodelacion/roca_n");
            if (t != null) { m.SetTexture("_BaseMap", t); m.SetTextureScale("_BaseMap", Vector2.one * 3f); }
            if (n != null) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", 1.2f); m.SetTextureScale("_BumpMap", Vector2.one * 3f); }
            m.SetFloat("_Smoothness", 0.12f);
            // un poco de luz propia (el reflejo de la nebulosa) para que no sean manchas negras a contraluz
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", oscura ? new Color(0.04f, 0.03f, 0.06f) : new Color(0.07f, 0.05f, 0.11f));
            if (oscura) rocaOscura = m; else roca = m;
            return m;
        }

        static Material Madera(Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.color = c;
            var t = Resources.Load<Texture2D>("Remodelacion/madera"); var n = Resources.Load<Texture2D>("Remodelacion/madera_n");
            if (t != null) m.SetTexture("_BaseMap", t);
            if (n != null) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", 1f); }
            m.SetFloat("_Smoothness", 0.22f);
            return m;
        }

        // ───────── ruido ─────────

        static float Ruido(float x, float y) => Mathf.PerlinNoise(x + 37.1f, y + 91.7f);
        static float Fbm(float x, float y)
        {
            float s = 0, a = 0.5f, t = 0;
            for (int o = 0; o < 4; o++) { s += a * Ruido(x, y); t += a; x *= 2.03f; y *= 2.03f; a *= 0.5f; }
            return s / t;
        }

        // ───────── suelo ─────────

        /// <summary>Cambia la imagen del suelo plano por una malla con dunas lejos del centro y bordes de acantilado.
        /// La colisión original (plana) se queda igual.</summary>
        static void Dunas(MeshRenderer suelo, Transform raiz, float alturaDunas, System.Random rnd)
        {
            var t = suelo.transform;
            var b = suelo.bounds;
            float ax = b.size.x, az = b.size.z;
            if (ax < 10f || az < 10f) return;
            int nx = Mathf.Clamp((int)(ax / 0.7f), 40, 200), nz = Mathf.Clamp((int)(az / 0.7f), 40, 200);
            float borde = 7f;   // el acantilado sale más allá del borde
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            int cols = nx + 1 + 4, filas = nz + 1 + 4;
            float y0 = b.max.y;
            for (int j = 0; j < filas; j++)
                for (int i = 0; i < cols; i++)
                {
                    // dos anillos extra por fuera para el acantilado
                    float fx = (i - 2) / (float)nx, fz = (j - 2) / (float)nz;
                    float x = b.min.x + Mathf.Clamp01(fx) * ax, z = b.min.z + Mathf.Clamp01(fz) * az;
                    float fuera = Mathf.Max(Mathf.Max(-fx, fx - 1f) * nx, Mathf.Max(-fz, fz - 1f) * nz);   // 0 dentro; 1–2 en los anillos
                    // distancia al borde, normalizada (0 en el borde, 1 en el centro)
                    float dBorde = Mathf.Min(Mathf.Min(x - b.min.x, b.max.x - x), Mathf.Min(z - b.min.z, b.max.z - z));
                    float k = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(dBorde / 12f));            // sube cerca del borde
                    float lejos = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Vector2.Distance(new Vector2(x, z), new Vector2(b.center.x, b.center.z)) - 14f) / 20f));
                    float h = (Fbm(x * 0.06f, z * 0.06f) - 0.45f) * alturaDunas * 2f * lejos + k * alturaDunas * 3f * Fbm(x * 0.15f, z * 0.15f);
                    float ruidoBorde = (Fbm(x * 0.2f + 5, z * 0.2f) - 0.5f) * 1.6f;
                    var p = new Vector3(x, y0 + Mathf.Max(0f, h) - 0.02f, z);
                    if (fuera > 0.5f)
                    {
                        // acantilado: el borde se dobla hacia abajo y hacia fuera, mordido por el ruido
                        var hacia = new Vector3(fx < 0 ? -1 : fx > 1 ? 1 : 0, 0, fz < 0 ? -1 : fz > 1 ? 1 : 0).normalized;
                        p += hacia * (fuera * 1.2f + ruidoBorde) + Vector3.down * (fuera * borde * 0.9f + ruidoBorde * 2f);
                    }
                    v.Add(p);
                    uv.Add(new Vector2((x - b.min.x) / ax, (z - b.min.z) / az) + new Vector2(0, -p.y * 0.02f));
                }
            for (int j = 0; j < filas - 1; j++)
                for (int i = 0; i < cols - 1; i++)
                {
                    int a = j * cols + i;
                    tri.Add(a); tri.Add(a + cols); tri.Add(a + 1);
                    tri.Add(a + 1); tri.Add(a + cols); tri.Add(a + cols + 1);
                }
            var m = new Mesh { name = "SueloDunas" };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            var go = new GameObject("SueloDunas");
            go.transform.SetParent(raiz, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            // el mismo material del suelo, con la repetición pasada a la malla entera
            var mat = new Material(suelo.sharedMaterial);
            mr.sharedMaterial = mat;
            mr.receiveShadows = true;
            suelo.enabled = false;   // la colisión sigue en el suelo original
            // rocas sueltas sobre el borde del acantilado
            for (int k = 0; k < 26; k++)
            {
                float s = (float)rnd.NextDouble();
                Vector3 p; int lado = rnd.Next(4);
                p = lado switch
                {
                    0 => new Vector3(Mathf.Lerp(b.min.x, b.max.x, s), y0, b.min.z + 1.2f),
                    1 => new Vector3(Mathf.Lerp(b.min.x, b.max.x, s), y0, b.max.z - 1.2f),
                    2 => new Vector3(b.min.x + 1.2f, y0, Mathf.Lerp(b.min.z, b.max.z, s)),
                    _ => new Vector3(b.max.x - 1.2f, y0, Mathf.Lerp(b.min.z, b.max.z, s)),
                };
                if (Mathf.Abs(p.x) < 5f && p.z > b.max.z - 3f) continue;   // no tapar la entrada del muelle
                Piedra(raiz, p, 0.5f + 1.6f * (float)rnd.NextDouble(), rnd, false);
            }
        }

        // ───────── rocas, cordillera y asteroides ─────────

        static Mesh Asteroide(int semilla)
        {
            // icosfera deformada con ruido 3D
            var m = Esfera(3);
            var v = m.vertices;
            var r = new System.Random(semilla);
            float ox = (float)r.NextDouble() * 50, oy = (float)r.NextDouble() * 50;
            var esc = new Vector3(0.8f + (float)r.NextDouble() * 0.5f, 0.6f + (float)r.NextDouble() * 0.4f, 0.8f + (float)r.NextDouble() * 0.5f);
            for (int i = 0; i < v.Length; i++)
            {
                var d = v[i].normalized;
                float n = Fbm(d.x * 1.6f + ox + d.z, d.y * 1.6f + oy - d.z * 0.7f);
                float crater = Mathf.Max(0f, Ruido(d.x * 3.1f + oy, d.z * 3.1f + d.y + ox) - 0.72f) * 1.6f;
                v[i] = Vector3.Scale(d * (0.75f + n * 0.55f - crater), esc);
            }
            m.vertices = v;
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            // coordenadas de textura esféricas
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++) { var d = v[i].normalized; uv[i] = new Vector2(Mathf.Atan2(d.x, d.z) / (2 * Mathf.PI) + 0.5f, d.y * 0.5f + 0.5f); }
            m.uv = uv;
            m.RecalculateTangents();
            return m;
        }

        static Mesh Esfera(int sub)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3> { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
            var f = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            for (int s = 0; s < sub; s++)
            {
                var medio = new Dictionary<long, int>(); var nf = new List<int>();
                int M(int a, int b) { long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; if (!medio.TryGetValue(k, out int i)) { i = v.Count; v.Add(((v[a] + v[b]) * 0.5f).normalized); medio[k] = i; } return i; }
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2]; int ab = M(a, b), bc = M(b, c), ca = M(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(f, 0);
            return m;
        }

        static Mesh MallaAsteroide(System.Random rnd)
        {
            while (asteroides.Count < 6) asteroides.Add(Asteroide(asteroides.Count * 13 + 5));
            return asteroides[rnd.Next(asteroides.Count)];
        }

        static Transform Piedra(Transform raiz, Vector3 pos, float tam, System.Random rnd, bool oscura)
        {
            var go = new GameObject("Roca");
            go.transform.SetParent(raiz, false);
            go.AddComponent<MeshFilter>().sharedMesh = MallaAsteroide(rnd);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Roca(oscura);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 360f);
            go.transform.localScale = Vector3.one * tam;
            return go.transform;
        }

        /// <summary>Anillo de picos rocosos en el horizonte, que la niebla aclara.</summary>
        static void Cordillera(Transform raiz, Vector3 centro, float r0, float r1, float alto, int n, System.Random rnd)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (i + (float)rnd.NextDouble() * 0.6f) / n * Mathf.PI * 2f;
                float r = Mathf.Lerp(r0, r1, (float)rnd.NextDouble());
                var p = centro + new Vector3(Mathf.Sin(a) * r, -alto * 0.35f, Mathf.Cos(a) * r);
                var pico = Piedra(raiz, p, 1f, rnd, true);
                float h = alto * (0.6f + (float)rnd.NextDouble() * 0.9f);
                pico.localScale = new Vector3(h * (0.45f + (float)rnd.NextDouble() * 0.4f), h * 1.3f, h * (0.45f + (float)rnd.NextDouble() * 0.4f));
                pico.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                pico.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        static void Asteroides(Transform raiz, Vector3 centro, Vector3 caja, int n, float tMin, float tMax, System.Random rnd)
        {
            for (int i = 0; i < n; i++)
            {
                var p = centro + new Vector3(((float)rnd.NextDouble() - 0.5f) * caja.x, ((float)rnd.NextDouble() - 0.5f) * caja.y, ((float)rnd.NextDouble() - 0.5f) * caja.z);
                float t = Mathf.Lerp(tMin, tMax, Mathf.Pow((float)rnd.NextDouble(), 2f));
                var a = Piedra(raiz, p, t, rnd, false);
                a.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var g = a.gameObject.AddComponent<Flotar>();
                g.Giro = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * 14f;
                g.Vaiven = 0.3f + (float)rnd.NextDouble() * 0.8f; g.Fase = (float)rnd.NextDouble() * 6f;
            }
        }

        /// <summary>Más allá de cierta X (la guarida del león) el cielo se apaga y vuelve la oscuridad.</summary>
        public class ZonaOscura : MonoBehaviour
        {
            public float DesdeX = 240f;
            bool oscuro;
            void LateUpdate()
            {
                var cam = Camera.main; if (cam == null) return;
                bool dentro = cam.transform.position.x > DesdeX;
                if (dentro == oscuro) return;
                oscuro = dentro;
                cam.clearFlags = dentro ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
                cam.backgroundColor = new Color(0.01f, 0.005f, 0.02f);
                foreach (Transform t in transform) if (t.GetComponent<Flotar>() != null || t.name == "Roca") t.gameObject.SetActive(!dentro);
            }
        }

        public class Flotar : MonoBehaviour
        {
            public Vector3 Giro; public float Vaiven, Fase; Vector3 base0;
            void Start() { base0 = transform.position; }
            void Update()
            {
                transform.Rotate(Giro * Time.deltaTime, Space.World);
                transform.position = base0 + Vector3.up * Mathf.Sin(Time.time * 0.35f + Fase) * Vaiven;
            }
        }

        // ───────── muelle del puerto ─────────

        static void Muelle(Transform muelle, Transform raiz, System.Random rnd)
        {
            var r = muelle.GetComponent<MeshRenderer>();
            if (r == null) return;
            var b = r.bounds;   // la caja original sigue siendo la colisión
            r.enabled = false;
            var dueña = new GameObject("MuelleNuevo").transform; dueña.SetParent(raiz, false);
            var tablaM = new[] { Madera(new Color(0.55f, 0.38f, 0.26f)), Madera(new Color(0.48f, 0.32f, 0.22f)), Madera(new Color(0.6f, 0.44f, 0.3f)) };
            var vigaM = Madera(new Color(0.3f, 0.2f, 0.14f));
            var cuerdaM = new Material(Shader.Find("Universal Render Pipeline/Lit")); cuerdaM.SetColor("_BaseColor", new Color(0.62f, 0.52f, 0.36f)); cuerdaM.SetFloat("_Smoothness", 0.1f);
            var hierro = new Material(Shader.Find("Universal Render Pipeline/Lit")); hierro.SetColor("_BaseColor", new Color(0.2f, 0.2f, 0.22f)); hierro.SetFloat("_Metallic", 0.8f); hierro.SetFloat("_Smoothness", 0.5f);
            float top = b.max.y;
            // tablones atravesados, cada uno un poco distinto
            float paso = 0.42f;
            for (float z = b.min.z + paso * 0.5f; z < b.max.z; z += paso)
            {
                float alto = 0.06f + (float)rnd.NextDouble() * 0.02f;
                var tabla = Caja(dueña, new Vector3(b.center.x + ((float)rnd.NextDouble() - 0.5f) * 0.08f, top - alto * 0.5f + (float)rnd.NextDouble() * 0.015f, z),
                                 new Vector3(b.size.x * (0.97f + (float)rnd.NextDouble() * 0.05f), alto, paso - 0.04f), tablaM[rnd.Next(3)]);
                tabla.localRotation = Quaternion.Euler(((float)rnd.NextDouble() - 0.5f) * 1.2f, ((float)rnd.NextDouble() - 0.5f) * 1.5f, ((float)rnd.NextDouble() - 0.5f) * 0.8f);
                // clavos
                foreach (var sx in new[] { -0.45f, 0.45f })
                    Caja(dueña, new Vector3(b.center.x + sx * b.size.x, top + 0.005f, z), new Vector3(0.04f, 0.01f, 0.04f), hierro);
            }
            // vigas laterales y travesaños debajo
            foreach (var sx in new[] { -1f, 1f })
                Caja(dueña, new Vector3(b.center.x + sx * (b.size.x * 0.5f - 0.1f), top - 0.25f, b.center.z), new Vector3(0.25f, 0.35f, b.size.z), vigaM);
            // pilotes que cuelgan al vacío, con barandilla de cuerda entre ellos
            Vector3? previo0 = null, previo1 = null;
            for (float z = b.min.z + 0.4f; z <= b.max.z + 0.01f; z += 3f)
            {
                for (int s = 0; s < 2; s++)
                {
                    float x = b.center.x + (s == 0 ? -1f : 1f) * (b.size.x * 0.5f + 0.12f);
                    float largo = 5f + (float)rnd.NextDouble() * 3f;
                    var pil = Cilindro(dueña, new Vector3(x, top + 1.1f - largo * 0.5f, z), 0.26f, largo, vigaM);
                    pil.localRotation = Quaternion.Euler(((float)rnd.NextDouble() - 0.5f) * 3f, 0, ((float)rnd.NextDouble() - 0.5f) * 3f);
                    Cilindro(dueña, new Vector3(x, top + 1.12f, z), 0.3f, 0.06f, hierro);   // remate
                    var poste = new Vector3(x, top + 0.95f, z);
                    var previo = s == 0 ? previo0 : previo1;
                    if (previo.HasValue) Cuerda(dueña, previo.Value, poste, cuerdaM);
                    if (s == 0) previo0 = poste; else previo1 = poste;
                }
            }
            foreach (var x in dueña.GetComponentsInChildren<MeshRenderer>()) { x.receiveShadows = true; x.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
        }

        static Transform Caja(Transform padre, Vector3 pos, Vector3 esc, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false); go.transform.position = pos; go.transform.localScale = esc;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        static Transform Cilindro(Transform padre, Vector3 pos, float grosor, float largo, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false); go.transform.position = pos; go.transform.localScale = new Vector3(grosor, largo * 0.5f, grosor);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        /// <summary>Cuerda colgando entre dos postes (catenaria hecha de tramos).</summary>
        static void Cuerda(Transform padre, Vector3 a, Vector3 b, Material m)
        {
            const int n = 8;
            Vector3 P(float t) => Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.28f;
            for (int i = 0; i < n; i++)
            {
                var p0 = P(i / (float)n); var p1 = P((i + 1) / (float)n);
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(padre, false);
                go.transform.position = (p0 + p1) * 0.5f;
                go.transform.up = (p1 - p0).normalized;
                go.transform.localScale = new Vector3(0.05f, Vector3.Distance(p0, p1) * 0.5f, 0.05f);
                go.GetComponent<Renderer>().sharedMaterial = m;
            }
        }
    }
}
