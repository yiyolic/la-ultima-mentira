using System.Collections.Generic;
using System.IO;
using System.Linq;
using LUM;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace LUM.EditorSetup
{
    /// <summary>
    /// Genera todos los assets del juego con la estructura de carpetas del proyecto:
    /// 02_Sprites (cartas y UI), 03_Animations, 04_Prefabs, 05_models, 06_textura, Settings y 00_Scenes.
    /// Menú: La Última Mentira → Regenerar prefabs y escena.
    /// </summary>
    public static partial class LUMPrefabBuilder
    {
        public const string Scenes = "Assets/00_Scenes";
        public const string ScenePath = Scenes + "/LaUltimaMentira.unity";
        const string SpritesCards = "Assets/02_Sprites/Cartas";
        const string SpritesUI = "Assets/02_Sprites/UI";
        const string Anims = "Assets/03_Animations";
        const string Prefabs = "Assets/04_Prefabs";
        const string PMundo = Prefabs + "/Mundo";
        const string PPersonajes = Prefabs + "/Personajes";
        const string PCartas = Prefabs + "/Cartas";
        const string PEfectos = Prefabs + "/Efectos";
        const string PUI = Prefabs + "/UI";
        const string PSistema = Prefabs + "/Sistema";
        const string Models = "Assets/05_models";
        const string Mats = "Assets/06_textura/Materiales";
        const string Sounds = "Assets/07_sonido";
        const string SettingsDir = "Assets/Settings";
        public const string JuegoPrefabPath = PSistema + "/Juego.prefab";

        // Modelos 3D generados con ChatGPT (convertidos de FBX a OBJ en metros, Y arriba, frente +Z)
        const string CGModels = Models + "/ChatGPT";
        const string CGMats = Mats + "/ChatGPT";
        const string CGMesa = CGModels + "/mesa-pirata-unity.obj";
        const string CGCamarote = CGModels + "/camarote-pirata-escenario.obj";
        const float MesaEscala = 1.4f;      // la mesa original mide 3.66 m de diámetro
        const float MesaFieltroY = 1.30f;   // altura del tapete en el FBX (medida del modelo)
        const float MesaRadioFieltro = 1.5f;
        const float CamaroteEscala = 2.2f;  // sala de 10 x 8 m -> 22 x 18 m
        const float PirataEscala = 1.4f;

        struct PersonajeDef
        {
            public string Archivo, Prefab, Nombre;
            public Color Color;
            public float Agresividad;
            public float Escala;
            public PersonajeDef(string archivo, string prefab, string nombre, Color c, float ag, float escala = PirataEscala)
            { Archivo = archivo; Prefab = prefab; Nombre = nombre; Color = c; Agresividad = ag; Escala = escala; }
        }

        static readonly PersonajeDef[] Personajes =
        {
            new PersonajeDef("capitan-espectral.obj", "Pirata_CapitanEspectral", "Capitán Espectral", new Color(0.45f, 0.9f, 1f), 1.1f),
            // Bruto Abisal: el pez rape de Meshy (PirataRape.fbx convertido a OBJ, ~3 m de alto)
            new PersonajeDef("pirata-rape.obj", "Pirata_BrutoAbisal", "Pirata Rape", new Color(1f, 0.35f, 0.3f), 1.25f, 1.8f),
            new PersonajeDef("navegante-tentaculos.obj", "Pirata_NaveganteTentaculos", "Navegante Tentacular", new Color(0.78f, 0.45f, 1f), 0.85f),
            new PersonajeDef("corsario-reptiliano.obj", "Pirata_CorsarioReptiliano", "Corsario Mantis", new Color(0.85f, 0.75f, 0.35f), 1.0f),
        };

        static readonly string[] SuitNames = { "Corazones", "Diamantes", "Treboles", "Picas" };
        static readonly Dictionary<string, Material> M = new Dictionary<string, Material>();

        [MenuItem("La Última Mentira/Regenerar prefabs y escena", false, 10)]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                EditorUtility.DisplayProgressBar("La Última Mentira", "Creando carpetas…", 0.05f);
                foreach (var d in new[] { Scenes, SpritesCards, SpritesUI, Anims, PMundo, PPersonajes, PCartas, PEfectos, PUI, PSistema, Models, Mats, Sounds, SettingsDir })
                    EnsureFolder(d);
                MejorarCalidadGrafica();

                EditorUtility.DisplayProgressBar("La Última Mentira", "Dibujando cartas…", 0.15f);
                var arte = BuildCardArt();
                var roundSprite = BuildRoundSprite();

                EditorUtility.DisplayProgressBar("La Última Mentira", "Materiales…", 0.35f);
                BuildMaterials(arte);

                EditorUtility.DisplayProgressBar("La Última Mentira", "Animaciones…", 0.45f);
                var latido = BuildClip("Corazon_Latido", "Latido", 1f, 1.18f, 1f);
                var anilloPulso = BuildClip("AnilloTurno_Pulso", "Anillo", 1.6f, 1f, 1.08f);

                EditorUtility.DisplayProgressBar("La Última Mentira", "Modelos de ChatGPT…", 0.5f);
                bool chatgpt = ImportChatGPTModels();

                EditorUtility.DisplayProgressBar("La Última Mentira", "Prefabs del mundo…", 0.55f);
                var camara = Save(BuildCamera(chatgpt), PSistema + "/CamaraPrincipal.prefab");
                var post = Save(BuildPostProcess(), PSistema + "/PostProceso.prefab");
                GameObject nave = null, escenario = null, silla = null, mesa;
                var esc = new EscenariosResult();
                if (chatgpt)
                {
                    EditorUtility.DisplayProgressBar("La Última Mentira", "Camarote del capitán por partes…", 0.6f);
                    var cam = BuildCamaroteCapitan();
                    escenario = cam.Escenario;
                    silla = cam.Silla;
                    EditorUtility.DisplayProgressBar("La Última Mentira", "Escenarios: taberna, cubierta e isla…", 0.62f);
                    try
                    {
                        esc = BuildEscenarios(
                            AssetDatabase.LoadAssetAtPath<GameObject>(PCamarote + "/05_FarolColgante.prefab"),
                            AssetDatabase.LoadAssetAtPath<GameObject>(PCamarote + "/03_MarTormenta.prefab"),
                            AssetDatabase.LoadAssetAtPath<GameObject>(PCamarote + "/09_Cofre.prefab"),
                            AssetDatabase.LoadAssetAtPath<GameObject>(PCamarote + "/14_BanderaPirata.prefab"));
                    }
                    catch (System.Exception e) { Debug.LogException(e); }
                    AssetDatabase.DeleteAsset(PMundo + "/Camarote.prefab");
                    mesa = Save(BuildMesaChatGPT(), PMundo + "/Mesa.prefab");
                    AssetDatabase.DeleteAsset(PMundo + "/NaveEspacial.prefab");
                }
                else
                {
                    nave = Save(BuildShip(), PMundo + "/NaveEspacial.prefab");
                    mesa = Save(BuildTable(), PMundo + "/Mesa.prefab");
                }
                var tesoro = Save(BuildTreasure(), PMundo + "/Tesoro.prefab");

                EditorUtility.DisplayProgressBar("La Última Mentira", "Personajes y cartas…", 0.7f);
                var corazon = Save(BuildHeart(latido), PPersonajes + "/Corazon.prefab");
                var moneda = Save(BuildCoin(), PPersonajes + "/Moneda.prefab");
                var pirata = Save(BuildPirate(corazon, moneda), PPersonajes + "/Pirata.prefab");
                var personajes = new List<PirateView>();
                if (chatgpt)
                    foreach (var def in Personajes)
                    {
                        var go = BuildPirataChatGPT(def, corazon, moneda);
                        if (go != null) personajes.Add(Save(go, PPersonajes + "/" + def.Prefab + ".prefab").GetComponent<PirateView>());
                    }
                var carta = Save(BuildCard(), PCartas + "/Carta.prefab");

                var anillo = Save(BuildTurnRing(anilloPulso), PEfectos + "/AnilloTurno.prefab");
                var rayo = Save(BuildRay(), PEfectos + "/Rayo.prefab");
                var confeti = Save(BuildConfetti(), PEfectos + "/Confeti.prefab");
                var pulso = Save(BuildPulseLight(), PEfectos + "/LuzPulso.prefab");

                EditorUtility.DisplayProgressBar("La Última Mentira", "Interfaz…", 0.82f);
                var font = FuentePixel();
                var tmpBtn = new GameObject("tmp");
                var btn = GameUI.CreateButton(tmpBtn.transform, "Botón", GameUI.Accent, font, roundSprite, 24);
                btn.transform.SetParent(null, false);
                btn.name = "UI_Boton";
                Object.DestroyImmediate(tmpBtn);
                var btnPrefab = Save(btn.gameObject, PUI + "/UI_Boton.prefab").GetComponent<Button>();

                var uiGO = new GameObject("UI_Juego", typeof(RectTransform));
                var ui = uiGO.AddComponent<GameUI>();
                ui.Build(font, roundSprite, btnPrefab);
                ui.SetRetratos(Retratos());
                ui.MarcoDialogo = esc.Marco;
                ui.RetratoMaw = esc.RetratoMaw;
                ui.RetratoFantasma = esc.RetratoFantasma;
                var uiPrefab = Save(uiGO, PUI + "/UI_Juego.prefab").GetComponent<GameUI>();

                EditorUtility.DisplayProgressBar("La Última Mentira", "Prefab Juego…", 0.9f);
                var juego = new GameObject("Juego");
                var gm = juego.AddComponent<GameManager>();
                var world = juego.GetComponent<TableWorld>();
                var audio = juego.GetComponent<AudioKit>();
                gm.UIPrefab = uiPrefab;
                world.CamaraPrefab = camara;
                world.PostProcesoPrefab = post;
                world.NavePrefab = nave;
                world.EscenarioPrefab = escenario;
                world.Escenarios = new[] { escenario, esc.Taberna, esc.Cubierta, esc.Isla };
                world.SillaPrefab = silla;
                world.PersonajesPrefabs = personajes.ToArray();
                if (chatgpt)
                {
                    world.AlturaMesa = MesaFieltroY * MesaEscala + 0.012f;
                    world.RadioAsientos = 1.83f * MesaEscala + 0.6f;
                    world.AlturaManoBots = world.AlturaMesa + 0.55f;
                    world.PosMazoFuera = new Vector3(-1.45f, 0f, 0.95f);
                    world.AlturaOjos = world.AlturaMesa + 1.25f;
                    world.DistanciaOjos = world.RadioAsientos - 0.25f;
                }
                world.MesaPrefab = mesa;
                world.MaterialRetro = null; // imagen realista (el filtro retro queda disponible: MaterialRetro())
                world.TesoroPrefab = tesoro;
                world.PirataPrefab = pirata.GetComponent<PirateView>();
                world.CartaPrefab = carta.GetComponent<CardView>();
                world.Arte = arte;
                world.AnilloTurnoPrefab = anillo;
                world.RayoPrefab = rayo;
                world.ConfetiPrefab = confeti;
                world.LuzPulsoPrefab = pulso;
                AsignarSonidos(audio);
                audio.Retro8Bits = false; // sonidos reales y ambiente de barco (lluvia, bandera, crujidos)
                var juegoPrefab = Save(juego, JuegoPrefabPath);

                EditorUtility.DisplayProgressBar("La Última Mentira", "Escena…", 0.96f);
                BuildScene(juegoPrefab);
                foreach (var m in M.Values)
                {
                    Kit.FixEmission(m);
                    EditorUtility.SetDirty(m);
                }
                AssetDatabase.SaveAssets();
                Debug.Log("[Mentiroso] Prefabs, materiales, sprites, animaciones y escena generados. Pulsa Play.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // ───────────────────────── Utilidades ─────────────────────────

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace("\\", "/");
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static GameObject Save(GameObject go, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject Nest(GameObject prefab, Transform parent, Vector3 localPos, Vector3 localScale)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            return go;
        }

        const string FuenteRuta = "Assets/06_textura/Fuentes/Cinzel-SemiBold.ttf";
        const string ShaderRetroRuta = "Assets/06_textura/Shaders/PantallaRetro.shader";

        /// <summary>Fuente pixelada VT323 (OFL) con respaldo para símbolos que no tiene.</summary>
        static Font FuentePixel()
        {
            var imp = AssetImporter.GetAtPath(FuenteRuta) as TrueTypeFontImporter;
            if (imp != null && (imp.fontNames == null || imp.fontNames.Length < 2))
            {
                imp.fontNames = new[] { "Cinzel", "Arial Unicode MS", "Arial", "Helvetica" };
                imp.SaveAndReimport();
            }
            var f = AssetDatabase.LoadAssetAtPath<Font>(FuenteRuta);
            return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>Material del filtro retro (pixelado + tramado + sepia).</summary>
        static Material MaterialRetro()
        {
            var sh = AssetDatabase.LoadAssetAtPath<Shader>(ShaderRetroRuta);
            if (sh == null) sh = Shader.Find("LUM/PantallaRetro");
            if (sh == null) { Debug.LogWarning("[Mentiroso] Falta el shader del filtro retro"); return null; }
            return SaveMat("Pantalla_Retro", new Material(sh));
        }

        /// <summary>Retratos de la selección de personaje (02_Sprites/Personajes/&lt;id&gt;.png), en el orden de Capitanes.Todos().</summary>
        static Sprite[] Retratos()
        {
            var list = new List<Sprite>();
            foreach (var c in Capitanes.Todos())
            {
                string path = "Assets/02_Sprites/Personajes/" + c.Id + ".png";
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled))
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.mipmapEnabled = false;
                    ti.maxTextureSize = 1024;
                    ti.SaveAndReimport();
                }
                // el sprite arcade del personaje principal se ve con píxeles nítidos
                if (ti != null && ti.filterMode == FilterMode.Point)
                {
                    ti.filterMode = FilterMode.Bilinear;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    ti.SaveAndReimport();
                }
                list.Add(AssetDatabase.LoadAssetAtPath<Sprite>(path));
            }
            return list.ToArray();
        }

        static AudioClip Clip(string n)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + "/" + n + ".ogg");
            if (c == null) Debug.LogWarning("[Mentiroso] Falta el sonido " + n + ".ogg en " + Sounds);
            return c;
        }

        static AudioClip[] Clips(params string[] n) => n.Select(Clip).Where(c => c != null).ToArray();

        /// <summary>Sonidos reales (grabaciones CC0, ver 07_sonido/CREDITOS_SONIDOS.txt).</summary>
        static void AsignarSonidos(AudioKit a)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Sounds }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;
                bool largo = path.Contains("ambiente_") || path.Contains("victoria") || path.Contains("derrota");
                var s = imp.defaultSampleSettings;
                s.loadType = largo ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                imp.defaultSampleSettings = s;
                imp.loadInBackground = largo;
                imp.SaveAndReimport();
            }
            a.CartaColocar = Clips("carta_colocar_1", "carta_colocar_2", "carta_colocar_3", "carta_colocar_4");
            a.CartaDeslizar = Clips("carta_deslizar_1", "carta_deslizar_2", "carta_deslizar_3");
            a.Barajar = Clip("barajar");
            a.CartaRevelar = Clip("carta_revelar");
            a.RecogerPila = Clips("recoger_1", "recoger_2");
            a.Disparo = Clip("disparo_pistola");
            a.Impacto = Clip("impacto");
            a.DolorHumano = Clips("dolor_1", "dolor_2");
            a.DolorAlien = Clip("dolor_alien");
            a.MuerteJugador = Clip("muerte_jugador");
            a.MuerteAlien = Clip("muerte_alien");
            a.Risas = Clips("risa_1", "risa_2", "risa_3");
            a.Acusacion = Clip("acusacion");
            a.Paginas = Clip("paginas");
            a.Cadenas = Clip("cadenas");
            a.Victoria = Clip("victoria");
            a.Derrota = Clip("derrota");
            a.Monedas = Clip("monedas");
            a.MonedaCaida = Clip("moneda_caida");
            a.Canon = Clip("canon");
            a.Clic = Clip("clic_madera");
            a.Lluvia = Clip("ambiente_lluvia");
            a.Bandera = Clip("ambiente_bandera");
            a.Trueno = Clip("trueno");
            a.Crujidos = Clips("crujido_1", "crujido_2", "crujido_3");
        }

        /// <summary>Guarda el material; si ya existe lo actualiza en su sitio (conserva GUID y referencias).</summary>
        static Material SaveMat(string name, Material m)
        {
            m.name = name;
            string path = Mats + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = m.shader;
                existing.CopyPropertiesFromMaterial(m);
                existing.shaderKeywords = m.shaderKeywords;
                existing.renderQueue = m.renderQueue;
                Object.DestroyImmediate(m);
                EditorUtility.SetDirty(existing);
                M[name] = existing;
                return existing;
            }
            AssetDatabase.CreateAsset(m, path);
            M[name] = m;
            return m;
        }

        /// <summary>Crea o actualiza en su sitio un asset (mesh, clip, ScriptableObject).</summary>
        static T SaveOrUpdate<T>(T obj, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(obj, path);
                return obj;
            }
            EditorUtility.CopySerialized(obj, existing);
            Object.DestroyImmediate(obj);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        static GameObject P(PrimitiveType t, Transform parent, string name, Vector3 pos, Vector3 scale, string mat, Vector3 euler = default, bool shadows = true)
        {
            var go = Kit.Prim(t, parent, pos, scale, M[mat], euler, false, shadows);
            go.name = name;
            return go;
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static Light AddLight(string name, Transform parent, Vector3 pos, LightType type, Color c, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = pos;
            l.type = type;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            return l;
        }

        // ───────────────────────── Sprites y texturas ─────────────────────────

        static MazoArte BuildCardArt()
        {
            var arte = ScriptableObject.CreateInstance<MazoArte>();
            arte.Caras = new Texture2D[53];
            // Si existen las cartas en alta definición (02_Sprites/CartasHD) se usan; si no, las dibujadas por código.
            for (int s = 0; s < 4; s++)
                for (int r = 1; r <= 13; r++)
                {
                    var c = new Card(0, (Suit)s, r);
                    string n = "Carta_" + Rules.RankSymbol(r) + "_" + SuitNames[s] + ".png";
                    arte.Caras[MazoArte.IndexOf(c)] = CartaHD(n) ?? SavePng(CardArt.Face(c, true), SpritesCards + "/" + n, false);
                }
            arte.Caras[52] = CartaHD("Carta_Joker.png") ?? SavePng(CardArt.Face(new Card(0, Suit.Joker, 0), true), SpritesCards + "/Carta_Joker.png", false);
            arte.Dorso = CartaHD("Carta_Dorso.png") ?? SavePng(CardArt.Back(true), SpritesCards + "/Carta_Dorso.png", false);
            return SaveOrUpdate(arte, SpritesCards + "/MazoArte.asset");
        }

        const string CartasHDDir = "Assets/02_Sprites/CartasHD";

        static Texture2D CartaHD(string nombre)
        {
            string path = CartasHDDir + "/" + nombre;
            if (!File.Exists(path)) return null;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return null;
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 9;
            ti.filterMode = FilterMode.Trilinear;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Calidad de imagen: antialiasing, sombras nítidas, HDR, oclusión ambiental (SSAO) y filtrado de texturas.</summary>
        static void MejorarCalidadGrafica()
        {
            var assets = new HashSet<UniversalRenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset d) assets.Add(d);
            for (int i = 0; i < QualitySettings.names.Length; i++)
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset q) assets.Add(q);

            foreach (var urp in assets)
            {
                urp.msaaSampleCount = 4;
                urp.supportsHDR = true;
                urp.renderScale = 1f;
                urp.shadowDistance = 30f;
                urp.shadowCascadeCount = 4;
                var so = new SerializedObject(urp);
                void Int(string n, int v) { var pr = so.FindProperty(n); if (pr != null) pr.intValue = v; }
                void Bool(string n, bool v) { var pr = so.FindProperty(n); if (pr != null) pr.boolValue = v; }
                Int("m_MainLightShadowmapResolution", 4096);
                Int("m_AdditionalLightsShadowmapResolution", 4096);
                Int("m_AdditionalLightsPerObjectLimit", 8);
                Int("m_SoftShadowQuality", 3);
                Bool("m_SoftShadowsSupported", true);
                Bool("m_AdditionalLightShadowsSupported", true);
                Bool("m_MainLightShadowsSupported", true);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(urp);

                // Oclusión ambiental (SSAO): sombras de contacto entre objetos
                try
                {
                    var list = so.FindProperty("m_RendererDataList");
                    var data = list != null && list.arraySize > 0 ? list.GetArrayElementAtIndex(0).objectReferenceValue as ScriptableRendererData : null;
                    var tipo = typeof(ScriptableRendererFeature).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
                    if (data != null && tipo != null && !data.rendererFeatures.Any(f => f != null && f.GetType() == tipo))
                    {
                        var feat = (ScriptableRendererFeature)ScriptableObject.CreateInstance(tipo);
                        feat.name = "SSAO";
                        AssetDatabase.AddObjectToAsset(feat, data);
                        data.rendererFeatures.Add(feat);
                        var dso = new SerializedObject(data);
                        var map = dso.FindProperty("m_RendererFeatureMap");
                        if (map != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out string _, out long id))
                        {
                            map.arraySize++;
                            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                            dso.ApplyModifiedPropertiesWithoutUndo();
                        }
                        data.SetDirty();
                        EditorUtility.SetDirty(data);
                    }
                }
                catch (System.Exception e) { Debug.LogWarning("[Mentiroso] No se pudo añadir SSAO: " + e.Message); }
            }
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.realtimeReflectionProbes = true;
            QualitySettings.lodBias = 2f;
            AssetDatabase.SaveAssets();
        }

        static Texture2D SavePng(Texture2D tex, string path, bool sprite)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            if (sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100;
                ti.spriteBorder = new Vector4(18, 18, 18, 18);
                ti.mipmapEnabled = false;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.mipmapEnabled = true;
                ti.anisoLevel = 4;
            }
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Sprite BuildRoundSprite()
        {
            const string path = SpritesUI + "/Panel_Redondeado.png";
            SavePng(GameUI.MakeRoundTexture(), path, true);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ───────────────────────── Materiales ─────────────────────────

        static void BuildMaterials(MazoArte arte)
        {
            M.Clear();
            SaveMat("Nave_Suelo", Kit.Lit(new Color(0.07f, 0.08f, 0.11f), 0.75f, 0.6f));
            SaveMat("Nave_NeonCian", Kit.Glow(Color.black, new Color(0.1f, 0.9f, 1f) * 3f));
            SaveMat("Nave_Pared", Kit.Lit(new Color(0.09f, 0.1f, 0.14f), 0.6f, 0.7f));
            SaveMat("Nave_NeonMorado", Kit.Glow(Color.black, new Color(0.8f, 0.3f, 1f) * 2.2f));
            SaveMat("Espacio_EstrellaBrillante", Kit.Unlit(new Color(1.6f, 1.6f, 1.8f), null, false, true));
            SaveMat("Espacio_EstrellaTenue", Kit.Unlit(new Color(0.6f, 0.65f, 0.9f), null, false, true));
            SaveMat("Espacio_Planeta", Kit.Glow(new Color(0.35f, 0.16f, 0.55f), new Color(0.06f, 0.02f, 0.12f), 0.3f));
            SaveMat("Espacio_Luna", Kit.Lit(new Color(0.45f, 0.55f, 0.7f), 0.2f));
            SaveMat("Espacio_AnilloPlaneta", Kit.Glow(new Color(0.5f, 0.4f, 0.7f), new Color(0.2f, 0.1f, 0.3f)));
            SaveMat("Mesa_Metal", Kit.Lit(new Color(0.18f, 0.19f, 0.23f), 0.8f, 0.85f));
            SaveMat("Mesa_Borde", Kit.Glow(new Color(0.05f, 0.05f, 0.08f), new Color(0.1f, 0.85f, 1f) * 2.5f));
            SaveMat("Mesa_Tapete", Kit.Lit(new Color(0.04f, 0.2f, 0.24f), 0.15f));
            SaveMat("Mesa_ZonaPila", Kit.Glow(new Color(0.02f, 0.12f, 0.15f), new Color(0f, 0.25f, 0.3f)));
            SaveMat("Tesoro_Madera", Kit.Lit(new Color(0.35f, 0.18f, 0.08f), 0.3f));
            SaveMat("Tesoro_Oro", Kit.Glow(new Color(1f, 0.75f, 0.2f), new Color(1f, 0.6f, 0.1f) * 1.4f, 0.9f));
            SaveMat("Tesoro_Pedestal", Kit.Lit(new Color(0.15f, 0.16f, 0.2f), 0.8f, 0.8f));
            SaveMat("Corazon", Kit.Glow(new Color(0.9f, 0.1f, 0.18f), new Color(1f, 0.05f, 0.15f) * 1.6f, 0.7f));
            SaveMat("Moneda", Kit.Glow(new Color(1f, 0.78f, 0.25f), new Color(1f, 0.65f, 0.1f) * 1.2f, 0.9f));
            SaveMat("Pirata_Traje", Kit.Lit(new Color(0.45f, 0.5f, 0.6f), 0.35f));
            SaveMat("Pirata_Piel", Kit.Lit(new Color(0.9f, 0.75f, 0.6f), 0.25f));
            SaveMat("Pirata_Oscuro", Kit.Lit(new Color(0.08f, 0.08f, 0.1f), 0.4f));
            SaveMat("Pirata_Metal", Kit.Lit(new Color(0.3f, 0.32f, 0.38f), 0.85f, 0.9f));
            SaveMat("Pirata_Brillo", Kit.Glow(new Color(0.3f, 0.9f, 1f), new Color(0.3f, 0.9f, 1f) * 3f));
            SaveMat("Pirata_Blanco", Kit.Lit(Color.white * 0.95f, 0.5f));
            SaveMat("Pirata_Cuero", Kit.Lit(new Color(0.3f, 0.16f, 0.08f), 0.3f));
            SaveMat("Carta_Frente", Kit.Unlit(new Color(0.93f, 0.93f, 0.93f), arte.Caras[0], cutout: true));
            SaveMat("Carta_Dorso", Kit.Unlit(new Color(0.93f, 0.93f, 0.93f), arte.Dorso, cutout: true));
            SaveMat("Efecto_AnilloTurno", Kit.Glow(Color.black, Color.cyan * 2f));
            SaveMat("Efecto_Rayo", Kit.Unlit(new Color(6f, 6f, 6f), null, false, true));
            SaveMat("Efecto_Confeti", Kit.Glow(new Color(1f, 0.78f, 0.2f), new Color(1f, 0.6f, 0.1f) * 2f, 0.9f));
        }

        // ───────────────────────── Animaciones ─────────────────────────

        /// <summary>Clip «legacy» en bucle que escala un hijo (latido / pulso).</summary>
        static AnimationClip BuildClip(string name, string childPath, float duration, float from, float peak)
        {
            var clip = new AnimationClip { name = name, legacy = true, wrapMode = WrapMode.Loop };
            var curve = new AnimationCurve(
                new Keyframe(0f, from), new Keyframe(duration * 0.15f, peak),
                new Keyframe(duration * 0.3f, from), new Keyframe(duration, from));
            if (childPath == "Anillo")
            {
                // pulso suave del anillo de turno (solo X y Z)
                var c = new AnimationCurve(new Keyframe(0f, 1.8f), new Keyframe(duration * 0.5f, 2.0f), new Keyframe(duration, 1.8f));
                clip.SetCurve(childPath, typeof(Transform), "localScale.x", c);
                clip.SetCurve(childPath, typeof(Transform), "localScale.y", AnimationCurve.Constant(0, duration, 0.01f));
                clip.SetCurve(childPath, typeof(Transform), "localScale.z", c);
            }
            else
            {
                clip.SetCurve(childPath, typeof(Transform), "localScale.x", curve);
                clip.SetCurve(childPath, typeof(Transform), "localScale.y", curve);
                clip.SetCurve(childPath, typeof(Transform), "localScale.z", curve);
            }
            return SaveOrUpdate(clip, Anims + "/" + name + ".anim");
        }

        static void AddAnimation(GameObject go, AnimationClip clip)
        {
            var anim = go.AddComponent<Animation>();
            anim.AddClip(clip, clip.name);
            anim.clip = clip;
            anim.playAutomatically = true;
            anim.wrapMode = WrapMode.Loop;
        }

        // ───────────────────────── Sistema ─────────────────────────

        static GameObject BuildCamera(bool chatgpt)
        {
            var go = new GameObject("CamaraPrincipal");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.012f, 0.03f);
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            if (chatgpt)
            {
                go.transform.position = new Vector3(0f, 7.0f, -7.4f);
                go.transform.LookAt(new Vector3(0f, 1.95f, 1.0f));
            }
            else
            {
                go.transform.position = new Vector3(0f, 5.4f, -7.4f);
                go.transform.LookAt(new Vector3(0f, 1.0f, 0.9f));
            }
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            return go;
        }

        static GameObject BuildPostProcess()
        {
            const string path = SettingsDir + "/PostProceso_Juego.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            else
            {
                // se rehace con los ajustes de calidad actuales
                foreach (var old in profile.components.ToList()) Object.DestroyImmediate(old, true);
                profile.components.Clear();
            }
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.9f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.7f);
            bloom.highQualityFiltering.Override(true);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var col = profile.Add<ColorAdjustments>(true);
            col.postExposure.Override(0.35f);
            // ambiente pirata: cálido, a la luz de los faroles
            col.contrast.Override(14f);
            col.saturation.Override(6f);
            col.colorFilter.Override(new Color(1f, 0.95f, 0.88f));
            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(8f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.45f);
            var dof = profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(9f);
            dof.gaussianEnd.Override(24f);
            dof.gaussianMaxRadius.Override(1.2f);
            dof.highQualitySampling.Override(true);
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.12f);
            var ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.Override(0.06f);
            foreach (var comp in profile.components)
            {
                comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(comp, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return MakeVolume(profile);
        }

        static GameObject MakeVolume(VolumeProfile profile)
        {
            var go = new GameObject("PostProceso");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            return go;
        }

        // ───────────────────────── Mundo ─────────────────────────

        static GameObject BuildShip()
        {
            var root = new GameObject("NaveEspacial").transform;

            var luces = Group("Luces", root);
            var sun = AddLight("Luz estelar", luces, Vector3.zero, LightType.Directional, new Color(0.75f, 0.82f, 1f), 0.85f, 10f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            AddLight("Lampara mesa", luces, new Vector3(0, 4.2f, 0), LightType.Point, new Color(1f, 0.85f, 0.65f), 2.2f, 9f);
            AddLight("Neon izquierdo", luces, new Vector3(-7, 2.5f, -2), LightType.Point, new Color(0.2f, 0.8f, 1f), 1.6f, 10f);
            AddLight("Neon derecho", luces, new Vector3(7, 2.5f, -2), LightType.Point, new Color(0.9f, 0.3f, 1f), 1.6f, 10f);

            var suelo = Group("Suelo", root);
            P(PrimitiveType.Cylinder, suelo, "Piso", new Vector3(0, -0.05f, 0), new Vector3(22, 0.05f, 22), "Nave_Suelo");
            var col = suelo.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, -0.05f, 0);
            col.size = new Vector3(24f, 0.1f, 24f);
            for (int i = 0; i < 36; i++)
            {
                float a = i / 36f * Mathf.PI * 2f;
                P(PrimitiveType.Cube, suelo, "LuzSuelo_" + i, new Vector3(Mathf.Cos(a) * 10.5f, 0.03f, Mathf.Sin(a) * 10.5f),
                    new Vector3(0.6f, 0.04f, 0.12f), "Nave_NeonCian", new Vector3(0, -a * Mathf.Rad2Deg + 90f, 0), false);
            }

            var paredes = Group("Columnas", root);
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                var pos = new Vector3(Mathf.Cos(a) * 12f, 3f, Mathf.Sin(a) * 12f);
                if (pos.z < -6f) continue; // no tapar la cámara
                var yaw = new Vector3(0, -a * Mathf.Rad2Deg + 90f, 0);
                P(PrimitiveType.Cube, paredes, "Columna_" + i, pos, new Vector3(0.5f, 6f, 0.5f), "Nave_Pared", yaw);
                P(PrimitiveType.Cube, paredes, "Neon_" + i, pos, new Vector3(0.08f, 5.5f, 0.6f), "Nave_NeonMorado", yaw, false);
            }

            var espacio = Group("Espacio", root);
            StarMesh(espacio, "EstrellasTenues", 700, 0.22f, 1, "Espacio_EstrellaTenue");
            StarMesh(espacio, "EstrellasBrillantes", 250, 0.38f, 2, "Espacio_EstrellaBrillante");
            P(PrimitiveType.Sphere, espacio, "Planeta", new Vector3(45, 18, 95), Vector3.one * 50f, "Espacio_Planeta");
            P(PrimitiveType.Sphere, espacio, "Luna", new Vector3(-55, 32, 110), Vector3.one * 10f, "Espacio_Luna");
            P(PrimitiveType.Cylinder, espacio, "AnilloPlaneta", new Vector3(45, 18, 95), new Vector3(85, 0.05f, 85), "Espacio_AnilloPlaneta", new Vector3(18, 0, -12), false);
            return root.gameObject;
        }

        static void StarMesh(Transform parent, string name, int count, float size, int seed, string mat)
        {
            const float radius = 150f;
            var rnd = new System.Random(seed);
            var verts = new Vector3[count * 4];
            var tris = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                var dir = new Vector3((float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() * 1.2f - 0.2f, (float)rnd.NextDouble() * 2 - 1).normalized;
                var c = dir * radius;
                var right = Vector3.Cross(dir, Vector3.up);
                if (right.sqrMagnitude < 0.01f) right = Vector3.right;
                right.Normalize();
                var up = Vector3.Cross(right, dir);
                float s = size * (0.5f + (float)rnd.NextDouble());
                verts[i * 4 + 0] = c + (-right - up) * s;
                verts[i * 4 + 1] = c + (right - up) * s;
                verts[i * 4 + 2] = c + (right + up) * s;
                verts[i * 4 + 3] = c + (-right + up) * s;
                tris[i * 6 + 0] = i * 4; tris[i * 6 + 1] = i * 4 + 1; tris[i * 6 + 2] = i * 4 + 2;
                tris[i * 6 + 3] = i * 4; tris[i * 6 + 4] = i * 4 + 2; tris[i * 6 + 5] = i * 4 + 3;
            }
            var mesh = new Mesh { name = name, vertices = verts, triangles = tris };
            mesh.RecalculateBounds();
            mesh = SaveOrUpdate(mesh, Models + "/" + name + ".asset");
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = M[mat];
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        static GameObject BuildTable()
        {
            var root = new GameObject("Mesa").transform;
            const float r2 = 6.4f;
            P(PrimitiveType.Cylinder, root, "Pie", new Vector3(0, 0.5f, 0), new Vector3(1.1f, 0.5f, 1.1f), "Mesa_Metal");
            P(PrimitiveType.Cylinder, root, "Base", new Vector3(0, 0.05f, 0), new Vector3(2.6f, 0.05f, 2.6f), "Mesa_Metal");
            P(PrimitiveType.Cylinder, root, "BordeNeon", new Vector3(0, 1.0f, 0), new Vector3(r2 + 0.35f, 0.06f, r2 + 0.35f), "Mesa_Borde", default, false);
            P(PrimitiveType.Cylinder, root, "Tapete", new Vector3(0, 1.05f, 0), new Vector3(r2, 0.06f, r2), "Mesa_Tapete");
            P(PrimitiveType.Cylinder, root, "ZonaPila", new Vector3(0, 1.114f, 0), new Vector3(2.6f, 0.002f, 2.6f), "Mesa_ZonaPila", default, false);
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1.06f, 0);
            col.size = new Vector3(4.6f, 0.1f, 4.6f);
            return root.gameObject;
        }

        static GameObject BuildTreasure()
        {
            var root = new GameObject("Tesoro").transform;
            root.position = new Vector3(-6.2f, 0f, 6.6f);
            root.rotation = Quaternion.Euler(0, 35f, 0);
            P(PrimitiveType.Cylinder, root, "Pedestal", new Vector3(0, 0.3f, 0), new Vector3(2.4f, 0.3f, 2.4f), "Tesoro_Pedestal");
            P(PrimitiveType.Cube, root, "Cofre", new Vector3(0, 1.0f, 0), new Vector3(1.6f, 0.8f, 1.0f), "Tesoro_Madera");
            P(PrimitiveType.Cylinder, root, "Tapa", new Vector3(0, 1.4f, -0.05f), new Vector3(1.0f, 0.8f, 1.0f), "Tesoro_Madera", new Vector3(0, 0, 90));
            P(PrimitiveType.Cube, root, "BandaOro", new Vector3(0, 1.0f, 0), new Vector3(1.64f, 0.12f, 1.04f), "Tesoro_Oro");
            P(PrimitiveType.Cube, root, "Cerradura", new Vector3(0, 1.1f, 0.52f), new Vector3(0.2f, 0.26f, 0.05f), "Tesoro_Oro");
            var monedas = Group("Monedas", root);
            for (int i = 0; i < 14; i++)
            {
                var p = new Vector3(Kit.Hash(i, 1) * 2f - 1f, 0.62f + Kit.Hash(i, 2) * 0.08f, Kit.Hash(i, 3) * 2f - 1f);
                if (Mathf.Abs(p.x) < 0.85f && Mathf.Abs(p.z) < 0.55f) p.z += 0.75f * Mathf.Sign(p.z + 0.01f);
                P(PrimitiveType.Cylinder, monedas, "Moneda_" + i, p, new Vector3(0.22f, 0.02f, 0.22f), "Tesoro_Oro", new Vector3(Kit.Hash(i, 4) * 30f, 0, 0), false);
            }
            AddLight("Brillo tesoro", root, new Vector3(0, 2.2f, 0.4f), LightType.Point, new Color(1f, 0.75f, 0.3f), 3f, 6f);
            return root.gameObject;
        }

        // ───────────────────────── Personajes ─────────────────────────

        static GameObject BuildHeart(AnimationClip latido)
        {
            var root = new GameObject("Corazon");
            var beat = Group("Latido", root.transform);
            bool built = false;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/Heart.fbx");
            if (model != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, beat);
                var rends = inst.GetComponentsInChildren<Renderer>();
                var b = new Bounds();
                bool any = false;
                foreach (var r in rends)
                {
                    if (r.bounds.size.sqrMagnitude <= 0f) continue;
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
                if (any)
                {
                    foreach (var r in rends)
                    {
                        r.sharedMaterials = Enumerable.Repeat(M["Corazon"], Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }
                    float max = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    inst.transform.localScale *= 1f / max;
                    inst.transform.localPosition = -b.center / max;
                    built = true;
                }
                else Object.DestroyImmediate(inst); // el FBX no trae malla visible
            }
            if (!built)
            {
                // Corazón de primitivas: dos lóbulos y una punta
                P(PrimitiveType.Sphere, beat, "LobuloIzq", new Vector3(-0.2f, 0.12f, 0), new Vector3(0.56f, 0.56f, 0.4f), "Corazon", default, false);
                P(PrimitiveType.Sphere, beat, "LobuloDer", new Vector3(0.2f, 0.12f, 0), new Vector3(0.56f, 0.56f, 0.4f), "Corazon", default, false);
                P(PrimitiveType.Cube, beat, "Punta", new Vector3(0, -0.13f, 0), new Vector3(0.5f, 0.5f, 0.38f), "Corazon", new Vector3(0, 0, 45), false);
            }
            AddAnimation(root, latido);
            return root;
        }

        static GameObject BuildCoin()
        {
            var root = new GameObject("Moneda");
            P(PrimitiveType.Cylinder, root.transform, "Disco", Vector3.zero, new Vector3(1f, 0.08f, 1f), "Moneda", new Vector3(90, 0, 0), false);
            return root;
        }

        static GameObject BuildPirate(GameObject corazon, GameObject moneda)
        {
            var root = new GameObject("Pirata");
            var pv = root.AddComponent<PirateView>();
            var t = root.transform;
            var coat = new List<Renderer>();
            var skin = new List<Renderer>();
            var glow = new List<Renderer>();
            Renderer R(GameObject g) => g.GetComponent<Renderer>();

            var silla = Group("Silla", t);
            P(PrimitiveType.Cube, silla, "Respaldo", new Vector3(0, 1.35f, -0.62f), new Vector3(1.3f, 2.2f, 0.16f), "Pirata_Metal");
            glow.Add(R(P(PrimitiveType.Cube, silla, "TiraNeon", new Vector3(0, 2.3f, -0.53f), new Vector3(1.1f, 0.06f, 0.04f), "Pirata_Brillo", default, false)));

            var body = Group("Cuerpo", t);
            coat.Add(R(P(PrimitiveType.Capsule, body, "Torso", new Vector3(0, 1.4f, 0), new Vector3(0.95f, 0.78f, 0.8f), "Pirata_Traje")));
            P(PrimitiveType.Cylinder, body, "Cinturon", new Vector3(0, 1.05f, 0), new Vector3(0.99f, 0.07f, 0.84f), "Pirata_Cuero");
            glow.Add(R(P(PrimitiveType.Cube, body, "Hebilla", new Vector3(0, 1.05f, 0.42f), new Vector3(0.18f, 0.12f, 0.04f), "Pirata_Brillo", default, false)));
            P(PrimitiveType.Sphere, body, "HombreraIzq", new Vector3(-0.48f, 1.95f, 0), new Vector3(0.38f, 0.22f, 0.38f), "Pirata_Metal");
            P(PrimitiveType.Sphere, body, "HombreraDer", new Vector3(0.48f, 1.95f, 0), new Vector3(0.38f, 0.22f, 0.38f), "Pirata_Metal");

            var head = P(PrimitiveType.Sphere, body, "Cabeza", new Vector3(0, 2.4f, 0), Vector3.one * 0.62f, "Pirata_Piel");
            skin.Add(R(head));
            P(PrimitiveType.Sphere, body, "Ojo", new Vector3(0.12f, 2.46f, 0.27f), Vector3.one * 0.12f, "Pirata_Blanco", default, false);
            P(PrimitiveType.Sphere, body, "Pupila", new Vector3(0.12f, 2.46f, 0.32f), Vector3.one * 0.06f, "Pirata_Oscuro", default, false);
            P(PrimitiveType.Cube, body, "Parche", new Vector3(-0.13f, 2.46f, 0.28f), new Vector3(0.17f, 0.13f, 0.06f), "Pirata_Oscuro", default, false);
            P(PrimitiveType.Cylinder, body, "CintaParche", new Vector3(0, 2.49f, 0), new Vector3(0.64f, 0.012f, 0.64f), "Pirata_Oscuro", new Vector3(0, 0, 14f), false);
            P(PrimitiveType.Cube, body, "Boca", new Vector3(0, 2.24f, 0.26f), new Vector3(0.18f, 0.04f, 0.04f), "Pirata_Oscuro", default, false);

            var hat = Group("Sombrero", body);
            P(PrimitiveType.Cylinder, hat, "Ala", new Vector3(0, 2.66f, 0), new Vector3(0.98f, 0.025f, 0.72f), "Pirata_Oscuro");
            P(PrimitiveType.Cylinder, hat, "Copa", new Vector3(0, 2.8f, 0), new Vector3(0.5f, 0.13f, 0.5f), "Pirata_Oscuro");
            glow.Add(R(P(PrimitiveType.Cylinder, hat, "Banda", new Vector3(0, 2.7f, 0), new Vector3(0.52f, 0.025f, 0.52f), "Pirata_Brillo", default, false)));
            P(PrimitiveType.Sphere, hat, "Calavera", new Vector3(0, 2.82f, 0.25f), Vector3.one * 0.12f, "Pirata_Blanco", default, false);
            P(PrimitiveType.Cylinder, hat, "Antena", new Vector3(0.16f, 3.04f, 0), new Vector3(0.025f, 0.16f, 0.025f), "Pirata_Metal");
            glow.Add(R(P(PrimitiveType.Sphere, hat, "LuzAntena", new Vector3(0.16f, 3.22f, 0), Vector3.one * 0.09f, "Pirata_Brillo", default, false)));

            coat.Add(R(P(PrimitiveType.Capsule, body, "BrazoIzq", new Vector3(-0.58f, 1.5f, 0.2f), new Vector3(0.24f, 0.42f, 0.24f), "Pirata_Traje", new Vector3(50, 0, 18))));
            coat.Add(R(P(PrimitiveType.Capsule, body, "BrazoDer", new Vector3(0.58f, 1.5f, 0.25f), new Vector3(0.24f, 0.42f, 0.24f), "Pirata_Traje", new Vector3(65, 0, -12))));
            var blaster = Group("Blaster", body);
            P(PrimitiveType.Cube, blaster, "Canon", new Vector3(0.62f, 1.36f, 0.72f), new Vector3(0.13f, 0.16f, 0.45f), "Pirata_Metal");
            P(PrimitiveType.Cube, blaster, "Empunadura", new Vector3(0.62f, 1.25f, 0.6f), new Vector3(0.1f, 0.2f, 0.1f), "Pirata_Oscuro");
            var muzzle = P(PrimitiveType.Sphere, blaster, "Boca", new Vector3(0.62f, 1.38f, 0.96f), Vector3.one * 0.07f, "Pirata_Brillo", default, false);
            glow.Add(R(muzzle));

            var hearts = Group("Vidas", t);
            hearts.localPosition = new Vector3(0, 3.75f, 0);
            var heartList = new List<GameObject>();
            for (int k = 0; k < Rules.StartLives; k++)
            {
                var h = Nest(corazon, hearts, new Vector3((k - 2) * 0.3f, 0, 0), Vector3.one * 0.22f);
                h.name = "Corazon_" + (k + 1);
                heartList.Add(h);
            }
            var coins = Group("Credibilidad", t);
            coins.localPosition = new Vector3(0, 3.45f, 0);
            var coinList = new List<GameObject>();
            for (int k = 0; k < Rules.StartCredibility; k++)
            {
                var c = Nest(moneda, coins, new Vector3((k - 1) * 0.28f, 0, 0), new Vector3(0.19f, 0.19f, 0.19f));
                c.name = "Moneda_" + (k + 1);
                coinList.Add(c);
            }

            pv.Body = body;
            pv.Head = head.transform;
            pv.Muzzle = muzzle.transform;
            pv.HeartsRoot = hearts;
            pv.CoinsRoot = coins;
            pv.Hearts = heartList.ToArray();
            pv.Coins = coinList.ToArray();
            pv.CoatRenderers = coat.ToArray();
            pv.SkinRenderers = skin.ToArray();
            pv.GlowRenderers = glow.ToArray();
            return root;
        }

        static GameObject BuildCard()
        {
            var root = new GameObject("Carta");
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(CardView.Width, 0.02f, CardView.Length);
            var v = root.AddComponent<CardView>();
            var front = P(PrimitiveType.Quad, root.transform, "Frente", new Vector3(0, 0.003f, 0), new Vector3(CardView.Width, CardView.Length, 1), "Carta_Frente", new Vector3(90, 0, 0), false);
            var back = P(PrimitiveType.Quad, root.transform, "Dorso", new Vector3(0, -0.003f, 0), new Vector3(CardView.Width, CardView.Length, 1), "Carta_Dorso", new Vector3(-90, 0, 0), false);
            v.Front = front.GetComponent<Renderer>();
            v.Back = back.GetComponent<Renderer>();
            return root;
        }

        // ───────────────────────── Modelos de ChatGPT ─────────────────────────

        /// <summary>
        /// Configura la importación de los FBX de ChatGPT (05_models/ChatGPT) y les asigna materiales URP
        /// propios guardados en 06_textura/Materiales/ChatGPT (copiando el color de cada material del FBX).
        /// </summary>
        static bool ImportChatGPTModels()
        {
            if (!AssetDatabase.IsValidFolder(CGModels) || !File.Exists(CGMesa)) return false;
            EnsureFolder(CGMats);
            var guids = AssetDatabase.FindAssets("t:Model", new[] { CGModels });
            foreach (var g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (mi == null) continue;
                mi.useFileScale = true;
                mi.globalScale = 1f;
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;

                var embedded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().ToList();
                var remaps = mi.GetExternalObjectMap();
                foreach (var em in embedded)
                {
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), em.name);
                    if (remaps.ContainsKey(id) && remaps[id] != null) continue;
                    mi.AddRemap(id, CGMaterial(em));
                }
                // materiales ya remapeados (la primera vez no hay "embedded" tras el remapeo)
                foreach (var kv in remaps)
                    if (kv.Value is Material rm) M["CG_" + kv.Key.name] = rm;
                mi.SaveAndReimport();
            }
            return true;
        }

        static Material CGMaterial(Material src)
        {
            string key = src.name.Replace(" ", "_");
            string path = CGMats + "/CG_" + key + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            Color c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : (src.HasProperty("_Color") ? src.GetColor("_Color") : Color.grey);
            c.a = 1f;
            Material m;
            string n = key.ToLowerInvariant();
            if (n.Contains("luz")) m = Kit.Glow(c, new Color(1f, 0.75f, 0.4f) * 2.2f, 0.6f);
            else if (n == "ojo") m = Kit.Glow(c, c * 0.9f, 0.85f);
            else if (n.Contains("turquesa")) m = Kit.Glow(c, c * 1.2f, 0.7f);
            else if (n.Contains("laton") || n.Contains("oro") || n.Contains("metal")) m = Kit.Lit(c, 0.75f, 0.85f);
            else if (n.Contains("mar") || n.Contains("cristal") || n.Contains("vidrio")) m = Kit.Lit(c, 0.9f, 0.1f);
            else m = Kit.Lit(c, 0.3f, 0f);
            m.name = "CG_" + key;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static GameObject InstanceModel(string path, Transform parent, float scale)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * scale;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials) Kit.FixEmission(m);
            return go;
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static GameObject BuildMesaChatGPT()
        {
            var root = new GameObject("Mesa").transform;
            InstanceModel(CGMesa, root, MesaEscala).name = "MesaPirata_ChatGPT";
            // Superficie de juego (colisión) a la altura del tapete
            var col = root.gameObject.AddComponent<BoxCollider>();
            float r = MesaRadioFieltro * MesaEscala;
            col.center = new Vector3(0, MesaFieltroY * MesaEscala - 0.05f, 0);
            col.size = new Vector3(r * 2f, 0.1f, r * 2f);
            // Zona de la pila: brillo suave en el centro
            P(PrimitiveType.Cylinder, root, "ZonaPila", new Vector3(0, MesaFieltroY * MesaEscala + 0.004f, 0), new Vector3(1.9f, 0.002f, 1.9f), "Mesa_ZonaPila", default, false);
            return root.gameObject;
        }

        static GameObject BuildCamarote()
        {
            var root = new GameObject("Camarote").transform;
            var sala = InstanceModel(CGCamarote, root, CamaroteEscala);
            sala.name = "Camarote_ChatGPT";
            // Girado 180°: la pared con ventanas y faroles queda al fondo, detrás de la mesa
            sala.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var luces = Group("Luces", root);
            var fill = AddLight("Luz ambiente", luces, Vector3.zero, LightType.Directional, new Color(0.75f, 0.8f, 1f), 0.45f, 10f);
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(60f, -30f, 0f);
            var lamp = AddLight("Lampara mesa", luces, new Vector3(0, 5.6f, 0), LightType.Point, new Color(1f, 0.82f, 0.6f), 3f, 12f);
            lamp.shadows = LightShadows.Soft;
            AddLight("Relleno piratas", luces, new Vector3(0f, 5.5f, -4.5f), LightType.Point, new Color(1f, 0.92f, 0.8f), 2.2f, 14f);
            AddLight("Farol 1", luces, new Vector3(-7f, 3.5f, 5f), LightType.Point, new Color(1f, 0.6f, 0.25f), 2f, 9f);
            AddLight("Farol 2", luces, new Vector3(7f, 3.5f, 5f), LightType.Point, new Color(1f, 0.6f, 0.25f), 2f, 9f);
            AddLight("Farol 3", luces, new Vector3(-7f, 3.5f, -5f), LightType.Point, new Color(0.3f, 0.85f, 1f), 1.6f, 9f);
            AddLight("Farol 4", luces, new Vector3(7f, 3.5f, -5f), LightType.Point, new Color(0.85f, 0.4f, 1f), 1.6f, 9f);
            return root.gameObject;
        }

        static GameObject BuildPirataChatGPT(PersonajeDef def, GameObject corazon, GameObject moneda)
        {
            string path = CGModels + "/" + def.Archivo;
            if (!File.Exists(path)) return null;
            var root = new GameObject(def.Prefab);
            var pv = root.AddComponent<PirateView>();
            var t = root.transform;
            var body = Group("Cuerpo", t);
            var model = InstanceModel(path, body, def.Escala);
            model.name = "Modelo_" + Path.GetFileNameWithoutExtension(def.Archivo);
            var b = WorldBounds(model);
            float h = b.max.y;

            var head = Group("Cabeza", body);
            head.localPosition = new Vector3(0, h * 0.88f, 0.1f);
            var muzzle = Group("Disparo", body);
            muzzle.localPosition = new Vector3(0.35f, h * 0.55f, b.max.z + 0.1f);

            // Aro de color del jugador a los pies (lo tiñe PirateView.ApplyColors)
            var aro = P(PrimitiveType.Cylinder, t, "AroJugador", new Vector3(0, 0.03f, 0), new Vector3(1.6f, 0.01f, 1.6f), "Pirata_Brillo", default, false);

            var hearts = Group("Vidas", t);
            hearts.localPosition = new Vector3(0, h + 0.5f, 0);
            var heartList = new List<GameObject>();
            for (int k = 0; k < Rules.StartLives; k++)
            {
                var hgo = Nest(corazon, hearts, new Vector3((k - 2) * 0.3f, 0, 0), Vector3.one * 0.22f);
                hgo.name = "Corazon_" + (k + 1);
                heartList.Add(hgo);
            }
            var coins = Group("Credibilidad", t);
            coins.localPosition = new Vector3(0, h + 0.2f, 0);
            var coinList = new List<GameObject>();
            for (int k = 0; k < Rules.StartCredibility; k++)
            {
                var c = Nest(moneda, coins, new Vector3((k - 1) * 0.28f, 0, 0), new Vector3(0.19f, 0.19f, 0.19f));
                c.name = "Moneda_" + (k + 1);
                coinList.Add(c);
            }

            pv.Nombre = def.Nombre;
            pv.ColorJugador = def.Color;
            pv.Agresividad = def.Agresividad;
            pv.TintarCuerpo = false;
            pv.Body = body;
            pv.Head = head;
            pv.Muzzle = muzzle;
            pv.HeartsRoot = hearts;
            pv.CoinsRoot = coins;
            pv.Hearts = heartList.ToArray();
            pv.Coins = coinList.ToArray();
            pv.CoatRenderers = model.GetComponentsInChildren<Renderer>();
            pv.SkinRenderers = new Renderer[0];
            pv.GlowRenderers = new[] { aro.GetComponent<Renderer>() };
            root.AddComponent<AnimadorPersonaje>().Modelo = model.transform;
            return root;
        }

        // ───────────────────────── Efectos ─────────────────────────

        static GameObject BuildTurnRing(AnimationClip pulso)
        {
            var root = new GameObject("AnilloTurno");
            P(PrimitiveType.Cylinder, root.transform, "Anillo", Vector3.zero, new Vector3(1.8f, 0.01f, 1.8f), "Efecto_AnilloTurno", default, false);
            AddLight("Luz", root.transform, new Vector3(0, 3.2f, 0.6f), LightType.Point, Color.cyan, 2.5f, 4f);
            AddAnimation(root, pulso);
            return root;
        }

        static GameObject BuildRay()
        {
            var root = new GameObject("Rayo");
            var lr = root.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.widthMultiplier = 0.09f;
            lr.numCapVertices = 4;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.sharedMaterial = M["Efecto_Rayo"];
            AddLight("Impacto", root.transform, Vector3.zero, LightType.Point, Color.white, 10f, 4f);
            AddLight("Fogonazo", root.transform, Vector3.zero, LightType.Point, Color.white, 6f, 2.5f);
            return root;
        }

        static GameObject BuildConfetti()
        {
            var go = Kit.Prim(PrimitiveType.Cube, null, Vector3.zero, Vector3.one * 0.09f, M["Efecto_Confeti"], default, true, false);
            go.name = "Confeti";
            go.AddComponent<Rigidbody>();
            return go;
        }

        static GameObject BuildPulseLight()
        {
            var go = new GameObject("LuzPulso");
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.intensity = 0f;
            l.range = 3.5f;
            return go;
        }

        // ───────────────────────── Escena ─────────────────────────

        static void BuildScene(GameObject juegoPrefab)
        {
            var world = juegoPrefab.GetComponentInChildren<TableWorld>(true);
            var escenas = new List<EditorBuildSettingsScene>();
            for (int e = 0; e < Escenas.PorEscenario.Length; e++)
            {
                string path = Scenes + "/" + Escenas.PorEscenario[e] + ".unity";
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                PrefabUtility.InstantiatePrefab(juegoPrefab);
                var marca = new GameObject("InicioEscena").AddComponent<InicioEscena>();
                marca.Escenario = (Escenario)e;
                marca.Acto = e;   // 0 = menú, 1..3 = actos
                // vista previa del escenario para verlo en la ventana Scene (se borra al dar Play)
                if (world != null && world.Escenarios != null && e < world.Escenarios.Length && world.Escenarios[e] != null)
                {
                    var vista = (GameObject)PrefabUtility.InstantiatePrefab(world.Escenarios[e]);
                    vista.name = "VistaPrevia_" + world.Escenarios[e].name;
                    vista.transform.SetParent(marca.transform, false);
                    marca.VistaPrevia = vista;
                }
                EditorSceneManager.SaveScene(scene, path);
                escenas.Add(new EditorBuildSettingsScene(path, true));
            }
            var nombres = new HashSet<string>(escenas.Select(x => x.path));
            escenas.AddRange(EditorBuildSettings.scenes.Where(x => !nombres.Contains(x.path) && File.Exists(x.path)));
            EditorBuildSettings.scenes = escenas.ToArray();
            if (File.Exists(Scenes + "/" + Aventura.EscInicio + ".unity")) EscenasEnBuild();   // la aventura arranca primero
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
    }
}
