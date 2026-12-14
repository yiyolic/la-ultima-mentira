using System.Collections.Generic;
using System.IO;
using LUM;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LUM.EditorSetup
{
    /// <summary>
    /// Camarote del capitán construido POR PARTES (cada una es un prefab en 04_Prefabs/Camarote):
    /// estructura del casco, ventanal de popa, mar en tormenta, timón, faroles, ojos de buey, cofres,
    /// escritorio de mapas, estantería, sillas, alfombra, bandera, cuerdas y tentáculos alienígenas.
    /// </summary>
    public static partial class LUMPrefabBuilder
    {
        const string PCamarote = Prefabs + "/Camarote";
        const string TexDir = "Assets/06_textura/Texturas";
        const string MeshDir = Models + "/Camarote";

        // Medidas del camarote (mesa en el origen; la cámara mira hacia +Z)
        const float CW = 10f;     // media anchura (paredes en x = ±10)
        const float CZB = -10f;   // pared delantera (detrás de la cámara)
        const float CZF = 9f;     // pared de popa con el ventanal
        const float CH = 8.6f;    // altura del techo

        public struct CamaroteResult
        {
            public GameObject Escenario;
            public GameObject Silla;
        }

        // ───────────────────────── Entrada ─────────────────────────

        public static CamaroteResult BuildCamaroteCapitan()
        {
            EnsureFolder(PCamarote);
            EnsureFolder(TexDir);
            EnsureFolder(MeshDir);
            CamaroteMaterials();

            var casco = Save(BuildCasco(), PCamarote + "/01_Casco.prefab");
            var ventanal = Save(BuildVentanal(), PCamarote + "/02_VentanalPopa.prefab");
            var mar = Save(BuildMarTormenta(), PCamarote + "/03_MarTormenta.prefab");
            var timon = Save(BuildTimon(), PCamarote + "/04_Timon.prefab");
            var farol = Save(BuildFarol(true), PCamarote + "/05_FarolColgante.prefab");
            var farolMesa = Save(BuildFarol(false), PCamarote + "/06_FarolMesa.prefab");
            var ojo = Save(BuildOjoDeBuey(false), PCamarote + "/07_OjoDeBuey.prefab");
            var ojoAlien = Save(BuildOjoDeBuey(true), PCamarote + "/08_OjoDeBueyAlien.prefab");
            var cofre = Save(BuildCofre(), PCamarote + "/09_Cofre.prefab");
            var escritorio = Save(BuildEscritorio(farolMesa), PCamarote + "/10_EscritorioMapas.prefab");
            var estante = Save(BuildEstanteria(farolMesa), PCamarote + "/11_Estanteria.prefab");
            var silla = Save(BuildSilla(), PCamarote + "/12_SillaCapitan.prefab");
            var alfombra = Save(BuildAlfombra(), PCamarote + "/13_Alfombra.prefab");
            var bandera = Save(BuildBandera(), PCamarote + "/14_BanderaPirata.prefab");
            var cuerdas = Save(BuildCuerdas(), PCamarote + "/15_Cuerdas.prefab");
            var tentaculos = Save(BuildTentaculos(), PCamarote + "/16_TentaculosAlien.prefab");

            // Ensamblado final: el camarote completo (cada parte sigue siendo su propio prefab)
            var root = new GameObject("CamaroteCapitan").transform;
            Nest(casco, root, Vector3.zero, Vector3.one);
            Nest(ventanal, root, Vector3.zero, Vector3.one);
            Nest(mar, root, Vector3.zero, Vector3.one);
            Nest(timon, root, new Vector3(0f, 0f, 7.6f), Vector3.one);
            Nest(alfombra, root, Vector3.zero, Vector3.one);
            Place(Nest(farol, root, new Vector3(0f, CH - 0.45f, 3.0f), Vector3.one * 0.9f), 0f);
            Place(Nest(farol, root, new Vector3(-6.2f, CH - 0.45f, -2.2f), Vector3.one * 0.85f), 0f);
            Place(Nest(farol, root, new Vector3(6.4f, CH - 0.45f, 1.6f), Vector3.one * 0.85f), 0f);
            Place(Nest(escritorio, root, new Vector3(-(CW - 1.1f), 0f, 2.6f), Vector3.one), 90f);
            Place(Nest(estante, root, new Vector3(CW - 0.85f, 0f, 2.4f), Vector3.one), -90f);
            Place(Nest(ojo, root, new Vector3(-(CW - 0.5f), 4.4f, -3.4f), Vector3.one), -90f);
            Place(Nest(ojoAlien, root, new Vector3(CW - 0.5f, 4.4f, -3.4f), Vector3.one), 90f);
            Nest(cofre, root, new Vector3(-7.6f, 0f, -5.4f), Vector3.one).transform.localRotation = Quaternion.LookRotation(new Vector3(7.6f, 0f, 5.4f));
            Nest(cofre, root, new Vector3(7.4f, 0f, -5.8f), Vector3.one * 1.1f).transform.localRotation = Quaternion.LookRotation(new Vector3(-7.4f, 0f, 5.8f));
            Nest(bandera, root, new Vector3(-4.4f, CH - 0.5f, 6.4f), Vector3.one);
            Nest(cuerdas, root, Vector3.zero, Vector3.one);
            Nest(tentaculos, root, new Vector3(CW - 0.6f, 0f, CZF - 0.6f), Vector3.one);

            var luces = Group("Luces", root);
            AddLight("Relleno piratas", luces, new Vector3(0f, 5.5f, -4.5f), LightType.Point, new Color(1f, 0.9f, 0.75f), 1.8f, 14f);

            var escenario = Save(root.gameObject, PCamarote + "/CamaroteCapitan.prefab");
            return new CamaroteResult { Escenario = escenario, Silla = silla };
        }

        static void Place(GameObject go, float yaw) => go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

        // ───────────────────────── Texturas y materiales ─────────────────────────

        static Texture2D SaveTex(Texture2D tex, string name, bool repeat)
        {
            string path = TexDir + "/" + name + ".png";
            var t = SavePng(tex, path, false);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material LitTex(string name, Texture tex, Color c, float smooth, float metal, Vector2 tiling, bool cutout = false, bool twoSided = false)
        {
            var m = Kit.Lit(c, smooth, metal);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", tiling);
            if (cutout)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = 2450;
            }
            if (twoSided) m.SetFloat("_Cull", 0f);
            return SaveMat(name, m);
        }

        static Material Transparente(string name, Color c, bool additive)
        {
            var m = new Material(Shader.Find(additive ? "Universal Render Pipeline/Particles/Unlit" : "Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", additive ? (int)BlendMode.One : (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return SaveMat(name, m);
        }

        static void CamaroteMaterials()
        {
            var maderaClara = SaveTex(TexturasProcedurales.Madera(new Color(0.42f, 0.27f, 0.16f), 7, 1), "Madera_Tablones", true);
            var maderaOscura = SaveTex(TexturasProcedurales.Madera(new Color(0.24f, 0.15f, 0.09f), 5, 7), "Madera_Oscura", true);
            var cuero = SaveTex(TexturasProcedurales.Cuero(new Color(0.24f, 0.13f, 0.09f)), "Cuero", true);
            var cueroEmblema = SaveTex(TexturasProcedurales.Cuero(new Color(0.22f, 0.12f, 0.08f), true), "Cuero_Emblema", false);
            var mapa = SaveTex(TexturasProcedurales.MapaTesoro(), "Mapa_Tesoro", false);
            var estelar = SaveTex(TexturasProcedurales.CartaEstelar(), "Carta_Estelar", false);
            var alfombra = SaveTex(TexturasProcedurales.Alfombra(), "Alfombra_Persa", false);
            var bandera = SaveTex(TexturasProcedurales.Bandera(), "Bandera_Pirata", false);
            var cielo = SaveTex(TexturasProcedurales.CieloTormenta(), "Cielo_Tormenta", false);

            LitTex("Cam_Piso", maderaClara, Color.white, 0.45f, 0f, new Vector2(5f, 9f));
            LitTex("Cam_ParedTablas", maderaClara, new Color(0.85f, 0.8f, 0.78f), 0.3f, 0f, new Vector2(6f, 3f));
            LitTex("Cam_Techo", maderaOscura, Color.white, 0.25f, 0f, new Vector2(6f, 6f));
            LitTex("Cam_Viga", maderaOscura, new Color(0.8f, 0.75f, 0.7f), 0.35f, 0f, new Vector2(4f, 1f));
            LitTex("Cam_Panel", maderaOscura, new Color(0.7f, 0.62f, 0.58f), 0.5f, 0f, new Vector2(3f, 1f));
            LitTex("Cam_MaderaOscura", maderaOscura, Color.white, 0.45f, 0f, Vector2.one);
            LitTex("Cam_Marco", maderaOscura, new Color(0.6f, 0.5f, 0.45f), 0.55f, 0f, Vector2.one);
            LitTex("Cam_Cuero", cuero, Color.white, 0.55f, 0f, Vector2.one);
            LitTex("Cam_CueroEmblema", cueroEmblema, Color.white, 0.55f, 0f, Vector2.one);
            LitTex("Cam_MapaTesoro", mapa, Color.white, 0.15f, 0f, Vector2.one);
            LitTex("Cam_CartaEstelar", estelar, Color.white, 0.2f, 0f, Vector2.one);
            LitTex("Cam_Alfombra", alfombra, Color.white, 0.05f, 0f, Vector2.one);
            LitTex("Cam_Bandera", bandera, Color.white, 0.05f, 0f, Vector2.one, cutout: true, twoSided: true);
            SaveMat("Cam_Cielo", Kit.Unlit(new Color(1f, 1f, 1f), cielo));
            SaveMat("Cam_Luna", Kit.Unlit(new Color(2.2f, 2.2f, 2f)));
            SaveMat("Cam_Mar", Kit.Lit(new Color(0.02f, 0.06f, 0.09f), 0.92f, 0.3f));
            SaveMat("Cam_Laton", Kit.Lit(new Color(0.78f, 0.56f, 0.26f), 0.7f, 0.9f));
            SaveMat("Cam_Hierro", Kit.Lit(new Color(0.12f, 0.12f, 0.13f), 0.45f, 0.8f));
            SaveMat("Cam_Hueso", Kit.Lit(new Color(0.82f, 0.76f, 0.62f), 0.3f));
            SaveMat("Cam_Pergamino", Kit.Lit(new Color(0.86f, 0.77f, 0.58f), 0.15f));
            SaveMat("Cam_Cuerda", Kit.Lit(new Color(0.55f, 0.42f, 0.26f), 0.1f));
            SaveMat("Cam_Vela", Kit.Lit(new Color(0.93f, 0.9f, 0.82f), 0.3f));
            SaveMat("Cam_Llama", Kit.Glow(new Color(1f, 0.8f, 0.45f), new Color(1f, 0.62f, 0.25f) * 4f));
            SaveMat("Cam_VidrioNoche", Kit.Unlit(new Color(0.9f, 0.95f, 1f), cielo));
            SaveMat("Cam_FrascoAlien", Kit.Glow(new Color(0.1f, 0.6f, 0.55f), new Color(0.15f, 1f, 0.85f) * 1.6f, 0.9f));
            SaveMat("Cam_OjoAlien", Kit.Glow(new Color(0.2f, 1f, 0.9f), new Color(0.2f, 1f, 0.9f) * 3f, 0.9f));
            SaveMat("Cam_Tentaculo", Kit.Lit(new Color(0.13f, 0.09f, 0.15f), 0.85f, 0.1f));
            SaveMat("Cam_Libro1", Kit.Lit(new Color(0.35f, 0.08f, 0.07f), 0.35f));
            SaveMat("Cam_Libro2", Kit.Lit(new Color(0.1f, 0.18f, 0.12f), 0.35f));
            SaveMat("Cam_Libro3", Kit.Lit(new Color(0.12f, 0.12f, 0.25f), 0.35f));
            SaveMat("Cam_Libro4", Kit.Lit(new Color(0.42f, 0.27f, 0.12f), 0.35f));
            Transparente("Cam_Vidrio", new Color(0.55f, 0.65f, 0.75f, 0.1f), false);
            Transparente("Cam_Lluvia", new Color(0.7f, 0.8f, 1f, 0.35f), true);
        }

        // ───────────────────────── Mallas ─────────────────────────

        /// <summary>Toroide en el plano XZ (radio mayor R, radio del tubo r).</summary>
        static Mesh Toro(string name, float R, float r, int seg = 40, int lados = 12)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var c = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int j = 0; j <= lados; j++)
                {
                    float b = j / (float)lados * Mathf.PI * 2f;
                    var dir = c * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    v.Add(c * R + dir * r);
                    n.Add(dir);
                    uv.Add(new Vector2(i / (float)seg * 4f, j / (float)lados));
                }
            }
            int fila = lados + 1;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < lados; j++)
                {
                    int a0 = i * fila + j, a1 = a0 + 1, b0 = a0 + fila, b1 = b0 + 1;
                    t.AddRange(new[] { a0, a1, b0, b0, a1, b1 });
                }
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return SaveOrUpdate(m, MeshDir + "/" + name + ".asset");
        }

        /// <summary>Malla plana subdividida. vertical=true: plano XY colgando hacia -Y desde y=0.</summary>
        static Mesh Rejilla(string name, float ancho, float alto, int nx, int ny, bool vertical)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int y = 0; y <= ny; y++)
                for (int x = 0; x <= nx; x++)
                {
                    float u = x / (float)nx, w = y / (float)ny;
                    v.Add(vertical ? new Vector3((u - 0.5f) * ancho, -w * alto, 0f) : new Vector3((u - 0.5f) * ancho, 0f, (w - 0.5f) * alto));
                    uv.Add(vertical ? new Vector2(u, 1f - w) : new Vector2(u * 8f, w * 8f));
                }
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    int a = y * (nx + 1) + x, b = a + 1, c = a + nx + 1, d = c + 1;
                    if (vertical) t.AddRange(new[] { a, b, c, c, b, d });
                    else t.AddRange(new[] { a, c, b, b, c, d });
                }
            var m = new Mesh { name = name };
            m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return SaveOrUpdate(m, MeshDir + "/" + name + ".asset");
        }

        static GameObject MeshGO(string name, Transform parent, Mesh mesh, string mat, Vector3 pos, Vector3 euler, Vector3 scale, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = M[mat];
            if (!shadows) r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Barra (cubo) entre dos puntos locales, en el plano que contiene ambos.</summary>
        static GameObject Barra(Transform parent, string name, Vector3 a, Vector3 b, float grosor, string mat, PrimitiveType tipo = PrimitiveType.Cube)
        {
            var d = b - a;
            var go = P(tipo, parent, name, (a + b) * 0.5f, Vector3.one, mat);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            float largo = tipo == PrimitiveType.Cylinder || tipo == PrimitiveType.Capsule ? d.magnitude * 0.5f : d.magnitude;
            go.transform.localScale = new Vector3(grosor, largo, grosor);
            return go;
        }

        // ───────────────────────── 01 · Casco (estructura) ─────────────────────────

        static GameObject BuildCasco()
        {
            var root = new GameObject("Casco").transform;
            float largo = CZF - CZB, cz = (CZF + CZB) * 0.5f;

            var piso = Group("Piso", root);
            P(PrimitiveType.Cube, piso, "Tablazon", new Vector3(0, -0.05f, cz), new Vector3(CW * 2 + 0.4f, 0.1f, largo + 0.4f), "Cam_Piso");
            var colPiso = piso.gameObject.AddComponent<BoxCollider>();
            colPiso.center = new Vector3(0, -0.05f, cz);
            colPiso.size = new Vector3(CW * 2, 0.1f, largo);

            var paredes = Group("Paredes", root);
            float inclin = 5f;
            for (int s = -1; s <= 1; s += 2)
            {
                var w = P(PrimitiveType.Cube, paredes, s < 0 ? "Babor" : "Estribor", new Vector3(s * (CW + 0.1f), CH * 0.5f, cz), new Vector3(0.2f, CH + 0.4f, largo + 0.4f), "Cam_ParedTablas", new Vector3(0, 0, s * inclin));
                P(PrimitiveType.Cube, paredes, "Zocalo", new Vector3(s * (CW - 0.05f), 0.7f, cz), new Vector3(0.12f, 1.4f, largo), "Cam_Panel");
                P(PrimitiveType.Cube, paredes, "Moldura", new Vector3(s * (CW - 0.12f), 1.45f, cz), new Vector3(0.12f, 0.12f, largo), "Cam_Viga");
            }
            P(PrimitiveType.Cube, paredes, "Proa", new Vector3(0, CH * 0.5f, CZB), new Vector3(CW * 2 + 0.4f, CH + 0.4f, 0.2f), "Cam_ParedTablas");

            var techo = Group("Techo", root);
            P(PrimitiveType.Cube, techo, "Cubierta", new Vector3(0, CH + 0.08f, cz), new Vector3(CW * 2 + 0.4f, 0.16f, largo + 0.4f), "Cam_Techo");
            P(PrimitiveType.Cube, techo, "Carlinga_Babor", new Vector3(-3.5f, CH - 0.55f, cz), new Vector3(0.35f, 0.35f, largo), "Cam_Viga");
            P(PrimitiveType.Cube, techo, "Carlinga_Estribor", new Vector3(3.5f, CH - 0.55f, cz), new Vector3(0.35f, 0.35f, largo), "Cam_Viga");

            // Cuadernas (costillas curvas del casco) y baos (vigas del techo)
            var cuadernas = Group("Cuadernas", root);
            float tan = Mathf.Tan(inclin * Mathf.Deg2Rad);
            int k = 0;
            for (float z = CZB + 1.6f; z < CZF - 0.5f; z += 2.4f, k++)
            {
                P(PrimitiveType.Cube, techo, "Bao_" + k, new Vector3(0, CH - 0.22f, z), new Vector3(CW * 2, 0.42f, 0.42f), "Cam_Viga");
                for (int s = -1; s <= 1; s += 2)
                {
                    var pts = new List<Vector3>();
                    float xr(float y) => CW - 0.32f - y * tan;
                    pts.Add(new Vector3(xr(0f), 0f, z));
                    pts.Add(new Vector3(xr(2.8f), 2.8f, z));
                    pts.Add(new Vector3(xr(5.2f), 5.2f, z));
                    // codo curvo hacia el techo
                    float R = 2.4f;
                    var c = new Vector3(xr(5.2f) - R, 5.2f, z);
                    for (int i = 1; i <= 6; i++)
                    {
                        float a = i / 6f * Mathf.PI * 0.5f;
                        pts.Add(c + new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R * 1.15f, 0f));
                    }
                    for (int i = 0; i < pts.Count - 1; i++)
                    {
                        var a = pts[i]; var b = pts[i + 1];
                        a.x *= s; b.x *= s;
                        Barra(cuadernas, "Cuaderna_" + k + "_" + i, a, b, 0.36f, "Cam_Viga");
                    }
                }
            }
            return root.gameObject;
        }

        // ───────────────────────── 02 · Ventanal de popa ─────────────────────────

        static GameObject BuildVentanal()
        {
            var root = new GameObject("VentanalPopa").transform;
            float z = CZF;
            float x0 = -7.9f, x1 = 7.9f, yb = 2.6f, yt = 7.6f;
            P(PrimitiveType.Cube, root, "PanelInferior", new Vector3(0, yb * 0.5f, z), new Vector3(CW * 2 + 0.4f, yb, 0.35f), "Cam_Panel");
            P(PrimitiveType.Cube, root, "Repisa", new Vector3(0, yb + 0.06f, z - 0.35f), new Vector3(16.4f, 0.14f, 0.9f), "Cam_Viga");
            P(PrimitiveType.Cube, root, "ParedBabor", new Vector3(-(CW + x1) * 0.5f - 0.1f, CH * 0.5f, z), new Vector3(CW - x1 + 0.4f, CH + 0.4f, 0.35f), "Cam_ParedTablas");
            P(PrimitiveType.Cube, root, "ParedEstribor", new Vector3((CW + x1) * 0.5f + 0.1f, CH * 0.5f, z), new Vector3(CW - x1 + 0.4f, CH + 0.4f, 0.35f), "Cam_ParedTablas");
            P(PrimitiveType.Cube, root, "Dintel", new Vector3(0, (yt + CH) * 0.5f + 0.1f, z), new Vector3(x1 - x0 + 0.2f, CH - yt + 0.4f, 0.35f), "Cam_ParedTablas");

            var marco = Group("Marco", root);
            float paso = (x1 - x0) / 6f;
            for (int i = 0; i <= 6; i++)
            {
                float x = x0 + i * paso;
                P(PrimitiveType.Cube, marco, "Parteluz_" + i, new Vector3(x, (yb + yt) * 0.5f, z - 0.05f), new Vector3(0.24f, yt - yb, 0.32f), "Cam_Marco");
                if (i < 6) P(PrimitiveType.Cube, marco, "Junquillo_" + i, new Vector3(x + paso * 0.5f, (yb + yt) * 0.5f, z), new Vector3(0.07f, yt - yb, 0.12f), "Cam_Marco");
            }
            P(PrimitiveType.Cube, marco, "Travesano_Inf", new Vector3(0, yb + 0.12f, z - 0.05f), new Vector3(x1 - x0 + 0.24f, 0.26f, 0.32f), "Cam_Marco");
            P(PrimitiveType.Cube, marco, "Travesano_Sup", new Vector3(0, yt - 0.12f, z - 0.05f), new Vector3(x1 - x0 + 0.24f, 0.26f, 0.32f), "Cam_Marco");
            P(PrimitiveType.Cube, marco, "Travesano_Medio", new Vector3(0, 5.3f, z - 0.03f), new Vector3(x1 - x0, 0.14f, 0.22f), "Cam_Marco");
            P(PrimitiveType.Cube, marco, "Junquillo_H1", new Vector3(0, 4.0f, z), new Vector3(x1 - x0, 0.06f, 0.1f), "Cam_Marco");
            P(PrimitiveType.Cube, marco, "Junquillo_H2", new Vector3(0, 6.5f, z), new Vector3(x1 - x0, 0.06f, 0.1f), "Cam_Marco");
            P(PrimitiveType.Quad, root, "Vidrio", new Vector3(0, (yb + yt) * 0.5f, z + 0.1f), new Vector3(x1 - x0, yt - yb, 1f), "Cam_Vidrio", default, false);
            return root.gameObject;
        }

        // ───────────────────────── 03 · Exterior: mar en tormenta ─────────────────────────

        static GameObject BuildMarTormenta()
        {
            var root = new GameObject("MarTormenta").transform;
            var malla = Rejilla("Malla_Mar", 140f, 80f, 110, 64, false);
            var mar = MeshGO("Mar", root, malla, "Cam_Mar", new Vector3(0f, -1.4f, CZF + 41f), Vector3.zero, Vector3.one, false);
            mar.AddComponent<MarOlas>();

            var cielo = P(PrimitiveType.Quad, root, "Cielo", new Vector3(0f, 24f, 92f), new Vector3(240f, 90f, 1f), "Cam_Cielo", new Vector3(0, 180f, 0), false);
            cielo.transform.localRotation = Quaternion.identity; // el quad mira hacia -Z (hacia el camarote)
            P(PrimitiveType.Sphere, root, "Luna", new Vector3(22f, 34f, 86f), Vector3.one * 7f, "Cam_Luna", default, false);

            var luna = AddLight("Luz de luna", root, Vector3.zero, LightType.Directional, new Color(0.55f, 0.65f, 1f), 0.35f, 10f);
            luna.transform.localRotation = Quaternion.Euler(28f, 200f, 0f);
            luna.shadows = LightShadows.None;
            var rayo = AddLight("Relampago", root, Vector3.zero, LightType.Directional, new Color(0.75f, 0.82f, 1f), 0f, 10f);
            rayo.transform.localRotation = Quaternion.Euler(50f, 185f, 0f);
            rayo.shadows = LightShadows.None;

            // Lluvia exterior
            var lluvia = new GameObject("Lluvia");
            lluvia.transform.SetParent(root, false);
            lluvia.transform.localPosition = new Vector3(0f, 18f, CZF + 22f);
            var ps = lluvia.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.2f;
            main.startSpeed = 0f;
            main.startSize = 0.05f;
            main.maxParticles = 5000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.7f, 0.8f, 1f, 0.35f);
            main.prewarm = true;
            var em = ps.emission;
            em.rateOverTime = 2200f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(70f, 1f, 40f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-3f);
            vel.y = new ParticleSystem.MinMaxCurve(-24f);
            vel.z = new ParticleSystem.MinMaxCurve(-2f);
            var pr = lluvia.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Stretch;
            pr.velocityScale = 0.05f;
            pr.lengthScale = 1f;
            pr.sharedMaterial = M["Cam_Lluvia"];
            pr.shadowCastingMode = ShadowCastingMode.Off;

            var tormenta = root.gameObject.AddComponent<Tormenta>();
            tormenta.LuzRelampago = rayo;
            tormenta.Cielo = cielo.GetComponent<Renderer>();
            return root.gameObject;
        }

        // ───────────────────────── 04 · Timón ─────────────────────────

        static GameObject BuildTimon()
        {
            var root = new GameObject("Timon").transform;
            P(PrimitiveType.Cube, root, "Base", new Vector3(0, 0.1f, 0), new Vector3(1.3f, 0.2f, 1.3f), "Cam_Viga");
            P(PrimitiveType.Cube, root, "Pedestal", new Vector3(0, 1.35f, 0), new Vector3(0.75f, 2.5f, 0.75f), "Cam_MaderaOscura");
            P(PrimitiveType.Cube, root, "Capitel", new Vector3(0, 2.7f, 0), new Vector3(0.95f, 0.2f, 0.95f), "Cam_Viga");
            P(PrimitiveType.Cylinder, root, "Eje", new Vector3(0, 3.1f, -0.35f), new Vector3(0.18f, 0.3f, 0.18f), "Cam_Hierro", new Vector3(90, 0, 0));

            var rueda = Group("Rueda", root);
            rueda.localPosition = new Vector3(0, 3.1f, -0.62f);
            var aro = Toro("Toro_Timon", 1.25f, 0.1f, 48, 12);
            var aroInt = Toro("Toro_TimonInterior", 0.55f, 0.06f, 32, 10);
            MeshGO("Aro", rueda, aro, "Cam_MaderaOscura", Vector3.zero, new Vector3(90, 0, 0), Vector3.one);
            MeshGO("AroInterior", rueda, aroInt, "Cam_Laton", Vector3.zero, new Vector3(90, 0, 0), Vector3.one);
            for (int i = 0; i < 4; i++)
            {
                P(PrimitiveType.Cylinder, rueda, "Rayo_" + i, Vector3.zero, new Vector3(0.12f, 1.62f, 0.12f), "Cam_MaderaOscura", new Vector3(0, 0, i * 45f));
                for (int e = -1; e <= 1; e += 2)
                {
                    float a = (i * 45f + 90f) * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * e;
                    P(PrimitiveType.Sphere, rueda, "Puno_" + i + "_" + e, dir * 1.62f, Vector3.one * 0.17f, "Cam_MaderaOscura");
                }
            }
            P(PrimitiveType.Cylinder, rueda, "Cubo", Vector3.zero, new Vector3(0.55f, 0.14f, 0.55f), "Cam_Laton", new Vector3(90, 0, 0));
            P(PrimitiveType.Sphere, rueda, "Calavera", new Vector3(0, 0.02f, -0.12f), new Vector3(0.32f, 0.36f, 0.14f), "Cam_Hueso");
            var bal = rueda.gameObject.AddComponent<Balanceo>();
            bal.Eje = Vector3.forward;
            bal.Amplitud = 12f;
            bal.Periodo = 8f;
            return root.gameObject;
        }

        // ───────────────────────── 05/06 · Faroles ─────────────────────────

        static GameObject BuildFarol(bool colgante)
        {
            var root = new GameObject(colgante ? "FarolColgante" : "FarolMesa").transform;
            var cuerpo = Group("Cuerpo", root);
            float yc;
            if (colgante)
            {
                const float cadena = 1.3f;
                for (int i = 0; i < 6; i++)
                    P(PrimitiveType.Cylinder, root, "Eslabon_" + i, new Vector3(0, -(i + 0.5f) * cadena / 6f, 0), new Vector3(0.05f, cadena / 12f, 0.05f), "Cam_Hierro", default, false);
                yc = -cadena - 0.6f;
            }
            else yc = 0.6f;
            cuerpo.localPosition = new Vector3(0, yc, 0);

            var aro = Toro("Toro_Asa", 0.12f, 0.025f, 20, 8);
            MeshGO("Asa", cuerpo, aro, "Cam_Laton", new Vector3(0, 0.78f, 0), new Vector3(0, 0, 90), Vector3.one);
            P(PrimitiveType.Cylinder, cuerpo, "Remate", new Vector3(0, 0.66f, 0), new Vector3(0.22f, 0.06f, 0.22f), "Cam_Laton");
            P(PrimitiveType.Cylinder, cuerpo, "Tejadillo", new Vector3(0, 0.56f, 0), new Vector3(0.42f, 0.07f, 0.42f), "Cam_Laton");
            P(PrimitiveType.Cylinder, cuerpo, "Tapa", new Vector3(0, 0.46f, 0), new Vector3(0.58f, 0.05f, 0.58f), "Cam_Laton");
            P(PrimitiveType.Cylinder, cuerpo, "Fondo", new Vector3(0, -0.46f, 0), new Vector3(0.58f, 0.06f, 0.58f), "Cam_Laton");
            P(PrimitiveType.Cylinder, cuerpo, "Pie", new Vector3(0, -0.56f, 0), new Vector3(0.36f, 0.05f, 0.36f), "Cam_Laton");
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                P(PrimitiveType.Cube, cuerpo, "Barra_" + i, new Vector3(Mathf.Cos(a) * 0.24f, 0f, Mathf.Sin(a) * 0.24f), new Vector3(0.05f, 0.9f, 0.05f), "Cam_Laton", new Vector3(0, -i * 90f - 45f, 0));
            }
            var llama = P(PrimitiveType.Cylinder, cuerpo, "VidrioLlama", Vector3.zero, new Vector3(0.38f, 0.42f, 0.38f), "Cam_Llama", default, false);
            var luz = AddLight("Luz", cuerpo, new Vector3(0, -0.05f, 0), LightType.Point, new Color(1f, 0.72f, 0.4f), colgante ? 2.4f : 1.2f, colgante ? 10f : 5f);
            luz.shadows = LightShadows.None;
            var parp = root.gameObject.AddComponent<FarolParpadeo>();
            parp.Luz = luz;
            parp.Llama = llama.GetComponent<Renderer>();
            parp.Intensidad = luz.intensity;
            if (colgante)
            {
                var bal = root.gameObject.AddComponent<Balanceo>();
                bal.Eje = Vector3.right;
                bal.Amplitud = 3.5f;
                bal.Periodo = 5f;
            }
            return root.gameObject;
        }

        // ───────────────────────── 07/08 · Ojos de buey ─────────────────────────

        static GameObject BuildOjoDeBuey(bool alien)
        {
            var root = new GameObject(alien ? "OjoDeBueyAlien" : "OjoDeBuey").transform;
            var aro = Toro("Toro_OjoDeBuey", 0.85f, 0.14f, 40, 12);
            MeshGO("Aro", root, aro, "Cam_Laton", Vector3.zero, new Vector3(90, 0, 0), Vector3.one);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                P(PrimitiveType.Sphere, root, "Remache_" + i, new Vector3(Mathf.Cos(a) * 1.05f, Mathf.Sin(a) * 1.05f, -0.06f), Vector3.one * 0.09f, "Cam_Laton", default, false);
            }
            P(PrimitiveType.Cylinder, root, "Cristal", new Vector3(0, 0, 0.04f), new Vector3(1.55f, 0.02f, 1.55f), alien ? "Cam_FrascoAlien" : "Cam_VidrioNoche", new Vector3(90, 0, 0), false);
            if (alien)
            {
                P(PrimitiveType.Sphere, root, "Silueta", new Vector3(0, -0.15f, 0.02f), new Vector3(0.7f, 0.5f, 0.02f), "Cam_Tentaculo", default, false);
                var l = AddLight("Brillo", root, new Vector3(0, 0, -0.6f), LightType.Point, new Color(0.2f, 1f, 0.85f), 1.2f, 4f);
                l.shadows = LightShadows.None;
            }
            return root.gameObject;
        }

        // ───────────────────────── 09 · Cofre ─────────────────────────

        static GameObject BuildCofre()
        {
            var root = new GameObject("Cofre").transform;
            P(PrimitiveType.Cube, root, "Caja", new Vector3(0, 0.5f, 0), new Vector3(1.8f, 1.0f, 1.1f), "Cam_MaderaOscura");
            P(PrimitiveType.Cylinder, root, "Tapa", new Vector3(0, 1.0f, 0), new Vector3(1.1f, 0.9f, 1.1f), "Cam_Cuero", new Vector3(0, 0, 90));
            for (int s = -1; s <= 1; s += 2)
            {
                P(PrimitiveType.Cube, root, "Fleje_" + s, new Vector3(s * 0.6f, 0.5f, 0), new Vector3(0.12f, 1.02f, 1.14f), "Cam_Laton");
                P(PrimitiveType.Cylinder, root, "FlejeTapa_" + s, new Vector3(s * 0.6f, 1.0f, 0), new Vector3(1.14f, 0.06f, 1.14f), "Cam_Laton", new Vector3(0, 0, 90));
                P(PrimitiveType.Cube, root, "Esquina_" + s, new Vector3(s * 0.88f, 0.08f, 0.53f), new Vector3(0.1f, 0.16f, 0.1f), "Cam_Laton");
            }
            P(PrimitiveType.Cube, root, "Cerradura", new Vector3(0, 0.95f, 0.56f), new Vector3(0.26f, 0.32f, 0.06f), "Cam_Laton");
            P(PrimitiveType.Cylinder, root, "Bocallave", new Vector3(0, 0.92f, 0.6f), new Vector3(0.06f, 0.01f, 0.06f), "Cam_Hierro", new Vector3(90, 0, 0), false);
            return root.gameObject;
        }

        // ───────────────────────── 10 · Escritorio de mapas ─────────────────────────

        static GameObject BuildEscritorio(GameObject farolMesa)
        {
            var root = new GameObject("EscritorioMapas").transform;
            P(PrimitiveType.Cube, root, "Cuerpo", new Vector3(0, 0.62f, 0), new Vector3(4.2f, 1.24f, 1.4f), "Cam_MaderaOscura");
            for (int f = 0; f < 2; f++)
                for (int c = 0; c < 3; c++)
                {
                    var pos = new Vector3((c - 1) * 1.35f, 0.35f + f * 0.5f, 0.71f);
                    P(PrimitiveType.Cube, root, "Cajon_" + f + c, pos, new Vector3(1.2f, 0.4f, 0.05f), "Cam_Panel");
                    P(PrimitiveType.Sphere, root, "Tirador_" + f + c, pos + new Vector3(0, 0, 0.05f), Vector3.one * 0.08f, "Cam_Laton", default, false);
                }
            P(PrimitiveType.Cube, root, "Tablero", new Vector3(0, 1.29f, 0), new Vector3(4.4f, 0.1f, 1.55f), "Cam_Viga");
            P(PrimitiveType.Cube, root, "MapaExtendido", new Vector3(0.3f, 1.345f, 0.05f), new Vector3(1.9f, 0.01f, 1.2f), "Cam_MapaTesoro", new Vector3(0, 8f, 0), false);
            P(PrimitiveType.Cylinder, root, "Rollo_1", new Vector3(-1.45f, 1.43f, -0.25f), new Vector3(0.17f, 0.32f, 0.17f), "Cam_Pergamino", new Vector3(0, 15f, 90));
            P(PrimitiveType.Cylinder, root, "Rollo_2", new Vector3(-1.3f, 1.43f, 0.2f), new Vector3(0.15f, 0.28f, 0.15f), "Cam_Pergamino", new Vector3(0, -20f, 90));
            for (int i = 0; i < 3; i++)
                P(PrimitiveType.Cube, root, "Libro_" + i, new Vector3(1.75f, 1.39f + i * 0.1f, -0.3f), new Vector3(0.55f - i * 0.05f, 0.09f, 0.75f), "Cam_Libro" + (i + 1), new Vector3(0, i * 12f, 0));
            // Reloj de arena
            P(PrimitiveType.Cylinder, root, "Reloj_Base", new Vector3(-0.85f, 1.36f, -0.4f), new Vector3(0.28f, 0.02f, 0.28f), "Cam_MaderaOscura");
            P(PrimitiveType.Sphere, root, "Reloj_Vidrio", new Vector3(-0.85f, 1.55f, -0.4f), new Vector3(0.22f, 0.36f, 0.22f), "Cam_Pergamino");
            P(PrimitiveType.Cylinder, root, "Reloj_Tapa", new Vector3(-0.85f, 1.74f, -0.4f), new Vector3(0.28f, 0.02f, 0.28f), "Cam_MaderaOscura");
            // Sextante
            var sext = Toro("Toro_Sextante", 0.3f, 0.025f, 24, 8);
            MeshGO("Sextante", root, sext, "Cam_Laton", new Vector3(1.0f, 1.55f, 0.35f), new Vector3(90, 30, 0), Vector3.one);
            // Vela
            P(PrimitiveType.Cylinder, root, "Vela", new Vector3(1.55f, 1.5f, 0.35f), new Vector3(0.1f, 0.18f, 0.1f), "Cam_Vela");
            var llama = P(PrimitiveType.Sphere, root, "Llama", new Vector3(1.55f, 1.74f, 0.35f), new Vector3(0.06f, 0.11f, 0.06f), "Cam_Llama", default, false);
            var lv = AddLight("LuzVela", root, new Vector3(1.55f, 1.85f, 0.35f), LightType.Point, new Color(1f, 0.7f, 0.4f), 0.7f, 3f);
            lv.shadows = LightShadows.None;
            var p = llama.AddComponent<FarolParpadeo>();
            p.Luz = lv; p.Llama = llama.GetComponent<Renderer>(); p.Intensidad = 0.7f; p.Variacion = 0.35f; p.Velocidad = 11f;
            Nest(farolMesa, root, new Vector3(-1.85f, 1.34f, -0.3f), Vector3.one * 0.75f);

            // Mapas en la pared, detrás del escritorio
            var pared = Group("MapasPared", root);
            Cuadro(pared, "Mapa", new Vector3(-0.7f, 3.4f, -0.78f), new Vector2(2.3f, 1.55f), "Cam_MapaTesoro");
            Cuadro(pared, "CartaEstelar", new Vector3(1.25f, 3.5f, -0.78f), new Vector2(1.5f, 1.5f), "Cam_CartaEstelar");
            Cuadro(pared, "MapaPequeno", new Vector3(1.4f, 2.1f, -0.78f), new Vector2(0.9f, 0.7f), "Cam_MapaTesoro");
            return root.gameObject;
        }

        static void Cuadro(Transform parent, string name, Vector3 pos, Vector2 size, string mat)
        {
            P(PrimitiveType.Quad, parent, name, pos, new Vector3(size.x, size.y, 1f), mat, new Vector3(0, 180f, 0), false);
            var m = "Cam_Marco";
            P(PrimitiveType.Cube, parent, name + "_MarcoSup", pos + new Vector3(0, size.y * 0.5f, -0.02f), new Vector3(size.x + 0.12f, 0.08f, 0.05f), m, default, false);
            P(PrimitiveType.Cube, parent, name + "_MarcoInf", pos + new Vector3(0, -size.y * 0.5f, -0.02f), new Vector3(size.x + 0.12f, 0.08f, 0.05f), m, default, false);
            P(PrimitiveType.Cube, parent, name + "_MarcoIzq", pos + new Vector3(-size.x * 0.5f, 0, -0.02f), new Vector3(0.08f, size.y, 0.05f), m, default, false);
            P(PrimitiveType.Cube, parent, name + "_MarcoDer", pos + new Vector3(size.x * 0.5f, 0, -0.02f), new Vector3(0.08f, size.y, 0.05f), m, default, false);
        }

        // ───────────────────────── 11 · Estantería ─────────────────────────

        static GameObject BuildEstanteria(GameObject farolMesa)
        {
            var root = new GameObject("Estanteria").transform;
            P(PrimitiveType.Cube, root, "Fondo", new Vector3(0, 2.7f, -0.45f), new Vector3(4.0f, 5.4f, 0.12f), "Cam_MaderaOscura");
            for (int s = -1; s <= 1; s += 2)
                P(PrimitiveType.Cube, root, "Lateral_" + s, new Vector3(s * 2.0f, 2.7f, 0f), new Vector3(0.15f, 5.4f, 1.0f), "Cam_Viga");
            float[] alturas = { 0.1f, 1.5f, 2.85f, 4.15f, 5.4f };
            for (int i = 0; i < alturas.Length; i++)
                P(PrimitiveType.Cube, root, "Balda_" + i, new Vector3(0, alturas[i], 0f), new Vector3(4.0f, 0.12f, 1.0f), "Cam_Viga");
            // libros
            var rnd = new System.Random(5);
            foreach (float y0 in new[] { 1.56f, 2.91f })
            {
                float x = -1.85f;
                int n = 0;
                while (x < 1.0f)
                {
                    float w = 0.12f + (float)rnd.NextDouble() * 0.1f;
                    float h = 0.6f + (float)rnd.NextDouble() * 0.35f;
                    P(PrimitiveType.Cube, root, "Libro_" + y0 + "_" + n, new Vector3(x + w * 0.5f, y0 + h * 0.5f, -0.05f), new Vector3(w, h, 0.65f), "Cam_Libro" + (1 + rnd.Next(4)), new Vector3(0, 0, (float)rnd.NextDouble() * 4f - 2f));
                    x += w + 0.01f;
                    n++;
                }
            }
            // frascos alienígenas brillantes
            for (int i = 0; i < 3; i++)
            {
                var pos = new Vector3(1.25f + i * 0.28f - 0.28f, 2.91f + 0.25f, 0f);
                P(PrimitiveType.Cylinder, root, "Frasco_" + i, pos, new Vector3(0.24f, 0.25f, 0.24f), "Cam_FrascoAlien", default, false);
                P(PrimitiveType.Cylinder, root, "Tapon_" + i, pos + Vector3.up * 0.28f, new Vector3(0.18f, 0.04f, 0.18f), "Cam_Laton", default, false);
            }
            var lf = AddLight("BrilloFrascos", root, new Vector3(1.3f, 3.4f, 0.4f), LightType.Point, new Color(0.2f, 1f, 0.85f), 0.9f, 3f);
            lf.shadows = LightShadows.None;
            // globo terráqueo y astrolabio
            P(PrimitiveType.Sphere, root, "Globo", new Vector3(-1.1f, 4.75f, 0f), Vector3.one * 0.95f, "Cam_MapaTesoro");
            var aro = Toro("Toro_Globo", 0.58f, 0.03f, 32, 8);
            MeshGO("AroGlobo", root, aro, "Cam_Laton", new Vector3(-1.1f, 4.75f, 0f), new Vector3(90, 0, 23), Vector3.one);
            P(PrimitiveType.Cylinder, root, "PieGlobo", new Vector3(-1.1f, 4.25f, 0f), new Vector3(0.3f, 0.06f, 0.3f), "Cam_Laton");
            MeshGO("Astrolabio_A", root, aro, "Cam_Laton", new Vector3(0.9f, 4.65f, 0f), new Vector3(90, 0, 0), Vector3.one * 0.6f);
            MeshGO("Astrolabio_B", root, aro, "Cam_Laton", new Vector3(0.9f, 4.65f, 0f), new Vector3(0, 0, 0), Vector3.one * 0.6f);
            Nest(farolMesa, root, new Vector3(0.1f, 0.16f, 0.1f), Vector3.one * 0.8f);
            return root.gameObject;
        }

        // ───────────────────────── 12 · Silla del capitán ─────────────────────────

        static GameObject BuildSilla()
        {
            var root = new GameObject("SillaCapitan").transform;
            var s = Group("Silla", root);
            s.localScale = Vector3.one * 1.1f;
            P(PrimitiveType.Cube, s, "Asiento", new Vector3(0, 1.0f, 0), new Vector3(1.3f, 0.2f, 1.2f), "Cam_Cuero");
            P(PrimitiveType.Cube, s, "Bastidor", new Vector3(0, 0.86f, 0), new Vector3(1.38f, 0.12f, 1.28f), "Cam_MaderaOscura");
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    P(PrimitiveType.Cylinder, s, "Pata_" + x + z, new Vector3(x * 0.56f, 0.42f, z * 0.5f), new Vector3(0.15f, 0.42f, 0.15f), "Cam_MaderaOscura");
            for (int x = -1; x <= 1; x += 2)
            {
                P(PrimitiveType.Cube, s, "Poste_" + x, new Vector3(x * 0.6f, 1.95f, -0.62f), new Vector3(0.14f, 1.9f, 0.14f), "Cam_MaderaOscura", new Vector3(-8f, 0, 0));
                P(PrimitiveType.Cube, s, "Brazo_" + x, new Vector3(x * 0.66f, 1.55f, 0.02f), new Vector3(0.14f, 0.12f, 1.05f), "Cam_MaderaOscura");
                P(PrimitiveType.Cylinder, s, "Soporte_" + x, new Vector3(x * 0.66f, 1.27f, 0.42f), new Vector3(0.1f, 0.26f, 0.1f), "Cam_MaderaOscura");
            }
            P(PrimitiveType.Cube, s, "Respaldo", new Vector3(0, 2.05f, -0.64f), new Vector3(1.12f, 1.5f, 0.1f), "Cam_CueroEmblema", new Vector3(-8f, 180f, 0));
            P(PrimitiveType.Cylinder, s, "Copete", new Vector3(0, 2.9f, -0.75f), new Vector3(0.18f, 0.66f, 0.18f), "Cam_MaderaOscura", new Vector3(0, 0, 90));
            return root.gameObject;
        }

        // ───────────────────────── 13 · Alfombra ─────────────────────────

        static GameObject BuildAlfombra()
        {
            var root = new GameObject("Alfombra").transform;
            P(PrimitiveType.Cube, root, "Alfombra", new Vector3(0, 0.015f, 0.2f), new Vector3(10.5f, 0.03f, 8.2f), "Cam_Alfombra", default, false);
            return root.gameObject;
        }

        // ───────────────────────── 14 · Bandera pirata ─────────────────────────

        static GameObject BuildBandera()
        {
            var root = new GameObject("BanderaPirata").transform;
            P(PrimitiveType.Cylinder, root, "Vara", new Vector3(0, 0.05f, 0), new Vector3(0.08f, 1.8f, 0.08f), "Cam_MaderaOscura", new Vector3(0, 0, 90));
            for (int s = -1; s <= 1; s += 2)
                Barra(root, "Cuerda_" + s, new Vector3(s * 1.5f, 0.05f, 0), new Vector3(s * 0.6f, 0.45f, 0), 0.03f, "Cam_Cuerda", PrimitiveType.Cylinder);
            var malla = Rejilla("Malla_Bandera", 3.2f, 2.4f, 28, 20, true);
            var tela = MeshGO("Tela", root, malla, "Cam_Bandera", new Vector3(0, 0f, 0), Vector3.zero, Vector3.one, false);
            tela.AddComponent<OndularTela>();
            return root.gameObject;
        }

        // ───────────────────────── 15 · Cuerdas ─────────────────────────

        static GameObject BuildCuerdas()
        {
            var root = new GameObject("Cuerdas").transform;
            var rollo = Group("Rollo", root);
            rollo.localPosition = new Vector3(-8.6f, 0f, -3.2f);
            var toro = Toro("Toro_Cuerda", 0.45f, 0.07f, 28, 8);
            for (int i = 0; i < 6; i++)
                MeshGO("Vuelta_" + i, rollo, toro, "Cam_Cuerda", new Vector3(Mathf.Sin(i) * 0.03f, 0.07f + i * 0.12f, Mathf.Cos(i) * 0.03f), new Vector3(0, i * 37f, 0), Vector3.one * (1f - i * 0.03f));
            Catenaria(root, "CuerdaTecho_1", new Vector3(2.5f, CH - 0.3f, 5.5f), new Vector3(9.0f, CH - 0.6f, 0.5f), 1.6f);
            Catenaria(root, "CuerdaTecho_2", new Vector3(3.5f, CH - 0.3f, 6.5f), new Vector3(8.6f, CH - 0.4f, 3.5f), 1.1f);
            Catenaria(root, "CuerdaBabor", new Vector3(-9.5f, 6.4f, -5.5f), new Vector3(-9.5f, 6.4f, -7.5f), 1.4f);
            return root.gameObject;
        }

        static void Catenaria(Transform parent, string name, Vector3 a, Vector3 b, float caida)
        {
            var g = Group(name, parent);
            const int n = 14;
            Vector3 prev = a;
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n;
                var p = Vector3.Lerp(a, b, t) + Vector3.down * (4f * caida * t * (1f - t));
                Barra(g, "Tramo_" + i, prev, p, 0.07f, "Cam_Cuerda", PrimitiveType.Cylinder);
                prev = p;
            }
        }

        // ───────────────────────── 16 · Tentáculos alienígenas ─────────────────────────

        static GameObject BuildTentaculos()
        {
            var root = new GameObject("TentaculosAlien").transform;
            var rnd = new System.Random(9);
            for (int t = 0; t < 5; t++)
            {
                var g = Group("Tentaculo_" + t, root);
                // curva desde el suelo/rincón hasta el techo, pegada a las paredes
                var p0 = new Vector3(-(float)rnd.NextDouble() * 1.5f, 0f, -(float)rnd.NextDouble() * 1.2f);
                var p1 = new Vector3(-0.3f - (float)rnd.NextDouble() * 1.6f, 3f + (float)rnd.NextDouble() * 2f, 0.2f);
                var p2 = new Vector3(-1.5f - (float)rnd.NextDouble() * 3f, CH - 0.6f, -(float)rnd.NextDouble() * 3f);
                const int seg = 22;
                Vector3 prev = p0;
                for (int i = 1; i <= seg; i++)
                {
                    float k = i / (float)seg;
                    var p = (1 - k) * (1 - k) * p0 + 2 * (1 - k) * k * p1 + k * k * p2;
                    p += new Vector3(Mathf.Sin(k * 9f + t) * 0.15f, 0f, Mathf.Cos(k * 7f + t) * 0.15f);
                    float r = Mathf.Lerp(0.38f, 0.07f, k);
                    Barra(g, "Seg_" + i, prev, p, r, "Cam_Tentaculo", PrimitiveType.Capsule);
                    if (i % 6 == 3)
                    {
                        P(PrimitiveType.Sphere, g, "Ojo_" + i, p + new Vector3(-r * 0.9f, 0, -r * 0.6f), Vector3.one * r * 0.9f, "Cam_OjoAlien", default, false);
                        P(PrimitiveType.Sphere, g, "Pupila_" + i, p + new Vector3(-r * 1.25f, 0, -r * 0.85f), Vector3.one * r * 0.35f, "Pirata_Oscuro", default, false);
                    }
                    prev = p;
                }
            }
            var l = AddLight("BrilloAlien", root, new Vector3(-1.5f, 3.5f, -1.5f), LightType.Point, new Color(0.2f, 1f, 0.85f), 1.3f, 5f);
            l.shadows = LightShadows.None;
            return root.gameObject;
        }
    }
}
