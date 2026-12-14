using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// El león gigante de la puerta falsa del Abismo. Usa las mallas esculpidas de
    /// Resources/Aventura/Leon (torso, cabeza, melena, patas, mandíbula…) montadas en un esqueleto
    /// sencillo: caderas y rodillas que caminan, cola que se balancea, cabeza que sigue a su presa,
    /// mandíbula que se abre para rugir y morder. Mide unos 4 m hasta la melena.
    /// Si faltan las mallas, se arma con piezas básicas para no romper la escena.
    /// </summary>
    public class LeonGigante : MonoBehaviour
    {
        Transform cuerpo, torso, cabeza, melena, mandibula, cola;
        readonly List<Transform> caderas = new List<Transform>();
        readonly List<Transform> rodillas = new List<Transform>();
        readonly List<Transform> parpados = new List<Transform>();
        bool caminando;
        float boca, bocaObjetivo, fase, ultimoPaso;
        readonly List<Transform> pupilas = new List<Transform>();
        readonly List<Transform> orejas = new List<Transform>();
        // zarpazo: la pata delantera derecha deja de caminar y la mueve el ataque
        bool zarpa; Quaternion zarpaCadera = Quaternion.identity, zarpaRodilla = Quaternion.identity;
        float proxRespiro = 2f, velPaso = 6.5f;

        /// <summary>Cazando: pupilas dilatadas, cola nerviosa, orejas atrás.</summary>
        public bool Excitado;
        /// <summary>Caminar agachado, con la cabeza baja (acechando a la presa).</summary>
        public bool Acechando;
        Quaternion extraCabeza = Quaternion.identity;

        /// <summary>Si se asigna, la cabeza la sigue con la mirada.</summary>
        public Transform Mirar;

        public Vector3 CabezaPos => cabeza.TransformPoint(new Vector3(0, 0.1f, 0.6f));

        public static LeonGigante Crear(Vector3 pos, float yaw, float escala = 1f)
        {
            var go = new GameObject("LeonGigante");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * escala;
            var l = go.AddComponent<LeonGigante>();
            l.Construir();
            return l;
        }

        // ───────── piezas ─────────

        static Material Mat(Color c, float brillo = 0f, float suave = 0.2f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.color = c;
            m.SetFloat("_Smoothness", suave);
            if (brillo > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * brillo); }
            return m;
        }

        static Transform Vacio(string n, Transform padre, Vector3 pos)
        {
            var t = new GameObject(n).transform;
            t.SetParent(padre, false);
            t.localPosition = pos;
            return t;
        }

        static Transform P(PrimitiveType t, Transform padre, Vector3 pos, Vector3 esc, Material m, Vector3? rot = null)
        {
            var go = GameObject.CreatePrimitive(t);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot ?? Vector3.zero);
            go.transform.localScale = esc;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        static Mesh Malla(string nombre)
        {
            if (cache.TryGetValue(nombre, out var m) && m != null) return m;
            var go = Resources.Load<GameObject>("Aventura/Leon/" + nombre);
            var mf = go != null ? go.GetComponentInChildren<MeshFilter>() : null;
            m = mf != null ? mf.sharedMesh : null;
            cache[nombre] = m;
            return m;
        }

        /// <summary>Pone una malla esculpida como hija; devuelve false si no existe.</summary>
        static bool Pieza(string nombre, Transform padre, Vector3 pos, Material mat)
        {
            var mesh = Malla(nombre);
            if (mesh == null) return false;
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return true;
        }

        void Construir()
        {
            var pelaje = Mat(new Color(0.84f, 0.58f, 0.25f), 0f, 0.18f);
            var claro = Mat(new Color(0.96f, 0.84f, 0.6f), 0f, 0.15f);
            var melenaM = Mat(new Color(0.42f, 0.17f, 0.06f), 0f, 0.08f);
            var negro = Mat(new Color(0.07f, 0.05f, 0.04f), 0f, 0.65f);
            var dientes = Mat(new Color(0.97f, 0.95f, 0.88f), 0.05f, 0.75f);
            var garganta = Mat(new Color(0.38f, 0.03f, 0.05f), 0.1f);
            var lenguaM = Mat(new Color(0.86f, 0.33f, 0.4f), 0.05f, 0.5f);
            var ojoM = Mat(new Color(1f, 0.78f, 0.12f), 1.6f, 0.85f);
            var bigote = Mat(new Color(0.95f, 0.93f, 0.88f), 0.2f);

            cuerpo = Vacio("Cuerpo", transform, Vector3.zero);
            torso = Vacio("Torso", cuerpo, Vector3.zero);
            bool esculpido = Pieza("leon_torso", torso, Vector3.zero, pelaje);
            if (!esculpido)
            {
                P(PrimitiveType.Capsule, torso, new Vector3(0, 2.05f, -0.2f), new Vector3(1.75f, 1.95f, 1.6f), pelaje, new Vector3(90, 0, 0));
                P(PrimitiveType.Sphere, torso, new Vector3(0, 2.15f, 1.15f), new Vector3(1.85f, 1.95f, 1.8f), pelaje);
                P(PrimitiveType.Sphere, torso, new Vector3(0, 2.2f, -1.55f), new Vector3(1.6f, 1.6f, 1.4f), pelaje);
            }

            // patas: cadera → muslo; rodilla → pata y zarpa
            var patas = new[] { (new Vector3(0.58f, 1.95f, 1.2f), false), (new Vector3(-0.58f, 1.95f, 1.2f), false), (new Vector3(0.56f, 1.95f, -1.45f), true), (new Vector3(-0.56f, 1.95f, -1.45f), true) };
            foreach (var (p, trasera) in patas)
            {
                var cad = Vacio("Cadera", cuerpo, p);
                var rod = Vacio("Rodilla", cad, new Vector3(0, -0.95f, trasera ? -0.08f : 0.06f));
                if (!Pieza(trasera ? "leon_pata_sup_tras" : "leon_pata_sup", cad, Vector3.zero, pelaje))
                    P(PrimitiveType.Capsule, cad, new Vector3(0, -0.5f, 0), new Vector3(0.62f, 0.6f, 0.62f), pelaje);
                if (!Pieza("leon_pata_inf", rod, Vector3.zero, pelaje))
                {
                    P(PrimitiveType.Capsule, rod, new Vector3(0, -0.4f, 0.05f), new Vector3(0.46f, 0.5f, 0.46f), pelaje);
                    P(PrimitiveType.Sphere, rod, new Vector3(0, -0.92f, 0.18f), new Vector3(0.6f, 0.32f, 0.75f), claro);
                }
                for (int k = 0; k < 4; k++)   // garras
                    P(PrimitiveType.Sphere, rod, new Vector3(-0.2f + k * 0.133f, -1.0f, 0.6f), new Vector3(0.05f, 0.05f, 0.12f), dientes, new Vector3(25, 0, 0));
                caderas.Add(cad);
                rodillas.Add(rod);
            }

            // cola
            cola = Vacio("Cola", cuerpo, new Vector3(0, 2.55f, -2.1f));
            var seg = cola;
            for (int k = 0; k < 5; k++)
            {
                var s = Vacio("Seg", seg, k == 0 ? Vector3.zero : new Vector3(0, 0, -0.42f));
                s.localRotation = Quaternion.Euler(k == 0 ? 40f : -14f, 0, 0);
                P(PrimitiveType.Capsule, s, new Vector3(0, 0, -0.21f), new Vector3(0.15f - k * 0.012f, 0.27f, 0.15f - k * 0.012f), pelaje, new Vector3(90, 0, 0));
                seg = s;
            }
            if (!Pieza("leon_borla", seg, new Vector3(0, 0, -0.38f), melenaM))
                P(PrimitiveType.Sphere, seg, new Vector3(0, 0, -0.55f), new Vector3(0.36f, 0.36f, 0.52f), melenaM);

            // cabeza (pivote en la nuca)
            cabeza = Vacio("Cabeza", cuerpo, new Vector3(0, 3.05f, 2.05f));
            melena = Vacio("Melena", cabeza, Vector3.zero);
            if (!Pieza("leon_melena", melena, Vector3.zero, melenaM))
                P(PrimitiveType.Sphere, melena, new Vector3(0, 0.05f, -0.35f), new Vector3(2.5f, 2.6f, 1.9f), melenaM);
            if (!Pieza("leon_cabeza", cabeza, Vector3.zero, pelaje))
                P(PrimitiveType.Sphere, cabeza, new Vector3(0, 0.1f, 0.35f), new Vector3(1.35f, 1.3f, 1.3f), pelaje);
            Pieza("leon_hocico", cabeza, Vector3.zero, claro);
            if (!Pieza("leon_nariz", cabeza, Vector3.zero, negro))
                P(PrimitiveType.Sphere, cabeza, new Vector3(0, 0.02f, 1.22f), new Vector3(0.34f, 0.2f, 0.18f), negro);

            // ojos con pupila de gato, párpado para parpadear y ceja fruncida
            foreach (var lado in new[] { -1f, 1f })
            {
                var o = Vacio("Ojo", cabeza, new Vector3(lado * 0.31f, 0.24f, 0.93f));
                P(PrimitiveType.Sphere, o, Vector3.zero, new Vector3(0.24f, 0.18f, 0.18f), ojoM);
                pupilas.Add(P(PrimitiveType.Sphere, o, new Vector3(0, 0, 0.075f), new Vector3(0.06f, 0.15f, 0.05f), negro));
                parpados.Add(P(PrimitiveType.Sphere, o, new Vector3(0, 0.08f, 0.02f), new Vector3(0.27f, 0.05f, 0.21f), pelaje));
                P(PrimitiveType.Sphere, o, new Vector3(lado * 0.02f, 0.11f, 0.03f), new Vector3(0.3f, 0.06f, 0.14f), negro, new Vector3(0, 0, -lado * 14f));
            }

            // orejas redondas asomando por la melena (se echan atrás cuando caza)
            var orejaIn = Mat(new Color(0.55f, 0.3f, 0.25f), 0f, 0.2f);
            foreach (var lado in new[] { -1f, 1f })
            {
                var o = Vacio("Oreja", cabeza, new Vector3(lado * 0.55f, 0.72f, 0.45f));
                o.localRotation = Quaternion.Euler(-10f, 0, -lado * 20f);
                P(PrimitiveType.Sphere, o, new Vector3(0, 0.12f, 0), new Vector3(0.34f, 0.36f, 0.14f), pelaje);
                P(PrimitiveType.Sphere, o, new Vector3(0, 0.12f, 0.05f), new Vector3(0.22f, 0.24f, 0.06f), orejaIn);
                orejas.Add(o);
            }
            // morro más marcado: mejillas y barbilla claras
            foreach (var lado in new[] { -1f, 1f })
                P(PrimitiveType.Sphere, cabeza, new Vector3(lado * 0.2f, -0.18f, 1.02f), new Vector3(0.34f, 0.26f, 0.3f), claro);

            // bigotes
            foreach (var lado in new[] { -1f, 1f })
                for (int k = 0; k < 3; k++)
                {
                    var b = P(PrimitiveType.Cylinder, cabeza, new Vector3(lado * 0.48f, -0.2f - k * 0.05f, 1.02f), new Vector3(0.012f, 0.34f, 0.012f), bigote);
                    b.localRotation = Quaternion.Euler(0, lado * 20f, lado * (80f + (k - 1) * 9f));
                }

            // dientes de arriba y garganta
            foreach (var x in new[] { -0.2f, 0.2f })
                P(PrimitiveType.Capsule, cabeza, new Vector3(x, -0.43f, 1.04f), new Vector3(0.085f, 0.16f, 0.085f), dientes, new Vector3(-8, 0, 0));
            for (int k = -2; k <= 2; k++)
                P(PrimitiveType.Cube, cabeza, new Vector3(k * 0.075f, -0.36f, 1.1f), new Vector3(0.06f, 0.08f, 0.05f), dientes);
            P(PrimitiveType.Sphere, cabeza, new Vector3(0, -0.42f, 0.72f), new Vector3(0.6f, 0.34f, 0.7f), garganta);

            // mandíbula (pivote en la bisagra)
            mandibula = Vacio("Mandibula", cabeza, new Vector3(0, -0.38f, 0.5f));
            if (!Pieza("leon_mandibula", mandibula, Vector3.zero, claro))
                P(PrimitiveType.Sphere, mandibula, new Vector3(0, -0.08f, 0.42f), new Vector3(0.7f, 0.3f, 0.9f), claro);
            if (!Pieza("leon_lengua", mandibula, new Vector3(0, 0.01f, 0.02f), lenguaM))
                P(PrimitiveType.Sphere, mandibula, new Vector3(0, 0.02f, 0.4f), new Vector3(0.36f, 0.1f, 0.6f), lenguaM);
            foreach (var x in new[] { -0.17f, 0.17f })
                P(PrimitiveType.Capsule, mandibula, new Vector3(x, 0.1f, 0.66f), new Vector3(0.075f, 0.13f, 0.075f), dientes, new Vector3(8, 0, 0));
            for (int k = -2; k <= 2; k++)
                P(PrimitiveType.Cube, mandibula, new Vector3(k * 0.07f, 0.06f, 0.76f), new Vector3(0.05f, 0.07f, 0.05f), dientes);

            // los ojos brillan un poco en la oscuridad
            var luz = Vacio("LuzOjos", cabeza, new Vector3(0, 0.3f, 2.2f)).gameObject.AddComponent<Light>();
            luz.type = LightType.Point; luz.color = new Color(1f, 0.75f, 0.25f); luz.range = 2.2f; luz.intensity = 0.6f;
        }

        // ───────── animación ─────────

        void Update()
        {
            float dt = Time.deltaTime;
            fase += dt * (caminando ? velPaso : 1.4f);
            // patas: diagonales opuestas; la rodilla se dobla al adelantar la pata
            for (int i = 0; i < caderas.Count; i++)
            {
                float s = (i == 0 || i == 3) ? 1f : -1f;
                float ang = caminando ? Mathf.Sin(fase) * s * 26f : 0f;
                float rod = caminando ? Mathf.Max(0f, Mathf.Cos(fase) * s) * (i < 2 ? -38f : 38f) : 0f;
                if (zarpa && i == 0)
                {
                    caderas[i].localRotation = Quaternion.Slerp(caderas[i].localRotation, zarpaCadera, dt * 30f);
                    rodillas[i].localRotation = Quaternion.Slerp(rodillas[i].localRotation, zarpaRodilla, dt * 30f);
                    continue;
                }
                caderas[i].localRotation = Quaternion.Slerp(caderas[i].localRotation, Quaternion.Euler(ang, 0, 0), dt * 12f);
                rodillas[i].localRotation = Quaternion.Slerp(rodillas[i].localRotation, Quaternion.Euler(rod, 0, 0), dt * 12f);
            }
            float f = Mathf.Repeat(fase, Mathf.PI);
            if (caminando && f < ultimoPaso) Sonido.Fx3D("leon_paso", transform.position, Acechando ? 0.45f : 0.8f, Random.Range(0.9f, 1.05f), 30f);   // ¡PUM! en cada paso
            ultimoPaso = f;

            // respiración y balanceo
            float resp = Mathf.Sin(Time.time * 1.6f);
            if (!agazapado) cuerpo.localPosition = Vector3.Lerp(cuerpo.localPosition, new Vector3(0, (caminando ? Mathf.Abs(Mathf.Sin(fase)) * 0.1f : 0f) - (Acechando ? 0.35f : 0f), 0), dt * 8f);
            torso.localScale = new Vector3(1f + resp * 0.012f, 1f + resp * 0.018f, 1f);
            if (!erizado) melena.localScale = Vector3.one * (1f + Mathf.Sin(fase * 2f) * (caminando ? 0.015f : 0.006f));
            float nervio = Excitado ? 2.6f : 1f;
            cola.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f * nervio) * 8f + (Excitado ? -10f : 0f), Mathf.Sin(Time.time * 1.7f * nervio) * (Excitado ? 40f : 32f), 0);
            // pupilas: rendijas tranquilo, redondas y enormes cazando
            foreach (var pu in pupilas) pu.localScale = Vector3.Lerp(pu.localScale, Excitado ? new Vector3(0.13f, 0.15f, 0.05f) : new Vector3(0.06f, 0.15f, 0.05f), dt * 4f);
            // orejas: atrás cuando caza, y un tic de vez en cuando
            float tic = Mathf.Repeat(Time.time, 4.3f) < 0.12f ? 12f : 0f;
            for (int i = 0; i < orejas.Count; i++)
            {
                float lado = i == 0 ? -1f : 1f;
                orejas[i].localRotation = Quaternion.Slerp(orejas[i].localRotation, Quaternion.Euler((Excitado ? 35f : -10f) + tic, 0, -lado * (Excitado ? 45f : 20f)), dt * 6f);
            }
            // respira (se oye en la oscuridad) cuando no hace nada
            proxRespiro -= dt;
            if (proxRespiro <= 0f && !caminando && bocaObjetivo < 0.5f)
            {
                proxRespiro = Random.Range(3.5f, 6f);
                Sonido.Fx3D(Excitado ? "leon_resoplido" : "leon_respira", CabezaPos, 0.6f, Random.Range(0.9f, 1.05f), 25f);
            }

            // la cabeza sigue a la presa
            var mirar = Quaternion.identity;
            if (Mirar != null)
            {
                var dir = transform.InverseTransformDirection(Mirar.position + Vector3.up * 0.9f - cabeza.position);
                float yaw = Mathf.Clamp(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, -35f, 35f);
                float pitch = Mathf.Clamp(-Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg, -10f, 40f);
                mirar = Quaternion.Euler(pitch + (Acechando ? 10f : 0f), yaw, Excitado ? Mathf.Sin(Time.time * 2.3f) * 6f : 0f);
            }
            cabeza.localRotation = Quaternion.Slerp(cabeza.localRotation, mirar * extraCabeza, dt * 10f);

            // boca y parpadeo
            boca = Mathf.Lerp(boca, bocaObjetivo, dt * 14f);
            mandibula.localRotation = Quaternion.Euler(boca * 46f, 0, 0);
            bool cierra = Mathf.Repeat(Time.time, 3.7f) < 0.13f;
            foreach (var p in parpados) p.localPosition = new Vector3(0, cierra ? 0f : 0.08f, 0.02f);
        }

        bool agazapado, erizado;

        public IEnumerator Caminar(Vector3 destino, float velocidad)
        {
            caminando = true;
            destino.y = transform.position.y;
            while (true)
            {
                var d = destino - transform.position; d.y = 0;
                if (d.magnitude < 0.05f) break;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 4f);
                transform.position += d.normalized * Mathf.Min(d.magnitude, velocidad * Time.deltaTime);
                yield return null;
            }
            caminando = false;
        }

        public IEnumerator Rugir(float dur = 1.8f)
        {
            Sonido.Fx("leon_rugido", 1f);
            bocaObjetivo = 1f;
            erizado = true;
            StartCoroutine(Aliento());
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = t / dur;
                extraCabeza = Quaternion.Euler(-20f * Mathf.Sin(k * Mathf.PI) + Mathf.Sin(t * 30f) * 3f, Mathf.Sin(t * 9f) * 7f, Mathf.Sin(t * 6f) * 4f);
                melena.localScale = Vector3.one * (1.05f + Mathf.Sin(t * 40f) * 0.02f);   // se le eriza la melena
                yield return null;
            }
            erizado = false;
            extraCabeza = Quaternion.identity;
            bocaObjetivo = 0.15f;
        }

        /// <summary>Vaho translúcido que sale de la boca al rugir (se desvanece y no tapa la cara).</summary>
        IEnumerator Aliento()
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.SetFloat("_Surface", 1f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            var nubes = new List<Transform>();
            var vel = new List<Vector3>();
            var nacio = new List<float>();
            var mats = new List<Material>();
            for (float t = 0; t < 1.6f; t += Time.deltaTime)
            {
                if (t < 1.1f && Random.value < 0.3f)
                {
                    var n = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(n.GetComponent<Collider>());
                    var m = new Material(mat);
                    n.GetComponent<Renderer>().sharedMaterial = m;
                    n.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    n.transform.position = cabeza.TransformPoint(new Vector3(Random.Range(-0.1f, 0.1f), -0.45f, 1.25f));
                    n.transform.localScale = Vector3.one * 0.08f;
                    nubes.Add(n.transform); mats.Add(m); nacio.Add(t);
                    // sale hacia delante y abajo, abriéndose hacia los lados (no hacia la cámara de la cara)
                    vel.Add(cabeza.TransformDirection(new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(-0.6f, -0.1f), 1f)).normalized * Random.Range(1.8f, 3f));
                }
                for (int i = 0; i < nubes.Count; i++)
                {
                    float vida = (t - nacio[i]) / 0.8f;
                    nubes[i].position += vel[i] * Time.deltaTime;
                    nubes[i].localScale = Vector3.one * Mathf.Lerp(0.08f, 0.45f, Mathf.Clamp01(vida));
                    var c = new Color(0.92f, 0.9f, 0.88f, 0.28f * Mathf.Clamp01(1f - vida));
                    mats[i].SetColor("_BaseColor", c);
                }
                yield return null;
            }
            foreach (var n in nubes) Destroy(n.gameObject);
        }

        /// <summary>Se agazapa, salta hacia la presa con la boca abierta y la cierra de golpe.</summary>
        public IEnumerator SaltarYMorder(Vector3 presa, float distanciaFinal = 3.0f)
        {
            bocaObjetivo = 1f;
            var ini = transform.position;
            var dir = presa - ini; dir.y = 0;
            var fin = presa - dir.normalized * distanciaFinal; fin.y = ini.y;
            agazapado = true;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.3f)
            {
                cuerpo.localPosition = Vector3.down * 0.4f * k;
                extraCabeza = Quaternion.Euler(12f * k, 0, 0);
                yield return null;
            }
            caminando = true;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.5f)
            {
                transform.position = Vector3.Lerp(ini, fin, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.6f;
                cuerpo.localPosition = Vector3.down * 0.4f * (1f - k);
                cuerpo.localRotation = Quaternion.Euler(Mathf.Lerp(-18f, 12f, k), 0, 0);
                extraCabeza = Quaternion.Euler(Mathf.Lerp(0f, 28f, k), 0, 0);
                yield return null;
            }
            agazapado = false;
            transform.position = fin;
            cuerpo.localRotation = Quaternion.identity;
            caminando = false;
            bocaObjetivo = 0f;
            boca = 0.05f;   // ¡ÑAC!
            Sonido.Fx("leon_mordisco", 1f);
        }

        /// <summary>Se relame y sacude la melena después de comer.</summary>
        public IEnumerator Relamerse()
        {
            bocaObjetivo = 0.35f;
            for (float t = 0; t < 1.3f; t += Time.deltaTime)
            {
                extraCabeza = Quaternion.Euler(-6f, Mathf.Sin(t * 14f) * 12f, Mathf.Sin(t * 14f) * 6f);
                yield return null;
            }
            extraCabeza = Quaternion.identity;
            bocaObjetivo = 0.1f;
        }

        public void AbrirBoca(float cuanto) => bocaObjetivo = Mathf.Clamp01(cuanto);

        // ───────── caza ─────────

        /// <summary>Un paso (un fotograma) hacia la presa. Llamar cada fotograma; <see cref="Detener"/> al acabar.</summary>
        public void Paso(Vector3 hacia, float velocidad, Vector2 minXZ, Vector2 maxXZ)
        {
            caminando = true;
            velPaso = Mathf.Lerp(5f, 10f, Mathf.InverseLerp(2f, 7f, velocidad));
            var d = hacia - transform.position; d.y = 0;
            if (d.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 5f);
            // avanza hacia donde mira (gira en curva, como un animal grande)
            var p = transform.position + transform.forward * velocidad * Time.deltaTime * Mathf.Clamp01(Vector3.Dot(transform.forward, d.normalized) + 0.35f);
            // rodea los obstáculos (columnas de la guarida) en vez de atravesarlos
            foreach (var o in Evitar)
            {
                var dd = new Vector2(p.x - o.x, p.z - o.z);
                if (dd.magnitude < o.w && dd.sqrMagnitude > 0.0001f)
                {
                    var fuera = dd.normalized * o.w;
                    p.x = o.x + fuera.x; p.z = o.z + fuera.y;
                }
            }
            p.x = Mathf.Clamp(p.x, minXZ.x, maxXZ.x);
            p.z = Mathf.Clamp(p.z, minXZ.y, maxXZ.y);
            transform.position = p;
        }

        public void Detener() { caminando = false; }

        /// <summary>Obstáculos que el león rodea al perseguir: (x, y, z, radio).</summary>
        public static readonly List<Vector4> Evitar = new List<Vector4>();

        /// <summary>Se gira deprisa hacia un punto.</summary>
        public IEnumerator Encarar(Vector3 punto, float dur = 0.35f)
        {
            var d = punto - transform.position; d.y = 0;
            if (d.sqrMagnitude < 0.01f) yield break;
            var ini = transform.rotation; var fin = Quaternion.LookRotation(d);
            caminando = true;
            for (float t = 0; t < dur; t += Time.deltaTime) { transform.rotation = Quaternion.Slerp(ini, fin, t / dur); yield return null; }
            transform.rotation = fin;
            caminando = false;
        }

        /// <summary>
        /// Zarpazo con la pata delantera: se apoya atrás, levanta la zarpa y barre de fuera hacia dentro.
        /// <paramref name="alGolpear"/> se llama justo en el impacto (para lanzar a la víctima).
        /// </summary>
        public IEnumerator Zarpazo(System.Action alGolpear)
        {
            caminando = false;
            zarpa = true;
            Sonido.Fx3D("leon_grunido", CabezaPos, 0.7f, 1.15f, 25f);
            // carga: se echa atrás, levanta la pata hacia fuera
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.28f)
            {
                float e = Mathf.SmoothStep(0, 1, k);
                cuerpo.localRotation = Quaternion.Euler(-10f * e, 0, 6f * e);
                zarpaCadera = Quaternion.Euler(0, 45f * e, 0) * Quaternion.Euler(-80f * e, 0, 0);
                zarpaRodilla = Quaternion.Euler(-50f * e, 0, 0);
                extraCabeza = Quaternion.Euler(-8f * e, 12f * e, 0);
                bocaObjetivo = 0.45f * e;
                yield return null;
            }
            // ¡ZAS! barre hacia dentro
            Sonido.Fx3D("leon_zarpazo", CabezaPos, 1f, Random.Range(0.9f, 1.1f), 30f);
            bool golpeo = false;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.16f)
            {
                float e = Mathf.SmoothStep(0, 1, k);
                cuerpo.localRotation = Quaternion.Euler(Mathf.Lerp(-10f, 6f, e), 0, Mathf.Lerp(6f, -8f, e));
                zarpaCadera = Quaternion.Euler(0, Mathf.Lerp(45f, -55f, e), 0) * Quaternion.Euler(Mathf.Lerp(-80f, -62f, e), 0, 0);
                zarpaRodilla = Quaternion.Euler(Mathf.Lerp(-50f, -5f, e), 0, 0);
                extraCabeza = Quaternion.Euler(Mathf.Lerp(-8f, 10f, e), Mathf.Lerp(12f, -10f, e), 0);
                if (!golpeo && k > 0.55f) { golpeo = true; alGolpear?.Invoke(); }
                yield return null;
            }
            if (!golpeo) alGolpear?.Invoke();
            yield return new WaitForSeconds(0.15f);
            // baja la pata
            var c0 = cuerpo.localRotation; var z0 = zarpaCadera; var r0 = zarpaRodilla;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.3f)
            {
                cuerpo.localRotation = Quaternion.Slerp(c0, Quaternion.identity, k);
                zarpaCadera = Quaternion.Slerp(z0, Quaternion.identity, k);
                zarpaRodilla = Quaternion.Slerp(r0, Quaternion.identity, k);
                extraCabeza = Quaternion.Slerp(extraCabeza, Quaternion.identity, k);
                yield return null;
            }
            cuerpo.localRotation = Quaternion.identity;
            zarpa = false;
            bocaObjetivo = 0.1f;
        }

        /// <summary>Juega con su presa: ladea la cabeza, ronronea y menea la cola, como un gato con un ratón.</summary>
        public IEnumerator Juguetear(float dur)
        {
            caminando = false;
            Sonido.Fx3D("leon_ronroneo", CabezaPos, 0.8f, 1f, 25f);
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                extraCabeza = Quaternion.Euler(Mathf.Sin(t * 2f) * 6f, 0, Mathf.Sin(t * 3f) * 22f);
                bocaObjetivo = 0.15f + Mathf.Max(0, Mathf.Sin(t * 5f)) * 0.15f;
                yield return null;
            }
            extraCabeza = Quaternion.identity;
            bocaObjetivo = 0.1f;
        }

        /// <summary>Antes de saltar: se agacha y menea las ancas (como un gato antes de cazar).</summary>
        public IEnumerator Menear(float dur)
        {
            caminando = false;
            agazapado = true;
            Sonido.Fx3D("leon_grunido", CabezaPos, 1f, 0.9f, 30f);
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 0.3f);
                cuerpo.localPosition = Vector3.down * 0.55f * k;
                cuerpo.localRotation = Quaternion.Euler(8f * k, Mathf.Sin(t * 16f) * 5f * k, Mathf.Sin(t * 16f) * 4f * k);
                extraCabeza = Quaternion.Euler(14f * k, -Mathf.Sin(t * 16f) * 4f * k, 0);
                bocaObjetivo = 0.2f;
                yield return null;
            }
            cuerpo.localRotation = Quaternion.identity;
            agazapado = false;
        }
    }
}
