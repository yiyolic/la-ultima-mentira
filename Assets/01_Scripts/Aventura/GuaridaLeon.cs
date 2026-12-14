using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Decorado de la guarida del león (detrás de la puerta falsa del Abismo): huesos y calaveras, un costillar gigante,
    /// el nido de paja, restos de piratas que eligieron mal, aranazos en la roca, cadenas, antorchas que titilan,
    /// polvo en el aire y su propio sonido ambiente. También pone paredes invisibles para poder caminar sin caerse.
    /// La guarida que trae la escena (20 × 8 m) se sustituye al entrar por una mucho más amplia:
    /// suelo de x 280…320, z −9…8 (40 × 17 m), a la altura y = 5, con paredes de roca altas.
    /// </summary>
    public class GuaridaLeon : MonoBehaviour
    {
        const float X0 = 280f, X1 = 320f, Z0 = -9f, Z1 = 8f;
        public static readonly Vector2 Min = new Vector2(X0 + 0.8f, Z0 + 0.7f), Max = new Vector2(X1 - 0.8f, Z1 - 0.7f);
        const float Suelo = 5.0f;

        AudioSource amb;
        float fundido;
        readonly List<Light> antorchas = new List<Light>();
        readonly List<float> base0 = new List<float>();

        public static GuaridaLeon Crear()
        {
            var go = new GameObject("GuaridaLeon");
            var g = go.AddComponent<GuaridaLeon>();
            g.Construir();
            return g;
        }

        static Material Mat(Color c, float brillo = 0f, float suave = 0.15f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.color = c;
            m.SetFloat("_Smoothness", suave);
            if (brillo > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * brillo); }
            return m;
        }

        Transform P(PrimitiveType t, Vector3 pos, Vector3 esc, Material m, Vector3? rot = null, Transform padre = null, bool sombra = true)
        {
            var go = GameObject.CreatePrimitive(t);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre != null ? padre : transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot ?? Vector3.zero);
            go.transform.localScale = esc;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = sombra ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        void Muro(Vector3 centro, Vector3 tam)
        {
            var go = new GameObject("ParedInvisible");
            go.transform.SetParent(transform, false);
            go.transform.position = centro;
            go.AddComponent<BoxCollider>().size = tam;
        }

        /// <summary>
        /// Quita el cuarto pequeño de la escena (suelo, pared del fondo y colisiones) y levanta uno grande
        /// con los mismos materiales de roca.
        /// </summary>
        void Ampliar(Material rocaPorDefecto)
        {
            Material suelo = null, pared = null;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            {
                var p = t.position;
                if (p.x < 285f || p.x > 315f || Mathf.Abs(p.z) > 6f || p.y < 3f || p.y > 15f) continue;
                if (t.name == "SueloCuarto" || t.name == "FondoCuarto" || (t.name == "Colision" && Mathf.Abs(Mathf.Abs(p.x - 300f) - 10.5f) < 0.6f))
                {
                    var r = t.GetComponent<Renderer>();
                    if (r != null && t.name == "SueloCuarto") suelo = r.sharedMaterial;
                    if (r != null && t.name == "FondoCuarto") pared = r.sharedMaterial;
                    t.gameObject.SetActive(false);
                }
            }
            Material Tile(Material m, float u, float v)
            {
                var c = new Material(m != null ? m : rocaPorDefecto);
                if (c.HasProperty("_BaseMap")) c.SetTextureScale("_BaseMap", new Vector2(u, v));
                return c;
            }
            float ancho = X1 - X0, fondo = Z1 - Z0;
            Caja("SueloGuarida", new Vector3((X0 + X1) * 0.5f, Suelo - 0.35f, (Z0 + Z1) * 0.5f), new Vector3(ancho, 0.7f, fondo), Tile(suelo, ancho / 4f, fondo / 4f), true);
            var mp = Tile(pared, ancho / 4f, 12f / 4f);
            Caja("FondoGuarida", new Vector3((X0 + X1) * 0.5f, Suelo + 6f, Z1 + 0.5f), new Vector3(ancho + 2f, 12f, 1f), mp, true);
            var ml = Tile(pared, fondo / 4f, 12f / 4f);
            Caja("LadoGuarida", new Vector3(X0 - 0.5f, Suelo + 6f, (Z0 + Z1) * 0.5f), new Vector3(1f, 12f, fondo), ml, true);
            Caja("LadoGuarida", new Vector3(X1 + 0.5f, Suelo + 6f, (Z0 + Z1) * 0.5f), new Vector3(1f, 12f, fondo), ml, true);
            // borde de roca a lo largo del lado abierto (para que se vea dónde acaba el suelo)
            var rnd = new System.Random(77);
            for (float x = X0 + 0.5f; x < X1; x += 1.3f)
            {
                float s = 0.5f + (float)rnd.NextDouble() * 0.6f;
                P(PrimitiveType.Sphere, new Vector3(x, Suelo + s * 0.2f, Z0 + 0.2f), new Vector3(s * 1.5f, s * 0.6f, s), rocaPorDefecto, new Vector3(0, (float)rnd.NextDouble() * 180f, 0));
            }
            // luz general suave para que la cueva grande no quede negra
            foreach (var x in new[] { 284f, 292f, 300f, 308f, 316f })
            {
                var l = new GameObject("LuzCueva").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.transform.position = new Vector3(x, Suelo + 7f, -2f);
                l.type = LightType.Point; l.color = new Color(0.75f, 0.35f, 0.3f); l.range = 20f; l.intensity = 3.6f;
            }
        }

        void Caja(string n, Vector3 centro, Vector3 tam, Material m, bool colision)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(transform, false);
            go.transform.position = centro;
            go.transform.localScale = tam;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!colision) Destroy(go.GetComponent<Collider>());
        }

        void Construir()
        {
            var rnd = new System.Random(1234);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            var hueso = Mat(new Color(0.88f, 0.84f, 0.72f), 0f, 0.25f);
            var huesoViejo = Mat(new Color(0.66f, 0.6f, 0.48f), 0f, 0.1f);
            var negro = Mat(new Color(0.05f, 0.04f, 0.04f));
            var paja = Mat(new Color(0.62f, 0.48f, 0.22f), 0f, 0.05f);
            var pajaOsc = Mat(new Color(0.42f, 0.3f, 0.12f), 0f, 0.05f);
            var sangre = Mat(new Color(0.22f, 0.02f, 0.03f), 0f, 0.55f);
            var roca = Mat(new Color(0.24f, 0.15f, 0.14f), 0f, 0.1f);
            var hierro = Mat(new Color(0.28f, 0.27f, 0.3f), 0f, 0.6f);
            var oro = Mat(new Color(1f, 0.78f, 0.25f), 0.4f, 0.8f);
            var tela = Mat(new Color(0.12f, 0.1f, 0.14f), 0f, 0.05f);
            var aranazo = Mat(new Color(0.08f, 0.04f, 0.04f));
            var llama = Mat(new Color(1f, 0.55f, 0.15f), 4f);
            var madera = Mat(new Color(0.3f, 0.18f, 0.1f));

            Ampliar(roca);

            // paredes invisibles: delante (lado abierto) y por si acaso en los otros lados
            Muro(new Vector3(300f, Suelo + 4f, Z0 - 0.25f), new Vector3(X1 - X0 + 2f, 10f, 0.5f));
            Muro(new Vector3(300f, Suelo + 4f, Z1 - 0.05f), new Vector3(X1 - X0 + 2f, 10f, 0.5f));
            Muro(new Vector3(X0 + 0.1f, Suelo + 4f, (Z0 + Z1) * 0.5f), new Vector3(0.5f, 10f, Z1 - Z0 + 1f));
            Muro(new Vector3(X1 - 0.1f, Suelo + 4f, (Z0 + Z1) * 0.5f), new Vector3(0.5f, 10f, Z1 - Z0 + 1f));

            // huesos sueltos por el suelo
            for (int i = 0; i < 90; i++)
            {
                var c = new Vector3(R(X0 + 1f, X1 - 1f), Suelo + 0.06f, R(Z0 + 0.8f, Z1 - 0.8f));
                if (Mathf.Abs(c.x - 295f) < 1.2f && Mathf.Abs(c.z) < 1.2f) continue;   // no encima del pirata al entrar
                var h = new GameObject("Hueso").transform;
                h.SetParent(transform, false);
                h.position = c;
                h.rotation = Quaternion.Euler(0, R(0, 360), 0);
                float L = R(0.35f, 0.9f);
                var m = rnd.NextDouble() < 0.5 ? hueso : huesoViejo;
                P(PrimitiveType.Capsule, Vector3.zero, new Vector3(0.07f, L * 0.5f, 0.07f), m, new Vector3(0, 0, 90), h);
                foreach (var s in new[] { -1f, 1f })
                    for (int k = -1; k <= 1; k += 2)
                        P(PrimitiveType.Sphere, new Vector3(s * L * 0.5f, 0, k * 0.04f), Vector3.one * 0.1f, m, null, h);
            }

            // calaveras (de víctimas anteriores)
            for (int i = 0; i < 12; i++)
            {
                var c = new Vector3(R(X0 + 1.5f, X1 - 1.5f), Suelo + 0.14f, R(Z0 + 1f, Z1 - 1f));
                var k = new GameObject("Calavera").transform;
                k.SetParent(transform, false);
                k.position = c; k.rotation = Quaternion.Euler(R(-15, 15), R(0, 360), R(-20, 20));
                P(PrimitiveType.Sphere, Vector3.zero, new Vector3(0.3f, 0.27f, 0.32f), hueso, null, k);
                P(PrimitiveType.Sphere, new Vector3(0, -0.1f, 0.1f), new Vector3(0.2f, 0.12f, 0.16f), hueso, null, k);
                foreach (var s in new[] { -1f, 1f }) P(PrimitiveType.Sphere, new Vector3(s * 0.07f, 0.02f, 0.14f), Vector3.one * 0.08f, negro, null, k);
                P(PrimitiveType.Sphere, new Vector3(0, -0.06f, 0.16f), new Vector3(0.04f, 0.05f, 0.03f), negro, null, k);
            }

            // un costillar gigante contra la pared del fondo
            foreach (var (cpos, cyaw, cesc) in new[] { (new Vector3(314f, Suelo, 6.2f), -15f, 1.4f), (new Vector3(285.5f, Suelo, 5.5f), 25f, 1f) })
            {
            var cost = new GameObject("Costillar").transform;
            cost.SetParent(transform, false);
            cost.position = cpos;
            cost.rotation = Quaternion.Euler(0, cyaw, 0);
            cost.localScale = Vector3.one * cesc;
            P(PrimitiveType.Capsule, new Vector3(0, 0.25f, 0), new Vector3(0.22f, 1.6f, 0.22f), huesoViejo, new Vector3(0, 0, 90), cost);
            for (int i = 0; i < 7; i++)
            {
                float x = -1.3f + i * 0.43f;
                foreach (var s in new[] { -1f, 1f })
                {
                    var arco = new GameObject("Costilla").transform;
                    arco.SetParent(cost, false);
                    arco.localPosition = new Vector3(x, 0.25f, 0);
                    for (int j = 0; j < 5; j++)
                    {
                        float a = j * 22f;
                        var pos = new Vector3(0, Mathf.Sin(a * Mathf.Deg2Rad) * 0.9f, s * (1f - Mathf.Cos(a * Mathf.Deg2Rad)) * 0.6f + s * 0.1f);
                        P(PrimitiveType.Capsule, pos, new Vector3(0.07f, 0.2f, 0.07f), huesoViejo, new Vector3(-s * (90f - a), 0, 0), arco);
                    }
                }
            }
            }

            // el nido de paja donde duerme el león
            for (int i = 0; i < 160; i++)
            {
                float a = R(0, Mathf.PI * 2), r = Mathf.Sqrt(R(0, 1)) * 3.6f;
                var c = new Vector3(309.5f + Mathf.Cos(a) * r * 1.3f, Suelo + 0.05f + R(0, 0.14f), 3.6f + Mathf.Sin(a) * r * 0.85f);
                P(PrimitiveType.Cube, c - transform.position, new Vector3(R(0.03f, 0.05f), 0.02f, R(0.5f, 1.1f)), rnd.NextDouble() < 0.6 ? paja : pajaOsc, new Vector3(R(-8, 8), R(0, 180), R(-8, 8)), null, false);
            }

            // restos de piratas: sombrero, sable y doblones
            var sombrero = new GameObject("SombreroPirata").transform;
            sombrero.SetParent(transform, false);
            sombrero.position = new Vector3(299.4f, Suelo + 0.05f, -2.1f);
            sombrero.rotation = Quaternion.Euler(8f, 35f, -6f);
            P(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.7f, 0.02f, 0.55f), tela, null, sombrero);
            P(PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0), new Vector3(0.38f, 0.12f, 0.34f), tela, null, sombrero);
            P(PrimitiveType.Cube, new Vector3(0.3f, Suelo + 0.03f, -1.6f) + new Vector3(301.5f, 0, 0) - Vector3.zero - transform.position, new Vector3(0.05f, 0.02f, 1.1f), hierro, new Vector3(0, 70f, 0), null);
            P(PrimitiveType.Cube, new Vector3(301.6f, Suelo + 0.04f, -1.55f) - transform.position, new Vector3(0.25f, 0.04f, 0.06f), oro, new Vector3(0, 70f, 0), null);
            for (int i = 0; i < 24; i++)
                P(PrimitiveType.Cylinder, new Vector3(R(296f, 304f), Suelo + 0.02f, R(-5f, -0.8f)) - transform.position, new Vector3(0.16f, 0.01f, 0.16f), oro, new Vector3(R(-10, 10), 0, R(-10, 10)), null, false);

            // manchas oscuras en el suelo
            for (int i = 0; i < 14; i++)
                P(PrimitiveType.Cylinder, new Vector3(R(X0 + 2f, X1 - 2f), Suelo + 0.012f, R(Z0 + 1f, Z1 - 1.5f)) - transform.position, new Vector3(R(0.5f, 1.4f), 0.005f, R(0.4f, 1.1f)), sangre, new Vector3(0, R(0, 180), 0), null, false);

            // rocas y peñascos contra el fondo
            for (int i = 0; i < 30; i++)
            {
                float s = R(0.6f, 2f);
                var c = i < 18 ? new Vector3(R(X0 + 1f, X1 - 1f), 0, R(Z1 - 1.2f, Z1 - 0.3f))
                       : new Vector3(i % 2 == 0 ? R(X0 + 0.3f, X0 + 1.2f) : R(X1 - 1.2f, X1 - 0.3f), 0, R(Z0 + 1f, Z1 - 1f));
                c.y = Suelo + s * 0.3f;
                P(PrimitiveType.Sphere, c - transform.position, new Vector3(s * 1.3f, s * 0.9f, s), roca, new Vector3(R(0, 40), R(0, 180), R(0, 40)));
            }
            // columnas de roca natural que sostienen la cueva (dan escala y sitios donde esconderse un momento)
            LeonGigante.Evitar.Clear();
            foreach (var c in new[] { new Vector3(287f, 0, -3f), new Vector3(293f, 0, 4.5f), new Vector3(304f, 0, -4.5f), new Vector3(313f, 0, -1f) })
            {
                LeonGigante.Evitar.Add(new Vector4(c.x, 0, c.z, 2.4f));
                P(PrimitiveType.Cylinder, new Vector3(c.x, Suelo + 4.5f, c.z) - transform.position, new Vector3(1.3f, 4.5f, 1.3f), roca, new Vector3(0, R(0, 90), R(-3, 3)));
                P(PrimitiveType.Sphere, new Vector3(c.x, Suelo + 0.4f, c.z) - transform.position, new Vector3(2.2f, 1f, 2.2f), roca);
                Muro(new Vector3(c.x, Suelo + 4f, c.z), new Vector3(1.2f, 8f, 1.2f));
            }

            // aranazos de garra en la pared del fondo (grupos de tres)
            foreach (var c in new[] { new Vector3(284.5f, Suelo + 3.2f, Z1 - 0.2f), new Vector3(293.5f, Suelo + 4.2f, Z1 - 0.2f), new Vector3(300.5f, Suelo + 4f, Z1 - 0.2f), new Vector3(306.8f, Suelo + 2.6f, Z1 - 0.2f), new Vector3(316f, Suelo + 3.6f, Z1 - 0.2f) })
                for (int k = 0; k < 3; k++)
                    P(PrimitiveType.Cube, c + new Vector3(k * 0.28f, -k * 0.08f, 0) - transform.position, new Vector3(0.07f, 1.6f, 0.02f), aranazo, new Vector3(0, 0, 28f), null, false);

            // cadenas que cuelgan de la pared, con un grillete al final
            foreach (var x in new[] { 289f, 296.5f, 302.5f, 311f })
            {
                for (int k = 0; k < 12; k++)
                    P(PrimitiveType.Capsule, new Vector3(x, Suelo + 5.5f - k * 0.28f, Z1 - 0.25f) - transform.position, new Vector3(0.08f, 0.15f, k % 2 == 0 ? 0.04f : 0.08f), hierro, new Vector3(0, k % 2 == 0 ? 0 : 90f, 0));
                P(PrimitiveType.Cylinder, new Vector3(x, Suelo + 2.1f, Z1 - 0.28f) - transform.position, new Vector3(0.32f, 0.05f, 0.32f), hierro, new Vector3(90, 0, 0));
            }

            // antorchas en la pared (titilan)
            foreach (var basePos0 in new[] { new Vector3(284f, 0, Z1 - 0.4f), new Vector3(292f, 0, Z1 - 0.4f), new Vector3(300f, 0, Z1 - 0.4f), new Vector3(308f, 0, Z1 - 0.4f), new Vector3(316f, 0, Z1 - 0.4f),
                                             new Vector3(X0 + 0.4f, 0, 0f), new Vector3(X1 - 0.4f, 0, 0f) })
            {
                var basePos = basePos0 + Vector3.up * (Suelo + 3.4f);
                float x = basePos.x;
                P(PrimitiveType.Cylinder, basePos - transform.position, new Vector3(0.12f, 0.45f, 0.12f), madera, new Vector3(-20, 0, 0));
                P(PrimitiveType.Sphere, basePos + new Vector3(0, 0.55f, -0.15f) - transform.position, new Vector3(0.22f, 0.34f, 0.22f), llama, null, null, false);
                var l = new GameObject("Antorcha").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.transform.position = basePos + new Vector3(0, 0.7f, -0.6f);
                l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.22f); l.range = 8f; l.intensity = 3.2f;
                l.range = 11f; l.intensity = 3.6f;
                l.shadows = x == 300f ? LightShadows.Soft : LightShadows.None;
                antorchas.Add(l); base0.Add(l.intensity);
            }

            // polvo flotando en la luz
            var ps = new GameObject("Polvo").AddComponent<ParticleSystem>();
            ps.transform.SetParent(transform, false);
            ps.transform.position = new Vector3(300f, Suelo + 3f, -0.5f);
            var main = ps.main; main.startLifetime = 8f; main.startSpeed = 0.05f; main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.maxParticles = 400; main.startColor = new Color(1f, 0.85f, 0.7f, 0.35f); main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 45f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(38f, 6f, 15f);
            var no = ps.noise; no.enabled = true; no.strength = 0.08f; no.frequency = 0.3f;
            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.material = Mat(new Color(1f, 0.9f, 0.75f), 1.2f);
            ps.Play();

            // sonido ambiente de la guarida (viento grave, goteo)
            var clip = Sonido.Clip("amb_guarida");
            if (clip != null)
            {
                amb = gameObject.AddComponent<AudioSource>();
                amb.clip = clip; amb.loop = true; amb.volume = 0f; amb.spatialBlend = 0f;
                amb.Play();
            }
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < antorchas.Count; i++)
                if (antorchas[i] != null)
                    antorchas[i].intensity = base0[i] * (0.8f + 0.2f * Mathf.PerlinNoise(t * 6f, i * 3.1f) + 0.06f * Mathf.Sin(t * 23f + i));
            // entra con un fundido de 2 s (después lo gobierna el mezclador de Sonido)
            if (amb != null && fundido < 2f) { fundido += Time.deltaTime; amb.volume = 0.55f * Mathf.Clamp01(fundido / 2f); }
        }
    }
}
