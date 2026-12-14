using System.Collections.Generic;
using System.IO;
using System.Linq;
using LUM;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LUM.EditorSetup
{
    /// <summary>
    /// Escenas de la aventura: Inicio (elegir pirata), Intro (Puerto Chatarra), Barco (por dentro, enorme),
    /// Mesa (cartas con la tripulación robot) y Precipicio (plataformas). Usa Space Kit + Kenney + Retro.
    /// </summary>
    public static partial class LUMPrefabBuilder
    {
        [MenuItem("La Última Mentira/Aventura: generar personajes y escenas", false, 5)]
        public static void BuildAventura()
        {
            try
            {
                AssetDatabase.StartAssetEditing();
                AssetDatabase.StopAssetEditing();
                M.Clear(); kitMat.Clear(); kitUnidad.Clear(); atlasMat = null;
                BuildEspacio();
                AssetDatabase.SaveAssets();
                EditorUtility.DisplayProgressBar("Aventura", "Escena: Inicio", 0.8f); EscenaInicio();
                EditorUtility.DisplayProgressBar("Aventura", "Escena: Puerto", 0.84f); EscenaIntro();
                EditorUtility.DisplayProgressBar("Aventura", "Escena: Barco", 0.88f); EscenaBarco();
                EditorUtility.DisplayProgressBar("Aventura", "Escena: Mesa", 0.92f); EscenaMesa();
                EditorUtility.DisplayProgressBar("Aventura", "Escena: Precipicio", 0.94f); EscenaPrecipicio();
                EditorUtility.DisplayProgressBar("Aventura", "Escena: Abismo", 0.96f); EscenaAbismo();
                EditorUtility.DisplayProgressBar("Aventura", "Escena: Manotazo", 0.98f); EscenaManotazo();
                EscenasEnBuild();
                AssetDatabase.SaveAssets();
                EditorSceneManager.OpenScene(Scenes + "/" + Aventura.EscInicio + ".unity", OpenSceneMode.Single);
                Debug.Log("[Aventura] Personajes y escenas generados. Abre Aventura_Inicio y pulsa Play.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static void EscenasEnBuild()
        {
            var nuevas = new[] { Aventura.EscInicio, Aventura.EscIntro, Aventura.EscBarco, Aventura.EscMesa, Aventura.EscPrecipicio, Aventura.EscAbismo, Aventura.EscManotazo }
                .Select(n => new EditorBuildSettingsScene(Scenes + "/" + n + ".unity", true)).ToList();
            var paths = new HashSet<string>(nuevas.Select(s => s.path));
            nuevas.AddRange(EditorBuildSettings.scenes.Where(s => !paths.Contains(s.path) && File.Exists(s.path)));
            EditorBuildSettings.scenes = nuevas.ToArray();
        }

        // ───────── Utilidades de escena ─────────

        static Transform NuevaEscena(string nombre, Color ambiente, Color niebla, float densidad, Color fondo)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambiente;
            RenderSettings.fog = densidad > 0;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = niebla;
            RenderSettings.fogDensity = densidad;
            RenderSettings.skybox = null;

            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            camGO.AddComponent<AudioListener>();
            camGO.AddComponent<CamaraAventura>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = fondo;
            cam.fieldOfView = 50f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 600f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            MakeVolume(PerfilAventura());
            var set = new GameObject("Set_" + nombre).transform;
            return set;
        }

        static VolumeProfile perfilAv;

        /// <summary>Post-proceso de la aventura: bloom, color nocturno y viñeta, sin desenfoque de profundidad.</summary>
        static VolumeProfile PerfilAventura()
        {
            if (perfilAv != null) return perfilAv;
            string path = SettingsDir + "/PostProceso_Aventura.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
            else { foreach (var old in profile.components.ToList()) Object.DestroyImmediate(old, true); profile.components.Clear(); }
            var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(1.1f); bloom.threshold.Override(0.95f); bloom.scatter.Override(0.72f);
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var col = profile.Add<ColorAdjustments>(true); col.postExposure.Override(0.55f); col.contrast.Override(12f); col.saturation.Override(14f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.28f); vig.smoothness.Override(0.5f);
            var grain = profile.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.1f);
            foreach (var comp in profile.components) { comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(comp, profile); }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            perfilAv = profile;
            return profile;
        }

        static void GuardarEscena(string nombre)
        {
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Scenes + "/" + nombre + ".unity");
        }

        static Transform Mk(Transform padre, string n, Vector3 pos, float yaw = 0f)
        {
            var t = new GameObject("Marca_" + n).transform;
            t.SetParent(padre, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        /// <summary>Modelo del Space Kit con la base en pos, a una altura dada.</summary>
        static GameObject E(Transform padre, string modelo, Vector3 pos, float yaw, float alto, bool colision = false)
        {
            var path = RutaEsp(modelo);
            if (path == null) { Debug.LogWarning("[Aventura] Falta " + modelo); return null; }
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre);
            go.name = modelo;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            PonerAtlas(go);
            var b = Limites(go);
            float s = alto / Mathf.Max(0.01f, b.size.y);
            go.transform.localScale = pf.transform.localScale * s;
            b = Limites(go);
            var dest = padre.TransformPoint(pos);
            go.transform.position += new Vector3(dest.x - b.center.x, dest.y - b.min.y, dest.z - b.center.z);
            if (colision)
            {
                b = Limites(go);
                var c = go.AddComponent<BoxCollider>();
                c.center = go.transform.InverseTransformPoint(b.center);
                var ls = go.transform.lossyScale;
                c.size = new Vector3(b.size.x / Mathf.Max(0.0001f, ls.x), b.size.y / Mathf.Max(0.0001f, ls.y), b.size.z / Mathf.Max(0.0001f, ls.z));
            }
            return go;
        }

        static GameObject Caja(Transform padre, string n, Vector3 centro, Vector3 tam, Material m, bool colision = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = centro;
            go.transform.localScale = tam;
            if (m != null) go.GetComponent<Renderer>().sharedMaterial = m; else Object.DestroyImmediate(go.GetComponent<Renderer>());
            if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void Muro(Transform padre, Vector3 centro, Vector3 tam) { Caja(padre, "Colision", centro, tam, null); }

        static Light Luz(Transform padre, Vector3 pos, Color c, float intensidad, float rango, bool sombras = false)
        {
            var l = AddLight("Luz", padre, pos, LightType.Point, c, intensidad, rango);
            l.shadows = sombras ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        static Light Sol(Color c, float intensidad, Vector3 euler)
        {
            var l = new GameObject("Luz_Direccional").AddComponent<Light>();
            l.type = LightType.Directional; l.color = c; l.intensity = intensidad; l.shadows = LightShadows.Soft;
            l.transform.rotation = Quaternion.Euler(euler);
            return l;
        }

        static void Estrellas(Transform padre, int n, int semilla)
        {
            if (!M.ContainsKey("Esp_Estrella"))
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                m.SetColor("_BaseColor", new Color(1.6f, 1.6f, 2f));
                SaveMat("Esp_Estrella", m);
            }
            StarMesh(padre, "Estrellas_" + semilla, n, 0.22f, semilla, "Esp_Estrella");
        }

        static void Planetas(Transform padre, Vector3 centro)
        {
            E(padre, "Planet_1", centro + new Vector3(-150, 110, 330), 20, 70);
            E(padre, "Planet_6", centro + new Vector3(170, 70, 380), 0, 40);
            E(padre, "Planet_9", centro + new Vector3(40, 190, 480), 0, 120);
            E(padre, "Planet_3", centro + new Vector3(-260, 40, 260), 0, 24);
        }

        static Material MatResplandor(string n, Color c, float fuerza)
        {
            var m = Kit.Lit(c, 0.6f, 0f);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * fuerza);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return SaveMat(n, m);
        }

        // ───────── Inicio ─────────

        static void EscenaInicio()
        {
            var set = NuevaEscena("Inicio", new Color(0.32f, 0.28f, 0.45f), new Color(0.08f, 0.05f, 0.14f), 0.006f, new Color(0.02f, 0.015f, 0.05f));
            Sol(new Color(0.65f, 0.7f, 1f), 0.9f, new Vector3(35, 150, 0));
            var suelo = Retro("floor_ground_sand", new Vector2(14, 14), false, null, new Color(0.75f, 0.55f, 0.85f));
            Suelo(set, "Suelo", Vector3.zero, new Vector2(140, 140), suelo);
            Estrellas(set, 900, 11);
            Planetas(set, Vector3.zero);
            E(set, "Spaceship_FinnTheFrog", new Vector3(0, 0, 24), 210, 3.6f);
            E(set, "GeodesicDome", new Vector3(-18, 0, 28), 0, 10f);
            E(set, "House_Long", new Vector3(18, 0, 26), -30, 6f);
            E(set, "Roof_Radar", new Vector3(14, 0, 14), 40, 4f);
            foreach (var p in new[] { new Vector3(-12, 0, 6), new Vector3(12, 0, 8), new Vector3(-7, 0, 14), new Vector3(9, 0, 18) })
                E(set, "Rock_Large_" + (1 + Mathf.Abs((int)p.x) % 3), p, p.x * 10f, 3.5f);
            E(set, "Tree_Light_1", new Vector3(-9, 0, 3), 0, 6f); Luz(set, new Vector3(-9, 5, 3), new Color(0.4f, 1f, 0.8f), 3f, 12f);
            E(set, "Tree_Light_2", new Vector3(9.5f, 0, 4), 0, 6.5f); Luz(set, new Vector3(9.5f, 5, 4), new Color(1f, 0.5f, 0.9f), 3f, 12f);
            E(set, "Tree_Spiral_2", new Vector3(-15, 0, 12), 0, 8f);
            E(set, "Tree_Swirl_1", new Vector3(15, 0, 10), 0, 7f);
            E(set, "Pickup_Crate", new Vector3(-6, 0, 2.5f), 20, 1.1f);
            E(set, "Pickup_Crate", new Vector3(-6.4f, 1.1f, 2.6f), 60, 0.9f);
            var pedestal = MatResplandor("Esp_Pedestal", new Color(0.9f, 0.7f, 0.3f), 0.6f);
            for (int i = 0; i < 4; i++)
            {
                float x = -4.8f + i * 3.2f;
                Kit.Prim(PrimitiveType.Cylinder, set, new Vector3(x, 0.12f, 0), new Vector3(2.1f, 0.12f, 2.1f), pedestal, default, false, true).name = "Pedestal" + i;
                Mk(set, "Pedestal" + i, new Vector3(x, 0.24f, 0), 180f);
                Luz(set, new Vector3(x, 4.2f, -1.6f), new Color(1f, 0.85f, 0.65f), 7f, 7f, i == 1);
            }
            Mk(set, "CamTitulo", new Vector3(0, 2.1f, -8.2f));
            Mk(set, "MiraTitulo", new Vector3(0, 2.3f, 0));
            Luz(set, new Vector3(0, 3f, -5f), new Color(0.85f, 0.8f, 1f), 3f, 14f);
            new GameObject("Director").AddComponent<DirectorInicio>();
            GuardarEscena(Aventura.EscInicio);
        }

        // ───────── Intro: Puerto Chatarra ─────────

        static void EscenaIntro()
        {
            var set = NuevaEscena("Puerto", new Color(0.3f, 0.28f, 0.42f), new Color(0.1f, 0.06f, 0.16f), 0.008f, new Color(0.02f, 0.015f, 0.05f));
            Sol(new Color(0.6f, 0.65f, 1f), 0.7f, new Vector3(30, 200, 0));
            Estrellas(set, 1100, 21);
            Planetas(set, new Vector3(0, 0, 20));
            var arena = Retro("floor_stone_sand_random", new Vector2(10, 10), false, null, new Color(0.7f, 0.6f, 0.75f));
            Suelo(set, "Suelo", new Vector3(0, 0, -10), new Vector2(90, 46), arena);
            // muelle de madera sobre el vacío
            var tablas = Retro("floor_wood_planks", new Vector2(2, 6), false, null, new Color(0.8f, 0.7f, 0.6f));
            Caja(set, "Muelle", new Vector3(0, 0.15f, 21), new Vector3(7, 0.3f, 30), tablas);
            for (int z = 8; z <= 34; z += 6)
                foreach (var x in new[] { -3.6f, 3.6f })
                {
                    E(set, "MetalSupport", new Vector3(x, 0.3f, z), 0, 3.2f);
                    Luz(set, new Vector3(x, 3.4f, z), new Color(1f, 0.7f, 0.4f), 4f, 9f);
                }
            // la barcaza: diminuta por fuera
            E(set, "Spaceship_RaeTheRedPanda", new Vector3(0, 0.3f, 41), 0, 2.4f);
            Luz(set, new Vector3(0, 4.5f, 36), new Color(1f, 0.6f, 0.3f), 8f, 14f);
            Luz(set, new Vector3(4, 3f, 44), new Color(0.5f, 0.7f, 1f), 5f, 12f);
            // el pueblo
            E(set, "House_Single", new Vector3(-14, 0, -2), 70, 6f);
            E(set, "House_Long", new Vector3(-16, 0, -14), 90, 6.5f);
            E(set, "Building_L", new Vector3(14, 0, -6), -100, 9f);
            E(set, "GeodesicDome", new Vector3(18, 0, -22), 0, 11f);
            E(set, "House_Cylinder", new Vector3(-10, 0, -26), 0, 7f);
            E(set, "Roof_Antenna", new Vector3(12, 0, 6), 0, 6f);
            E(set, "SolarPanel_Ground", new Vector3(9, 0, -16), 30, 2.5f);
            foreach (var p in new[] { new Vector3(-6, 0, -6), new Vector3(7, 0, -12), new Vector3(-9, 0, 6), new Vector3(10, 0, 2) })
                E(set, "Rock_" + (1 + Mathf.Abs((int)p.z) % 4), p, p.x * 17f, 1.6f);
            E(set, "Tree_Light_1", new Vector3(-7, 0, 2), 0, 6f); Luz(set, new Vector3(-7, 5, 2), new Color(0.4f, 1f, 0.8f), 3f, 12f);
            E(set, "Tree_Lava_2", new Vector3(8, 0, -2), 0, 5.5f); Luz(set, new Vector3(8, 4, -2), new Color(1f, 0.4f, 0.2f), 3f, 10f);
            // el rincón de Grog: cajas como mesa y un farol
            E(set, "Pickup_Crate", new Vector3(3.2f, 0, 4.6f), 15, 1.0f);
            E(set, "Pickup_Crate", new Vector3(4.6f, 0, 3.4f), 40, 0.8f);
            E(set, "Pickup_Jar", new Vector3(3.2f, 1.0f, 4.6f), 0, 0.35f);
            Luz(set, new Vector3(3.8f, 2.6f, 5f), new Color(1f, 0.75f, 0.4f), 4f, 7f, true);
            K(set, "mini-dungeon", "barrel", new Vector3(-2.5f, 0, 6.5f), 0, 0.3f);
            K(set, "mini-dungeon", "barrel", new Vector3(-3.2f, 0, 7.4f), 30, 0.3f);
            K(set, "mini-dungeon", "banner", new Vector3(2.6f, 0, 7.3f), 180, 0.4f);

            Mk(set, "ProtaEntrada", new Vector3(-6, 0, -14), 20);
            Mk(set, "ProtaGrog", new Vector3(2.0f, 0, 3.8f), 0);
            Mk(set, "Grog", new Vector3(4.1f, 0, 6.3f), 210);
            Mk(set, "PuertaBarca", new Vector3(0, 0.3f, 35.5f), 0);
            Mk(set, "GrogMuelle", new Vector3(1.4f, 0.3f, 27f), 330);
            Mk(set, "ProtaMuelle", new Vector3(-0.6f, 0.3f, 26.4f), 20);
            Mk(set, "Barca", new Vector3(0, 2.2f, 39));
            Mk(set, "CamCielo", new Vector3(0, 3, -28));
            Mk(set, "MiraCielo", new Vector3(10, 45, 80));
            Mk(set, "CamPuerto", new Vector3(-16, 10, -24));
            Mk(set, "MiraPuerto", new Vector3(2, 1, 12));
            Mk(set, "CamLlegada", new Vector3(-1, 2.4f, -7));
            Mk(set, "CamBarca", new Vector3(5.5f, 3.2f, 21.5f));
            new GameObject("Director").AddComponent<DirectorIntro>();
            GuardarEscena(Aventura.EscIntro);
        }

        // ───────── Barco por dentro ─────────

        static void EscenaBarco()
        {
            var set = NuevaEscena("Barco", new Color(0.55f, 0.43f, 0.36f), new Color(0.16f, 0.1f, 0.07f), 0.005f, new Color(0.03f, 0.02f, 0.015f));
            Sol(new Color(1f, 0.82f, 0.62f), 0.45f, new Vector3(60, 30, 0));
            var suelo = Retro("floor_wood_planks_wide", new Vector2(8, 16), false, null, new Color(0.85f, 0.7f, 0.55f));
            var pared = Retro("wall_timber_structure", Vector2.one, false, null, new Color(0.8f, 0.68f, 0.56f));
            var techo = Retro("floor_wood_planks_damaged", new Vector2(8, 16), false, null, new Color(0.45f, 0.35f, 0.3f));
            const float W = 14f, L = 58f, H = 13f;
            Suelo(set, "Suelo", new Vector3(0, 0, L * 0.5f), new Vector2(W * 2, L), suelo);
            Muro(set, new Vector3(0, -0.5f, L * 0.5f), new Vector3(W * 2, 1, L));
            var t = Quad(set, "Techo", new Vector3(0, H, L * 0.5f), new Vector2(W * 2, L), techo, 0f);
            t.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            Pared(set, "ParedIzq", new Vector3(-W, 0, L * 0.5f), L, H, pared, -90);
            Pared(set, "ParedDer", new Vector3(W, 0, L * 0.5f), L, H, pared, 90);
            Pared(set, "ParedEntrada", new Vector3(0, 0, 0), W * 2, H, pared, 180);
            Pared(set, "ParedFondoIzq", new Vector3(-(W + 2.5f) * 0.5f, 0, L), W - 2.5f, H, pared, 0);
            Pared(set, "ParedFondoDer", new Vector3((W + 2.5f) * 0.5f, 0, L), W - 2.5f, H, pared, 0);
            var dintel = Pared(set, "Dintel", new Vector3(0, 5.5f, L), 5f, H - 5.5f, pared, 0);
            Muro(set, new Vector3(-W - 0.5f, H * 0.5f, L * 0.5f), new Vector3(1, H, L));
            Muro(set, new Vector3(W + 0.5f, H * 0.5f, L * 0.5f), new Vector3(1, H, L));
            Muro(set, new Vector3(0, H * 0.5f, -0.5f), new Vector3(W * 2, H, 1));
            Muro(set, new Vector3(-(W + 2.5f) * 0.5f, H * 0.5f, L + 0.5f), new Vector3(W - 2.5f, H, 1));
            Muro(set, new Vector3((W + 2.5f) * 0.5f, H * 0.5f, L + 0.5f), new Vector3(W - 2.5f, H, 1));

            // columnas y lámparas
            for (int z = 8; z <= 50; z += 14)
                foreach (var x in new[] { -9f, 9f })
                {
                    K(set, "mini-dungeon", "column", new Vector3(x, 0, z), 0, 0.45f, new Vector3(1f, 5f, 1f));
                    Muro(set, new Vector3(x, H * 0.5f, z), new Vector3(0.9f, H, 0.9f));
                }
            for (int z = 6; z <= 54; z += 12)
            {
                Luz(set, new Vector3(0, H - 2.5f, z), new Color(1f, 0.74f, 0.45f), 10f, 26f, z == 30);
                E(set, "Pickup_Sphere", new Vector3(0, H - 3.2f, z), 0, 0.9f);
            }
            // farolillos en las paredes
            for (int z = 4; z <= 54; z += 8)
                foreach (var x in new[] { -W + 0.4f, W - 0.4f })
                    Luz(set, new Vector3(x * 0.95f, 3.5f, z), new Color(1f, 0.6f, 0.3f), 3f, 8f);

            // mesas: la del mentiroso y las de la tripulación
            var mesaPf = AssetDatabase.LoadAssetAtPath<GameObject>(PMundo + "/Mesa.prefab");
            System.Action<Vector3, float> mesa = (p, s) =>
            {
                if (mesaPf == null) { Caja(set, "Mesa", p + Vector3.up * 0.55f, new Vector3(3, 1.1f, 2), Retro("floor_wood_planks", Vector2.one)); return; }
                var m = (GameObject)PrefabUtility.InstantiatePrefab(mesaPf, set);
                m.transform.localPosition = p; m.transform.localScale = Vector3.one * s;
                Muro(set, p + Vector3.up * 0.6f, new Vector3(3.4f * s, 1.2f, 3.4f * s));
            };
            mesa(new Vector3(0, 0, 26), 0.55f);
            var marcaMesa = Mk(set, "Mesa", new Vector3(0, 0, 26));
            Luz(set, new Vector3(0, 4.2f, 26), new Color(1f, 0.85f, 0.55f), 7f, 9f, true);
            Mk(set, "Vortice", new Vector3(0, 0, 28.6f), 180);
            Mk(set, "JugadorMesa", new Vector3(0, 0, 22.2f), 0);
            var decos = new[] { new Vector3(-7, 0, 13), new Vector3(7, 0, 13), new Vector3(-7, 0, 40), new Vector3(7, 0, 40) };
            for (int i = 0; i < decos.Length; i++)
            {
                mesa(decos[i], 0.42f);
                Mk(set, "Robot" + i, decos[i] + new Vector3(0, 0, 2.1f), 180);
                Luz(set, decos[i] + Vector3.up * 3.8f, new Color(1f, 0.8f, 0.5f), 4f, 7f);
            }
            // barriles, cajas y tesoros por la bodega
            foreach (var p in new[] { new Vector3(-12, 0, 4), new Vector3(-12.5f, 0, 5.5f), new Vector3(12, 0, 22), new Vector3(12.3f, 0, 24), new Vector3(-12, 0, 31), new Vector3(11.8f, 0, 46) })
                K(set, "mini-dungeon", "barrel", p, p.z * 13f, 0.35f);
            foreach (var p in new[] { new Vector3(-11.5f, 0, 18), new Vector3(11.5f, 0, 34), new Vector3(-11, 0, 50) })
                E(set, "Pickup_Crate", p, p.z * 7f, 1.3f, true);
            K(set, "mini-dungeon", "chest", new Vector3(-11, 0, 44), 90, 0.5f);
            K(set, "mini-dungeon", "banner", new Vector3(-W + 0.3f, 3f, 20), 90, 0.8f);
            K(set, "mini-dungeon", "banner", new Vector3(W - 0.3f, 3f, 32), -90, 0.8f);
            E(set, "Pickup_Thunder", new Vector3(12, 0, 52), 0, 1.4f);

            // la puerta dorada y su pasillo
            var oro = MatResplandor("Esp_PuertaDorada", new Color(1f, 0.75f, 0.25f), 0.5f);
            Caja(set, "PuertaDorada", new Vector3(0, 2.75f, L), new Vector3(5f, 5.5f, 0.6f), oro);
            Luz(set, new Vector3(0, 5f, L - 2f), new Color(1f, 0.8f, 0.4f), 6f, 9f);
            var pasillo = Retro("floor_stone_pattern", new Vector2(2, 8), false, null, new Color(0.7f, 0.65f, 0.6f));
            var paredP = Retro("wall_brick_stone_center", Vector2.one, false, null, new Color(0.65f, 0.6f, 0.6f));
            Suelo(set, "SueloPasillo", new Vector3(0, 0.001f, L + 7.5f), new Vector2(5, 15), pasillo);
            Muro(set, new Vector3(0, -0.5f, L + 7.5f), new Vector3(5, 1, 15));
            var tr = Caja(set, "Trampilla", new Vector3(0, -0.05f, L + 17f), new Vector3(5f, 0.1f, 4f), pasillo);
            Suelo(set, "SueloPasillo2", new Vector3(0, 0.001f, L + 22f), new Vector2(5, 6), pasillo);
            Muro(set, new Vector3(0, -0.5f, L + 22f), new Vector3(5, 1, 6));
            Pared(set, "PasilloIzq", new Vector3(-2.5f, 0, L + 12.5f), 25, 5.5f, paredP, -90);
            Pared(set, "PasilloDer", new Vector3(2.5f, 0, L + 12.5f), 25, 5.5f, paredP, 90);
            Pared(set, "PasilloFondo", new Vector3(0, 0, L + 25), 5, 5.5f, paredP, 0);
            Muro(set, new Vector3(-3f, 2.75f, L + 12.5f), new Vector3(1, 5.5f, 25));
            Muro(set, new Vector3(3f, 2.75f, L + 12.5f), new Vector3(1, 5.5f, 25));
            Muro(set, new Vector3(0, 2.75f, L + 25.5f), new Vector3(5, 5.5f, 1));
            Luz(set, new Vector3(0, 4.5f, L + 8), new Color(0.5f, 0.6f, 1f), 2.5f, 8f);
            Luz(set, new Vector3(0, 4.5f, L + 18), new Color(1f, 0.3f, 0.3f), 2.5f, 8f);
            Mk(set, "Trampilla", new Vector3(0, 0, L + 17f));

            Mk(set, "Guardia", new Vector3(2.9f, 0, L - 2.2f), 200);
            Mk(set, "Guardia2", new Vector3(-2.9f, 0, L - 2.2f), 160);
            Mk(set, "JugadorEntrada", new Vector3(0, 0, 7.5f), 0);
            Mk(set, "Polizon", new Vector3(0.6f, 0, 10.2f), 10);
            Mk(set, "GuardiaEntrada", new Vector3(1.9f, 0, 12.6f), 200);
            Mk(set, "JugadorPuerta", new Vector3(0, 0, L - 5f), 0);
            Mk(set, "CamPanoramica", new Vector3(0, 8.5f, 1.2f));
            Mk(set, "MiraPanoramica", new Vector3(0, 2, 40));
            new GameObject("Director").AddComponent<DirectorBarco>();
            GuardarEscena(Aventura.EscBarco);
        }

        // ───────── Mesa de cartas (escena de juego con la tripulación robot) ─────────

        static void EscenaMesa()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var juego = AssetDatabase.LoadAssetAtPath<GameObject>(JuegoPrefabPath);
            if (juego != null) PrefabUtility.InstantiatePrefab(juego);
            var marca = new GameObject("InicioEscena").AddComponent<InicioEscena>();
            marca.Escenario = Escenario.Taberna;
            marca.Acto = 0;
            GuardarEscena(Aventura.EscMesa);
        }

        // ───────── Precipicio ─────────

        static void Plataforma(Transform set, string n, float x0, float x1, float y, Material top, bool roca = true, float fondo = 2.2f)
        {
            float w = x1 - x0, cx = (x0 + x1) * 0.5f;
            Caja(set, n, new Vector3(cx, y - 0.35f, 0), new Vector3(w, 0.7f, fondo), top);
            if (!roca) return;
            int piezas = Mathf.Max(1, Mathf.RoundToInt(w / 3.5f));
            for (int k = 0; k < piezas; k++)
            {
                float x = x0 + (k + 0.5f) * w / piezas;
                var r = E(set, "Rock_Large_" + (1 + (int)Mathf.Abs(x) % 3), new Vector3(x, y - 0.7f - 2.4f, 0.3f), x * 31f, 2.6f);
                if (r != null) { r.transform.Rotate(180, 0, 0, Space.World); var b = Limites(r); r.transform.position += Vector3.up * ((y - 0.6f) - b.max.y); }
            }
        }

        static void Moneda(Transform set, Vector3 p, GameObject modelo)
        {
            GameObject go;
            if (modelo != null) { go = (GameObject)PrefabUtility.InstantiatePrefab(modelo, set); go.transform.localPosition = p; go.transform.localScale = Vector3.one * 0.32f; }
            else go = Kit.Prim(PrimitiveType.Cylinder, set, p, new Vector3(0.4f, 0.04f, 0.4f), MatResplandor("Esp_Moneda", new Color(1f, 0.8f, 0.3f), 0.8f), new Vector3(90, 0, 0), false, false);
            go.name = "Doblon";
            go.AddComponent<Recogible>().Valor = 1;
        }

        /// <summary>Una franja de pinchos que cruza la plataforma de lado a lado (para el Abismo en 3D).</summary>
        static void PinchosAncho(Transform set, float x, float y)
        {
            for (float z = -FondoAbismo * 0.5f + 0.8f; z < FondoAbismo * 0.5f; z += 1.6f)
                K(set, "mini-dungeon", "trap", new Vector3(x, y, z), 0, 0.4f);
            var t = new GameObject("Pinchos").transform;
            t.SetParent(set, false);
            t.localPosition = new Vector3(x, y, 0);
            var tr = t.gameObject.AddComponent<Trampa>(); tr.Ancho = 1.6f; tr.Fondo = FondoAbismo + 0.6f;
            Luz(set, new Vector3(x, y + 1.2f, -1.5f), new Color(1f, 0.35f, 0.25f), 2f, 5f);
        }

        static void Pinchos(Transform set, float x, float y)
        {
            var go = K(set, "mini-dungeon", "trap", new Vector3(x, y, 0), 0, 0.4f);
            var t = new GameObject("Pinchos").transform;
            t.SetParent(set, false);
            t.localPosition = new Vector3(x, y, 0);
            t.gameObject.AddComponent<Trampa>().Ancho = 1.6f;
            var luz = Luz(set, new Vector3(x, y + 1.2f, -1f), new Color(1f, 0.35f, 0.25f), 1.6f, 3.5f);
        }

        static void EscenaPrecipicio()
        {
            var set = NuevaEscena("Precipicio", new Color(0.3f, 0.25f, 0.45f), new Color(0.07f, 0.03f, 0.12f), 0.01f, new Color(0.015f, 0.008f, 0.03f));
            Sol(new Color(0.7f, 0.6f, 1f), 0.8f, new Vector3(40, -30, 0));
            Estrellas(set, 1400, 31);
            Planetas(set, new Vector3(50, -20, 0));
            var piedra = Retro("floor_stone_pattern_small", new Vector2(3, 1), false, null, new Color(0.42f, 0.36f, 0.55f));
            var moneda = AssetDatabase.LoadAssetAtPath<GameObject>(PPersonajes + "/Moneda.prefab");

            Plataforma(set, "P0", -4, 8, 0, piedra);
            Plataforma(set, "P1", 10.5f, 15, 0.8f, piedra);
            Plataforma(set, "P2", 18, 23, 2f, piedra);
            var movil = Caja(set, "PlataformaMovil1", new Vector3(26.5f, 1.65f, 0), new Vector3(3.2f, 0.7f, 2.2f), MatResplandor("Esp_Plataforma", new Color(0.45f, 0.9f, 1f), 0.35f));
            movil.AddComponent<PlataformaMovil>().Recorrido = new Vector3(5f, 0, 0);
            Plataforma(set, "P4", 35, 43, 1f, piedra);
            Plataforma(set, "P5", 45.5f, 48, 3f, piedra);
            Plataforma(set, "P6", 50.5f, 53.5f, 5f, piedra);
            Plataforma(set, "P7", 57, 67, 4f, piedra);
            var movil2 = Caja(set, "PlataformaMovil2", new Vector3(70.5f, 3.65f, 0), new Vector3(3.2f, 0.7f, 2.2f), MatResplandor("Esp_Plataforma", new Color(0.45f, 0.9f, 1f), 0.35f));
            var pm2 = movil2.AddComponent<PlataformaMovil>(); pm2.Recorrido = new Vector3(0, 4.2f, 0); pm2.Periodo = 3.5f;
            Plataforma(set, "P9", 74, 80, 8f, piedra);
            Plataforma(set, "P10", 83, 86, 7f, piedra);
            Plataforma(set, "P11", 89, 92, 6f, piedra);
            Plataforma(set, "P12", 96, 112, 5f, piedra);

            // decorado
            E(set, "Tree_Floating_1", new Vector3(14, 6, 26), 0, 6f);
            E(set, "Tree_Floating_2", new Vector3(46, 10, 30), 0, 7f);
            E(set, "Tree_Floating_3", new Vector3(86, 13, 28), 0, 6f);
            E(set, "Tree_Light_1", new Vector3(5, 0, 1.2f), 0, 4.5f); Luz(set, new Vector3(5, 4, 0), new Color(0.4f, 1f, 0.8f), 3f, 10f);
            E(set, "Tree_Light_2", new Vector3(40, 1, 1.2f), 0, 4.5f); Luz(set, new Vector3(40, 5, 0), new Color(1f, 0.5f, 0.9f), 3f, 10f);
            E(set, "Tree_Spikes_1", new Vector3(62, 4, 1.4f), 0, 3.5f);
            E(set, "Plant_2", new Vector3(20, 2, 1.3f), 0, 1.2f);
            E(set, "Plant_3", new Vector3(77, 8, 1.3f), 0, 1.2f);
            E(set, "Bush_1", new Vector3(99, 5, 1.4f), 0, 1.4f);
            for (int i = 0; i < 14; i++)
            {
                float x = i * 9f - 4f;
                E(set, "Rock_" + (1 + i % 4), new Vector3(x, -9 + (i * 7) % 11, 18 + (i * 13) % 20), i * 40f, 3f + (i % 3) * 2f);
            }
            // luz suave que sigue el camino
            for (int x = 0; x <= 110; x += 14) Luz(set, new Vector3(x, 9, -4), new Color(0.65f, 0.6f, 1f), 3f, 18f);

            // monedas en los saltos
            foreach (var p in new[] { new Vector3(9.5f, 2.2f, 0), new Vector3(16.5f, 3.2f, 0), new Vector3(20, 3.2f, 0), new Vector3(31, 3.4f, 0), new Vector3(33, 3.4f, 0),
                                      new Vector3(38, 2.2f, 0), new Vector3(40, 2.2f, 0), new Vector3(49.5f, 6.5f, 0), new Vector3(55, 7.5f, 0), new Vector3(60, 5.2f, 0),
                                      new Vector3(64, 5.2f, 0), new Vector3(72, 9.5f, 0), new Vector3(77, 9.2f, 0), new Vector3(87.5f, 9f, 0), new Vector3(94, 8f, 0) })
                Moneda(set, p, moneda);
            var vida = E(set, "Pickup_Health", new Vector3(62, 4.6f, 0), 0, 0.8f);
            if (vida != null) { vida.name = "Corazon"; var r = vida.AddComponent<Recogible>(); r.Corazon = true; }

            // bichos (Marca_Bicho_<id>_<n>; la escala X es el rango de patrulla)
            Mk(set, "Bicho_babosa_1", new Vector3(20.5f, 2f, 0)).localScale = new Vector3(1.8f, 1, 1);
            Mk(set, "Bicho_ojete_2", new Vector3(39, 1f, 0)).localScale = new Vector3(3f, 1, 1);
            Mk(set, "Bicho_volador_3", new Vector3(55.5f, 6.5f, 0)).localScale = new Vector3(1.2f, 1, 1);
            Mk(set, "Bicho_babosa_4", new Vector3(60, 4f, 0)).localScale = new Vector3(2.5f, 1, 1);
            Mk(set, "Bicho_ojete_5", new Vector3(65, 4f, 0)).localScale = new Vector3(1.6f, 1, 1);
            Mk(set, "Bicho_ojete_6", new Vector3(77, 8f, 0)).localScale = new Vector3(2.4f, 1, 1);
            Mk(set, "Bicho_volador_7", new Vector3(94, 8.5f, 0)).localScale = new Vector3(1.4f, 1, 1);
            Mk(set, "Bicho_babosa_8", new Vector3(102, 5f, 0)).localScale = new Vector3(3f, 1, 1);

            Mk(set, "Inicio", new Vector3(0, 0.05f, 0), 90);
            Mk(set, "Control_1", new Vector3(36.5f, 1.1f, 0));
            Mk(set, "Control_2", new Vector3(58, 4.1f, 0));
            Mk(set, "Control_3", new Vector3(75.5f, 8.1f, 0));
            foreach (var c in new[] { new Vector3(36.5f, 1, 1.4f), new Vector3(58, 4, 1.4f), new Vector3(75.5f, 8, 1.4f) })
            {
                E(set, "MetalSupport", c, 0, 2.6f);
                Luz(set, c + Vector3.up * 2.8f, new Color(0.5f, 1f, 0.6f), 2.5f, 6f);
            }
            // la puerta del final
            var puerta = E(set, "House_Door", new Vector3(108, 5, 0.8f), 180, 4f);
            Luz(set, new Vector3(108, 7.5f, -1.5f), new Color(1f, 0.8f, 0.4f), 6f, 10f);
            Mk(set, "Meta", new Vector3(108, 5.2f, 0));
            new GameObject("Director").AddComponent<DirectorPlataformas>();
            GuardarEscena(Aventura.EscPrecipicio);
        }

        /// <summary>Isla flotante del Abismo en 3D: losa de piedra con borde que brilla (para medir los saltos) y rocas colgando.</summary>
        static void Isla(Transform set, string n, Vector3 c, float ancho, float fondo, Material top, Material borde)
        {
            Caja(set, n, new Vector3(c.x, c.y - 0.35f, c.z), new Vector3(ancho, 0.7f, fondo), top);
            // borde luminoso, sin colisión, un pelín por encima de la cara superior
            float hx = ancho * 0.5f, hz = fondo * 0.5f, g = 0.12f;
            Caja(set, "Borde", new Vector3(c.x, c.y + 0.01f, c.z - hz + g * 0.5f), new Vector3(ancho, 0.04f, g), borde, false);
            Caja(set, "Borde", new Vector3(c.x, c.y + 0.01f, c.z + hz - g * 0.5f), new Vector3(ancho, 0.04f, g), borde, false);
            Caja(set, "Borde", new Vector3(c.x - hx + g * 0.5f, c.y + 0.01f, c.z), new Vector3(g, 0.04f, fondo), borde, false);
            Caja(set, "Borde", new Vector3(c.x + hx - g * 0.5f, c.y + 0.01f, c.z), new Vector3(g, 0.04f, fondo), borde, false);
            int nx = Mathf.Max(1, Mathf.RoundToInt(ancho / 3.2f)), nz = Mathf.Max(1, Mathf.RoundToInt(fondo / 3.2f));
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                {
                    float x = c.x - hx + (i + 0.5f) * ancho / nx, z = c.z - hz + (k + 0.5f) * fondo / nz;
                    float alto = 2.2f + ((i * 7 + k * 3 + (int)Mathf.Abs(c.x)) % 4) * 0.7f;
                    var r = E(set, "Rock_Large_" + (1 + (i + k + (int)Mathf.Abs(c.x)) % 3), new Vector3(x, c.y - 3f, z), x * 31f + z * 17f, alto);
                    if (r != null) { r.transform.Rotate(180, 0, 0, Space.World); var b = Limites(r); r.transform.position += Vector3.up * ((c.y - 0.6f) - b.max.y); }
                }
        }

        /// <summary>Tablón estrecho entre dos puntos (las caras superiores en a y b).</summary>
        static void Tabla(Transform set, string n, Vector3 a, Vector3 b, float ancho, Material m, Material borde)
        {
            var d = b - a;
            var go = Caja(set, n, (a + b) * 0.5f - Vector3.up * 0.2f, new Vector3(ancho, 0.4f, d.magnitude + 0.6f), m);
            go.transform.rotation = Quaternion.LookRotation(d.normalized);
            foreach (float lado in new[] { -1f, 1f })
            {
                var t = Caja(set, "BordeTabla", Vector3.zero, new Vector3(0.08f, 0.05f, d.magnitude + 0.6f), borde, false).transform;
                t.rotation = go.transform.rotation;
                t.position = (a + b) * 0.5f + go.transform.right * lado * (ancho * 0.5f - 0.04f) + Vector3.up * 0.01f;
            }
            // cuerdas y postes en los extremos (decorado)
            foreach (var p in new[] { a, b })
                foreach (float lado in new[] { -1f, 1f })
                    Caja(set, "Poste", p + go.transform.right * lado * (ancho * 0.5f + 0.1f) + Vector3.up * 0.45f, new Vector3(0.14f, 0.9f, 0.14f), m, false);
        }

        /// <summary>Campo de pinchos (ancho a lo largo de su X local, fondo a lo largo de su Z local).</summary>
        static void PinchosCampo(Transform set, Vector3 c, float ancho, float fondo, float yaw)
        {
            var t = new GameObject("Pinchos").transform;
            t.SetParent(set, false);
            t.localPosition = c;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            for (float x = -ancho * 0.5f + 0.8f; x < ancho * 0.5f + 0.01f; x += 1.6f)
                for (float z = -fondo * 0.5f + 0.8f; z < fondo * 0.5f + 0.01f; z += 1.6f)
                {
                    var p = c + t.rotation * new Vector3(x, 0, z);
                    K(set, "mini-dungeon", "trap", p, yaw, 0.4f);
                }
            var tr = t.gameObject.AddComponent<Trampa>(); tr.Ancho = ancho; tr.Fondo = fondo + 0.4f;
            Luz(set, c + Vector3.up * 1.3f, new Color(1f, 0.35f, 0.25f), 2.2f, 5f);
        }

        const float FondoAbismo = 6f;

        /// <summary>Escena 5 · El Abismo en 3D (4 tramos de dificultad creciente) y el acertijo de las dos puertas.</summary>
        static void EscenaAbismo()
        {
            var set = NuevaEscena("Abismo", new Color(0.3f, 0.25f, 0.45f), new Color(0.07f, 0.03f, 0.12f), 0.008f, new Color(0.015f, 0.008f, 0.03f));
            Sol(new Color(0.75f, 0.68f, 1f), 1.15f, new Vector3(48, -35, 0));
            Estrellas(set, 1600, 31);
            Planetas(set, new Vector3(80, -20, 0));
            var piedra = Retro("floor_stone_pattern_small", new Vector2(3, 1), false, null, new Color(0.55f, 0.48f, 0.68f));
            var moneda = AssetDatabase.LoadAssetAtPath<GameObject>(PPersonajes + "/Moneda.prefab");
            var azulMovil = MatResplandor("Esp_Plataforma", new Color(0.45f, 0.9f, 1f), 0.35f);

            var bordeMat = MatResplandor("Esp_BordeIsla", new Color(0.55f, 0.85f, 1f), 1.2f);
            var tabla = Retro("wall_timber_structure", new Vector2(1, 4), false, null, new Color(0.55f, 0.42f, 0.35f));

            // El camino serpentea en 3D (izquierda, derecha, arriba y abajo): islas, tablones y piedras para saltar.
            // ── Tramo 1: aprender (saltar entre piedras, un tablón, pinchos y un slime)
            Isla(set, "I0", new Vector3(3f, 0f, 0f), 14f, 9f, piedra, bordeMat);
            Isla(set, "S1", new Vector3(12.5f, 0.4f, 2.5f), 3f, 3f, piedra, bordeMat);
            Isla(set, "S2", new Vector3(16f, 0.9f, 5.5f), 3f, 3f, piedra, bordeMat);
            Isla(set, "I1", new Vector3(22.5f, 1.3f, 7f), 8f, 7f, piedra, bordeMat);
            PinchosCampo(set, new Vector3(21.5f, 1.3f, 7f), 1.6f, 7f, 0);
            Mk(set, "Slime_1", new Vector3(25f, 1.3f, 8.5f));
            Tabla(set, "Tabla1", new Vector3(26.5f, 1.3f, 5f), new Vector3(29f, 1.6f, 1.2f), 1.6f, tabla, bordeMat);
            Isla(set, "I2", new Vector3(31f, 1.6f, 0f), 6f, 6f, piedra, bordeMat);
            Mk(set, "Control_1", new Vector3(31f, 1.7f, 0f), 90);

            // ── Tramo 2: brutos que empujan, plataforma móvil en profundidad, slimes con pinchos y piedras en zigzag
            Isla(set, "I3", new Vector3(39.5f, 1.6f, -1f), 9f, 8f, piedra, bordeMat);
            Mk(set, "Bruto_1", new Vector3(39.5f, 1.6f, -1f), 90).localScale = new Vector3(2.6f, 1, 1);   // patrulla de lado a lado (eje Z)
            var movil = Caja(set, "PlataformaMovil1", new Vector3(46.2f, 1.25f, -2f), new Vector3(3.4f, 0.7f, 3.4f), azulMovil);
            var pm1 = movil.AddComponent<PlataformaMovil>(); pm1.Recorrido = new Vector3(0f, 0f, -6.5f); pm1.Periodo = 4.5f;
            Isla(set, "I4", new Vector3(51.5f, 2.2f, -8.5f), 7f, 7f, piedra, bordeMat);
            Mk(set, "Slime_2", new Vector3(50f, 2.2f, -10f));
            PinchosCampo(set, new Vector3(52f, 2.2f, -7.3f), 1.6f, 4.4f, 0);
            Mk(set, "Slime_3", new Vector3(54f, 2.2f, -6.5f));
            Isla(set, "S3", new Vector3(57.5f, 2.8f, -5.5f), 2.6f, 2.6f, piedra, bordeMat);
            Isla(set, "S4", new Vector3(60f, 3.3f, -2.5f), 2.6f, 2.6f, piedra, bordeMat);
            Isla(set, "S5", new Vector3(62.3f, 3.3f, 0.8f), 2.6f, 2.6f, piedra, bordeMat);
            Isla(set, "I5", new Vector3(68.5f, 3f, 2f), 10f, 8f, piedra, bordeMat);
            Mk(set, "Control_2", new Vector3(64.6f, 3.1f, 2f), 90);
            Mk(set, "Bruto_2", new Vector3(69.5f, 3f, 3.5f)).localScale = new Vector3(2.2f, 1, 1);
            PinchosCampo(set, new Vector3(71.5f, 3f, -0.4f), 4.8f, 1.6f, 0);    // franja a lo largo: rodéala

            // ── Tramo 3: todo junto (tablón con medusa, brutos al borde, ascensor y bajada en escalera)
            Tabla(set, "Tabla2", new Vector3(73.8f, 3f, 4.5f), new Vector3(77.5f, 4.5f, 7f), 1.4f, tabla, bordeMat);
            Isla(set, "I6", new Vector3(79.5f, 4.5f, 7.5f), 4.5f, 4.5f, piedra, bordeMat);
            Mk(set, "Bicho_volador_1", new Vector3(83.5f, 6.3f, 7.5f)).localScale = new Vector3(1.3f, 1, 1);
            Isla(set, "I7", new Vector3(90f, 4f, 6f), 11f, 7f, piedra, bordeMat);
            Mk(set, "Slime_4", new Vector3(86.5f, 4f, 4.5f));
            Mk(set, "Bruto_3", new Vector3(90f, 4f, 6f), 90).localScale = new Vector3(2.2f, 1, 1);
            Mk(set, "Slime_5", new Vector3(93.5f, 4f, 7.8f));
            var movil2 = Caja(set, "PlataformaMovil2", new Vector3(97.6f, 3.65f, 5f), new Vector3(3.4f, 0.7f, 3.4f), azulMovil);
            var pm2 = movil2.AddComponent<PlataformaMovil>(); pm2.Recorrido = new Vector3(0, 4.2f, 0); pm2.Periodo = 3.5f;
            Isla(set, "I8", new Vector3(104f, 8f, 4f), 9f, 7f, piedra, bordeMat);
            Mk(set, "Control_3", new Vector3(101f, 8.1f, 4f), 90);
            PinchosCampo(set, new Vector3(104.5f, 8f, 2.6f), 1.6f, 4.2f, 0);
            Mk(set, "Bruto_4", new Vector3(106.8f, 8f, 4f), 90).localScale = new Vector3(1.6f, 1, 1);
            Isla(set, "S6", new Vector3(110.5f, 7.5f, 1.2f), 3f, 3f, piedra, bordeMat);
            Isla(set, "I9", new Vector3(115f, 7f, -1.5f), 5f, 5f, piedra, bordeMat);
            Mk(set, "Slime_6", new Vector3(115.5f, 7f, -1f));
            Isla(set, "I10", new Vector3(121f, 6f, -2f), 5f, 4f, piedra, bordeMat);
            Mk(set, "Bicho_ojete_2", new Vector3(121f, 6f, -2f)).localScale = new Vector3(1.4f, 1, 1);
            Tabla(set, "Tabla3", new Vector3(123.4f, 6f, -1.6f), new Vector3(130.2f, 5f, 0f), 1.6f, tabla, bordeMat);

            // atajos con premio fuera del camino (opcionales)
            Isla(set, "Premio1", new Vector3(14f, 1.6f, -6f), 3.2f, 3.2f, piedra, bordeMat);
            Isla(set, "Premio2", new Vector3(60.5f, 4.6f, -9f), 3f, 3f, piedra, bordeMat);
            Isla(set, "Premio3", new Vector3(96f, 6.2f, 12f), 3f, 3f, piedra, bordeMat);

            // ── Tramo 4: zona segura y la plaza de las dos puertas (en 3D: se camina, se habla y se abre)
            Isla(set, "P14", new Vector3(134.5f, 5f, 0f), 9f, 6f, piedra, bordeMat);
            Mk(set, "Control_4", new Vector3(132f, 5.1f, 0), 90);
            Isla(set, "Plaza", new Vector3(149f, 5f, -1.5f), 20f, 12f, piedra, bordeMat);
            Mk(set, "Acertijo", new Vector3(140.5f, 5f, 0));
            var madera = Retro("wall_timber_structure", Vector2.one, false, null, new Color(0.6f, 0.5f, 0.45f));
            var hoja = Retro("door_wood", Vector2.one, false, null, new Color(0.75f, 0.6f, 0.5f));
            var hueco = Retro("wall_rock", Vector2.one, false, null, new Color(0.05f, 0.03f, 0.06f));
            var marco = MatResplandor("Esp_MarcoPuerta", new Color(1f, 0.72f, 0.3f), 0.7f);
            var rojoTela = MatResplandor("Esp_TelaRoja", new Color(0.75f, 0.12f, 0.12f), 0.25f);
            var azulTela = MatResplandor("Esp_TelaAzul", new Color(0.15f, 0.3f, 0.85f), 0.25f);
            // fachada con grosor: tramos de muro (con colisión) y huecos de verdad en las puertas
            const float zMuro = 2.4f;
            foreach (var tramo in new[] { new Vector2(139.4f, 144.8f), new Vector2(147.2f, 150.8f), new Vector2(153.2f, 158.6f) })
                Caja(set, "Muro", new Vector3((tramo.x + tramo.y) * 0.5f, 8.5f, zMuro), new Vector3(tramo.y - tramo.x, 7f, 0.6f), madera);
            foreach (var px in new[] { 146f, 152f })
                Caja(set, "Dintel", new Vector3(px, 10.25f, zMuro), new Vector3(2.4f, 3.5f, 0.6f), madera);
            Caja(set, "Cornisa", new Vector3(149f, 12.2f, zMuro - 0.2f), new Vector3(20.6f, 0.5f, 1.4f), marco, false);
            foreach (var tx in new[] { 139.4f, 158.6f })
            {
                Caja(set, "Torre", new Vector3(tx, 9.2f, zMuro - 0.1f), new Vector3(1.4f, 8.4f, 1.4f), madera);
                Caja(set, "Remate", new Vector3(tx, 13.6f, zMuro - 0.1f), new Vector3(1.8f, 0.5f, 1.8f), marco, false);
                Luz(set, new Vector3(tx, 13.2f, zMuro - 1.2f), new Color(1f, 0.6f, 0.3f), 4f, 9f);
            }
            // estandartes: rojo y azul, uno por portero (encima de cada uno)
            Caja(set, "EstandarteRojo", new Vector3(148.3f, 9.6f, zMuro - 0.35f), new Vector3(1.1f, 3f, 0.06f), rojoTela, false);
            Caja(set, "EstandarteAzul", new Vector3(149.7f, 9.6f, zMuro - 0.35f), new Vector3(1.1f, 3f, 0.06f), azulTela, false);
            for (int i = 0; i < 2; i++)
            {
                float px = i == 0 ? 146f : 152f;
                // pasillo oscuro detrás de cada puerta
                Caja(set, "PasilloSuelo", new Vector3(px, 4.65f, 5.3f), new Vector3(2.4f, 0.7f, 5f), hueco);
                Caja(set, "PasilloFondo", new Vector3(px, 7f, 7.9f), new Vector3(2.6f, 5f, 0.3f), hueco);
                Caja(set, "PasilloLado", new Vector3(px - 1.35f, 7f, 5.3f), new Vector3(0.3f, 5f, 5.4f), hueco);
                Caja(set, "PasilloLado", new Vector3(px + 1.35f, 7f, 5.3f), new Vector3(0.3f, 5f, 5.4f), hueco);
                Caja(set, "PasilloTecho", new Vector3(px, 8.55f, 5.3f), new Vector3(2.6f, 0.3f, 5.4f), hueco, false);
                // la hoja gira sobre su bisagra (la abre el director)
                var bisagra = new GameObject("Bisagra_" + i).transform;
                bisagra.SetParent(set, false);
                bisagra.localPosition = new Vector3(px - 1.05f, 6.7f, zMuro - 0.15f);
                var h = Caja(set, "HojaPuerta", new Vector3(px, 6.7f, zMuro - 0.15f), new Vector3(2.1f, 3.3f, 0.15f), hoja);
                h.transform.SetParent(bisagra, true);
                Caja(set, "Pomo", new Vector3(px + 0.7f, 6.6f, zMuro - 0.3f), new Vector3(0.18f, 0.18f, 0.1f), marco, false).transform.SetParent(h.transform, true);
                Caja(set, "MarcoIzq", new Vector3(px - 1.3f, 6.85f, zMuro - 0.35f), new Vector3(0.3f, 3.7f, 0.3f), marco, false);
                Caja(set, "MarcoDer", new Vector3(px + 1.3f, 6.85f, zMuro - 0.35f), new Vector3(0.3f, 3.7f, 0.3f), marco, false);
                Caja(set, "Dintel", new Vector3(px, 8.75f, zMuro - 0.35f), new Vector3(2.9f, 0.3f, 0.3f), marco, false);
                // escalón y antorchas a los lados
                Caja(set, "Escalon", new Vector3(px, 5.1f, zMuro - 0.8f), new Vector3(3f, 0.2f, 0.9f), piedra);
                Luz(set, new Vector3(px, 8.4f, zMuro - 1.4f), new Color(1f, 0.8f, 0.5f), 4f, 7f);
                Mk(set, i == 0 ? "PuertaIzqSuelo" : "PuertaDerSuelo", new Vector3(px, 5.05f, zMuro - 1.2f), 0);
            }
            Luz(set, new Vector3(149f, 10f, -4f), new Color(0.8f, 0.7f, 1f), 4f, 16f);
            Mk(set, "PuertaIzq", new Vector3(146f, 9.6f, zMuro - 0.6f));
            Mk(set, "PuertaDer", new Vector3(152f, 9.6f, zMuro - 0.6f));
            Mk(set, "Inscripcion", new Vector3(149f, 12.9f, zMuro - 0.6f));
            Mk(set, "PorteroRojo", new Vector3(148.3f, 5f, 0.9f), 180);
            Mk(set, "PorteroAzul", new Vector3(149.7f, 5f, 0.9f), 180);
            Mk(set, "CamAcertijo", new Vector3(142.5f, 8.6f, -11f));
            Mk(set, "MiraAcertijo", new Vector3(148.6f, 6.6f, 0f));
            // columnas y braseros en la plaza (dan profundidad y sirven para orientarse)
            foreach (var c in new[] { new Vector3(141.6f, 5f, -6.9f), new Vector3(156.4f, 5f, -6.9f) })
            {
                Caja(set, "Columna", c + Vector3.up * 1.6f, new Vector3(0.7f, 3.2f, 0.7f), madera).layer = 2;   // la cámara no choca con ellas
                Caja(set, "Brasero", c + Vector3.up * 3.35f, new Vector3(1f, 0.3f, 1f), marco, false);
                Luz(set, c + Vector3.up * 4f, new Color(1f, 0.55f, 0.25f), 3f, 8f);
            }

            // la guarida de la bestia (detrás de la puerta falsa), lejos del camino
            var roca = Retro("wall_rock", new Vector2(2, 1), false, null, new Color(0.35f, 0.2f, 0.2f));
            Caja(set, "SueloCuarto", new Vector3(300f, 4.65f, 0f), new Vector3(20f, 0.7f, 8f), roca);
            Pared(set, "FondoCuarto", new Vector3(300f, 5f, 3.5f), 20f, 9f, roca, 0);
            Muro(set, new Vector3(289.5f, 9f, 0), new Vector3(1, 9, 8));
            Muro(set, new Vector3(310.5f, 9f, 0), new Vector3(1, 9, 8));
            Luz(set, new Vector3(296f, 8f, -2f), new Color(0.9f, 0.45f, 0.35f), 5f, 12f);
            Luz(set, new Vector3(304f, 9f, -3f), new Color(0.8f, 0.25f, 0.2f), 5f, 14f);
            Luz(set, new Vector3(300f, 7f, -6f), new Color(0.6f, 0.5f, 0.7f), 2.5f, 14f);
            Mk(set, "CuartoProta", new Vector3(295f, 5.05f, 0f), 90);
            Mk(set, "CuartoBestia", new Vector3(305f, 5f, 0.5f), 270);
            Mk(set, "CuartoCam", new Vector3(296f, 7.6f, -9f));

            // decorado: islas lejanas a ambos lados (ahora la cámara mira en todas direcciones)
            E(set, "Tree_Floating_1", new Vector3(14, 6, 45), 0, 6f);
            E(set, "Tree_Floating_2", new Vector3(56, 10, 48), 0, 7f);
            E(set, "Tree_Floating_3", new Vector3(98, 13, 45), 0, 6f);
            E(set, "Tree_Floating_1", new Vector3(140, 14, 50), 40, 7f);
            E(set, "Tree_Floating_2", new Vector3(30, 9, -42), 120, 7f);
            E(set, "Tree_Floating_3", new Vector3(80, 12, -46), 200, 6f);
            E(set, "Tree_Floating_1", new Vector3(125, 15, -44), 80, 7f);
            // árboles de luz en islotes propios, apartados del camino (que no tapen la cámara)
            foreach (var a in new[] { new Vector4(8f, -1.5f, -15f, 0), new Vector4(44f, 0f, 15f, 1), new Vector4(76f, 1f, -14f, 0), new Vector4(96f, 2f, 22f, 1), new Vector4(122f, 3f, 14f, 0) })
            {
                var c = new Vector3(a.x, a.y, a.z);
                Isla(set, "Islote", c, 4f, 4f, piedra, bordeMat);
                E(set, a.w < 0.5f ? "Tree_Light_1" : "Tree_Light_2", c, a.x * 13f, 5f);
                Luz(set, c + Vector3.up * 4f, a.w < 0.5f ? new Color(0.4f, 1f, 0.8f) : new Color(1f, 0.5f, 0.9f), 4f, 16f);
            }
            E(set, "Tree_Spikes_1", new Vector3(73f, 3f, -1.6f), 0, 2.2f);
            E(set, "Plant_2", new Vector3(24.5f, 1.3f, 9.8f), 0, 1.2f);
            E(set, "Plant_3", new Vector3(107.5f, 8, 6.8f), 0, 1.2f);
            E(set, "Plant_2", new Vector3(53.5f, 2.2f, -11.2f), 0, 1.2f);
            E(set, "Bush_1", new Vector3(134, 5, -2.7f), 0, 1.4f);
            E(set, "Bush_2", new Vector3(155, 5, -6.5f), 0, 1.4f);
            for (int i = 0; i < 28; i++)
            {
                float x = i * 6.5f - 6f;
                float lado = i % 2 == 0 ? 1f : -1f;
                E(set, "Rock_" + (1 + i % 4), new Vector3(x, -9 + (i * 7) % 13, lado * (30 + (i * 13) % 20)), i * 40f, 3f + (i % 3) * 2f);
            }
            // luz suave sobre cada tramo del camino (el resto queda en penumbra)
            foreach (var l in new[] { new Vector3(4, 8, 0), new Vector3(20, 9, 6), new Vector3(36, 9, -1), new Vector3(50, 10, -7), new Vector3(62, 10, -1),
                                      new Vector3(72, 10, 3), new Vector3(86, 11, 6), new Vector3(100, 14, 4), new Vector3(114, 13, -1), new Vector3(126, 12, -1),
                                      new Vector3(138, 11, -2), new Vector3(152, 11, -3) })
                Luz(set, l, new Color(0.65f, 0.6f, 1f), 3.2f, 18f);

            // doblones: arcos sobre los saltos (te enseñan la trayectoria) y montones en los atajos
            foreach (var p in new[] { new Vector3(10.5f, 1.6f, 1.6f), new Vector3(14.3f, 2.2f, 4f), new Vector3(18.2f, 2.6f, 6.4f), new Vector3(21.5f, 2.9f, 7f),
                                      new Vector3(27.7f, 2.4f, 3.1f), new Vector3(35.5f, 2.4f, -3.8f), new Vector3(43.5f, 2.8f, -2f), new Vector3(46.2f, 2.7f, -5.5f),
                                      new Vector3(49f, 3.6f, -8.5f), new Vector3(52f, 3.8f, -7.3f), new Vector3(56f, 4f, -6f), new Vector3(58.8f, 4.5f, -4f),
                                      new Vector3(61.2f, 4.7f, -0.9f), new Vector3(71.5f, 4.4f, -0.4f), new Vector3(75.6f, 5f, 5.8f), new Vector3(83.5f, 5.8f, 7f),
                                      new Vector3(95.6f, 5.6f, 5.5f), new Vector3(97.6f, 9.6f, 5f), new Vector3(104.5f, 9.4f, 2.6f), new Vector3(108.5f, 9f, 2.5f),
                                      new Vector3(112.8f, 8.4f, -0.2f), new Vector3(118f, 7.8f, -1.8f), new Vector3(126.8f, 6.6f, -0.8f) })
                Moneda(set, p, moneda);
            foreach (var c in new[] { new Vector3(14f, 1.6f, -6f), new Vector3(60.5f, 4.6f, -9f), new Vector3(96f, 6.2f, 12f) })
                for (int i = 0; i < 5; i++)
                    Moneda(set, c + new Vector3(Mathf.Cos(i * 1.2566f) * 0.9f, 0.6f, Mathf.Sin(i * 1.2566f) * 0.9f), moneda);
            foreach (var p in new[] { new Vector3(60.5f, 5.2f, -9f), new Vector3(119.5f, 6.6f, -3f), new Vector3(134f, 5.6f, 0f) })
            {
                var vida = E(set, "Pickup_Health", p, 0, 0.8f);
                if (vida != null) { vida.name = "Corazon"; var r = vida.AddComponent<Recogible>(); r.Corazon = true; }
            }
            // balizas de los puntos de control
            foreach (var c in new[] { new Vector3(31f, 1.6f, 2.4f), new Vector3(64.6f, 3f, 5.4f), new Vector3(101f, 8f, 6.9f), new Vector3(132f, 5f, 2.6f) })
            {
                E(set, "MetalSupport", c, 0, 2.6f);
                Luz(set, c + Vector3.up * 2.8f, new Color(0.5f, 1f, 0.6f), 2.5f, 6f);
            }

            Mk(set, "Inicio", new Vector3(0, 0.05f, 0), 90);
            new GameObject("Director").AddComponent<DirectorAbismo>();
            GuardarEscena(Aventura.EscAbismo);
        }

        /// <summary>Escena 6 · El cuarto del capitán: la mesa del Manotazo (el juego de reflejos de la tripulación).</summary>
        static void EscenaManotazo()
        {
            var set = NuevaEscena("Manotazo", new Color(0.5f, 0.38f, 0.3f), new Color(0.12f, 0.07f, 0.05f), 0.004f, new Color(0.03f, 0.02f, 0.015f));
            Sol(new Color(1f, 0.8f, 0.6f), 0.35f, new Vector3(65, 25, 0));
            var suelo = Retro("floor_wood_planks_wide", new Vector2(6, 6), false, null, new Color(0.8f, 0.62f, 0.48f));
            var pared = Retro("wall_timber_structure", Vector2.one, false, null, new Color(0.7f, 0.58f, 0.48f));
            var techo = Retro("floor_wood_planks_damaged", new Vector2(6, 6), false, null, new Color(0.35f, 0.27f, 0.22f));
            const float W = 8f, H = 7f;
            Suelo(set, "Suelo", new Vector3(0, 0, 0), new Vector2(W * 2, W * 2), suelo);
            Muro(set, new Vector3(0, -0.5f, 0), new Vector3(W * 2, 1, W * 2));
            var t = Quad(set, "Techo", new Vector3(0, H, 0), new Vector2(W * 2, W * 2), techo, 0f);
            t.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            Pared(set, "ParedN", new Vector3(0, 0, W), W * 2, H, pared, 0);
            Pared(set, "ParedS", new Vector3(0, 0, -W), W * 2, H, pared, 180);
            Pared(set, "ParedE", new Vector3(W, 0, 0), W * 2, H, pared, 90);
            Pared(set, "ParedO", new Vector3(-W, 0, 0), W * 2, H, pared, -90);

            // la mesa redonda
            var maderaMesa = Retro("floor_wood_planks_wide", new Vector2(2, 2), false, null, new Color(0.55f, 0.32f, 0.18f));
            var tablero = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tablero.name = "Tablero"; tablero.transform.SetParent(set, false);
            tablero.transform.localPosition = new Vector3(0, 0.95f, 0); tablero.transform.localScale = new Vector3(4.6f, 0.06f, 4.6f);
            tablero.GetComponent<Renderer>().sharedMaterial = maderaMesa;
            var pata = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pata.name = "Pata"; pata.transform.SetParent(set, false);
            pata.transform.localPosition = new Vector3(0, 0.45f, 0); pata.transform.localScale = new Vector3(0.7f, 0.45f, 0.7f);
            pata.GetComponent<Renderer>().sharedMaterial = maderaMesa;

            Mk(set, "Mesa", new Vector3(0, 1.02f, 0));
            // asientos en las diagonales (0 = tú, abajo a la izquierda, como en las fotos)
            Mk(set, "Asiento_0", new Vector3(-2.15f, 0, -2.15f), 45);
            Mk(set, "Asiento_1", new Vector3(-2.15f, 0, 2.15f), 135);
            Mk(set, "Asiento_2", new Vector3(2.15f, 0, 2.15f), 225);
            Mk(set, "Asiento_3", new Vector3(2.15f, 0, -2.15f), 315);
            Mk(set, "Capitan", new Vector3(0, 0, 4.4f), 180);
            Mk(set, "Entrada", new Vector3(0, 0, -6.5f), 0);
            Mk(set, "CamMesa", new Vector3(0, 7.2f, -1.1f));
            Mk(set, "CamSala", new Vector3(0, 3.4f, -7.2f));

            // tapete verde sobre la mesa y borde dorado
            var tapete = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tapete.name = "Tapete"; tapete.transform.SetParent(set, false);
            tapete.transform.localPosition = new Vector3(0, 1.0f, 0); tapete.transform.localScale = new Vector3(4.1f, 0.025f, 4.1f);
            tapete.GetComponent<Renderer>().sharedMaterial = SaveMat("Esp_Tapete", Kit.Lit(new Color(0.12f, 0.36f, 0.2f), 0.2f, 0f));
            var borde = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            borde.name = "BordeMesa"; borde.transform.SetParent(set, false);
            borde.transform.localPosition = new Vector3(0, 0.97f, 0); borde.transform.localScale = new Vector3(4.75f, 0.05f, 4.75f);
            borde.GetComponent<Renderer>().sharedMaterial = MatResplandor("Esp_BordeMesa", new Color(0.9f, 0.65f, 0.2f), 0.25f);

            // mesa mejorada: reborde de madera oscura, filete dorado en el tapete, zonas de cada jugador, monedas y velas
            var maderaOscura = Retro("floor_wood_planks_wide", Vector2.one, false, null, new Color(0.32f, 0.17f, 0.1f));
            for (int k = 0; k < 32; k++)
            {
                float an = k * (360f / 32f);
                var p = Quaternion.Euler(0, an, 0) * new Vector3(0, 0, 2.2f);
                var tabla = Caja(set, "Reborde", new Vector3(p.x, 1.04f, p.z), new Vector3(0.48f, 0.1f, 0.2f), maderaOscura, false);
                tabla.transform.localRotation = Quaternion.Euler(0, an, 0);
            }
            var oroMesa = MatResplandor("Esp_FileteOro", new Color(1f, 0.75f, 0.25f), 0.35f);
            foreach (var r in new[] { new Vector2(3.9f, 1.0145f), new Vector2(1.5f, 1.0145f) })
            {
                var fil = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                fil.name = "Filete"; fil.transform.SetParent(set, false);
                fil.transform.localPosition = new Vector3(0, r.y, 0); fil.transform.localScale = new Vector3(r.x, 0.002f, r.x);
                fil.GetComponent<Renderer>().sharedMaterial = oroMesa;
                Object.DestroyImmediate(fil.GetComponent<Collider>());
                var dentro = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                dentro.name = "TapeteInterior"; dentro.transform.SetParent(set, false);
                dentro.transform.localPosition = new Vector3(0, r.y + 0.001f, 0); dentro.transform.localScale = new Vector3(r.x - 0.08f, 0.002f, r.x - 0.08f);
                dentro.GetComponent<Renderer>().sharedMaterial = SaveMat(r.x > 2f ? "Esp_Tapete" : "Esp_TapeteCentro", Kit.Lit(r.x > 2f ? new Color(0.12f, 0.36f, 0.2f) : new Color(0.08f, 0.26f, 0.15f), 0.2f, 0f));
                Object.DestroyImmediate(dentro.GetComponent<Collider>());
            }
            var coloresJ = new[] { new Color(0.95f, 0.18f, 0.12f), new Color(1f, 0.82f, 0.1f), new Color(0.1f, 0.72f, 1f), new Color(0.25f, 0.92f, 0.2f) };
            var oroMoneda = MatResplandor("Esp_MonedaMesa", new Color(1f, 0.78f, 0.2f), 0.4f);
            // tú (abajo izquierda), los dos sirvientes (diagonales) y el capitán (hacia su trono)
            var angulos = new[] { 225f, 135f, -45f, 90f };
            coloresJ = new[] { new Color(0.95f, 0.18f, 0.12f), new Color(1f, 0.82f, 0.1f), new Color(0.1f, 0.72f, 1f), new Color(0.72f, 0.32f, 1f) };
            for (int i = 0; i < 4; i++)
            {
                float an = angulos[i];
                var dir = new Vector3(Mathf.Cos(an * Mathf.Deg2Rad), 0, Mathf.Sin(an * Mathf.Deg2Rad));
                // la zona de cada jugador: un semicírculo de su color, muy fino
                var zona = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                zona.name = "Zona_" + i; zona.transform.SetParent(set, false);
                zona.transform.localPosition = dir * 1.62f + Vector3.up * 1.017f; zona.transform.localScale = new Vector3(0.95f, 0.002f, 0.95f);
                zona.GetComponent<Renderer>().sharedMaterial = SaveMat("Esp_Zona_" + i, Kit.Lit(Color.Lerp(coloresJ[i], new Color(0.1f, 0.3f, 0.18f), 0.55f), 0.25f, 0f));
                Object.DestroyImmediate(zona.GetComponent<Collider>());
                // montoncito de monedas a la izquierda de cada uno
                var izq = Vector3.Cross(dir, Vector3.up);
                for (int m = 0; m < 3 + i % 3; m++)
                {
                    var mon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    mon.name = "MonedaMesa"; mon.transform.SetParent(set, false);
                    mon.transform.localPosition = dir * 1.85f + izq * 0.75f + Vector3.up * (1.03f + m * 0.03f) + new Vector3(Mathf.Sin(m * 2.1f), 0, Mathf.Cos(m * 1.7f)) * 0.02f;
                    mon.transform.localScale = new Vector3(0.18f, 0.012f, 0.18f);
                    mon.GetComponent<Renderer>().sharedMaterial = oroMoneda;
                    Object.DestroyImmediate(mon.GetComponent<Collider>());
                }
            }
            var cera = SaveMat("Esp_Cera", Kit.Lit(new Color(0.95f, 0.9f, 0.78f), 0.3f, 0f));
            var llama = MatResplandor("Esp_Llama", new Color(1f, 0.7f, 0.25f), 5f);
            for (int k = 0; k < 4; k++)
            {
                float an = k * 90f * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)) * 2.0f;
                var plato = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                plato.name = "Candelero"; plato.transform.SetParent(set, false);
                plato.transform.localPosition = p + Vector3.up * 1.03f; plato.transform.localScale = new Vector3(0.22f, 0.015f, 0.22f);
                plato.GetComponent<Renderer>().sharedMaterial = oroMesa; Object.DestroyImmediate(plato.GetComponent<Collider>());
                var vela = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                vela.name = "VelaMesa"; vela.transform.SetParent(set, false);
                vela.transform.localPosition = p + Vector3.up * 1.15f; vela.transform.localScale = new Vector3(0.08f, 0.11f, 0.08f);
                vela.GetComponent<Renderer>().sharedMaterial = cera; Object.DestroyImmediate(vela.GetComponent<Collider>());
                var fuego = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                fuego.name = "Llama"; fuego.transform.SetParent(set, false);
                fuego.transform.localPosition = p + Vector3.up * 1.3f; fuego.transform.localScale = new Vector3(0.05f, 0.09f, 0.05f);
                fuego.GetComponent<Renderer>().sharedMaterial = llama; Object.DestroyImmediate(fuego.GetComponent<Collider>());
                Luz(set, p + Vector3.up * 1.4f, new Color(1f, 0.7f, 0.35f), 1.2f, 2.6f);
            }
            // pie de la mesa más sólido
            var pie = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pie.name = "PieMesa"; pie.transform.SetParent(set, false);
            pie.transform.localPosition = new Vector3(0, 0.06f, 0); pie.transform.localScale = new Vector3(1.6f, 0.06f, 1.6f);
            pie.GetComponent<Renderer>().sharedMaterial = maderaOscura;
            // foco cálido sobre el botón (lo que importa se ve mejor)
            var foco = Luz(set, new Vector3(0, 3.2f, 0), new Color(1f, 0.88f, 0.65f), 3f, 4.5f);

            // alfombra redonda
            var alfombra = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            alfombra.name = "Alfombra"; alfombra.transform.SetParent(set, false);
            alfombra.transform.localPosition = new Vector3(0, 0.01f, 0); alfombra.transform.localScale = new Vector3(9f, 0.01f, 9f);
            Object.DestroyImmediate(alfombra.GetComponent<Collider>());
            alfombra.GetComponent<Renderer>().sharedMaterial = SaveMat("Esp_Alfombra", Kit.Lit(new Color(0.45f, 0.08f, 0.1f), 0.1f, 0f));

            // lámpara de araña sobre la mesa
            var aro = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            aro.name = "Arana"; aro.transform.SetParent(set, false);
            aro.transform.localPosition = new Vector3(0, 5.2f, 0); aro.transform.localScale = new Vector3(2.2f, 0.06f, 2.2f);
            aro.GetComponent<Renderer>().sharedMaterial = MatResplandor("Esp_Arana", new Color(1f, 0.75f, 0.3f), 0.6f);
            Object.DestroyImmediate(aro.GetComponent<Collider>());
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                var vela = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                vela.name = "Vela"; vela.transform.SetParent(set, false);
                vela.transform.localPosition = new Vector3(Mathf.Cos(a) * 1.05f, 5.35f, Mathf.Sin(a) * 1.05f);
                vela.transform.localScale = Vector3.one * 0.16f;
                vela.GetComponent<Renderer>().sharedMaterial = MatResplandor("Esp_Vela", new Color(1f, 0.8f, 0.4f), 4f);
                Object.DestroyImmediate(vela.GetComponent<Collider>());
            }
            Luz(set, new Vector3(0, 4.6f, 0), new Color(1f, 0.82f, 0.55f), 7f, 11f, true);

            // el trono del capitán (detrás de la mesa)
            var trono = Retro("floor_wood_planks_wide", Vector2.one, false, null, new Color(0.45f, 0.2f, 0.25f));
            Caja(set, "TronoAsiento", new Vector3(0, 0.45f, 5.6f), new Vector3(2.2f, 0.9f, 1.4f), trono);
            Caja(set, "TronoRespaldo", new Vector3(0, 2.2f, 6.25f), new Vector3(2.4f, 3.6f, 0.3f), trono);
            Caja(set, "TronoAdorno", new Vector3(0, 4.05f, 6.2f), new Vector3(1.4f, 0.4f, 0.35f), MatResplandor("Esp_TronoOro", new Color(1f, 0.75f, 0.2f), 0.5f), false);
            Luz(set, new Vector3(0, 3.2f, 4.6f), new Color(0.75f, 0.5f, 1f), 2.5f, 6f);

            // montones de tesoro y cofres por la sala
            var oroMat = MatResplandor("Esp_OroSala", new Color(1f, 0.72f, 0.15f), 0.35f);
            foreach (var c in new[] { new Vector3(-5.8f, 0, 5.8f), new Vector3(5.8f, 0, 5.8f), new Vector3(-6.2f, 0, -1.5f), new Vector3(6.3f, 0, 1.2f) })
            {
                for (int k = 0; k < 7; k++)
                {
                    var m = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    m.name = "Monedas"; m.transform.SetParent(set, false);
                    m.transform.localPosition = c + new Vector3((k % 3 - 1) * 0.35f, 0.05f + (k / 3) * 0.12f, (k % 2) * 0.3f);
                    m.transform.localScale = new Vector3(0.55f - (k / 3) * 0.12f, 0.06f, 0.55f - (k / 3) * 0.12f);
                    m.GetComponent<Renderer>().sharedMaterial = oroMat;
                }
                Luz(set, c + Vector3.up * 1.2f, new Color(1f, 0.75f, 0.3f), 1.5f, 3.5f);
            }
            K(set, "mini-dungeon", "chest", new Vector3(5.8f, 0, 6.4f), 200, 0.35f);
            K(set, "mini-dungeon", "chest", new Vector3(-6.4f, 0, 4.6f), 120, 0.35f);
            K(set, "mini-dungeon", "barrel", new Vector3(-6.5f, 0, -6.2f), 0, 0.3f);
            K(set, "mini-dungeon", "barrel", new Vector3(-5.6f, 0, -6.8f), 40, 0.3f);
            K(set, "mini-dungeon", "barrel", new Vector3(6.6f, 0, -6.4f), 10, 0.3f);
            K(set, "mini-dungeon", "banner", new Vector3(-3.5f, 0, 7.6f), 180, 0.45f);
            K(set, "mini-dungeon", "banner", new Vector3(3.5f, 0, 7.6f), 180, 0.45f);

            // faroles en las paredes
            foreach (var f in new[] { new Vector3(-7.6f, 3f, 3f), new Vector3(-7.6f, 3f, -3f), new Vector3(7.6f, 3f, 3f), new Vector3(7.6f, 3f, -3f), new Vector3(-3f, 3f, -7.6f), new Vector3(3f, 3f, -7.6f) })
            {
                var farol = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                farol.name = "Farol"; farol.transform.SetParent(set, false);
                farol.transform.localPosition = f; farol.transform.localScale = new Vector3(0.35f, 0.5f, 0.35f);
                farol.GetComponent<Renderer>().sharedMaterial = MatResplandor("Esp_Farol", new Color(1f, 0.55f, 0.2f), 3f);
                Object.DestroyImmediate(farol.GetComponent<Collider>());
                Luz(set, f, new Color(1f, 0.55f, 0.25f), 1.6f, 6f);
            }

            // faroles descargados (CC0, Khronos/Microsoft) en las cuatro esquinas, con el farol hacia la mesa
            Farol(set, new Vector3(-6.7f, 0, -6.7f), -45f);
            Farol(set, new Vector3(6.7f, 0, -6.7f), -135f);
            Farol(set, new Vector3(6.7f, 0, 6.7f), 135f);
            Farol(set, new Vector3(-6.7f, 0, 6.7f), 45f);

            // jarras de grog delante de cada jugador y la botella del capitán (la usa la trampa de la bebida)
            for (int i = 0; i < 4; i++)
            {
                float ang = (225f - i * 90f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                var lado = Vector3.Cross(Vector3.up, dir);
                var jarra = K(set, "mini-dungeon", "potion", dir * 1.95f + lado * 0.55f + Vector3.up * 1.02f, i * 70f, 0.14f);
                if (jarra != null) jarra.name = "Jarra_" + i;
            }
            var botella = K(set, "mini-dungeon", "potion", new Vector3(0, 1.02f, 1.9f), 0, 0.2f);
            if (botella != null) botella.name = "Botella_Grog";

            // armas y escudos colgados, columnas y monedas de verdad
            K(set, "mini-dungeon", "shield-round", new Vector3(-7.8f, 2.6f, 0), 90, 0.5f);
            K(set, "mini-dungeon", "shield-rectangle", new Vector3(7.8f, 2.6f, 0), -90, 0.5f);
            K(set, "mini-dungeon", "weapon-sword", new Vector3(-7.8f, 2.4f, -1.4f), 90, 0.6f);
            K(set, "mini-dungeon", "weapon-sword", new Vector3(-7.8f, 2.4f, 1.4f), 90, 0.6f);
            K(set, "mini-dungeon", "weapon-spear", new Vector3(7.8f, 2.2f, -1.6f), -90, 0.6f);
            K(set, "mini-dungeon", "weapon-spear", new Vector3(7.8f, 2.2f, 1.6f), -90, 0.6f);
            foreach (var c in new[] { new Vector3(-7.4f, 0, -2.2f), new Vector3(-7.4f, 0, 2.2f), new Vector3(7.4f, 0, -2.2f), new Vector3(7.4f, 0, 2.2f) })
                K(set, "mini-dungeon", "column", c, 0, 1.2f);
            for (int k = 0; k < 10; k++)
                K(set, "mini-dungeon", "coin", new Vector3(-5.8f + (k % 4) * 0.3f, 0.35f + (k / 4) * 0.08f, 5.6f + (k % 3) * 0.25f), k * 37f, 0.18f);
            for (int k = 0; k < 10; k++)
                K(set, "mini-dungeon", "coin", new Vector3(5.5f + (k % 4) * 0.3f, 0.35f + (k / 4) * 0.08f, 5.6f + (k % 3) * 0.25f), k * 53f, 0.18f);

            // el público: la tripulación mira el partido desde las paredes
            Mk(set, "Publico_0", new Vector3(-5.2f, 0, 3.8f), 125);
            Mk(set, "Publico_1", new Vector3(5.2f, 0, 3.8f), 235);
            Mk(set, "Publico_2", new Vector3(-5.4f, 0, -3.2f), 60);
            Mk(set, "Publico_3", new Vector3(5.4f, 0, -3.2f), 300);
            Luz(set, new Vector3(-5, 3.5f, 5), new Color(1f, 0.5f, 0.3f), 2f, 8f);
            Luz(set, new Vector3(5, 3.5f, -5), new Color(0.6f, 0.5f, 1f), 1.6f, 8f);
            new GameObject("Director").AddComponent<DirectorManotazo>();
            GuardarEscena(Aventura.EscManotazo);
        }

        static Material matFarol;

        /// <summary>Farol callejero de madera descargado (glTF Sample Assets, CC0) y convertido a OBJ.</summary>
        static void Farol(Transform set, Vector3 pos, float yaw)
        {
            const string dir = Models + "/Descargas/Farol/";
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "farol-callejero.obj");
            if (modelo == null) { Debug.LogWarning("[Aventura] Falta el farol descargado en " + dir); return; }
            if (matFarol == null)
            {
                var imp = AssetImporter.GetAtPath(dir + "farol_normal.png") as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
                var m = Kit.Lit(Color.white, 0.35f, 0f);
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "farol_color.png"));
                var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "farol_normal.png");
                if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); }
                var em = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "farol_emision.png");
                if (em != null) { m.SetTexture("_EmissionMap", em); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.4f) * 3f); }
                matFarol = SaveMat("Esp_FarolDescargado", m);
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(modelo, set);
            go.name = "Farol";
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = matFarol;
                r.sharedMaterials = ms;
            }
            Luz(set, pos + Quaternion.Euler(0, yaw, 0) * new Vector3(1.55f, 2.45f, 0), new Color(1f, 0.7f, 0.35f), 3f, 7f);
        }
    }
}
