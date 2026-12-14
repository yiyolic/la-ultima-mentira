using System.Collections.Generic;
using System.IO;
using System.Linq;
using LUM;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace LUM.EditorSetup
{
    /// <summary>
    /// Escenarios de la Historia construidos con los assets de Descargas:
    /// Kenney Mini (dungeon, shop, forest, arena), Kenney Retro Textures, Kenney Fantasy UI Borders
    /// y dos personajes Mixamo (Maw y el Pirata Fantasma).
    /// La mesa de juego está en el origen y la cámara mira hacia +Z.
    /// </summary>
    public static partial class LUMPrefabBuilder
    {
        const string PEsc = Prefabs + "/Escenarios";
        const string KenneyDir = Models + "/Kenney";
        const string MixamoDir = Models + "/Mixamo";
        const string RetroDir = "Assets/06_textura/Retro";
        const string BordesDir = "Assets/02_Sprites/UI/Bordes";
        const float KS = 4f;   // 1 casilla Kenney = 4 unidades del juego

        static readonly Dictionary<string, Material> kitMat = new Dictionary<string, Material>();
        static readonly Dictionary<string, float> kitUnidad = new Dictionary<string, float>();

        public struct EscenariosResult
        {
            public GameObject Taberna, Cubierta, Isla;
            public Sprite Marco, RetratoMaw, RetratoFantasma;
        }

        // ───────────────────────── Entrada ─────────────────────────

        public static EscenariosResult BuildEscenarios(GameObject farol, GameObject mar, GameObject cofre, GameObject bandera)
        {
            EnsureFolder(PEsc);
            kitMat.Clear();
            kitUnidad.Clear();
            var r = new EscenariosResult();
            r.Marco = MarcoKenney();
            if (!AssetDatabase.IsValidFolder(KenneyDir))
            {
                Debug.LogWarning("[Mentiroso] No están los modelos de Kenney en " + KenneyDir + ": se usa solo el camarote.");
                return r;
            }
            ConfigurarTexturasKenney();
            var npcMaw = NPC("Maw", "NPC_Maw", 3.7f, false);
            var npcFantasma = NPC("PirataFantasma", "NPC_PirataFantasma", 3.3f, true);
            if (npcMaw != null) r.RetratoMaw = RetratoNPC(npcMaw, "maw");
            if (npcFantasma != null) r.RetratoFantasma = RetratoNPC(npcFantasma, "fantasma");

            r.Taberna = Save(BuildTaberna(farol, npcMaw), PEsc + "/Escenario_Taberna.prefab");
            r.Cubierta = Save(BuildCubierta(farol, mar, npcMaw, bandera), PEsc + "/Escenario_Cubierta.prefab");
            r.Isla = Save(BuildIsla(mar, npcMaw, npcFantasma, cofre), PEsc + "/Escenario_Isla.prefab");
            return r;
        }

        // ───────────────────────── Kenney ─────────────────────────

        static void ConfigurarTexturasKenney()
        {
            foreach (var kit in new[] { "mini-dungeon", "mini-shop", "mini-forest", "mini-arena" })
            {
                var ti = AssetImporter.GetAtPath(KenneyDir + "/" + kit + "/Textures/colormap.png") as TextureImporter;
                if (ti == null || (ti.filterMode == FilterMode.Point && !ti.mipmapEnabled)) continue;
                ti.filterMode = FilterMode.Point;   // es una paleta: sin filtrado para que los colores no se mezclen
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
        }

        static Material MatKit(string kit)
        {
            if (kitMat.TryGetValue(kit, out var m) && m != null) return m;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(KenneyDir + "/" + kit + "/Textures/colormap.png");
            // tono cálido y algo apagado para que los colores de juguete encajen con el resto
            m = Kit.Lit(new Color(0.8f, 0.72f, 0.64f), 0.18f, 0f);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m = SaveMat("Kenney_" + kit, m);
            kitMat[kit] = m;
            return m;
        }

        static GameObject ModeloKenney(string kit, string nombre) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(KenneyDir + "/" + kit + "/" + nombre + ".fbx");

        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Factor para que una casilla del kit mida 1 unidad (los FBX pueden venir en otra escala).</summary>
        static float Unidad(string kit)
        {
            if (kitUnidad.TryGetValue(kit, out var u)) return u;
            var refModel = ModeloKenney(kit, kit == "mini-forest" ? "patch-grass" : "floor");
            u = 1f;
            if (refModel != null)
            {
                var go = Object.Instantiate(refModel);
                go.transform.position = Vector3.zero;
                var b = Limites(go);
                Object.DestroyImmediate(go);
                if (b.size.x > 0.0001f) u = 1f / b.size.x;
            }
            kitUnidad[kit] = u;
            return u;
        }

        /// <summary>Coloca un modelo Kenney con la base en pos.y y el centro en pos.xz.</summary>
        static GameObject K(Transform padre, string kit, string nombre, Vector3 pos, float yaw = 0f, float esc = 1f, Vector3? estirar = null)
        {
            var prefab = ModeloKenney(kit, nombre);
            if (prefab == null) { Debug.LogWarning("[Mentiroso] Falta el modelo Kenney " + kit + "/" + nombre); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
            go.name = nombre;
            float u = Unidad(kit) * KS * esc;
            var sc = Vector3.Scale(prefab.transform.localScale, new Vector3(u, u, u));
            if (estirar.HasValue) sc = Vector3.Scale(sc, estirar.Value);
            go.transform.localScale = sc;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localPosition = Vector3.zero;
            var mat = MatKit(kit);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            var b = Limites(go);
            var destino = padre.TransformPoint(pos);
            go.transform.position += new Vector3(destino.x - b.center.x, destino.y - b.min.y, destino.z - b.center.z);
            return go;
        }

        // ───────────────────────── Retro textures ─────────────────────────

        static Material Retro(string archivo, Vector2 tiling, bool recorte = false, Color? emision = null, Color? tinte = null)
        {
            string key = "Retro_" + archivo + (emision.HasValue ? "_lit" : "");
            if (M.TryGetValue(key, out var ya) && ya != null) return ya;
            string path = RetroDir + "/" + archivo + ".png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && (ti.filterMode != FilterMode.Bilinear || ti.wrapMode != TextureWrapMode.Repeat || !ti.alphaIsTransparency))
            {
                ti.filterMode = FilterMode.Bilinear;   // suave: sin aspecto pixelado
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = true;
                ti.anisoLevel = 4;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var m = LitTex(key, tex, tinte ?? Color.white, 0.15f, 0f, tiling, recorte, recorte);
            if (emision.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", tex);
                m.SetColor("_EmissionColor", emision.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            return m;
        }

        static GameObject Quad(Transform padre, string nombre, Vector3 pos, Vector2 tam, Material m, float yaw, bool sombras = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = nombre;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = new Vector3(tam.x, tam.y, 1f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = sombras ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        static GameObject Suelo(Transform padre, string nombre, Vector3 centro, Vector2 tam, Material m)
        {
            var go = Quad(padre, nombre, centro, tam, m, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.GetComponent<Renderer>().receiveShadows = true;
            return go;
        }

        /// <summary>Pared plana de una textura retro, mirando hacia el centro de la sala.</summary>
        static GameObject Pared(Transform padre, string nombre, Vector3 centroBase, float ancho, float alto, Material m, float yaw)
        {
            // un material por tamaño para que la textura no se estire
            string key = m.name + "_" + Mathf.RoundToInt(ancho) + "x" + Mathf.RoundToInt(alto);
            if (!M.TryGetValue(key, out var mm) || mm == null)
            {
                var copia = new Material(m);
                copia.SetTextureScale("_BaseMap", new Vector2(ancho / 4f, alto / 4f));
                mm = SaveMat(key, copia);
            }
            return Quad(padre, nombre, centroBase + Vector3.up * alto * 0.5f, new Vector2(ancho, alto), mm, yaw, true);
        }

        // ───────────────────────── Marco de diálogo ─────────────────────────

        static Sprite MarcoKenney()
        {
            string path = BordesDir + "/Transparent center/panel-transparent-center-000.png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return null;
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteBorder.x < 1f)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spriteBorder = new Vector4(16, 16, 16, 16);
                ti.filterMode = FilterMode.Point;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ───────────────────────── Personajes Mixamo ─────────────────────────

        static AnimationClip ClipCaminar()
        {
            string path = MixamoDir + "/Anim_Walking.fbx";
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) return null;
            if (imp.animationType != ModelImporterAnimationType.Human || imp.clipAnimations.Length == 0)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                var clips = imp.defaultClipAnimations;
                for (int i = 0; i < clips.Length; i++)
                {
                    clips[i].loopTime = true;
                    clips[i].lockRootRotation = true;
                    clips[i].lockRootHeightY = true;
                    clips[i].lockRootPositionXZ = true;
                    clips[i].keepOriginalOrientation = true;
                    clips[i].keepOriginalPositionY = true;
                    clips[i].keepOriginalPositionXZ = true;
                }
                imp.clipAnimations = clips;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        static GameObject NPC(string fbx, string nombre, float altura, bool fantasma)
        {
            string path = MixamoDir + "/" + fbx + ".fbx";
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) return null;
            if (imp.animationType != ModelImporterAnimationType.Human)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.importAnimation = false;
                imp.SaveAndReimport();
            }
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (modelo == null) return null;

            var clip = ClipCaminar();
            AnimatorController ctrl = null;
            if (clip != null)
            {
                string cp = PEsc + "/Caminar.controller";
                ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);
                if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPathWithClip(cp, clip);
            }

            var root = new GameObject(nombre);
            var m = (GameObject)PrefabUtility.InstantiatePrefab(modelo, root.transform);
            m.name = "Modelo";
            var b = Limites(m);
            float s = altura / Mathf.Max(0.01f, b.size.y);
            m.transform.localScale = modelo.transform.localScale * s;
            b = Limites(m);
            m.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);

            MaterialesMixamo(m, path, fbx, fantasma);

            var anim = m.GetComponent<Animator>();
            if (anim == null) anim = m.AddComponent<Animator>();
            if (anim.avatar == null) anim.avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            var pat = root.AddComponent<Patrulla>();
            pat.Anim = anim;
            pat.Velocidad = 1.25f * altura / 1.8f;
            pat.Flota = fantasma;

            if (fantasma)
            {
                var l = AddLight("Aura", root.transform, new Vector3(0, altura * 0.6f, 0.4f), LightType.Point, new Color(0.4f, 1f, 0.6f), 1.4f, 6f);
                l.shadows = LightShadows.None;
            }
            return Save(root, PEsc + "/" + nombre + ".prefab");
        }

        /// <summary>
        /// Saca las texturas incrustadas del FBX de Mixamo y crea materiales URP propios
        /// (color, normales y un brillo suave), para que no salgan blancos ni sobreexpuestos.
        /// </summary>
        static void MaterialesMixamo(GameObject inst, string path, string fbx, bool fantasma)
        {
            string dir = MixamoDir + "/" + fbx + "_Texturas";
            if (!AssetDatabase.IsValidFolder(dir))
            {
                EnsureFolder(dir);
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.ExtractTextures(dir);
                AssetDatabase.Refresh();
            }
            var texs = AssetDatabase.FindAssets("t:Texture2D", new[] { dir })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(t => t != null).ToList();
            foreach (var t in texs)
            {
                var tp = AssetDatabase.GetAssetPath(t);
                var ti = AssetImporter.GetAtPath(tp) as TextureImporter;
                if (ti != null && t.name.ToLower().Contains("normal") && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    ti.SaveAndReimport();
                }
            }
            texs = AssetDatabase.FindAssets("t:Texture2D", new[] { dir })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(t => t != null).ToList();
            Texture2D Buscar(string original, string tipo)
            {
                var lista = texs.Where(t => t.name.ToLower().Contains(tipo)).ToList();
                if (lista.Count == 0) return null;
                string o = (original ?? "").ToLower().Replace("_mat", "").Replace("material", "");
                var exacta = lista.FirstOrDefault(t => o.Length > 2 && t.name.ToLower().StartsWith(o));
                if (exacta != null) return exacta;
                // «body» antes que el resto si el material lo menciona
                var body = lista.FirstOrDefault(t => o.Contains("body") == t.name.ToLower().Contains("body"));
                return body ?? lista[0];
            }
            int k = 0;
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string nom = mats[i] != null ? mats[i].name : "";
                    var baseTex = (mats[i] != null && mats[i].HasProperty("_BaseMap") ? mats[i].GetTexture("_BaseMap") as Texture2D : null) ?? Buscar(nom, "diffuse");
                    var nrm = Buscar(nom, "normal");
                    var glow = Buscar(nom, "glow");
                    var m = Kit.Lit(fantasma ? new Color(0.72f, 1f, 0.82f) : Color.white, 0.25f, 0f);
                    if (baseTex != null) m.SetTexture("_BaseMap", baseTex);
                    if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); }
                    if (glow != null)
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetTexture("_EmissionMap", glow);
                        m.SetColor("_EmissionColor", fantasma ? new Color(0.25f, 0.9f, 0.5f) * 0.6f : new Color(0.6f, 0.6f, 0.6f));
                    }
                    else if (fantasma)
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", new Color(0.05f, 0.18f, 0.1f));
                    }
                    mats[i] = SaveMat("NPC_" + fbx + "_" + (k++), m);
                }
                r.sharedMaterials = mats;
            }
        }

        /// <summary>Retrato pintado a partir del modelo 3D (para los diálogos).</summary>
        static Sprite RetratoNPC(GameObject prefab, string id)
        {
            string path = "Assets/02_Sprites/Personajes/" + id + ".png";
            GameObject go = null, camGO = null, luzGO = null;
            RenderTexture rt = null;
            try
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.position = new Vector3(800f, 800f, 800f);
                go.transform.rotation = Quaternion.identity;
                var clip = ClipCaminar();
                var modelo = go.GetComponentInChildren<Animator>() != null ? go.GetComponentInChildren<Animator>().gameObject : go;
                if (clip != null)
                {
                    AnimationMode.StartAnimationMode();
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(modelo, clip, clip.length * 0.25f);
                    AnimationMode.EndSampling();
                }
                var b = Limites(go);
                var cabeza = new Vector3(b.center.x, b.min.y + b.size.y * 0.72f, b.center.z);
                camGO = new GameObject("CamRetrato");
                var cam = camGO.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.1f, 0.07f, 0.05f, 1f);
                cam.fieldOfView = 26f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 60f;
                cam.transform.position = cabeza + new Vector3(b.size.y * 0.12f, b.size.y * 0.02f, b.size.y * 1.05f);
                cam.transform.LookAt(cabeza);
                luzGO = new GameObject("LuzRetrato");
                var luz = luzGO.AddComponent<Light>();
                luz.type = LightType.Directional;
                luz.intensity = 1.6f;
                luz.color = new Color(1f, 0.85f, 0.7f);
                luzGO.transform.rotation = Quaternion.LookRotation(cabeza - cam.transform.position + Vector3.down * 2f + Vector3.left);
                rt = new RenderTexture(512, 640, 24);
                cam.targetTexture = rt;
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(512, 640, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, 512, 640), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                cam.targetTexture = null;
                SavePng(tex, path, true);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.spriteBorder = Vector4.zero;
                ti.SaveAndReimport();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Mentiroso] No se pudo pintar el retrato de " + id + ": " + e.Message);
            }
            finally
            {
                if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
                if (go != null) Object.DestroyImmediate(go);
                if (camGO != null) Object.DestroyImmediate(camGO);
                if (luzGO != null) Object.DestroyImmediate(luzGO);
                if (rt != null) rt.Release();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static GameObject PonerNPC(GameObject npc, Transform padre, params Vector3[] puntos)
        {
            if (npc == null) return null;
            var go = Nest(npc, padre, puntos.Length > 0 ? puntos[0] : Vector3.zero, Vector3.one);
            var p = go.GetComponent<Patrulla>();
            if (p != null) p.Puntos = puntos;
            return go;
        }

        static Material MarOscuro()
        {
            if (M.TryGetValue("Esc_MarOscuro", out var m) && m != null) return m;
            return SaveMat("Esc_MarOscuro", Kit.Lit(new Color(0.02f, 0.05f, 0.08f), 0.9f, 0f));
        }

        static AmbienteEscenario Ambiente(GameObject root, Color amb, bool niebla, Color colNiebla, float dens, Color lampara, float intLampara)
        {
            var a = root.AddComponent<AmbienteEscenario>();
            a.Ambiente = amb;
            a.Niebla = niebla;
            a.ColorNiebla = colNiebla;
            a.DensidadNiebla = dens;
            a.ColorLampara = lampara;
            a.IntensidadLampara = intLampara;
            return a;
        }

        static void Antorcha(Transform padre, Vector3 pos, float intensidad = 2.2f)
        {
            var t = Group("Antorcha", padre);
            t.localPosition = pos;
            Barra(t, "Palo", Vector3.zero, new Vector3(0f, 1.2f, 0f), 0.12f, "Cam_MaderaOscura");
            P(PrimitiveType.Sphere, t, "Llama", new Vector3(0f, 1.35f, 0f), new Vector3(0.35f, 0.55f, 0.35f), "Cam_Llama", default, false);
            var l = AddLight("Fuego", t, new Vector3(0f, 1.6f, 0f), LightType.Point, new Color(1f, 0.6f, 0.3f), intensidad, 9f);
            l.shadows = LightShadows.None;
        }

        // ───────────────────────── ACTO 1 · Taberna «El Ancla Rota» ─────────────────────────

        static GameObject BuildTaberna(GameObject farol, GameObject npcMaw)
        {
            var root = new GameObject("Escenario_Taberna").transform;
            const float X = 18f, ZB = -14f, ZF = 22f, H = 9.6f;
            var est = Group("Estructura", root);
            Suelo(est, "Suelo", new Vector3(0f, 0f, (ZB + ZF) / 2f), new Vector2(2 * X, ZF - ZB), M["Cam_Piso"]);
            var techo = Suelo(est, "Techo", new Vector3(0f, H, (ZB + ZF) / 2f), new Vector2(2 * X, ZF - ZB), M["Cam_Techo"]);
            techo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var paredTimber = Retro("wall_timber_structure", Vector2.one);
            var paredTimber2 = Retro("wall_timber_structure_cross", Vector2.one);
            var paredPiedra = Retro("wall_brick_stone_center", Vector2.one);
            // fondo: piedra abajo y entramado arriba
            Pared(est, "Fondo_Piedra", new Vector3(0f, 0f, ZF), 2 * X, 3.2f, paredPiedra, 0f);
            Pared(est, "Fondo_Madera", new Vector3(0f, 3.2f, ZF), 2 * X, H - 3.2f, paredTimber, 0f);
            Pared(est, "Izq", new Vector3(-X, 0f, (ZB + ZF) / 2f), ZF - ZB, H, paredTimber2, -90f);
            Pared(est, "Der", new Vector3(X, 0f, (ZB + ZF) / 2f), ZF - ZB, H, paredTimber, 90f);
            Pared(est, "Delante", new Vector3(0f, 0f, ZB), 2 * X, H, paredTimber, 180f);

            // vigas
            for (float z = -8f; z <= 20f; z += 6f) Barra(est, "Viga", new Vector3(-X, H - 0.4f, z), new Vector3(X, H - 0.4f, z), 0.45f, "Cam_Viga");
            foreach (var x in new[] { -9f, 9f })
                foreach (var z in new[] { 3f, 15f })
                    Barra(est, "Pilar", new Vector3(x, 0f, z), new Vector3(x, H, z), 0.55f, "Cam_Viga");

            // ventanas iluminadas por la luna y puerta
            var ventana = Retro("window_tall_divided_lit", Vector2.one, true, new Color(0.35f, 0.45f, 0.7f));
            foreach (var z in new[] { 0f, 10f }) { Quad(est, "Ventana", new Vector3(-X + 0.05f, 3.4f, z), new Vector2(2.2f, 4.4f), ventana, -90f); Quad(est, "Ventana", new Vector3(X - 0.05f, 3.4f, z + 3f), new Vector2(2.2f, 4.4f), ventana, 90f); }
            Quad(est, "Puerta", new Vector3(13f, 2.6f, ZF - 0.05f), new Vector2(2.6f, 5.2f), Retro("door_wood_window_lit", Vector2.one, true, new Color(0.6f, 0.4f, 0.2f)), 0f);

            // barra del tabernero al fondo
            var barra = Group("Barra", root);
            for (int i = 0; i < 4; i++) K(barra, "mini-dungeon", "table", new Vector3(-6f + i * 3.4f, 0f, 16.5f), 0f, 1f, new Vector3(1f, 1.9f, 1f));
            foreach (var x in new[] { -5f, -2.4f, 1.5f, 4.2f, 7f }) K(barra, "mini-dungeon", "potion", new Vector3(x, 2.2f, 16.6f), Random.Range(0f, 360f), 0.6f);
            for (int i = 0; i < 5; i++) K(barra, "mini-shop", i % 2 == 0 ? "shelf-boxes" : "shelf-bags", new Vector3(-8f + i * 4f, 0f, 20.3f), 180f, 1.1f);
            // barriles apilados
            var bar = Group("Barriles", root);
            foreach (var p in new[] { new Vector3(12f, 0f, 17f), new Vector3(14.2f, 0f, 17f), new Vector3(16.2f, 0f, 15.5f), new Vector3(13.1f, 2f, 17f) })
                K(bar, "mini-dungeon", "barrel", p, Random.Range(0f, 360f), 1.05f);
            foreach (var p in new[] { new Vector3(-15.5f, 0f, 18.5f), new Vector3(-13.4f, 0f, 19.5f), new Vector3(-14.5f, 1.95f, 19f) })
                K(bar, "mini-dungeon", "barrel", p, Random.Range(0f, 360f), 1.05f);

            // mesas de clientes a los lados
            var mesas = Group("Mesas", root);
            foreach (var c in new[] { new Vector3(-12.5f, 0f, 5f), new Vector3(-12.5f, 0f, 12.5f), new Vector3(12.5f, 0f, 8f) })
            {
                K(mesas, "mini-dungeon", "table", c, 90f, 1.15f);
                K(mesas, "mini-dungeon", "chair", c + new Vector3(-2.2f, 0f, 0f), 90f);
                K(mesas, "mini-dungeon", "chair", c + new Vector3(2.2f, 0f, 0f), -90f);
                K(mesas, "mini-dungeon", "coin", c + new Vector3(0f, 1.25f, 0.3f), 30f, 0.5f);
                K(mesas, "mini-dungeon", "potion", c + new Vector3(0.5f, 1.25f, -0.6f), 0f, 0.5f);
            }
            // parroquianos
            var gente = Group("Parroquianos", root);
            K(gente, "mini-dungeon", "character-human", new Vector3(-14.6f, 0f, 5f), 90f, 1.05f);
            K(gente, "mini-dungeon", "character-orc", new Vector3(-10.4f, 0f, 12.5f), -90f, 1.1f);
            K(gente, "mini-shop", "character-employee", new Vector3(0f, 0f, 19f), 180f, 1.05f);  // el tabernero
            K(gente, "mini-arena", "character-soldier", new Vector3(14.8f, 0f, 8f), -90f, 1.05f);

            // decoración de paredes
            var deco = Group("Decoracion", root);
            foreach (var x in new[] { -10f, 10f }) K(deco, "mini-dungeon", "banner", new Vector3(x, 4.6f, ZF - 0.3f), 180f, 1.4f);
            K(deco, "mini-dungeon", "shield-round", new Vector3(X - 0.3f, 4.2f, 5f), -90f, 1.4f);
            K(deco, "mini-dungeon", "weapon-sword", new Vector3(X - 0.3f, 3.6f, 6.6f), -90f, 1.4f);
            K(deco, "mini-dungeon", "shield-rectangle", new Vector3(-X + 0.3f, 4.2f, 7.5f), 90f, 1.4f);
            K(deco, "mini-dungeon", "chest", new Vector3(15.5f, 0f, -2f), -110f, 1.2f);
            K(deco, "mini-dungeon", "pot", new Vector3(-16f, 0f, -3f), 0f, 1.1f);
            K(deco, "mini-shop", "display-fruit", new Vector3(-6.5f, 0f, 19.6f), 180f, 0.9f);
            K(deco, "mini-shop", "display-bread", new Vector3(6.5f, 0f, 19.6f), 180f, 0.9f);

            // luces: faroles, chimenea y luna en las ventanas
            var luces = Group("Luces", root);
            if (farol != null)
                foreach (var p in new[] { new Vector3(-9f, H - 0.4f, 9f), new Vector3(9f, H - 0.4f, 9f), new Vector3(0f, H - 0.4f, 16f), new Vector3(-12.5f, H - 0.4f, 1f) })
                    Nest(farol, luces, p, Vector3.one * 0.85f);
            AddLight("Chimenea", luces, new Vector3(-X + 1.5f, 1.6f, 16f), LightType.Point, new Color(1f, 0.5f, 0.2f), 3.2f, 14f);
            K(deco, "mini-dungeon", "rocks", new Vector3(-X + 1.6f, 0f, 16f), 0f, 0.8f);
            P(PrimitiveType.Sphere, deco, "Fuego", new Vector3(-X + 1.6f, 1.1f, 16f), new Vector3(1.4f, 1f, 1.4f), "Cam_Llama", default, false);
            var luna = AddLight("Luna ventanas", luces, new Vector3(0f, 6f, 0f), LightType.Directional, new Color(0.45f, 0.55f, 0.9f), 0.25f, 10f);
            luna.transform.localRotation = Quaternion.Euler(35f, 70f, 0f);
            luna.shadows = LightShadows.None;
            AddLight("Relleno", luces, new Vector3(0f, 6f, -4f), LightType.Point, new Color(1f, 0.85f, 0.7f), 2.4f, 22f);
            AddLight("Relleno fondo", luces, new Vector3(0f, 7f, 12f), LightType.Point, new Color(1f, 0.75f, 0.5f), 2.8f, 24f);
            AddLight("Relleno izq", luces, new Vector3(-12f, 6f, 8f), LightType.Point, new Color(1f, 0.7f, 0.45f), 2f, 16f);
            AddLight("Relleno der", luces, new Vector3(12f, 6f, 8f), LightType.Point, new Color(1f, 0.7f, 0.45f), 2f, 16f);

            // Maw carga barriles detrás de la barra
            PonerNPC(npcMaw, root, new Vector3(-11f, 0f, 9f), new Vector3(-6f, 0f, 13.5f), new Vector3(6f, 0f, 13.5f), new Vector3(11f, 0f, 4f));

            Ambiente(root.gameObject, new Color(0.45f, 0.34f, 0.25f), false, Color.black, 0f, new Color(1f, 0.74f, 0.48f), 9f);
            return root.gameObject;
        }

        // ───────────────────────── ACTO 2 · Cubierta en la tormenta ─────────────────────────

        static GameObject BuildCubierta(GameObject farol, GameObject mar, GameObject npcMaw, GameObject bandera)
        {
            var root = new GameObject("Escenario_Cubierta").transform;
            const float X = 12f, ZB = -18f, ZF = 30f;
            var casco = Group("Casco", root);
            Suelo(casco, "Cubierta", new Vector3(0f, 0f, (ZB + ZF) / 2f), new Vector2(2 * X, ZF - ZB), Retro("floor_wood_planks_wide", new Vector2(6f, 12f)));
            // borda
            foreach (var s in new[] { -1f, 1f })
            {
                var b = P(PrimitiveType.Cube, casco, "Borda", new Vector3(s * (X + 0.3f), 0.8f, (ZB + ZF) / 2f), new Vector3(0.6f, 1.6f, ZF - ZB), "Cam_MaderaOscura");
                for (float z = ZB + 2f; z < ZF; z += 4.4f) K(casco, "mini-forest", "fence", new Vector3(s * (X + 0.3f), 1.6f, z), 90f, 1f);
            }
            P(PrimitiveType.Cube, casco, "Proa", new Vector3(0f, 0.8f, ZF + 0.3f), new Vector3(2 * X + 1.2f, 1.6f, 0.6f), "Cam_MaderaOscura");
            P(PrimitiveType.Cube, casco, "CascoBajo", new Vector3(0f, -1.2f, (ZB + ZF) / 2f), new Vector3(2 * X + 1.4f, 2.4f, ZF - ZB + 1f), "Cam_MaderaOscura");

            // mástiles, vergas y velas
            var aparejo = Group("Aparejo", root);
            foreach (var z in new[] { 14f, -10f })
            {
                Barra(aparejo, "Mastil", new Vector3(0f, 0f, z), new Vector3(0f, 34f, z), 0.9f, "Cam_Viga", PrimitiveType.Cylinder);
                foreach (var y in new[] { 12f, 22f })
                {
                    Barra(aparejo, "Verga", new Vector3(-9f, y, z), new Vector3(9f, y, z), 0.35f, "Cam_Viga", PrimitiveType.Cylinder);
                    P(PrimitiveType.Quad, aparejo, "Vela", new Vector3(0f, y - 4.2f, z + 0.6f), new Vector3(16f, 8f, 1f), "Cam_Vela", default, false);
                }
                // jarcias
                foreach (var s in new[] { -1f, 1f }) Barra(aparejo, "Jarcia", new Vector3(s * X, 1.6f, z - 3f), new Vector3(0f, 30f, z), 0.06f, "Cam_Cuerda");
            }
            if (bandera != null) Nest(bandera, aparejo, new Vector3(0f, 34f, 14f), Vector3.one * 1.4f);

            // cañones
            var canones = Group("Canones", root);
            foreach (var s in new[] { -1f, 1f })
                foreach (var z in new[] { -4f, 4f, 22f })
                {
                    var c = Group("Canon", canones);
                    c.localPosition = new Vector3(s * (X - 1.4f), 0f, z);
                    P(PrimitiveType.Cube, c, "Cureña", new Vector3(0f, 0.45f, 0f), new Vector3(1.4f, 0.9f, 1.8f), "Cam_MaderaOscura");
                    var tubo = P(PrimitiveType.Cylinder, c, "Tubo", new Vector3(s * 0.6f, 1.1f, 0f), new Vector3(0.6f, 1.3f, 0.6f), "Cam_Hierro", new Vector3(0f, 0f, 90f));
                }

            // carga
            var carga = Group("Carga", root);
            foreach (var p in new[] { new Vector3(-9f, 0f, 9f), new Vector3(-7f, 0f, 9.5f), new Vector3(-8f, 2f, 9.2f), new Vector3(8.5f, 0f, 18f), new Vector3(9.5f, 0f, 20f) })
                K(carga, "mini-dungeon", "barrel", p, Random.Range(0f, 360f), 1.05f);
            K(carga, "mini-dungeon", "chest", new Vector3(-8.6f, 0f, 19f), 70f, 1.2f);
            K(carga, "mini-dungeon", "wood-structure", new Vector3(6f, 0f, 9.5f), 0f, 1f);
            K(carga, "mini-dungeon", "pot", new Vector3(9.5f, 0f, -1f), 0f, 1f);
            K(carga, "mini-forest", "ladder", new Vector3(-3f, 0f, ZF - 1.5f), 180f, 1.4f);

            // faroles en los mástiles
            var luces = Group("Luces", root);
            if (farol != null)
                foreach (var p in new[] { new Vector3(0.9f, 8f, 13f), new Vector3(-0.9f, 8f, -9f), new Vector3(7f, 4f, 22f), new Vector3(-7f, 4f, 3f) })
                    Nest(farol, luces, p, Vector3.one * 0.85f);
            AddLight("Relleno", luces, new Vector3(0f, 7f, -4f), LightType.Point, new Color(0.9f, 0.8f, 0.7f), 1.2f, 16f);

            // mar en tormenta alrededor
            if (mar != null) Nest(mar, root, new Vector3(0f, 0f, -12f), Vector3.one);
            Suelo(root, "MarFondo", new Vector3(0f, -1.6f, 0f), new Vector2(400f, 400f), MarOscuro());

            // Maw camina por la cubierta
            PonerNPC(npcMaw, root, new Vector3(-8f, 0f, 13f), new Vector3(8f, 0f, 13f), new Vector3(8f, 0f, 24f), new Vector3(-8f, 0f, 24f));

            Ambiente(root.gameObject, new Color(0.2f, 0.22f, 0.3f), true, new Color(0.04f, 0.06f, 0.09f), 0.012f, new Color(1f, 0.8f, 0.6f), 8f);
            return root.gameObject;
        }

        // ───────────────────────── ACTO 3 · Isla del Tesoro ─────────────────────────

        static GameObject BuildIsla(GameObject mar, GameObject npcMaw, GameObject npcFantasma, GameObject cofre)
        {
            var root = new GameObject("Escenario_Isla").transform;
            var suelo = Group("Suelo", root);
            Suelo(suelo, "Arena", new Vector3(0f, 0f, 6f), new Vector2(70f, 56f), Retro("floor_ground_sand", new Vector2(18f, 14f), false, null, new Color(1f, 0.88f, 0.66f)));
            foreach (var p in new[] { new Vector3(-10f, 0.01f, 12f), new Vector3(-14f, 0.01f, 16f), new Vector3(12f, 0.01f, 14f), new Vector3(15f, 0.01f, 6f), new Vector3(-16f, 0.01f, 4f) })
                K(suelo, "mini-forest", "patch-grass", p, Random.Range(0f, 360f), 1.3f);
            foreach (var p in new[] { new Vector3(4f, 0.01f, 16f), new Vector3(-3f, 0.01f, 19f) })
                K(suelo, "mini-forest", "patch-dirt", p, 0f, 1.2f);

            // selva
            var selva = Group("Selva", root);
            var arboles = new[]
            {
                new Vector3(-18f, 0f, 10f), new Vector3(-21f, 0f, 18f), new Vector3(-15f, 0f, 24f), new Vector3(-7f, 0f, 27f),
                new Vector3(8f, 0f, 27f), new Vector3(16f, 0f, 23f), new Vector3(21f, 0f, 15f), new Vector3(19f, 0f, 6f),
                new Vector3(-23f, 0f, 2f), new Vector3(24f, 0f, -1f), new Vector3(0f, 0f, 30f), new Vector3(-12f, 0f, 30f), new Vector3(13f, 0f, 31f),
            };
            for (int i = 0; i < arboles.Length; i++)
                K(selva, "mini-forest", i % 3 == 0 ? "tree" : "tree-high", arboles[i], Random.Range(0f, 360f), Random.Range(1.4f, 1.9f));
            foreach (var p in new[] { new Vector3(-13f, 0f, 20f), new Vector3(14f, 0f, 19f), new Vector3(-20f, 0f, 6f), new Vector3(20f, 0f, 10f) })
                K(selva, "mini-forest", "rocks-high", p, Random.Range(0f, 360f), 1.4f);
            foreach (var p in new[] { new Vector3(-9f, 0f, 15f), new Vector3(10f, 0f, 12f), new Vector3(-16f, 0f, -2f), new Vector3(17f, 0f, 1f) })
                K(selva, "mini-forest", Random.value < 0.5f ? "rocks-low" : "stones", p, Random.Range(0f, 360f), 1.2f);
            foreach (var p in new[] { new Vector3(-6f, 0f, 13f), new Vector3(7f, 0f, 15f), new Vector3(11f, 0f, 9f) })
                K(selva, "mini-forest", "plant", p, Random.Range(0f, 360f), 1.6f);

            // ruinas del templo (juicio, fantasma)
            var ruinas = Group("Ruinas", root);
            K(ruinas, "mini-arena", "statue", new Vector3(0f, 0f, 22f), 180f, 1.8f);
            foreach (var p in new[] { new Vector3(-6f, 0f, 20f), new Vector3(6f, 0f, 20f), new Vector3(-6f, 0f, 25f), new Vector3(6f, 0f, 25f) })
                K(ruinas, "mini-arena", Random.value < 0.5f ? "column" : "column-damaged", p, Random.Range(0f, 360f), 1.6f);
            K(ruinas, "mini-arena", "stairs", new Vector3(0f, 0f, 18.2f), 180f, 1.5f);
            var muro = Retro("wall_brick_stone_center", Vector2.one, false, null, new Color(0.75f, 0.8f, 0.75f));
            Pared(ruinas, "MuroRuina", new Vector3(-12f, 0f, 27f), 10f, 4.4f, muro, 0f);
            Pared(ruinas, "MuroRuina", new Vector3(12f, 0f, 27f), 8f, 3f, muro, 0f);
            K(ruinas, "mini-arena", "trophy", new Vector3(3.2f, 0f, 21f), 200f, 1.2f);

            // campamento y tesoro
            var camp = Group("Campamento", root);
            K(camp, "mini-forest", "tent", new Vector3(-13f, 0f, 9f), 60f, 1.6f);
            K(camp, "mini-forest", "flag", new Vector3(-10f, 0f, 12.5f), 0f, 1.6f);
            K(camp, "mini-dungeon", "barrel", new Vector3(-16f, 0f, 12f), 0f, 1.05f);
            if (cofre != null) Nest(cofre, camp, new Vector3(4.5f, 0f, 17f), Vector3.one * 1.1f).transform.localRotation = Quaternion.Euler(0f, 200f, 0f);
            foreach (var p in new[] { new Vector3(3.5f, 0f, 15.6f), new Vector3(5.6f, 0f, 15.9f), new Vector3(4.6f, 0f, 15.1f) })
                K(camp, "mini-dungeon", "coin", p, Random.Range(0f, 360f), 0.6f);
            K(camp, "mini-dungeon", "key", new Vector3(2.8f, 0f, 17.5f), 40f, 0.7f);
            K(camp, "mini-forest", "stones", new Vector3(9f, 0f, 6f), 0f, 0.9f);
            P(PrimitiveType.Sphere, camp, "Hoguera", new Vector3(9f, 0.9f, 6f), new Vector3(1.1f, 1.4f, 1.1f), "Cam_Llama", default, false);
            AddLight("Hoguera", camp, new Vector3(9f, 2f, 6f), LightType.Point, new Color(1f, 0.55f, 0.25f), 3.6f, 14f).shadows = LightShadows.Soft;
            foreach (var p in new[] { new Vector3(-4f, 0f, 18f), new Vector3(4f, 0f, 24f), new Vector3(-10f, 0f, 3f), new Vector3(13f, 0f, 16f) })
                Antorcha(root, p);

            // mar alrededor, sin lluvia
            if (mar != null)
            {
                var m = Nest(mar, root, new Vector3(0f, 0f, -10f), Vector3.one);
                PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var lluvia = m.transform.Find("Lluvia");
                if (lluvia != null) Object.DestroyImmediate(lluvia.gameObject);
            }
            Suelo(root, "MarFondo", new Vector3(0f, -1.6f, 0f), new Vector2(400f, 400f), MarOscuro());

            var luna = AddLight("Luna", root, new Vector3(0f, 20f, 0f), LightType.Directional, new Color(0.55f, 0.7f, 1f), 0.6f, 10f);
            luna.transform.localRotation = Quaternion.Euler(40f, 210f, 0f);
            luna.shadows = LightShadows.Soft;

            // el Pirata Fantasma ronda las ruinas; Maw vigila el campamento
            PonerNPC(npcFantasma, root, new Vector3(-7f, 0f, 16.5f), new Vector3(0f, 0f, 15.5f), new Vector3(7f, 0f, 16.5f), new Vector3(9f, 0f, 22f), new Vector3(-9f, 0f, 22f));
            PonerNPC(npcMaw, root, new Vector3(-14f, 0f, 4f), new Vector3(-17f, 0f, 13f), new Vector3(-11f, 0f, 15f));

            Ambiente(root.gameObject, new Color(0.22f, 0.26f, 0.28f), true, new Color(0.05f, 0.09f, 0.08f), 0.018f, new Color(0.95f, 0.85f, 0.7f), 8f);
            return root.gameObject;
        }
    }
}
