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
    /// Ultimate Space Kit (Quaternius): material del atlas, animaciones en bucle, controladores,
    /// prefabs de personajes con toque pirata, retratos y los robots de la mesa de cartas.
    /// </summary>
    public static partial class LUMPrefabBuilder
    {
        const string EspDir = Models + "/Espacio";
        const string EspAnim = Anims + "/Espacio";
        const string ResAv = "Assets/Resources/Aventura";

        static readonly string[] ClipsEnBucle = { "Idle", "Walk", "Run", "Idle_Gun", "Walk_Gun", "Run_Gun", "Run_Gun_Shoot", "Flying_Idle", "Fast_Flying", "Jump_Idle", "Dance" };

        static Material atlasMat;

        static Material MatAtlas()
        {
            if (atlasMat != null) return atlasMat;
            string tp = EspDir + "/Atlas.png";
            var ti = AssetImporter.GetAtPath(tp) as TextureImporter;
            if (ti != null && (ti.filterMode != FilterMode.Point || ti.mipmapEnabled))
            {
                ti.filterMode = FilterMode.Point;   // paleta de colores: sin mezclar
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
            var m = Kit.Lit(Color.white, 0.35f, 0f);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            atlasMat = SaveMat("Espacio_Atlas", m);
            return atlasMat;
        }

        static string RutaEsp(string modelo)
        {
            foreach (var sub in new[] { "Astronautas", "Mechs", "Enemigos", "Entorno", "Objetos", "Vehiculos" })
            {
                var p = EspDir + "/" + sub + "/" + modelo + ".fbx";
                if (File.Exists(p)) return p;
            }
            return null;
        }

        /// <summary>Importación de los personajes: rig genérico y animaciones de bucle con loop.</summary>
        static void ConfigurarImportEspacio()
        {
            foreach (var sub in new[] { "Astronautas", "Mechs", "Enemigos" })
            {
                if (!AssetDatabase.IsValidFolder(EspDir + "/" + sub)) continue;
                foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { EspDir + "/" + sub }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(g);
                    var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (imp == null || imp.userData == "LUM_esp_v1") continue;
                    imp.animationType = ModelImporterAnimationType.Generic;
                    imp.importAnimation = true;
                    var clips = imp.defaultClipAnimations;
                    foreach (var c in clips)
                    {
                        string n = c.name.Contains("|") ? c.name.Substring(c.name.LastIndexOf('|') + 1) : c.name;
                        c.name = n;
                        c.loopTime = ClipsEnBucle.Contains(n);
                    }
                    imp.clipAnimations = clips;
                    imp.userData = "LUM_esp_v1";
                    imp.SaveAndReimport();
                }
            }
        }

        static AnimatorController Controlador(string modelo, string path)
        {
            EnsureFolder(EspAnim);
            string cp = EspAnim + "/" + modelo + ".controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(cp) != null) AssetDatabase.DeleteAsset(cp);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(cp);
            var sm = ctrl.layers[0].stateMachine;
            AnimatorState idle = null;
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")))
            {
                if (sm.states.Any(s => s.state.name == clip.name)) continue;
                var st = sm.AddState(clip.name);
                st.motion = clip;
                if (clip.name == "Idle" || (idle == null && clip.name == "Flying_Idle")) idle = st;
            }
            if (idle != null) sm.defaultState = idle;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        static Transform Hueso(Transform raiz, string nombre)
        {
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) if (t.name == nombre) return t;
            return null;
        }

        static void PonerAtlas(GameObject go)
        {
            var m = MatAtlas();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        /// <summary>Modelo del kit escalado a una altura, con los pies en 0 y centrado.</summary>
        static GameObject ModeloEspacio(string modelo, Transform padre, float altura, out Bounds b)
        {
            b = new Bounds();
            var path = RutaEsp(modelo);
            if (path == null) { Debug.LogWarning("[Aventura] Falta el modelo " + modelo); return null; }
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var m = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre);
            m.name = "Modelo";
            m.transform.localPosition = Vector3.zero;
            m.transform.localRotation = Quaternion.identity;
            PonerAtlas(m);
            // pose de reposo (Idle) para medir bien
            var idle = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == "Idle" || c.name == "Flying_Idle");
            if (idle != null) idle.SampleAnimation(m, 0f);
            var bb = Limites(m);
            float s = altura / Mathf.Max(0.01f, bb.size.y);
            m.transform.localScale = pf.transform.localScale * s;
            if (idle != null) idle.SampleAnimation(m, 0f);
            bb = Limites(m);
            m.transform.position += new Vector3(padre.position.x - bb.center.x, padre.position.y - bb.min.y, padre.position.z - bb.center.z);
            b = Limites(m);
            return m;
        }

        // ───────── Accesorios piratas (primitivas pegadas a la cabeza) ─────────

        static Material MatSimple(string n, Color c, float suave = 0.3f, float metal = 0f, Color? emision = null)
        {
            var m = Kit.Lit(c, suave, metal);
            if (emision.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emision.Value); }
            return SaveMat(n, m);
        }

        static Transform Accesorio(Transform cabeza, Transform raiz, string nombre, PrimitiveType t, Vector3 posMundo, Vector3 escala, Material m, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(t);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = nombre;
            go.transform.position = posMundo;
            go.transform.rotation = raiz.rotation * Quaternion.Euler(euler);
            go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.transform.SetParent(cabeza != null ? cabeza : raiz, true);
            return go.transform;
        }

        /// <summary>Tricornio negro con banda dorada y pluma del color del personaje.</summary>
        static void Sombrero(Transform raiz, Transform cabeza, Bounds b, Color pluma, float tam, float subir = 0f)
        {
            var negro = MatSimple("Pirata_SombreroNegro", new Color(0.08f, 0.06f, 0.07f), 0.25f);
            var oro = MatSimple("Pirata_Oro", new Color(1f, 0.78f, 0.3f), 0.75f, 0.9f);
            var pl = MatSimple("Pirata_Pluma_" + ColorUtility.ToHtmlStringRGB(pluma), pluma, 0.3f, 0f, pluma * 0.4f);
            var cab = cabeza != null ? cabeza.position : b.center;
            var top = new Vector3(cab.x, b.max.y - tam * 0.05f + subir, cab.z);
            Accesorio(cabeza, raiz, "Ala", PrimitiveType.Cylinder, top, new Vector3(tam * 1.25f, tam * 0.03f, tam * 1.05f), negro);
            Accesorio(cabeza, raiz, "Copa", PrimitiveType.Cylinder, top + Vector3.up * tam * 0.16f, new Vector3(tam * 0.72f, tam * 0.15f, tam * 0.66f), negro);
            Accesorio(cabeza, raiz, "Banda", PrimitiveType.Cylinder, top + Vector3.up * tam * 0.06f, new Vector3(tam * 0.74f, tam * 0.04f, tam * 0.68f), oro);
            // picos del tricornio
            for (int k = 0; k < 3; k++)
            {
                float a = k * 120f + 180f;
                var dir = raiz.rotation * Quaternion.Euler(0, a, 0) * Vector3.forward;
                Accesorio(cabeza, raiz, "Pico" + k, PrimitiveType.Cube, top + dir * tam * 0.52f + Vector3.up * tam * 0.07f,
                    new Vector3(tam * 0.5f, tam * 0.16f, tam * 0.06f), negro, new Vector3(-25f, a, 0f));
            }
            Accesorio(cabeza, raiz, "Pluma", PrimitiveType.Capsule, top + raiz.right * tam * 0.3f + Vector3.up * tam * 0.38f,
                new Vector3(tam * 0.09f, tam * 0.32f, tam * 0.09f), pl, new Vector3(0, 0, -35f));
            Accesorio(cabeza, raiz, "Calavera", PrimitiveType.Sphere, top + raiz.forward * tam * 0.34f + Vector3.up * tam * 0.15f,
                Vector3.one * tam * 0.12f, MatSimple("Pirata_Hueso", new Color(0.95f, 0.92f, 0.85f), 0.4f));
        }

        static void Parche(Transform raiz, Transform cabeza, Bounds b, float tam)
        {
            var negro = MatSimple("Pirata_Parche", new Color(0.03f, 0.03f, 0.03f), 0.2f);
            var cab = cabeza != null ? cabeza.position : b.center;
            Accesorio(cabeza, raiz, "Parche", PrimitiveType.Cylinder, cab + raiz.forward * tam * 1.05f + raiz.right * tam * 0.3f + Vector3.up * tam * 1.2f,
                new Vector3(tam * 0.5f, tam * 0.04f, tam * 0.5f), negro, new Vector3(90f, 0, 0));
        }

        static void Pañuelo(Transform raiz, Transform cuello, Bounds b, Color c, float tam)
        {
            var m = MatSimple("Pirata_Panuelo_" + ColorUtility.ToHtmlStringRGB(c), c, 0.25f);
            var pos = cuello != null ? cuello.position : new Vector3(b.center.x, b.min.y + b.size.y * 0.62f, b.center.z);
            Accesorio(cuello, raiz, "Panuelo", PrimitiveType.Cylinder, pos, new Vector3(tam, tam * 0.08f, tam * 0.9f), m);
            Accesorio(cuello, raiz, "Nudo", PrimitiveType.Sphere, pos + raiz.forward * tam * 0.45f + Vector3.down * tam * 0.1f, Vector3.one * tam * 0.22f, m);
        }

        /// <summary>Crea el prefab de un personaje del espacio (Resources/Aventura/Personajes/id).</summary>
        static GameObject PersonajeEspacioPrefab(FichaEspacio f)
        {
            var path = RutaEsp(f.Modelo);
            if (path == null) return null;
            var root = new GameObject(f.Id);
            var pe = root.AddComponent<PersonajeEspacio>();
            pe.Id = f.Id;
            Bounds b;
            var m = ModeloEspacio(f.Modelo, root.transform, f.Altura, out b);
            if (m == null) { Object.DestroyImmediate(root); return null; }
            var anim = m.GetComponent<Animator>();
            if (anim == null) anim = m.AddComponent<Animator>();
            anim.runtimeAnimatorController = Controlador(f.Modelo, path);
            anim.applyRootMotion = false;
            pe.Anim = anim;

            var cabeza = Hueso(m.transform, "Head");
            var cuello = Hueso(m.transform, "Neck");
            float h = b.size.y;
            switch (f.Papel)
            {
                case Papel.Protagonista:
                    Sombrero(root.transform, cabeza, b, f.Color, h * 0.34f, -h * 0.06f);
                    Pañuelo(root.transform, cuello, b, f.Color, h * 0.32f);
                    break;
                case Papel.Portero:
                    Pañuelo(root.transform, cuello, b, f.Color, h * 0.3f);
                    Sombrero(root.transform, cabeza, b, f.Color, h * 0.27f, -h * 0.04f);
                    break;
                case Papel.Guardia:
                    Pañuelo(root.transform, cuello, b, new Color(0.75f, 0.12f, 0.1f), h * 0.3f);
                    Sombrero(root.transform, cabeza, b, new Color(0.8f, 0.1f, 0.1f), h * 0.26f, -h * 0.04f);
                    break;
                case Papel.Informante:
                    if (f.Id == "grog") { Parche(root.transform, cabeza, b, h * 0.2f); Pañuelo(root.transform, cuello, b, new Color(0.5f, 0.3f, 0.1f), h * 0.3f); }
                    else Sombrero(root.transform, cabeza, b, f.Color, h * 0.28f, -h * 0.04f);
                    break;
                case Papel.Rival:
                    Pañuelo(root.transform, cuello, b, f.Color, h * 0.28f);
                    break;
            }
            EnsureFolder(ResAv + "/Personajes");
            return Save(root, ResAv + "/Personajes/" + f.Id + ".prefab");
        }

        /// <summary>Retrato para los diálogos (Resources/Aventura/Retratos/id).</summary>
        static void RetratoEspacio(GameObject prefab, string id, Color fondo)
        {
            EnsureFolder(ResAv + "/Retratos");
            string path = ResAv + "/Retratos/" + id + ".png";
            GameObject go = null, camGO = null, luzGO = null, luz2 = null;
            RenderTexture rt = null;
            try
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.position = new Vector3(900f, 900f, 900f);
                var anim = go.GetComponentInChildren<Animator>();
                if (anim != null && anim.runtimeAnimatorController != null)
                {
                    var clip = anim.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name == "Idle" || c.name == "Flying_Idle");
                    if (clip != null) clip.SampleAnimation(anim.gameObject, clip.length * 0.3f);
                }
                var b = Limites(go);
                var cab = new Vector3(b.center.x, b.min.y + b.size.y * 0.74f, b.center.z);
                camGO = new GameObject("CamRetrato");
                var cam = camGO.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.Lerp(new Color(0.06f, 0.04f, 0.1f), fondo, 0.25f);
                cam.fieldOfView = 30f;
                cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
                cam.transform.position = cab + new Vector3(b.size.y * 0.15f, b.size.y * 0.04f, b.size.y * 0.95f);
                cam.transform.LookAt(cab);
                luzGO = new GameObject("Luz"); var l = luzGO.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.5f; l.color = new Color(1f, 0.92f, 0.82f);
                luzGO.transform.rotation = Quaternion.LookRotation(cab - cam.transform.position + Vector3.down * 2f + Vector3.left);
                luz2 = new GameObject("Contra"); var l2 = luz2.AddComponent<Light>(); l2.type = LightType.Directional; l2.intensity = 0.8f; l2.color = fondo;
                luz2.transform.rotation = Quaternion.LookRotation(Vector3.forward * -1f + Vector3.down * 0.3f + Vector3.right);
                rt = new RenderTexture(512, 640, 24);
                cam.targetTexture = rt;
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(512, 640, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, 512, 640), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                SavePng(tex, path, true);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.spriteBorder = Vector4.zero;
                ti.SaveAndReimport();
            }
            catch (System.Exception e) { Debug.LogWarning("[Aventura] Retrato de " + id + ": " + e.Message); }
            finally
            {
                if (go != null) Object.DestroyImmediate(go);
                if (camGO != null) Object.DestroyImmediate(camGO);
                if (luzGO != null) Object.DestroyImmediate(luzGO);
                if (luz2 != null) Object.DestroyImmediate(luz2);
                if (rt != null) rt.Release();
            }
        }

        /// <summary>Robot de la mesa de cartas con PirateView (corazones, credibilidad, color).</summary>
        static void RivalMesa(FichaEspacio f, GameObject personaje)
        {
            var corazon = AssetDatabase.LoadAssetAtPath<GameObject>(PPersonajes + "/Corazon.prefab");
            var moneda = AssetDatabase.LoadAssetAtPath<GameObject>(PPersonajes + "/Moneda.prefab");
            var root = new GameObject("Mesa_" + f.Id);
            var pv = root.AddComponent<PirateView>();
            var body = Group("Cuerpo", root.transform);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(personaje, body);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localScale = Vector3.one * (f.Altura > 2.5f ? 1.15f : 1.45f);   // en la mesa, a la altura de los capitanes clásicos
            // el PersonajeEspacio va en la raíz para que AnimadorPersonaje lo encuentre
            var peHijo = inst.GetComponent<PersonajeEspacio>();
            var pe = root.AddComponent<PersonajeEspacio>();
            pe.Id = f.Id; pe.Anim = inst.GetComponentInChildren<Animator>();
            if (peHijo != null) Object.DestroyImmediate(peHijo);
            var b = Limites(inst);
            float h = b.size.y;
            var head = Group("Cabeza", body); head.localPosition = new Vector3(0, h * 0.85f, 0.1f);
            var muzzle = Group("Disparo", body); muzzle.localPosition = new Vector3(0.35f, h * 0.55f, 0.6f);
            var hearts = Group("Vidas", root.transform); hearts.localPosition = new Vector3(0, h + 0.5f, 0);
            var hl = new List<GameObject>();
            for (int k = 0; k < Rules.StartLives && corazon != null; k++) { var g = Nest(corazon, hearts, new Vector3((k - 2) * 0.3f, 0, 0), Vector3.one * 0.22f); g.name = "Corazon_" + (k + 1); hl.Add(g); }
            var coins = Group("Credibilidad", root.transform); coins.localPosition = new Vector3(0, h + 0.2f, 0);
            var cl = new List<GameObject>();
            for (int k = 0; k < Rules.StartCredibility && moneda != null; k++) { var c = Nest(moneda, coins, new Vector3((k - 1) * 0.28f, 0, 0), Vector3.one * 0.19f); c.name = "Moneda_" + (k + 1); cl.Add(c); }
            var aro = Kit.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.03f, 0), new Vector3(1.6f, 0.01f, 1.6f), MatSimple("Mesa_Aro_" + f.Id, f.Color, 0.5f, 0f, f.Color * 1.5f), default, false, false);
            aro.name = "AroJugador";
            pv.Nombre = f.Def.Nombre; pv.ColorJugador = f.Color; pv.Agresividad = 0.7f; pv.TintarCuerpo = false;
            pv.Body = body; pv.Head = head; pv.Muzzle = muzzle; pv.HeartsRoot = hearts; pv.CoinsRoot = coins;
            pv.Hearts = hl.ToArray(); pv.Coins = cl.ToArray();
            pv.CoatRenderers = inst.GetComponentsInChildren<Renderer>();
            pv.SkinRenderers = new Renderer[0];
            pv.GlowRenderers = new[] { aro.GetComponent<Renderer>() };
            root.AddComponent<AnimadorPersonaje>().Modelo = inst.transform;
            EnsureFolder(ResAv + "/Mesa");
            Save(root, ResAv + "/Mesa/" + f.Id + ".prefab");
        }

        static void RecursosPrefab()
        {
            var go = new GameObject("Recursos");
            var r = go.AddComponent<RecursosAventura>();
            r.Fuente = AssetDatabase.LoadAssetAtPath<Font>(FuenteRuta);
            r.Marco = MarcoKenney();
            r.Sonidos = AssetDatabase.FindAssets("t:AudioClip", new[] { Sounds })
                .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).Where(c => c != null).ToArray();
            var cartas = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/02_Sprites/CartasHD" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.ToLower().Contains("as") || p.ToLower().Contains("a_"));
            if (cartas == null) cartas = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/02_Sprites" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.Contains("Carta"));
            if (cartas != null) r.IconoCartas = AssetDatabase.LoadAssetAtPath<Sprite>(cartas);
            r.MusicaPuerto = r.Sonidos.FirstOrDefault(c => c.name == "ambiente_bandera");
            r.MusicaBarco = r.Sonidos.FirstOrDefault(c => c.name == "ambiente_lluvia");
            r.MusicaPrecipicio = null;
            EnsureFolder(ResAv);
            Save(go, ResAv + "/Recursos.prefab");
        }

        /// <summary>Todo lo del Space Kit: importación, prefabs, retratos y robots de la mesa.</summary>
        static void BuildEspacio()
        {
            if (!AssetDatabase.IsValidFolder(EspDir)) { Debug.LogWarning("[Aventura] No está " + EspDir); return; }
            EditorUtility.DisplayProgressBar("Aventura", "Importando el Space Kit…", 0.1f);
            ConfigurarImportEspacio();
            MatAtlas();
            RecursosPrefab();
            int i = 0;
            var todos = Reparto.Todos.ToList();
            foreach (var f in todos)
            {
                EditorUtility.DisplayProgressBar("Aventura", "Personaje: " + f.Nombre, 0.15f + 0.6f * i++ / todos.Count);
                var pf = PersonajeEspacioPrefab(f);
                if (pf == null) continue;
                if (f.Papel != Papel.Enemigo) RetratoEspacio(pf, f.Id, f.Color);
                if (f.Papel == Papel.Rival || f.Id == "vortice") RivalMesa(f, pf);
            }
        }
    }
}
