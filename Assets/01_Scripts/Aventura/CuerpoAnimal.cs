using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Cuerpo nuevo para los animales (astronautas y mechs): esconde el modelo viejo y pega a cada hueso piezas
    /// esculpidas y texturizadas, distintas por especie. Mismo esqueleto, mismas animaciones.
    ///  · Abeja: tórax peludo, abdomen a rayas con aguijón, patitas negras y finas.
    ///  · Flamenco: cuerpo de plumas en forma de pera, alas en lugar de brazos, patas larguísimas y finas, pies palmeados.
    ///  · Panda rojo: cuerpo rechoncho óxido con barriga y patas negras.
    ///  · Rana: cuerpo ancho y bajo, barriga crema, manos y pies palmeados.
    /// Todos con chaleco pirata del color del personaje. Los mechs: cabina-tina de metal pintado según la especie,
    /// patas de metal con pistones y adornos propios (hélices y aguijón-cañón, faroles de rana, cañones de pólvora…).
    /// </summary>
    public class CuerpoAnimal : MonoBehaviour
    {
        public string Especie = "abeja";
        public bool EsMech;

        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Texture2D> texturas = new Dictionary<string, Texture2D>();
        float alto = 2f;
        readonly List<Transform> giran = new List<Transform>();
        Transform aguijon;

        // ───────── utilidades ─────────

        static Mesh Malla(string n)
        {
            if (cache.TryGetValue(n, out var m) && m != null) return m;
            var go = Resources.Load<GameObject>("Aventura/Animales/" + n) ?? Resources.Load<GameObject>("Aventura/Alien/" + n);
            var mf = go != null ? go.GetComponentInChildren<MeshFilter>() : null;
            m = mf != null ? mf.sharedMesh : null;
            cache[n] = m;
            return m;
        }

        static Texture2D Tex(string n)
        {
            if (texturas.TryGetValue(n, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>("Aventura/Animales/" + n) ?? Resources.Load<Texture2D>("Aventura/Gato/" + n);
            texturas[n] = t; return t;
        }

        static Material Mat(Color c, float suave = 0.3f, float brillo = 0f, float metal = 0f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.color = c; m.SetFloat("_Smoothness", suave); m.SetFloat("_Metallic", metal);
            if (brillo > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * brillo); }
            return m;
        }

        static Material Textura(string nombre, Color tinte, float suave, float bump, string normal = null, float metal = 0f)
        {
            var m = Mat(tinte, suave, 0f, metal);
            var t = Tex(nombre);
            if (t != null) { m.SetTexture("_BaseMap", t); m.mainTexture = t; }
            var n = Tex(normal ?? nombre + "_normal");
            if (n != null) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", bump); }
            return m;
        }

        Transform H(string n) => Buscar(transform, n);
        static Transform Buscar(Transform t, string nombre)
        {
            if (t.name == nombre) return t;
            foreach (Transform h in t) { var r = Buscar(h, nombre); if (r != null) return r; }
            return null;
        }

        /// <summary>Pega una pieza a un hueso en una posición del mundo, con +Y hacia «dir» y +Z hacia «ref».</summary>
        Transform Pegar(string malla, Transform hueso, Vector3 pos, Vector3 dir, Vector3 refMundo, Vector3 escala, Material mat, bool espejo = false)
        {
            if (hueso == null) return null;
            var mesh = Malla(malla);
            GameObject go;
            if (mesh != null) { go = new GameObject(malla); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>(); }
            else { go = GameObject.CreatePrimitive(PrimitiveType.Capsule); Destroy(go.GetComponent<Collider>()); }
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var t = go.transform;
            t.SetParent(hueso, false);
            dir = dir.sqrMagnitude < 1e-8f ? transform.up : dir.normalized;
            var perp = refMundo - Vector3.Dot(refMundo, dir) * dir;
            if (perp.sqrMagnitude < 1e-6f) perp = Vector3.Cross(dir, transform.right);
            t.rotation = Quaternion.LookRotation(perp.normalized, dir);
            t.position = pos;
            var ls = hueso.lossyScale;
            if (espejo) escala.x = -escala.x;
            t.localScale = new Vector3(escala.x / ls.x, escala.y / ls.y, escala.z / ls.z);
            return t;
        }

        Transform Prim(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 esc, Material m, Vector3? rot = null)
        {
            var go = GameObject.CreatePrimitive(tipo); Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos; go.transform.localScale = esc; go.transform.localRotation = Quaternion.Euler(rot ?? Vector3.zero);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        /// <summary>Un miembro entre dos puntos (pieza abombada, a lo largo del hueso).</summary>
        Transform Miembro(Transform hueso, Vector3 a, Vector3 b, float grosor, Material m, string malla = "cuerpo_miembro")
            => Pegar(malla, hueso, a, b - a, transform.forward, new Vector3(grosor, Vector3.Distance(a, b) * 1.05f, grosor), m);

        Vector3 P(string n) { var t = H(n); return t != null ? t.position : transform.position; }

        // ───────── construcción ─────────

        void Start()
        {
            var smrs = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Bounds b = new Bounds(transform.position, Vector3.zero); bool hay = false;
            foreach (var r in smrs) { if (r.name == "Pistol") continue; if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds); }
            alto = Mathf.Max(1f, b.size.y);
            foreach (var r in smrs) if (r.name != "Pistol") r.enabled = false;   // el modelo viejo se esconde (la pistola se queda)

            var pe = GetComponent<PersonajeEspacio>();
            var ficha = pe != null ? Reparto.Buscar(pe.Id) : null;
            var color = ficha != null ? ficha.Color : Color.gray;

            if (EsMech) Mech(color); else Animal(color);
            foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        void Animal(Color color)
        {
            var fw = transform.forward; var up = transform.up;
            Material cuerpo, miembros, manos, pies;
            float anchoT, gBrazo, gPierna, gMano;
            string pieMalla = "alien_bota";
            switch (Especie)
            {
                case "abeja":
                    cuerpo = Textura("abeja_cuerpo", Color.white, 0.15f, 0.9f);
                    miembros = Textura("abeja_cuerpo", new Color(0.12f, 0.1f, 0.08f), 0.2f, 0.9f);
                    manos = Mat(new Color(0.1f, 0.08f, 0.07f), 0.4f); pies = Mat(new Color(0.08f, 0.06f, 0.05f), 0.45f);
                    anchoT = 0.36f; gBrazo = 0.055f; gPierna = 0.065f; gMano = 0.1f; break;
                case "flamenco":
                    cuerpo = Textura("flamenco_cuerpo", Color.white, 0.2f, 0.6f);
                    miembros = Mat(new Color(0.95f, 0.55f, 0.62f), 0.45f);
                    manos = cuerpo; pies = Mat(new Color(0.92f, 0.5f, 0.58f), 0.45f); pieMalla = "cuerpo_pie";
                    anchoT = 0.4f; gBrazo = 0.07f; gPierna = 0.035f; gMano = 0.12f; break;
                case "panda":
                    cuerpo = Textura("panda_cuerpo", Color.white, 0.15f, 0.8f);
                    miembros = Textura("panda_cuerpo", new Color(0.2f, 0.09f, 0.05f), 0.15f, 0.8f);
                    manos = Mat(new Color(0.1f, 0.05f, 0.03f), 0.2f); pies = manos; pieMalla = "cuerpo_pie";
                    anchoT = 0.44f; gBrazo = 0.11f; gPierna = 0.12f; gMano = 0.13f; break;
                case "gato":   // Finn: pelo atigrado con la barriga blanca, patitas blancas
                    cuerpo = Textura("pelo_gato", Color.white, 0.18f, 0.7f);
                    miembros = Textura("pelo_gato", Color.white, 0.18f, 0.7f);
                    manos = Mat(new Color(0.97f, 0.94f, 0.88f), 0.25f); pies = manos; pieMalla = "pata";
                    anchoT = 0.4f; gBrazo = 0.085f; gPierna = 0.09f; gMano = 0.12f; break;
                default:
                    cuerpo = Textura("rana_cuerpo", Color.white, 0.55f, 0.5f);
                    miembros = Textura("rana_cuerpo", Color.white, 0.55f, 0.5f);
                    manos = Mat(new Color(0.36f, 0.66f, 0.2f), 0.55f); pies = manos; pieMalla = "cuerpo_pie";
                    anchoT = 0.48f; gBrazo = 0.085f; gPierna = 0.1f; gMano = 0.15f; break;
            }
            var chalecoM = Mat(Color.Lerp(color, Color.black, 0.35f), 0.3f);
            var cuero = Mat(new Color(0.3f, 0.17f, 0.08f), 0.35f);
            var oro = Mat(new Color(1f, 0.76f, 0.25f), 0.85f, 0.2f, 0.6f);

            float wT = alto * anchoT;
            // tronco (del abdomen al cuello) y cadera
            var abd = H("Abdomen") ?? H("Hips");
            var torso = H("Torso");
            Vector3 baseT = Vector3.Lerp(P("Abdomen"), P("Torso"), 0.2f), topeT = P("Neck") + up * alto * 0.03f;
            float altoT = Vector3.Distance(baseT, topeT);
            Pegar("cuerpo_tronco", torso, baseT, topeT - baseT, fw, new Vector3(wT, altoT, wT * 0.88f), cuerpo);
            var cad = Pegar("cuerpo_cadera", H("Hips"), P("Hips") + up * alto * 0.02f, up, fw, new Vector3(wT * 0.95f, wT * 0.7f, wT * 0.82f), cuerpo);
            // chaleco pirata y cinturón con hebilla
            Pegar("alien_chaleco", torso, Vector3.Lerp(baseT, topeT, 0.08f), topeT - baseT, fw, new Vector3(wT * 0.86f / 1.24f, altoT * 0.8f, wT * 0.86f / 1.24f), chalecoM);
            if (cad != null)
            {
                Prim(PrimitiveType.Cylinder, cad, new Vector3(0, 0.2f, 0), new Vector3(1.04f, 0.09f, 0.92f), cuero);
                Prim(PrimitiveType.Cube, cad, new Vector3(0, 0.2f, 0.45f), new Vector3(0.22f, 0.16f, 0.04f), oro);
            }
            // cuello
            Miembro(H("Neck"), P("Neck") - up * alto * 0.02f, P("Head"), alto * 0.08f, Especie == "abeja" ? miembros : cuerpo);

            foreach (var s in new[] { "L", "R" })
            {
                bool der = s == "R";
                // brazos
                var hom = P("UpperArm." + s); var codo = P("LowerArm." + s);
                var dedos = new List<Vector3>();
                foreach (var d in new[] { "Index1.", "Middle1.", "Pinky1." }) { var t = H(d + s); if (t != null) dedos.Add(t.position); }
                Vector3 nud = codo;
                if (dedos.Count > 0) { nud = Vector3.zero; foreach (var d in dedos) nud += d; nud /= dedos.Count; }
                var muneca = Vector3.Lerp(codo, nud, 0.82f);
                var punta = H("Middle3." + s + "_end") != null ? P("Middle3." + s + "_end") : nud + (nud - codo).normalized * alto * 0.06f;
                if (Especie == "flamenco")
                {
                    // alas: plumas desde el hombro, la segunda tapa la mano y termina en «dedos» de pluma
                    Pegar("flamenco_ala", H("UpperArm." + s), hom, codo - hom, fw, new Vector3(alto * 0.12f, Vector3.Distance(hom, codo) * 1.1f, alto * 0.12f), cuerpo, der);
                    var ala = Pegar("flamenco_ala", H("LowerArm." + s), codo, punta - codo, fw, new Vector3(alto * 0.11f, Vector3.Distance(codo, punta) * 1.0f, alto * 0.11f), cuerpo, der);
                    if (ala != null)   // puntas negras
                        for (int k = -1; k <= 1; k++)
                            Prim(PrimitiveType.Sphere, ala, new Vector3(k * 0.25f, 1.18f, 0), new Vector3(0.18f, 0.2f, 0.16f), Mat(new Color(0.08f, 0.06f, 0.06f), 0.4f));
                }
                else
                {
                    Miembro(H("UpperArm." + s), hom, codo, alto * gBrazo, Especie == "panda" ? miembros : (Especie == "abeja" ? miembros : cuerpo));
                    Miembro(H("LowerArm." + s), codo, muneca, alto * gBrazo * 0.9f, miembros);
                    var padreMano = H("Middle1." + s) != null ? H("Middle1." + s).parent : H("LowerArm." + s);
                    Pegar("cuerpo_mano", padreMano, muneca, punta - muneca, -up, Vector3.one * alto * gMano, manos, der);
                    // mangas del chaleco (el color del personaje)
                    Pegar("cuerpo_miembro", H("UpperArm." + s), hom, codo - hom, fw, new Vector3(alto * gBrazo * 1.25f, Vector3.Distance(hom, codo) * 0.45f, alto * gBrazo * 1.25f), chalecoM);
                }
                // piernas
                var cad1 = P("UpperLeg." + s); var rod = P("LowerLeg." + s); var tob = P("Foot." + s);
                Miembro(H("UpperLeg." + s), cad1, rod, alto * gPierna * (Especie == "flamenco" ? 1.6f : 1.05f), Especie == "flamenco" ? cuerpo : miembros);
                Miembro(H("LowerLeg." + s), rod, tob, alto * gPierna * 0.9f, miembros);
                if (Especie == "flamenco")   // rodilla marcada
                    Pegar("cuerpo_cadera", H("LowerLeg." + s), rod, up, fw, Vector3.one * alto * 0.05f, miembros);
                var pieFin = H("Foot." + s + "_end") != null ? P("Foot." + s + "_end") : tob + fw * alto * 0.1f;
                float largoPie = Mathf.Max(Vector3.Distance(tob, pieFin), alto * 0.08f);
                if (pieMalla == "pata")
                {
                    var dirP = Vector3.ProjectOnPlane(pieFin - tob, up); if (dirP.sqrMagnitude < 1e-6f) dirP = fw;
                    Pegar("cuerpo_cadera", H("Foot." + s), tob + dirP.normalized * largoPie * 0.35f - up * alto * 0.02f, up, dirP, new Vector3(largoPie * 0.75f, largoPie * 0.45f, largoPie * 1.05f), pies);
                }
                else if (pieMalla == "alien_bota")
                {
                    var bota = Pegar("alien_bota", H("Foot." + s), tob, pieFin - tob, up, Vector3.one * largoPie * 1.25f, pies);
                    if (bota != null) bota.position -= bota.up * largoPie * 1.25f * 0.15f;
                }
                else
                {
                    var dirPie = Vector3.ProjectOnPlane(pieFin - tob, up); if (dirPie.sqrMagnitude < 1e-6f) dirPie = fw;
                    float lp = largoPie * (Especie == "flamenco" ? 1.5f : Especie == "rana" ? 1.6f : 1.25f);
                    Pegar("cuerpo_pie", H("Foot." + s), tob - up * alto * 0.035f, dirPie, up, new Vector3(lp * 0.8f, lp, lp * 0.6f), pies);
                }
            }

            // extras por especie
            if (Especie == "abeja" && H("Hips") != null)
            {
                var rayas = Textura("abeja_rayas", Color.white, 0.15f, 0.9f);
                var dir = -fw + up * -0.55f;
                var ab = Pegar("abeja_abdomen", H("Hips"), P("Hips") - fw * wT * 0.25f + up * alto * 0.02f, dir, up, new Vector3(wT * 0.85f, wT * 1.25f, wT * 0.8f), rayas);
                if (ab != null)
                {
                    aguijon = Prim(PrimitiveType.Capsule, ab, new Vector3(0, 1.1f, 0), new Vector3(0.08f, 0.14f, 0.08f), Mat(new Color(0.15f, 0.12f, 0.1f), 0.7f));
                }
            }
            if (Especie == "flamenco" && torso != null)   // cola corta de plumas
            {
                var cola = Pegar("flamenco_ala", H("Hips"), P("Hips") - fw * wT * 0.4f, -fw - up * 0.3f, up, new Vector3(wT * 0.5f, wT * 0.55f, wT * 0.5f), cuerpo);
                if (cola != null) Prim(PrimitiveType.Sphere, cola, new Vector3(0, 1.15f, 0), new Vector3(0.5f, 0.25f, 0.2f), Mat(new Color(0.08f, 0.06f, 0.06f), 0.4f));
            }
            if (Especie == "rana" && torso != null)   // bolsa de croar bajo la barbilla
                Pegar("cuerpo_cadera", torso, Vector3.Lerp(baseT, topeT, 0.82f) + fw * wT * 0.32f, up, fw, new Vector3(wT * 0.4f, wT * 0.25f, wT * 0.3f), Mat(new Color(0.95f, 0.92f, 0.66f), 0.6f));
        }

        void Mech(Color color)
        {
            var fw = transform.forward; var up = transform.up;
            var pintura = Textura("metal_" + Especie, Color.white, 0.55f, 0.6f, null, 0.35f);
            var oscuro = Mat(new Color(0.18f, 0.18f, 0.2f), 0.6f, 0f, 0.7f);
            var acero = Mat(new Color(0.62f, 0.63f, 0.66f), 0.75f, 0f, 0.9f);
            var oro = Mat(new Color(1f, 0.76f, 0.25f), 0.85f, 0.2f, 0.8f);
            var luz = Mat(Especie == "rana" ? new Color(1f, 0.85f, 0.3f) : color, 0.9f, 2.5f);

            // medidas: la tina va del arranque de las piernas hasta el cuello del piloto
            float ancho = Especie switch { "abeja" => 0.55f, "flamenco" => 0.4f, "rana" => 0.66f, _ => 0.58f } * alto;
            float fondo = Especie switch { "abeja" => 0.95f, "flamenco" => 0.9f, "rana" => 0.75f, _ => 0.85f };
            float tope = Vector3.Dot(P("Head") - transform.position, up) - alto * 0.015f;
            float piernas = Mathf.Max(Vector3.Dot(P("UpperLeg.L") - transform.position, up), Vector3.Dot(P("UpperLeg.R") - transform.position, up));
            float suelo = piernas - alto * (Especie == "flamenco" ? 0.06f : 0.12f);
            float h = Mathf.Max(alto * 0.25f, tope - suelo);
            var centro = transform.position + up * suelo + Vector3.ProjectOnPlane(P("Torso") - transform.position, up);
            var torso = H("Torso") ?? H("Chest") ?? H("Body");
            // la tina: el modelo mide 1 de alto (de -0.15 a 0.85)
            var tina = Pegar("mech_tina", torso, centro + up * h * 0.15f, up, fw, new Vector3(ancho, h, ancho * fondo), pintura);
            if (tina != null)
            {
                Pegar("mech_aro", torso, centro + up * h * 0.995f, up, fw, new Vector3(ancho * 0.96f, h * 0.9f, ancho * fondo * 0.96f), oscuro);
                // remaches dorados y faros en el frente
                for (int k = -2; k <= 2; k++)
                    Prim(PrimitiveType.Sphere, tina, new Vector3(k * 0.16f, 0.7f, 0.45f - Mathf.Abs(k) * 0.04f), Vector3.one * 0.05f, oro);
                Prim(PrimitiveType.Cylinder, tina, new Vector3(0, 0.25f, 0.47f), new Vector3(0.18f, 0.02f, 0.18f), luz, new Vector3(90, 0, 0));
                switch (Especie)
                {
                    case "abeja":   // hélices de abejorro y aguijón-cañón
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var poste = Prim(PrimitiveType.Cylinder, tina, new Vector3(0.42f * s, 0.95f, -0.15f), new Vector3(0.05f, 0.18f, 0.05f), oscuro, new Vector3(0, 0, -25f * s));
                            var hel = new GameObject("Helice").transform; hel.SetParent(tina, false);
                            hel.localPosition = new Vector3(0.52f * s, 1.12f, -0.15f);
                            Prim(PrimitiveType.Cube, hel, Vector3.zero, new Vector3(0.75f, 0.012f, 0.09f), Mat(new Color(0.85f, 0.95f, 1f), 0.95f));
                            Prim(PrimitiveType.Cube, hel, Vector3.zero, new Vector3(0.09f, 0.012f, 0.75f), Mat(new Color(0.85f, 0.95f, 1f), 0.95f));
                            Prim(PrimitiveType.Sphere, hel, Vector3.zero, Vector3.one * 0.07f, oro);
                            giran.Add(hel);
                        }
                        aguijon = Prim(PrimitiveType.Capsule, tina, new Vector3(0, 0.15f, -0.55f), new Vector3(0.12f, 0.22f, 0.12f), oscuro, new Vector3(-70, 0, 0));
                        Prim(PrimitiveType.Cylinder, aguijon, new Vector3(0, 1f, 0), new Vector3(0.6f, 0.15f, 0.6f), oro);
                        break;
                    case "flamenco":   // chimenea de vapor y cuello-grúa
                        Prim(PrimitiveType.Cylinder, tina, new Vector3(-0.25f, 0.95f, -0.3f), new Vector3(0.1f, 0.22f, 0.1f), oscuro);
                        Prim(PrimitiveType.Cylinder, tina, new Vector3(-0.25f, 1.18f, -0.3f), new Vector3(0.14f, 0.02f, 0.14f), oro);
                        Prim(PrimitiveType.Capsule, tina, new Vector3(0, 0.5f, -0.52f), new Vector3(0.22f, 0.12f, 0.1f), pintura, new Vector3(60, 0, 0));
                        break;
                    case "rana":   // dos faroles saltones encima, como ojos
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Prim(PrimitiveType.Sphere, tina, new Vector3(0.33f * s, 0.92f, 0.28f), new Vector3(0.24f, 0.22f, 0.22f), pintura);
                            Prim(PrimitiveType.Sphere, tina, new Vector3(0.33f * s, 0.94f, 0.36f), new Vector3(0.17f, 0.16f, 0.1f), luz);
                        }
                        break;
                    default:   // panda: cañones de pólvora a los lados y tubo de escape anillado
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Prim(PrimitiveType.Cylinder, tina, new Vector3(0.53f * s, 0.55f, 0.05f), new Vector3(0.14f, 0.32f, 0.14f), oscuro, new Vector3(90, 0, 0));
                            Prim(PrimitiveType.Cylinder, tina, new Vector3(0.53f * s, 0.55f, 0.37f), new Vector3(0.17f, 0.03f, 0.17f), oro, new Vector3(90, 0, 0));
                        }
                        for (int k = 0; k < 5; k++)
                            Prim(PrimitiveType.Cylinder, tina, new Vector3(0, 0.25f + k * 0.04f, -0.5f - k * 0.09f), new Vector3(0.14f, 0.05f, 0.14f), k % 2 == 0 ? pintura : oscuro, new Vector3(-55, 0, 0));
                        break;
                }
            }

            // patas: muslo pintado, espinilla de acero con pistón y garra
            foreach (var s in new[] { "L", "R" })
            {
                var a = P("UpperLeg." + s); var r = P("LowerLeg." + s); var f = P("Foot." + s);
                float g = alto * (Especie == "flamenco" ? 0.055f : Especie == "rana" ? 0.11f : 0.085f);
                Miembro(H("UpperLeg." + s), a, r, g, pintura);
                Miembro(H("LowerLeg." + s), r, f, g * 0.75f, acero);
                Pegar("cuerpo_cadera", H("LowerLeg." + s), r, up, fw, Vector3.one * g * 1.1f, oscuro);   // rodilla
                var pis = Pegar("cuerpo_miembro", H("UpperLeg." + s), Vector3.Lerp(a, r, 0.2f) + fw * g * 0.55f, r - a, fw, new Vector3(g * 0.3f, Vector3.Distance(a, r) * 0.65f, g * 0.3f), oro);
                var fin = H("Foot." + s + "_end") != null ? P("Foot." + s + "_end") : f + fw * alto * 0.1f;
                var dirPie = Vector3.ProjectOnPlane(fin - f, up); if (dirPie.sqrMagnitude < 1e-6f) dirPie = fw;
                float lp = Mathf.Max(Vector3.Distance(f, fin), alto * 0.08f) * 1.5f;
                Pegar(Especie == "rana" || Especie == "flamenco" ? "cuerpo_pie" : "mech_garra", H("Foot." + s), f - up * alto * 0.03f, dirPie, up, new Vector3(lp * 0.9f, lp, lp * 0.6f), oscuro);
            }
        }

        void LateUpdate()
        {
            float t = Time.time;
            for (int i = 0; i < giran.Count; i++) giran[i].localRotation = Quaternion.Euler(0, t * 900f * (i % 2 == 0 ? 1 : -1), 0);
            if (aguijon != null && !EsMech) aguijon.localRotation = Quaternion.Euler(Mathf.Sin(t * 2f) * 8f, 0, 0);
        }
    }
}
