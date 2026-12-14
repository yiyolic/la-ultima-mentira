using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Versión nueva de los tripulantes grandullones (guardia, porteros, Grog…): mismo esqueleto y mismas animaciones,
    /// pero con un cuerpo hecho a mano pieza a pieza pegado a cada hueso: cabeza de pera con ojos caídos y boca de
    /// trompetilla, aletas, cuello largo, piel verde moteada, camisa a rayas del color del personaje, chaleco de cuero,
    /// pantalón con cinturón y botas. Esconde el modelo viejo y le saca un retrato nuevo para los diálogos.
    /// </summary>
    public class AlienGrandullon : MonoBehaviour
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        Transform parpados;
        float proxParpadeo = 1.5f, parpadeo;
        float alto = 2.5f;

        static Mesh Malla(string n)
        {
            if (cache.TryGetValue(n, out var m) && m != null) return m;
            var go = Resources.Load<GameObject>("Aventura/Alien/" + n);
            var mf = go != null ? go.GetComponentInChildren<MeshFilter>() : null;
            m = mf != null ? mf.sharedMesh : null;
            cache[n] = m;
            return m;
        }

        static Material Mat(Color c, float suave = 0.3f, float brillo = 0f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.color = c; m.SetFloat("_Smoothness", suave);
            if (brillo > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * brillo); }
            return m;
        }

        static Material Tex(string tex, string normal, Color tinte, float suave, Vector2 escala)
        {
            var m = Mat(tinte, suave);
            var t = Resources.Load<Texture2D>("Aventura/Alien/" + tex);
            if (t != null) { m.SetTexture("_BaseMap", t); m.mainTexture = t; m.SetTextureScale("_BaseMap", escala); }
            var n = normal != null ? Resources.Load<Texture2D>("Aventura/Alien/" + normal) : null;
            if (n != null) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", 0.8f); }
            return m;
        }

        static Transform Buscar(Transform t, string nombre)
        {
            if (t.name == nombre) return t;
            foreach (Transform h in t) { var r = Buscar(h, nombre); if (r != null) return r; }
            return null;
        }

        /// <summary>Pega una pieza a un hueso, alineando su eje +Y con la dirección del hueso y su +Z con «ref».</summary>
        Transform Pegar(string malla, Transform hueso, Vector3 dirMundo, Vector3 refMundo, Vector3 escalaMundo, Material mat, Vector3 desplLocal = default)
        {
            if (hueso == null) return null;
            var mesh = Malla(malla);
            var go = new GameObject(malla);
            if (mesh != null) { go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = mat; }
            var t = go.transform;
            t.SetParent(hueso, false);
            var dir = dirMundo.normalized;
            var perp = refMundo - Vector3.Dot(refMundo, dir) * dir;
            if (perp.sqrMagnitude < 1e-6f) perp = Vector3.Cross(dir, transform.right);
            var rot = Quaternion.LookRotation(perp.normalized, dir);
            t.rotation = rot;
            t.position = hueso.position + rot * Vector3.Scale(desplLocal, escalaMundo);
            var ls = hueso.lossyScale;
            t.localScale = new Vector3(escalaMundo.x / ls.x, escalaMundo.y / ls.y, escalaMundo.z / ls.z);
            return t;
        }

        void Start()
        {
            var smrs = GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds b = new Bounds(transform.position, Vector3.zero);
            foreach (var r in smrs) b.Encapsulate(r.bounds);
            alto = Mathf.Max(1f, b.size.y);
            foreach (var r in smrs) r.enabled = false;   // el modelo viejo se esconde

            var pe = GetComponent<PersonajeEspacio>();
            var ficha = pe != null ? Reparto.Buscar(pe.Id) : null;
            var color = ficha != null ? ficha.Color : new Color(0.9f, 0.3f, 0.25f);

            var piel = Tex("piel_alien", "piel_alien_normal", Color.white, 0.5f, new Vector2(1.5f, 1f));
            piel.SetFloat("_BumpScale", 0.4f);
            var camisa = Tex("camisa_rayas", null, Color.Lerp(color, Color.white, 0.25f), 0.2f, Vector2.one);
            var cuero = Mat(new Color(0.36f, 0.2f, 0.1f), 0.35f);
            var pantalon = Mat(new Color(0.16f, 0.18f, 0.28f), 0.2f);
            var bota = Mat(new Color(0.08f, 0.06f, 0.05f), 0.45f);
            var oro = Mat(new Color(1f, 0.76f, 0.25f), 0.85f, 0.2f);

            Transform H(string n) => Buscar(transform, n);
            Vector3 D(string a, string c) { var x = H(a); var y = H(c); return x != null && y != null ? y.position - x.position : transform.up; }
            float L(string a, string c) { var x = H(a); var y = H(c); return x != null && y != null ? Vector3.Distance(x.position, y.position) : 0.3f; }
            var fw = transform.forward; var up = transform.up;

            // el sombrero y demás adornos que cuelgan de la cabeza: la cabeza nueva va justo debajo (cuello largo, como el original)
            float baseSombrero = float.NaN;
            var huesoCab = H("Head");
            if (huesoCab != null)
                foreach (var r in huesoCab.GetComponentsInChildren<Renderer>())
                    if (!(r is SkinnedMeshRenderer)) baseSombrero = float.IsNaN(baseSombrero) ? r.bounds.min.y : Mathf.Min(baseSombrero, r.bounds.min.y);

            // tronco
            float anchoTorso = alto * 0.36f;
            var torso = Pegar("alien_torso", H("Torso"), D("Torso", "Neck"), fw, new Vector3(anchoTorso / 1.24f, L("Torso", "Neck"), anchoTorso / 1.24f * 0.9f), camisa);
            Pegar("alien_chaleco", H("Torso"), D("Torso", "Neck"), fw, new Vector3(anchoTorso / 1.24f, L("Torso", "Neck"), anchoTorso / 1.24f * 0.9f), cuero);
            var cad = Pegar("alien_cadera", H("Hips"), up, fw, Vector3.one * anchoTorso, pantalon);
            if (cad != null)
            {
                // cinturón ancho con hebilla de oro
                var cin = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(cin.GetComponent<Collider>());
                cin.transform.SetParent(cad, false); cin.transform.localPosition = new Vector3(0, 0.12f, 0.03f); cin.transform.localScale = new Vector3(1.02f, 0.06f, 0.82f);
                cin.GetComponent<Renderer>().sharedMaterial = cuero;
                var heb = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(heb.GetComponent<Collider>());
                heb.transform.SetParent(cad, false); heb.transform.localPosition = new Vector3(0, 0.12f, 0.44f); heb.transform.localScale = new Vector3(0.2f, 0.13f, 0.03f);
                heb.GetComponent<Renderer>().sharedMaterial = oro;
            }
            // cuello largo y cabeza (bajo el sombrero)
            float grosorCuello = alto * 0.07f;
            float tamCabeza = alto * 0.27f;
            var hc = H("Head"); var hn = H("Neck");
            float baseCabeza = !float.IsNaN(baseSombrero) ? baseSombrero + alto * 0.04f - tamCabeza * 1.0f
                                                          : (hc != null ? hc.position.y + alto * 0.12f : transform.position.y + alto * 0.7f);
            if (hc != null && hn != null)
            {
                var basePos = new Vector3(hc.position.x, Mathf.Max(baseCabeza, hc.position.y), hc.position.z);
                Pegar("alien_segmento", hn, basePos - hn.position, fw, new Vector3(grosorCuello, Vector3.Distance(hn.position, basePos) + tamCabeza * 0.15f, grosorCuello), piel);
                var cabeza = Pegar("alien_cabeza", hc, up, fw, Vector3.one * tamCabeza, piel, new Vector3(0, (basePos.y - hc.position.y) / tamCabeza, 0));
                if (cabeza != null) Cara(cabeza, piel);
            }

            // brazos: manga a rayas, antebrazo verde, manaza de tres dedos
            foreach (var s in new[] { "L", "R" })
            {
                Pegar("alien_segmento", H("UpperArm." + s), D("UpperArm." + s, "LowerArm." + s), fw, new Vector3(alto * 0.085f, L("UpperArm." + s, "LowerArm." + s) * 1.05f, alto * 0.085f), camisa);
                var palma = H("Index1." + s) != null ? H("Index1." + s).parent : null;
                var pn = palma != null ? palma.name : "LowerArm." + s;
                Pegar("alien_segmento", H("LowerArm." + s), palma != null ? palma.position - H("LowerArm." + s).position : D("LowerArm." + s, "Index1." + s), fw,
                      new Vector3(alto * 0.07f, (palma != null ? Vector3.Distance(palma.position, H("LowerArm." + s).position) : 0.3f) * 1.05f, alto * 0.07f), piel);
                if (palma != null)
                {
                    var punta = H("Middle3." + s + "_end") ?? H("Middle3." + s);
                    float largoMano = punta != null ? Vector3.Distance(palma.position, punta.position) : alto * 0.12f;
                    var dirMano = punta != null ? punta.position - palma.position : -up;
                    var mano = Pegar("alien_mano", palma, dirMano, fw, Vector3.one * Mathf.Min(largoMano * 0.8f, alto * 0.11f), piel);
                    if (mano != null && s == "R") mano.localScale = Vector3.Scale(mano.localScale, new Vector3(-1, 1, 1));
                }
                // piernas: pantalón y bota
                Pegar("alien_segmento", H("UpperLeg." + s), D("UpperLeg." + s, "LowerLeg." + s), fw, new Vector3(alto * 0.11f, L("UpperLeg." + s, "LowerLeg." + s) * 1.08f, alto * 0.11f), pantalon);
                Pegar("alien_segmento", H("LowerLeg." + s), D("LowerLeg." + s, "Foot." + s), fw, new Vector3(alto * 0.095f, L("LowerLeg." + s, "Foot." + s) * 1.02f, alto * 0.095f), pantalon);
                float largoPie = Mathf.Max(L("Foot." + s, "Foot." + s + "_end"), alto * 0.1f) * 1.25f;
                Pegar("alien_bota", H("Foot." + s), D("Foot." + s, "Foot." + s + "_end"), up, Vector3.one * largoPie, bota, new Vector3(0, -0.15f, 0));
            }

            foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            StartCoroutine(RetratoLuego());
        }

        /// <summary>Ojos saltones de párpado caído, boca de trompetilla y un aro de oro en la aleta.</summary>
        void Cara(Transform cab, Material piel)
        {
            var blanco = Mat(new Color(0.95f, 0.93f, 0.82f), 0.85f);
            var negro = Mat(new Color(0.03f, 0.03f, 0.03f), 0.9f);
            var iris = Mat(new Color(0.85f, 0.6f, 0.15f), 0.9f, 0.1f);
            parpados = new GameObject("Parpados").transform; parpados.SetParent(cab, false);
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? 1f : -1f;
                var ojo = new GameObject("Ojo").transform; ojo.SetParent(cab, false);
                ojo.localPosition = new Vector3(0.25f * sx, 0.63f, 0.41f); ojo.localRotation = Quaternion.Euler(0, 14f * sx, 0);
                P(PrimitiveType.Sphere, ojo, Vector3.zero, new Vector3(0.24f, 0.23f, 0.16f), blanco);
                P(PrimitiveType.Sphere, ojo, new Vector3(0, -0.02f, 0.07f), new Vector3(0.11f, 0.11f, 0.03f), iris);
                P(PrimitiveType.Sphere, ojo, new Vector3(0, -0.02f, 0.082f), new Vector3(0.05f, 0.06f, 0.02f), negro);
                P(PrimitiveType.Sphere, ojo, new Vector3(0.025f * sx, 0.02f, 0.09f), new Vector3(0.025f, 0.025f, 0.01f), Mat(Color.white, 0.9f, 1.2f));
                // párpado caído (la mirada aburrida de los originales)
                var p = P(PrimitiveType.Sphere, parpados, new Vector3(0.25f * sx, 0.68f, 0.415f), new Vector3(0.26f, 0.16f, 0.18f), piel);
                p.localRotation = Quaternion.Euler(0, 14f * sx, -8f * sx);
            }
            P(PrimitiveType.Sphere, cab, new Vector3(0, 0.36f, 0.62f), new Vector3(0.15f, 0.15f, 0.06f), Mat(new Color(0.15f, 0.03f, 0.05f)));   // el agujero de la boca
            var aro = P(PrimitiveType.Cylinder, cab, new Vector3(0.62f, 0.68f, -0.14f), new Vector3(0.1f, 0.012f, 0.1f), Mat(new Color(1f, 0.76f, 0.25f), 0.85f, 0.2f));
            aro.localRotation = Quaternion.Euler(0, 0, 90);
        }

        static Transform P(PrimitiveType t, Transform padre, Vector3 pos, Vector3 esc, Material m)
        {
            var go = GameObject.CreatePrimitive(t); Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false); go.transform.localPosition = pos; go.transform.localScale = esc;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        void LateUpdate()
        {
            if (parpados == null) return;
            proxParpadeo -= Time.deltaTime;
            if (proxParpadeo <= 0f) { parpadeo = 0.15f; proxParpadeo = Random.Range(2f, 5f); }
            parpadeo = Mathf.Max(0f, parpadeo - Time.deltaTime);
            float k = parpadeo > 0f ? 1f : 0f;
            parpados.localPosition = new Vector3(0, -0.05f * k, 0);
            parpados.localScale = new Vector3(1f, 1f + 0.9f * k, 1f);
        }

        // ───────── retrato para los diálogos ─────────

        IEnumerator RetratoLuego()
        {
            yield return null; yield return null;
            var pe = GetComponent<PersonajeEspacio>();
            if (pe == null || string.IsNullOrEmpty(pe.Id)) yield break;
            var sp = HacerRetrato();
            Reparto.RetratoExtra[pe.Id] = sp;
#if UNITY_EDITOR
            try { System.IO.File.WriteAllBytes(Application.dataPath + "/../Logs/retrato_" + pe.Id + ".png", sp.texture.EncodeToPNG()); } catch { }
#endif
        }

        Sprite HacerRetrato()
        {
            const int capa = 29, an = 512, al = 640;
            var rends = GetComponentsInChildren<Renderer>();
            var capas = new int[rends.Length];
            for (int i = 0; i < rends.Length; i++) { capas[i] = rends[i].gameObject.layer; rends[i].gameObject.layer = capa; }
            var camGo = new GameObject("CamRetratoAlien");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false; cam.cullingMask = 1 << capa;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.25f, 0.2f, 0.3f, 1f);
            cam.fieldOfView = 26f; cam.nearClipPlane = 0.02f; cam.farClipPlane = 40f;
            var cab = Buscar(transform, "alien_cabeza");
            var cara = cab != null ? cab.position + transform.up * alto * 0.12f : transform.position + transform.up * alto * 0.8f;
            float d = alto * 1.5f;
            camGo.transform.position = cara + (transform.forward + transform.right * 0.2f).normalized * d;
            camGo.transform.LookAt(cara - transform.up * alto * 0.08f);
            var luz = new GameObject("LuzRetratoAlien").AddComponent<Light>();
            luz.type = LightType.Directional; luz.intensity = 1.15f; luz.color = new Color(1f, 0.95f, 0.88f); luz.cullingMask = 1 << capa;
            luz.transform.rotation = Quaternion.LookRotation(cara - camGo.transform.position - transform.up * alto);
            var rt = new RenderTexture(an, al, 24);
            cam.targetTexture = rt; cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(an, al, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, an, al), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); Destroy(rt);
            Destroy(camGo); Destroy(luz.gameObject);
            for (int i = 0; i < rends.Length; i++) rends[i].gameObject.layer = capas[i];
            return Sprite.Create(tex, new Rect(0, 0, an, al), new Vector2(0.5f, 0.5f));
        }
    }
}
