using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LUM
{
    /// <summary>
    /// Remodelación de todos los objetos descargados (kit espacial, kits Kenney y texturas «Retro») en todas las escenas,
    /// sin tocar los archivos originales:
    ///  · Los modelos de paleta (un color plano por cara) se rehacen: cada color pasa a ser un material de verdad
    ///    (roca, hoja, corteza, madera, piedra, metal…) con textura y relieve, y con coordenadas de textura nuevas.
    ///  · Las formas orgánicas (rocas, árboles, arbustos, plantas, planetas) se suavizan y subdividen, y las rocas
    ///    reciben relieve propio: dejan de verse como bloques de polígonos.
    ///  · Las texturas Retro de 64 px se cambian por versiones de 512 px con mapa de relieve.
    ///  · La escena recibe luz ambiental en degradado, sombras suaves, un ajuste de color y polvo flotando en el aire.
    /// Se aplica al cargar cada escena y vigila lo que aparece después (personajes, cajas, premios…).
    /// </summary>
    public static class Remodelacion
    {
        public static bool Activa = true;

        static readonly Dictionary<Mesh, Resultado> mallas = new Dictionary<Mesh, Resultado>();
        static readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
        static readonly Dictionary<Material, Material> retro = new Dictionary<Material, Material>();
        static readonly Dictionary<Texture, Color32[]> pixeles = new Dictionary<Texture, Color32[]>();
        static readonly Dictionary<string, Texture2D> texturas = new Dictionary<string, Texture2D>();
        static readonly HashSet<MeshRenderer> hechos = new HashSet<MeshRenderer>();

        class Resultado { public Mesh Malla; public string[] Claves; public Color[] Colores; public string[] Categorias; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            SceneManager.sceneLoaded += (s, m) => { hechos.Clear(); Aplicar(true); };
            var go = new GameObject("RemodelacionVigia");
            Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideInHierarchy;
            go.AddComponent<Vigia>();
            Aplicar(true);
        }

        class Vigia : MonoBehaviour
        {
            float prox;
            void Update()
            {
                if (Time.unscaledTime < prox) return;
                prox = Time.unscaledTime + 1.2f;
                Aplicar(false);
            }
        }

        public static void Aplicar(bool escenaNueva)
        {
            if (!Activa) return;
            int n = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r == null || !hechos.Add(r)) continue;
                try { if (Rehacer(r)) n++; } catch (System.Exception e) { Debug.LogWarning("[Remodelación] " + r.name + ": " + e.Message); }
            }
            if (escenaNueva) Ambiente();
            Polvo();
            if (escenaNueva || n > 0) Debug.Log("[Remodelación] " + SceneManager.GetActiveScene().name + ": " + n + " objetos mejorados");
        }

        // ───────── texturas ─────────

        static Texture2D Tex(string ruta)
        {
            if (texturas.TryGetValue(ruta, out var t)) return t;
            t = Resources.Load<Texture2D>("Remodelacion/" + ruta);
            texturas[ruta] = t;
            return t;
        }

        static bool EsAtlas(Material m)
        {
            if (m == null) return false;
            var t = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : m.mainTexture;
            if (t == null) return false;
            string n = t.name.ToLowerInvariant();
            return n == "atlas" || n.StartsWith("atlas") || n == "colormap";
        }

        static Color32[] Pixeles(Texture t, out int w, out int h)
        {
            w = t.width; h = t.height;
            if (pixeles.TryGetValue(t, out var p)) return p;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(t, rt);
            RenderTexture.active = rt;
            var tx = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tx.ReadPixels(new Rect(0, 0, w, h), 0, 0); tx.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            p = tx.GetPixels32();
            Object.Destroy(tx);
            pixeles[t] = p;
            return p;
        }

        // ───────── objetos ─────────

        static readonly string[] Organicos = { "rock", "tree", "bush", "plant", "grass", "planet", "stone", "patch", "mushroom", "crystal", "lava", "roca", "arbol", "arbusto", "planta" };
        static readonly string[] Maderas = { "wood", "barrel", "chest", "table", "chair", "fence", "bridge", "ladder", "tent", "structure", "support", "crate", "shelf", "stall", "cart", "floor", "plank", "door", "gate", "banner", "coin" };

        static bool Contiene(string n, string[] l) { foreach (var x in l) if (n.Contains(x)) return true; return false; }

        static string NombreModelo(Transform t)
        {
            // el nombre útil suele estar en el objeto o en su padre (las instancias del FBX se llaman «Modelo»)
            var mf = t.GetComponent<MeshFilter>();
            string n = (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name + " " : "") + t.name + " " + (t.parent != null ? t.parent.name : "");
            return n.ToLowerInvariant();
        }

        static bool Rehacer(MeshRenderer r)
        {
            if (r.GetComponentInParent<PersonajeEspacio>() != null) return false;   // los personajes tienen su propio rediseño
            var mats = r.sharedMaterials;
            if (mats.Length == 0) return false;

            // 1) texturas Retro: versión HD con relieve
            bool cambioRetro = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = Retro(mats[i]);
                if (m != null && m != mats[i]) { mats[i] = m; cambioRetro = true; }
            }
            if (cambioRetro) { r.sharedMaterials = mats; return true; }

            // 2) modelos de paleta
            bool todosAtlas = true;
            foreach (var m in mats) if (!EsAtlas(m)) { todosAtlas = false; break; }
            if (!todosAtlas) return false;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return false;
            if (mf.sharedMesh.name.EndsWith("_remodelado")) return false;

            var src = mf.sharedMesh;
            if (!mallas.TryGetValue(src, out var res))
            {
                string nombre = NombreModelo(r.transform);
                bool kenney = mats[0].GetTexture("_BaseMap") != null && mats[0].GetTexture("_BaseMap").name.ToLowerInvariant() == "colormap";
                res = Procesar(src, mats[0], nombre, kenney);
                mallas[src] = res;
            }
            if (res == null) return false;
            var nuevos = new Material[res.Claves.Length];
            bool brilla = mats[0].IsKeywordEnabled("_EMISSION");
            for (int i = 0; i < nuevos.Length; i++) nuevos[i] = MaterialDe(res.Categorias[i], res.Colores[i], brilla, mats[0]);
            mf.sharedMesh = res.Malla;
            r.sharedMaterials = nuevos;
            return true;
        }

        static Material Retro(Material m)
        {
            if (m == null) return null;
            if (retro.TryGetValue(m, out var hecho)) return hecho;
            Material nuevo = null;
            var t = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
            if (t != null)
            {
                var hd = Tex("Retro/" + t.name);
                if (hd != null)
                {
                    nuevo = new Material(m) { name = m.name + "_HD" };
                    nuevo.SetTexture("_BaseMap", hd); nuevo.mainTexture = hd;
                    nuevo.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap")); nuevo.SetTextureOffset("_BaseMap", m.GetTextureOffset("_BaseMap"));
                    var nm = Tex("Retro/" + t.name + "_n");
                    if (nm != null)
                    {
                        nuevo.EnableKeyword("_NORMALMAP"); nuevo.SetTexture("_BumpMap", nm); nuevo.SetFloat("_BumpScale", 1.1f);
                        nuevo.SetTextureScale("_BumpMap", m.GetTextureScale("_BaseMap"));
                    }
                    string n = t.name;
                    float suave = n.Contains("water") ? 0.85f : n.Contains("tiles") ? 0.45f : n.Contains("stone") || n.Contains("brick") || n.Contains("rock") ? 0.18f : 0.25f;
                    if (nuevo.HasProperty("_Smoothness")) nuevo.SetFloat("_Smoothness", Mathf.Max(suave, Mathf.Min(m.GetFloat("_Smoothness"), suave + 0.2f)));
                }
            }
            retro[m] = nuevo;
            if (nuevo != null) retro[nuevo] = nuevo;
            return nuevo;
        }

        // ───────── categorías y materiales ─────────

        static string Categoria(string nombre, Color c, bool kenney, bool organico)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            bool brillante = v > 0.85f && s > 0.45f;
            if (organico)
            {
                if (nombre.Contains("lava") && (h < 0.05f || h > 0.97f) && s > 0.55f) return "lava";
                if (nombre.Contains("light") && brillante) return "luz";
                if (nombre.Contains("rock") || nombre.Contains("stone") || nombre.Contains("roca")) return s > 0.55f && v > 0.6f ? "luz" : "roca";
                if (s > 0.22f && h > 0.17f && h < 0.55f) return "hoja";                  // verdes y turquesas
                if (s > 0.3f && (h >= 0.55f || h < 0.02f)) return "hoja";               // plantas alienígenas moradas, rosas, azules
                if (h >= 0.02f && h < 0.13f && s > 0.25f && v < 0.75f) return "corteza"; // marrones
                if (nombre.Contains("planet")) return s > 0.25f ? "hoja" : "roca";
                return "roca";
            }
            if (kenney)
            {
                if (h >= 0.02f && h < 0.14f && s > 0.2f && v < 0.85f) return "madera";
                if (s < 0.18f) return Contiene(nombre, Maderas) && v < 0.5f ? "madera" : "piedra";
                return brillante ? "luz" : "liso";
            }
            // kit espacial: casas, bases, antenas, vehículos, premios
            if (brillante && (nombre.Contains("light") || nombre.Contains("lamp") || nombre.Contains("thunder"))) return "luz";
            return "metal";
        }

        static Material MaterialDe(string cat, Color c, bool brilla, Material original)
        {
            string clave = cat + "_" + ColorUtility.ToHtmlStringRGB(c) + (brilla ? "_e" : "");
            if (materiales.TryGetValue(clave, out var m) && m != null) return m;
            m = new Material(original) { name = "Remodelado_" + clave };
            string tex = cat == "lava" || cat == "luz" ? "liso" : cat;
            var t = Tex(tex); var n = Tex(tex + "_n");
            m.SetColor("_BaseColor", c); m.color = c;
            if (t != null) { m.SetTexture("_BaseMap", t); m.mainTexture = t; m.SetTextureScale("_BaseMap", Vector2.one); m.SetTextureOffset("_BaseMap", Vector2.zero); }
            if (n != null) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", n); }
            Color.RGBToHSV(c, out _, out float s, out float v);
            float suave = 0.3f, metal = 0f, relieve = 1f;
            switch (cat)
            {
                case "roca": suave = 0.16f; relieve = 1.2f; break;
                case "hoja": suave = 0.38f; relieve = 0.8f; break;
                case "corteza": suave = 0.12f; relieve = 1.3f; break;
                case "madera": suave = 0.24f; relieve = 0.9f; break;
                case "piedra": suave = 0.15f; relieve = 1.1f; break;
                case "metal": suave = 0.55f; metal = s < 0.2f ? 0.55f : 0.2f; relieve = 0.8f; break;
                case "liso": suave = 0.5f; relieve = 0.4f; break;
                case "lava": case "luz": suave = 0.7f; relieve = 0.2f; break;
            }
            m.SetFloat("_Smoothness", suave); m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", relieve);
            if (cat == "lava" || cat == "luz")
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", c * (cat == "lava" ? 1.3f : 1.1f));
            }
            materiales[clave] = m;
            return m;
        }

        // ───────── geometría ─────────

        static Resultado Procesar(Mesh src, Material mat, string nombre, bool kenney)
        {
            var tex = mat.GetTexture("_BaseMap");
            var pix = Pixeles(tex, out int w, out int h);
            var st = new Vector4(mat.GetTextureScale("_BaseMap").x, mat.GetTextureScale("_BaseMap").y, mat.GetTextureOffset("_BaseMap").x, mat.GetTextureOffset("_BaseMap").y);
            var V = src.vertices; var UV = src.uv; var N = src.normals;
            if (UV == null || UV.Length != V.Length) return null;
            bool organico = !kenney ? Contiene(nombre, Organicos) : (nombre.Contains("rock") || nombre.Contains("tree") || nombre.Contains("plant") || nombre.Contains("stone") || nombre.Contains("grass"));

            // color de cada triángulo (por la paleta)
            var tris = new List<int>();
            for (int sm = 0; sm < src.subMeshCount; sm++) tris.AddRange(src.GetTriangles(sm));
            int nt = tris.Count / 3;
            var grupoTri = new int[nt];
            var claves = new List<string>(); var colores = new List<Color>();
            var indice = new Dictionary<string, int>();
            for (int t = 0; t < nt; t++)
            {
                var uv = (UV[tris[t * 3]] + UV[tris[t * 3 + 1]] + UV[tris[t * 3 + 2]]) / 3f;
                uv = new Vector2(uv.x * st.x + st.z, uv.y * st.y + st.w);
                int px = Mathf.Clamp((int)(Mathf.Repeat(uv.x, 1f) * w), 0, w - 1), py = Mathf.Clamp((int)(Mathf.Repeat(uv.y, 1f) * h), 0, h - 1);
                Color c = pix[py * w + px];
                string k = ((int)(c.r * 31)) + "_" + ((int)(c.g * 31)) + "_" + ((int)(c.b * 31));
                if (!indice.TryGetValue(k, out int g)) { g = claves.Count; indice[k] = g; claves.Add(k); colores.Add(c); }
                grupoTri[t] = g;
            }

            var b = src.bounds; float tam = Mathf.Max(0.0001f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            List<Vector3> pos; List<int> tri; List<int> grupo; List<Vector3> nor = null;
            if (organico)
            {
                Soldar(V, tris, grupoTri, tam, out pos, out tri, out grupo);
                if (tri.Count / 3 < 6000) Subdividir(pos, tri, grupo);
                Suavizar(pos, tri, 3);
                if (nombre.Contains("rock") || nombre.Contains("stone") || nombre.Contains("roca")) Relieve(pos, tri, tam * 0.03f, 4f / tam);
            }
            else
            {
                // superficies duras: se conservan las aristas (vértices por cara)
                pos = new List<Vector3>(nt * 3); tri = new List<int>(nt * 3); grupo = new List<int>(nt); nor = new List<Vector3>(nt * 3);
                bool hayN = N != null && N.Length == V.Length;
                for (int t = 0; t < nt; t++)
                {
                    for (int k = 0; k < 3; k++) { int i = tris[t * 3 + k]; pos.Add(V[i]); nor.Add(hayN ? N[i] : Vector3.up); tri.Add(t * 3 + k); }
                    grupo.Add(grupoTri[t]);
                }
            }

            // categorías
            var cats = new string[claves.Count];
            for (int g = 0; g < cats.Length; g++) cats[g] = Categoria(nombre, colores[g], kenney, organico);

            var malla = new Mesh { name = src.name + "_remodelado" };
            if (pos.Count > 65000) malla.indexFormat = IndexFormat.UInt32;
            malla.SetVertices(pos);
            if (nor != null) malla.SetNormals(nor);
            // submallas por color
            var porGrupo = new List<int>[claves.Count];
            for (int g = 0; g < porGrupo.Length; g++) porGrupo[g] = new List<int>();
            for (int t = 0; t < tri.Count / 3; t++) { var l = porGrupo[grupo[t]]; l.Add(tri[t * 3]); l.Add(tri[t * 3 + 1]); l.Add(tri[t * 3 + 2]); }
            malla.subMeshCount = porGrupo.Length;
            for (int g = 0; g < porGrupo.Length; g++) malla.SetTriangles(porGrupo[g], g, false);
            if (nor == null) malla.RecalculateNormals();
            // coordenadas de textura nuevas: proyección por la cara dominante (caja)
            var nn = malla.normals; var uvs = new Vector2[pos.Count];
            float rep = (organico ? 2.2f : kenney ? 1.5f : 2f) / tam;
            for (int i = 0; i < pos.Count; i++)
            {
                var p = pos[i] - b.min; var q = nn[i];
                float ax = Mathf.Abs(q.x), ay = Mathf.Abs(q.y), az = Mathf.Abs(q.z);
                uvs[i] = ax >= ay && ax >= az ? new Vector2(p.z, p.y) * rep : ay >= az ? new Vector2(p.x, p.z) * rep : new Vector2(p.x, p.y) * rep;
            }
            malla.uv = uvs;
            malla.RecalculateTangents();
            malla.RecalculateBounds();
            return new Resultado { Malla = malla, Claves = claves.ToArray(), Colores = colores.ToArray(), Categorias = cats };
        }

        static void Soldar(Vector3[] V, List<int> tris, int[] grupoTri, float tam, out List<Vector3> pos, out List<int> tri, out List<int> grupo)
        {
            pos = new List<Vector3>(); tri = new List<int>(tris.Count); grupo = new List<int>(tris.Count / 3);
            var mapa = new Dictionary<Vector3Int, int>();
            float q = 2000f / tam;
            int nt = tris.Count / 3;
            for (int t = 0; t < nt; t++)
            {
                int a = Id(V[tris[t * 3]]), bb = Id(V[tris[t * 3 + 1]]), c = Id(V[tris[t * 3 + 2]]);
                if (a == bb || bb == c || a == c) continue;
                tri.Add(a); tri.Add(bb); tri.Add(c); grupo.Add(grupoTri[t]);
            }
            int Id(Vector3 v)
            {
                var k = new Vector3Int(Mathf.RoundToInt(v.x * q), Mathf.RoundToInt(v.y * q), Mathf.RoundToInt(v.z * q));
                if (!mapa.TryGetValue(k, out int i)) { i = mapa.Count; mapa[k] = i; }
                return i;
            }
            var arr = new Vector3[mapa.Count];
            foreach (var kv in mapa) arr[kv.Value] = new Vector3(kv.Key.x / q, kv.Key.y / q, kv.Key.z / q);
            pos.AddRange(arr);
        }

        static void Subdividir(List<Vector3> pos, List<int> tri, List<int> grupo)
        {
            var medio = new Dictionary<long, int>();
            int M(int a, int b)
            {
                long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (!medio.TryGetValue(k, out int i)) { i = pos.Count; pos.Add((pos[a] + pos[b]) * 0.5f); medio[k] = i; }
                return i;
            }
            int nt = tri.Count / 3;
            var nuevo = new List<int>(nt * 12); var ng = new List<int>(nt * 4);
            for (int t = 0; t < nt; t++)
            {
                int a = tri[t * 3], b = tri[t * 3 + 1], c = tri[t * 3 + 2];
                int ab = M(a, b), bc = M(b, c), ca = M(c, a);
                nuevo.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
                int g = grupo[t]; ng.Add(g); ng.Add(g); ng.Add(g); ng.Add(g);
            }
            tri.Clear(); tri.AddRange(nuevo); grupo.Clear(); grupo.AddRange(ng);
        }

        /// <summary>Suavizado de Taubin: redondea sin encoger. Los bordes abiertos no se mueven.</summary>
        static void Suavizar(List<Vector3> pos, List<int> tri, int pasadas)
        {
            int n = pos.Count;
            var vec = new List<int>[n];
            for (int i = 0; i < n; i++) vec[i] = new List<int>(8);
            var usoArista = new Dictionary<long, int>();
            for (int t = 0; t < tri.Count; t += 3)
                for (int k = 0; k < 3; k++)
                {
                    int a = tri[t + k], b = tri[t + (k + 1) % 3];
                    if (!vec[a].Contains(b)) vec[a].Add(b);
                    if (!vec[b].Contains(a)) vec[b].Add(a);
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    usoArista.TryGetValue(key, out int u); usoArista[key] = u + 1;
                }
            var fijo = new bool[n];
            foreach (var kv in usoArista) if (kv.Value == 1) { fijo[(int)(kv.Key >> 32)] = true; fijo[(int)(kv.Key & 0xffffffff)] = true; }
            var tmp = new Vector3[n];
            for (int p = 0; p < pasadas * 2; p++)
            {
                float f = p % 2 == 0 ? 0.5f : -0.53f;
                for (int i = 0; i < n; i++)
                {
                    if (fijo[i] || vec[i].Count == 0) { tmp[i] = pos[i]; continue; }
                    var m = Vector3.zero; foreach (var j in vec[i]) m += pos[j];
                    m /= vec[i].Count;
                    tmp[i] = pos[i] + (m - pos[i]) * f;
                }
                for (int i = 0; i < n; i++) pos[i] = tmp[i];
            }
        }

        /// <summary>Relieve de roca: desplaza cada vértice por su normal con ruido 3D.</summary>
        static void Relieve(List<Vector3> pos, List<int> tri, float amp, float frec)
        {
            var nrm = new Vector3[pos.Count];
            for (int t = 0; t < tri.Count; t += 3)
            {
                var fn = Vector3.Cross(pos[tri[t + 1]] - pos[tri[t]], pos[tri[t + 2]] - pos[tri[t]]);
                nrm[tri[t]] += fn; nrm[tri[t + 1]] += fn; nrm[tri[t + 2]] += fn;
            }
            for (int i = 0; i < pos.Count; i++)
            {
                var p = pos[i] * frec;
                float r = Ruido(p) * 0.65f + Ruido(p * 2.3f + Vector3.one * 7f) * 0.35f;
                pos[i] += nrm[i].normalized * (r - 0.5f) * 2f * amp;
            }
        }

        static float Hash(int x, int y, int z) { unchecked { int h = x * 374761393 + y * 668265263 + z * 1274126177; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        static float Ruido(Vector3 p)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float fx = p.x - x, fy = p.y - y, fz = p.z - z;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
            float L(float a, float b, float t) => a + (b - a) * t;
            return L(L(L(Hash(x, y, z), Hash(x + 1, y, z), fx), L(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx), fy),
                     L(L(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx), L(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx), fy), fz);
        }

        // ───────── ambiente de la escena ─────────

        static void Ambiente()
        {
            // luz ambiental en degradado (cielo / horizonte / suelo) en vez de un color plano
            if (RenderSettings.ambientMode == AmbientMode.Flat)
            {
                var c = RenderSettings.ambientLight;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = c * 1.3f + new Color(0.02f, 0.03f, 0.06f);
                RenderSettings.ambientEquatorColor = c;
                RenderSettings.ambientGroundColor = c * 0.45f + new Color(0.02f, 0.01f, 0f);
            }
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional && l.shadows != LightShadows.None)
                {
                    l.shadows = LightShadows.Soft;
                    l.shadowStrength = Mathf.Max(l.shadowStrength, 0.85f);
                    l.shadowNormalBias = Mathf.Min(l.shadowNormalBias, 0.3f);
                }
            try { AmbienteEspacial.Aplicar(); } catch (System.Exception e) { Debug.LogWarning("[Ambiente] " + e); }
            // ajuste de color común: más contraste y color, grano de película fino
            if (GameObject.Find("Remodelacion_Volumen") == null)
            {
                var go = new GameObject("Remodelacion_Volumen");
                var vol = go.AddComponent<Volume>();
                vol.isGlobal = true; vol.priority = 50;
                var p = ScriptableObject.CreateInstance<VolumeProfile>();
                var ca = p.Add<ColorAdjustments>(true); ca.contrast.Override(14f); ca.saturation.Override(10f); ca.postExposure.Override(0.05f);
                var smh = p.Add<ShadowsMidtonesHighlights>(true);
                smh.shadows.Override(new Vector4(0.96f, 0.98f, 1.06f, -0.02f)); smh.highlights.Override(new Vector4(1.04f, 1.01f, 0.96f, 0.02f));
                var fg = p.Add<FilmGrain>(true); fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.12f);
                var chr = p.Add<ChromaticAberration>(true); chr.intensity.Override(0.05f);
                vol.profile = p;
            }
        }

        /// <summary>Si un personaje queda pegado a la cámara (y la taparía entera), se oculta mientras dure la toma.</summary>
        class NoTapar : MonoBehaviour
        {
            readonly List<Renderer> ocultos = new List<Renderer>();
            float prox;
            void LateUpdate()
            {
                if (Time.unscaledTime < prox) return;
                prox = Time.unscaledTime + 0.1f;
                foreach (var r in ocultos) if (r != null) r.forceRenderingOff = false;
                ocultos.Clear();
                var cam = GetComponent<Camera>(); if (cam == null) return;
                var p = cam.transform.position; var fw = cam.transform.forward;
                foreach (var pe in Object.FindObjectsByType<PersonajeEspacio>(FindObjectsSortMode.None))
                {
                    var rs = pe.GetComponentsInChildren<Renderer>();
                    bool hay = false; Bounds b = default;
                    foreach (var r in rs) { if (!r.enabled || r is ParticleSystemRenderer) continue; if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds); }
                    if (!hay) continue;
                    var c = b.ClosestPoint(p);
                    float d = Vector3.Distance(c, p);
                    // pegado a la cámara y delante de ella
                    if (d < 1.1f && Vector3.Dot(b.center - p, fw) > -0.2f && b.size.y > 1.5f)
                        foreach (var r in rs) if (r.enabled) { r.forceRenderingOff = true; ocultos.Add(r); }
                }
            }
        }

        // polvo luminoso flotando cerca de la cámara (sólo en escenas 3D)
        static ParticleSystem polvo;
        static void Polvo()
        {
            var cam = Camera.main;
            if (cam == null || cam.orthographic) return;
            if (cam.GetComponent<NoTapar>() == null) cam.gameObject.AddComponent<NoTapar>();
            if (polvo != null && polvo.transform.parent == cam.transform) return;
            if (polvo != null) Object.Destroy(polvo.gameObject);
            var go = new GameObject("Remodelacion_Polvo");
            go.transform.SetParent(cam.transform, false);
            go.transform.localPosition = Vector3.forward * 4f;
            polvo = go.AddComponent<ParticleSystem>();
            polvo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = polvo.main;
            main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f); main.startSpeed = 0.05f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.045f); main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var niebla = RenderSettings.fog ? RenderSettings.fogColor : new Color(0.8f, 0.75f, 0.6f);
            var tono = Color.Lerp(niebla, new Color(1f, 0.9f, 0.7f), 0.55f); tono.a = 0.55f;
            main.startColor = tono;
            var em = polvo.emission; em.rateOverTime = 26f;
            var sh = polvo.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(9f, 5f, 8f);
            var vel = polvo.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f); vel.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.07f); vel.z = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
            var col = polvo.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                       new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var sh2 = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh2 != null)
            {
                var m = new Material(sh2);
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);   // aditivo
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.One); m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3100;
                m.SetTexture("_BaseMap", Punto());
                r.sharedMaterial = m;
            }
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            polvo.Play();
        }

        static Texture2D punto;
        static Texture2D Punto()
        {
            if (punto != null) return punto;
            punto = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16, 16)) / 16f;
                float a = Mathf.Clamp01(1f - d); a *= a;
                punto.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            punto.Apply();
            return punto;
        }
    }
}
