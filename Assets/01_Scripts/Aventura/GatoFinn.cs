using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Convierte a Finn en un gato anaranjado atigrado: esconde la cabeza de rana del modelo (encogiendo su hueso),
    /// pone encima una cabeza de gato esculpida (pelo atigrado, hocico blanco, ojos verdes, bigotes, orejas que se mueven),
    /// una cola anillada que se menea, y pinta los detalles verdes del traje de naranja.
    /// Mantiene el esqueleto y todas las animaciones del personaje original.
    /// </summary>
    public class GatoFinn : MonoBehaviour
    {
        Transform boca;
        Transform hueso, raizGato, orejaI, orejaD, colaBase, parpados;
        readonly List<Transform> cola = new List<Transform>();
        Quaternion giroRel; Vector3 desplRel; float ancho = 0.4f;
        bool depurado;
        float proxParpadeo = 2f, parpadeo, proxOreja = 3f, oreja;
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        static readonly Color Naranja = new Color(0.88f, 0.47f, 0.16f);
        static readonly Color NaranjaOscuro = new Color(0.6f, 0.25f, 0.07f);

        void Start()
        {
            var anim = GetComponentInChildren<Animator>();
            hueso = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            if (hueso == null) hueso = Buscar(transform, "Head");
            if (hueso == null) { Debug.LogWarning("[Gato] No encontré el hueso de la cabeza de Finn."); enabled = false; return; }

            // 1) medir la cabeza de rana: del hueso de la cabeza a su punta (Head_end), o por la altura del personaje
            var smrs = GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds todo = new Bounds(transform.position, Vector3.zero);
            foreach (var r in GetComponentsInChildren<Renderer>()) todo.Encapsulate(r.bounds);
            float alto = Mathf.Max(0.5f, todo.size.y);
            var punta = Buscar(hueso, "Head_end");
            float largo = punta != null ? Vector3.Distance(hueso.position, punta.position) : 0f;
            Vector3 centro;
            if (largo > alto * 0.08f) { centro = Vector3.Lerp(hueso.position, punta.position, 0.62f); ancho = largo * 1.15f; }
            else { centro = hueso.position + transform.up * alto * 0.17f; ancho = alto * 0.42f; }
            ancho = Mathf.Clamp(ancho, alto * 0.25f, alto * 0.6f);
            bool hay = punta != null;

            // 2) la cabeza de gato sigue al hueso (sin heredar su escala, que vamos a encoger)
            raizGato = new GameObject("CabezaGato").transform;
            raizGato.SetParent(transform, true);
            giroRel = Quaternion.Inverse(hueso.rotation) * transform.rotation;
            desplRel = Quaternion.Inverse(hueso.rotation) * (centro - hueso.position);
            Construir();
            Debug.Log("[Gato] hueso=" + hueso.name + " punta=" + hay + " largo=" + largo + " alto=" + alto + " cabezaY=" + (hueso.position.y - transform.position.y) + " centro=" + centro + " (raíz " + transform.position + ") ancho=" + ancho + " escalaRaiz=" + transform.lossyScale + " malla=" + (Malla("gato_cabeza") != null));

            // 3) los accesorios que colgaban de la cabeza (sombrero, pluma…) pasan a la cabeza de gato
            var huesos = new HashSet<Transform>();
            foreach (var smr in smrs) foreach (var h in smr.bones) if (h != null) huesos.Add(h);
            var hijos = new List<Transform>();
            foreach (Transform h in hueso) if (!huesos.Contains(h)) hijos.Add(h);
            Seguir();
            foreach (var h in hijos) { h.SetParent(raizGato, true); h.position += raizGato.up * ancho * 0.42f; }   // el sombrero, encima de la cabeza de gato (más grande)
            foreach (var h in hijos) if (h.name == "Panuelo" || h.name == "Nudo") h.gameObject.SetActive(false);
   // el pañuelo de rana no encaja en la cabeza de gato

            // 4) el traje: lo verde pasa a naranja (cuello, detalles) y la piel de rana a pelo naranja
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r.transform.IsChildOf(raizGato)) continue;
                foreach (var mat in r.materials)
                {
                    var c = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;
                    bool verde = c.g > c.r * 1.25f && c.g > c.b * 1.2f;
                    if (mat.name.ToLower().Contains("skin"))
                    {
                        // la piel de rana (cabeza y nuca) se vuelve invisible: ahí va la cabeza de gato
                        mat.SetFloat("_Surface", 1f);
                        mat.SetOverrideTag("RenderType", "Transparent");
                        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                        mat.SetInt("_ZWrite", 0);
                        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        mat.renderQueue = 3000;
                        mat.SetColor("_BaseColor", new Color(0, 0, 0, 0));
                        continue;
                    }
                    if (verde)
                    {
                        var nuevo = mat.name.ToLower().Contains("skin") ? Naranja : Color.Lerp(Naranja, new Color(1f, 0.72f, 0.4f), c.grayscale);
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", nuevo);
                        mat.color = nuevo;
                    }
                }
            }

            // 5) la cola atigrada
            var cadera = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (cadera == null) cadera = Buscar(transform, "Hips") ?? Buscar(transform, "Abdomen");
            if (cadera != null) ConstruirCola(cadera);

            StartCoroutine(RetratoLuego());
        }

        static Transform Buscar(Transform t, string nombre)
        {
            if (t.name == nombre) return t;
            foreach (Transform h in t) { var r = Buscar(h, nombre); if (r != null) return r; }
            return null;
        }

        // ───────── construcción ─────────

        static Material Mat(Color c, float suave = 0.3f, float brillo = 0f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.color = c; m.SetFloat("_Smoothness", suave);
            if (brillo > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * brillo); }
            return m;
        }

        static Material Textura(string nombre, string normal, float suave, Vector2 escala)
        {
            var m = Mat(Color.white, suave);
            var t = Resources.Load<Texture2D>("Aventura/Gato/" + nombre);
            if (t != null) { m.SetTexture("_BaseMap", t); m.mainTexture = t; m.SetTextureScale("_BaseMap", escala); }
            else m.SetColor("_BaseColor", Naranja);
            var n = normal != null ? Resources.Load<Texture2D>("Aventura/Gato/" + normal) : null;
            if (n != null) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", 0.7f); }
            return m;
        }

        static Mesh Malla(string n)
        {
            if (cache.TryGetValue(n, out var m) && m != null) return m;
            var go = Resources.Load<GameObject>("Aventura/Gato/" + n);
            var mf = go != null ? go.GetComponentInChildren<MeshFilter>() : null;
            m = mf != null ? mf.sharedMesh : null;
            cache[n] = m;
            return m;
        }

        static Transform Pieza(string n, Transform padre, Material mat, PrimitiveType reserva, Vector3 esc)
        {
            var mesh = Malla(n);
            GameObject go;
            if (mesh != null) { go = new GameObject(n); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>(); }
            else { go = GameObject.CreatePrimitive(reserva); Destroy(go.GetComponent<Collider>()); go.transform.localScale = esc; }
            go.transform.SetParent(padre, false);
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

        void Construir()
        {
            var pelo = Textura("pelo_gato", "pelo_gato_normal", 0.18f, Vector2.one);
            var pelOreja = Textura("oreja_gato", null, 0.15f, Vector2.one);
            var rosa = Mat(new Color(0.95f, 0.62f, 0.62f), 0.35f);
            var nariz = Mat(new Color(0.88f, 0.48f, 0.5f), 0.55f);
            var ojoM = Mat(new Color(0.58f, 0.68f, 0.18f), 0.95f, 0.15f);
            var negro = Mat(new Color(0.03f, 0.03f, 0.02f), 0.9f);
            var bigoteM = Mat(new Color(0.97f, 0.96f, 0.92f), 0.5f);

            // todo se construye en «unidades de cabeza» (ancho 1) y luego se escala al tamaño de la cabeza de rana
            var cab = new GameObject("Gato").transform;
            cab.SetParent(raizGato, false);
            cab.localScale = Vector3.one * ancho / transform.lossyScale.x * 1.42f;
            Pieza("gato_cabeza", cab, pelo, PrimitiveType.Sphere, new Vector3(0.95f, 0.85f, 0.9f));
            // ojos verdes con pupila de rendija y brillo
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? 1f : -1f;
                var ojo = new GameObject("Ojo").transform;
                ojo.SetParent(cab, false); ojo.localPosition = new Vector3(0.16f * sx, 0.04f, 0.355f);
                ojo.localRotation = Quaternion.Euler(0, 12f * sx, 0);
                Prim(PrimitiveType.Sphere, ojo, Vector3.zero, new Vector3(0.18f, 0.16f, 0.12f), ojoM);
                Prim(PrimitiveType.Sphere, ojo, new Vector3(0, 0, 0.05f), new Vector3(0.035f, 0.13f, 0.03f), negro);
                Prim(PrimitiveType.Sphere, ojo, new Vector3(0.03f * sx, 0.04f, 0.058f), new Vector3(0.035f, 0.035f, 0.01f), Mat(Color.white, 0.9f, 1.2f));
            }
            // párpados (parpadean) con el mismo pelo
            parpados = new GameObject("Parpados").transform; parpados.SetParent(cab, false);
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? 1f : -1f;
                Prim(PrimitiveType.Sphere, parpados, new Vector3(0.16f * sx, 0.1f, 0.36f), new Vector3(0.2f, 0.06f, 0.14f), pelo, new Vector3(0, 12f * sx, 0));
            }
            // naricita rosa, boca y bigotes
            Prim(PrimitiveType.Sphere, cab, new Vector3(0, -0.06f, 0.44f), new Vector3(0.09f, 0.055f, 0.05f), nariz);
            // boquita de gato: la rayita bajo la nariz y la «ω», con una boca que se abre al hablar
            var labio = Mat(new Color(0.3f, 0.14f, 0.1f), 0.4f);
            Prim(PrimitiveType.Capsule, cab, new Vector3(0, -0.112f, 0.455f), new Vector3(0.022f, 0.035f, 0.022f), labio);
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? 1f : -1f;
                Prim(PrimitiveType.Capsule, cab, new Vector3(0.026f * sx, -0.155f, 0.452f), new Vector3(0.02f, 0.034f, 0.02f), labio, new Vector3(0, 0, 60f * sx));
                Prim(PrimitiveType.Capsule, cab, new Vector3(0.07f * sx, -0.16f, 0.44f), new Vector3(0.02f, 0.032f, 0.02f), labio, new Vector3(0, 0, -60f * sx));
            }
            boca = new GameObject("Boca").transform;
            boca.SetParent(cab, false); boca.localPosition = new Vector3(0, -0.178f, 0.428f);
            Prim(PrimitiveType.Sphere, boca, Vector3.zero, new Vector3(0.11f, 0.06f, 0.05f), Mat(new Color(0.35f, 0.06f, 0.1f), 0.3f));
            Prim(PrimitiveType.Sphere, boca, new Vector3(0, -0.012f, 0.008f), new Vector3(0.06f, 0.025f, 0.035f), Mat(new Color(0.95f, 0.5f, 0.55f), 0.5f));   // lengüita
            Prim(PrimitiveType.Cube, boca, new Vector3(0.025f, 0.02f, 0.016f), new Vector3(0.008f, 0.014f, 0.006f), Mat(Color.white, 0.8f));               // colmillitos
            Prim(PrimitiveType.Cube, boca, new Vector3(-0.025f, 0.02f, 0.016f), new Vector3(0.008f, 0.014f, 0.006f), Mat(Color.white, 0.8f));
            boca.localScale = new Vector3(1f, 0.05f, 1f);
            for (int s = 0; s < 2; s++)
                for (int k = 0; k < 3; k++)
                {
                    float sx = s == 0 ? 1f : -1f;
                    var bg = Prim(PrimitiveType.Cylinder, cab, new Vector3(0.26f * sx, -0.11f - k * 0.025f, 0.36f), new Vector3(0.008f, 0.17f, 0.008f), bigoteM,
                                  new Vector3(0, 0, 90f * sx - (k - 1) * 9f * sx));
                    bg.localRotation = Quaternion.Euler(0, -20f * sx, 0) * bg.localRotation;
                }
            // orejas: pelo por fuera, rosa por dentro; se mueven de vez en cuando
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? 1f : -1f;
                var o = new GameObject("Oreja").transform;
                o.SetParent(cab, false);
                o.localPosition = new Vector3(0.31f * sx, 0.24f, -0.02f);
                o.localRotation = Quaternion.Euler(-8f, 0, -34f * sx);
                o.localScale = new Vector3(0.72f, 0.95f, 1f);   // orejas más finas, asomando bajo el ala del sombrero
                Pieza("gato_oreja", o, pelOreja, PrimitiveType.Cube, new Vector3(0.25f, 0.3f, 0.06f));
                Pieza("gato_oreja_dentro", o, rosa, PrimitiveType.Cube, new Vector3(0.16f, 0.22f, 0.02f));
                if (s == 0) orejaI = o; else orejaD = o;
            }
            foreach (var r in cab.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        void ConstruirCola(Transform cadera)
        {
            var naranja = Mat(Naranja, 0.15f);
            var oscuro = Mat(NaranjaOscuro, 0.15f);
            float esc = ancho / transform.lossyScale.x;
            colaBase = new GameObject("Cola").transform;
            colaBase.SetParent(cadera, false);
            colaBase.localScale = Vector3.one * (transform.lossyScale.x / Mathf.Max(0.0001f, cadera.lossyScale.x));   // los huesos del FBX vienen escalados
            colaBase.position = cadera.position - transform.forward * 0.18f * esc * 2.2f - transform.up * 0.05f * esc;
            colaBase.rotation = Quaternion.LookRotation(-transform.forward + transform.up * 0.6f, transform.up);
            var padre = colaBase;
            int n = 9;
            for (int i = 0; i < n; i++)
            {
                var seg = new GameObject("Seg" + i).transform;
                seg.SetParent(padre, false);
                seg.localPosition = i == 0 ? Vector3.zero : Vector3.forward * 0.11f * esc;
                float grosor = Mathf.Lerp(0.11f, 0.07f, i / (float)(n - 1)) * esc;
                Prim(PrimitiveType.Capsule, seg, Vector3.forward * 0.055f * esc, new Vector3(grosor, 0.075f * esc, grosor), (i % 2 == 0 && i < n - 1) ? naranja : oscuro, new Vector3(90, 0, 0));
                cola.Add(seg);
                padre = seg;
            }
        }

        // ───────── cada fotograma ─────────

        void Seguir()
        {
            raizGato.SetPositionAndRotation(hueso.position + hueso.rotation * desplRel, hueso.rotation * giroRel);
        }

        void LateUpdate()
        {
            if (hueso == null || raizGato == null) return;
            hueso.localScale = Vector3.one * 0.001f;   // la cabeza de rana desaparece (el gato va encima)
            Seguir();
            float t = Time.time, dt = Time.deltaTime;

            // parpadeo
            proxParpadeo -= dt;
            if (proxParpadeo <= 0f) { parpadeo = 0.14f; proxParpadeo = Random.Range(2f, 5f); }
            parpadeo = Mathf.Max(0f, parpadeo - dt);
            if (parpados != null)
            {
                float k = parpadeo > 0f ? 1f : 0f;
                parpados.localPosition = new Vector3(0, -0.06f * k, 0);
                parpados.localScale = new Vector3(1f, 1f + 1.6f * k, 1f);
            }
            // la boca se abre cuando Finn habla en un diálogo; si no, apenas asoma
            if (boca != null)
            {
                var pe = GetComponent<PersonajeEspacio>();
                bool habla = DialogoUI.Activo && Time.unscaledTime < DialogoUI.HablaHasta &&
                             pe != null && ((DialogoUI.Hablando == "PROTA" && Reparto.Prota != null && Reparto.Prota.Id == pe.Id) || DialogoUI.Hablando == pe.Id.ToUpper());
                float abre = habla ? 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 13f)) * (0.6f + 0.4f * Mathf.Sin(t * 3.3f)) : 0.05f;
                var e = boca.localScale;
                boca.localScale = new Vector3(1f, Mathf.Lerp(e.y, abre, dt * 18f), 1f);
                boca.gameObject.SetActive(boca.localScale.y > 0.12f);
            }
            // las orejas se giran solas de vez en cuando (como un gato atento)
            proxOreja -= dt;
            if (proxOreja <= 0f) { oreja = 1f; proxOreja = Random.Range(2.5f, 6f); }
            oreja = Mathf.MoveTowards(oreja, 0f, dt * 2.2f);
            float tic = Mathf.Sin(oreja * Mathf.PI) * 18f;
            if (orejaI != null) orejaI.localRotation = Quaternion.Euler(-8f - tic * 0.3f, -tic, -34f);
            if (orejaD != null) orejaD.localRotation = Quaternion.Euler(-8f, Mathf.Sin(t * 0.7f) * 4f, 34f);

            // la cola se menea despacio, como una S
            for (int i = 0; i < cola.Count; i++)
            {
                float a = Mathf.Sin(t * 1.8f - i * 0.55f) * (6f + i * 2.2f);
                float sube = i == 0 ? 0f : Mathf.Lerp(-10f, -16f, i / (float)cola.Count) + Mathf.Sin(t * 1.1f - i * 0.4f) * 4f;
                cola[i].localRotation = Quaternion.Euler(sube, a, 0);
            }
        }

        // ───────── retrato para los diálogos ─────────

        IEnumerator RetratoLuego()
        {
            yield return null; yield return null;
            var pe = GetComponent<PersonajeEspacio>();
            string id = pe != null && !string.IsNullOrEmpty(pe.Id) ? pe.Id : "finn";
            var sp = HacerRetrato();
            Reparto.RetratoExtra[id] = sp;
#if UNITY_EDITOR
            try
            {
                System.IO.File.WriteAllBytes(Application.dataPath + "/../Logs/retrato_gato.png", sp.texture.EncodeToPNG());
            }
            catch { }
#endif
        }

        Sprite HacerRetrato(float angulo = 0f)
        {
            const int capa = 30, an = 512, al = 640;
            var rends = GetComponentsInChildren<Renderer>();
            var capas = new int[rends.Length]; var activos = new bool[rends.Length];
            for (int i = 0; i < rends.Length; i++) { capas[i] = rends[i].gameObject.layer; activos[i] = rends[i].enabled; rends[i].gameObject.layer = capa; if (rends[i].transform.IsChildOf(raizGato)) rends[i].enabled = true; }
            var camGo = new GameObject("CamRetratoGato");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false; cam.cullingMask = 1 << capa;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.2f, 0.32f, 0.18f, 1f);
            cam.fieldOfView = 24f; cam.nearClipPlane = 0.02f; cam.farClipPlane = 30f;
            var cara = raizGato.position;
            float d = ancho * 7.5f;
            var dirFoto = Quaternion.AngleAxis(angulo, transform.up) * (transform.forward + transform.right * 0.18f);
            camGo.transform.position = cara + dirFoto * d - transform.up * ancho * 0.1f;
            camGo.transform.LookAt(cara - transform.up * ancho * 0.05f);
            var luz = new GameObject("LuzRetratoGato").AddComponent<Light>();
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
