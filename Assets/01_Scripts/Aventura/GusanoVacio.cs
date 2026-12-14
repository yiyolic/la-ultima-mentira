using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// El Gusano del Vacío: a mitad del precipicio sale del abismo por detrás y te persigue volando por encima de los huecos.
    /// Si te alcanza, te atrapa con las fauces, te sacude y te lanza al vacío (muerte en el acto).
    /// Se rinde cuando llegas a cierto punto: se vuelve a hundir en la oscuridad con un rugido.
    /// </summary>
    public class GusanoVacio : MonoBehaviour
    {
        public float Velocidad = 4f;
        public System.Action AlAtrapar;
        public bool Activo = true;

        Transform cabeza, mandibula, mandibulaSup;
        readonly List<Transform> segmentos = new List<Transform>();
        readonly List<Vector3> rastro = new List<Vector3>();
        AudioSource retumbo;
        float fase, tiempo;
        bool atrapando;
        Material ojosM;

        public Vector3 Boca => cabeza.TransformPoint(new Vector3(0, -0.1f, 1.2f));
        public float X => cabeza.position.x;

        static Material Mat(Color c, float brillo = 0f, float suave = 0.35f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.color = c; m.SetFloat("_Smoothness", suave);
            if (brillo > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * brillo); }
            return m;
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

        public static GusanoVacio Crear(Vector3 pos)
        {
            var go = new GameObject("GusanoVacio");
            go.transform.position = pos;
            var g = go.AddComponent<GusanoVacio>();
            g.Construir(pos);
            return g;
        }

        void Construir(Vector3 pos)
        {
            var piel = Mat(new Color(0.22f, 0.08f, 0.3f), 0f, 0.55f);
            var placas = Mat(new Color(0.12f, 0.05f, 0.18f), 0f, 0.7f);
            var brillo = Mat(new Color(0.9f, 0.2f, 1f), 2.2f);
            var diente = Mat(new Color(0.95f, 0.93f, 0.85f), 0.1f, 0.8f);
            var boca = Mat(new Color(0.5f, 0.02f, 0.1f), 0.6f);
            ojosM = Mat(new Color(1f, 0.25f, 0.1f), 4f);

            // cabeza: mira hacia +x (hacia ti)
            cabeza = new GameObject("Cabeza").transform;
            cabeza.SetParent(transform, false);
            cabeza.position = pos;
            P(PrimitiveType.Sphere, cabeza, Vector3.zero, new Vector3(2.4f, 2.2f, 2.6f), piel);
            P(PrimitiveType.Sphere, cabeza, new Vector3(0, 0.55f, -0.2f), new Vector3(2f, 1.2f, 2.2f), placas);
            // cuernos-antenas brillantes
            foreach (var s in new[] { -1f, 1f })
            {
                var a = P(PrimitiveType.Capsule, cabeza, new Vector3(s * 0.6f, 1.2f, -0.3f), new Vector3(0.14f, 0.6f, 0.14f), placas, new Vector3(-35, 0, s * -25));
                P(PrimitiveType.Sphere, a, new Vector3(0, 1.1f, 0), Vector3.one * 1.6f, brillo);
            }
            // cuatro ojos rojos
            foreach (var (x, y) in new[] { (-0.5f, 0.35f), (0.5f, 0.35f), (-0.3f, 0.7f), (0.3f, 0.7f) })
                P(PrimitiveType.Sphere, cabeza, new Vector3(x, y, 1.05f), Vector3.one * (y > 0.5f ? 0.2f : 0.3f), ojosM);
            // fauces: mandíbula de arriba y de abajo con dientes, garganta brillante
            mandibulaSup = new GameObject("FauceSup").transform; mandibulaSup.SetParent(cabeza, false); mandibulaSup.localPosition = new Vector3(0, 0f, 0.8f);
            mandibula = new GameObject("FauceInf").transform; mandibula.SetParent(cabeza, false); mandibula.localPosition = new Vector3(0, -0.2f, 0.8f);
            P(PrimitiveType.Sphere, mandibulaSup, new Vector3(0, 0.05f, 0.45f), new Vector3(1.8f, 0.6f, 1.3f), piel);
            P(PrimitiveType.Sphere, mandibula, new Vector3(0, -0.15f, 0.45f), new Vector3(1.7f, 0.55f, 1.3f), piel);
            P(PrimitiveType.Sphere, cabeza, new Vector3(0, -0.1f, 0.9f), new Vector3(1.3f, 0.8f, 0.6f), boca);
            for (int i = 0; i < 7; i++)
            {
                float x = -0.7f + i * 0.233f;
                P(PrimitiveType.Capsule, mandibulaSup, new Vector3(x, -0.25f, 0.85f + Mathf.Abs(x) * -0.3f), new Vector3(0.09f, 0.18f, 0.09f), diente, new Vector3(180, 0, 0));
                P(PrimitiveType.Capsule, mandibula, new Vector3(x, 0.1f, 0.85f + Mathf.Abs(x) * -0.3f), new Vector3(0.08f, 0.15f, 0.08f), diente);
            }
            var luz = new GameObject("LuzBoca").AddComponent<Light>();
            luz.transform.SetParent(cabeza, false); luz.transform.localPosition = new Vector3(0, 0, 2f);
            luz.type = LightType.Point; luz.color = new Color(1f, 0.3f, 0.6f); luz.range = 7f; luz.intensity = 4f;

            // cuerpo: anillos que siguen el rastro de la cabeza
            for (int i = 0; i < 16; i++)
            {
                var sg = new GameObject("Segmento").transform;
                sg.SetParent(transform, false);
                sg.position = pos + Vector3.left * (i + 1) * 1.2f + Vector3.down * i * 0.5f;
                float r = Mathf.Lerp(2f, 0.9f, i / 15f);
                P(PrimitiveType.Sphere, sg, Vector3.zero, Vector3.one * r, piel);
                P(PrimitiveType.Sphere, sg, new Vector3(0, r * 0.35f, 0), new Vector3(r * 0.9f, r * 0.45f, r * 0.95f), placas);
                if (i % 2 == 0) P(PrimitiveType.Sphere, sg, new Vector3(0, r * 0.55f, 0), Vector3.one * r * 0.2f, brillo);
                segmentos.Add(sg);
            }
            for (int i = 0; i < 200; i++) rastro.Add(pos + Vector3.left * i * 0.12f + Vector3.down * i * 0.05f);

            // retumbo constante (sube cuanto más cerca está)
            var clip = Sonido.Clip("gusano_retumbo");
            if (clip != null)
            {
                retumbo = gameObject.AddComponent<AudioSource>();
                retumbo.clip = clip; retumbo.loop = true; retumbo.volume = 0f; retumbo.spatialBlend = 0f;
                retumbo.Play();
            }
        }

        /// <summary>Sale del vacío con un rugido.</summary>
        public IEnumerator Emerger(Vector3 hasta, float dur = 1.6f)
        {
            Sonido.Fx("leon_rugido", 1f, 0.6f);
            var ini = cabeza.position;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / dur);
                Mover(Vector3.Lerp(ini, hasta, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2f);
                AbrirBoca(0.5f + Mathf.Sin(t * 20f) * 0.3f);
                yield return null;
            }
        }

        void AbrirBoca(float k)
        {
            k = Mathf.Clamp01(k);
            mandibulaSup.localRotation = Quaternion.Euler(-35f * k, 0, 0);
            mandibula.localRotation = Quaternion.Euler(45f * k, 0, 0);
        }

        /// <summary>Lleva la cabeza a un punto, mirando hacia donde va, y arrastra el cuerpo detrás.</summary>
        void Mover(Vector3 p)
        {
            var antes = cabeza.position;
            cabeza.position = p;
            var d = p - antes;
            var mirar = d.sqrMagnitude > 0.0001f ? d : Vector3.right;
            mirar.z = 0;
            if (mirar.sqrMagnitude > 0.0001f) cabeza.rotation = Quaternion.Slerp(cabeza.rotation, Quaternion.LookRotation(mirar.normalized + new Vector3(0, 0, -0.25f)), Time.deltaTime * 6f);
            if ((rastro[0] - p).sqrMagnitude > 0.01f) { rastro.Insert(0, p); if (rastro.Count > 400) rastro.RemoveAt(rastro.Count - 1); }
            // cada anillo se coloca a una distancia fija a lo largo del rastro
            float sep = 1.25f, acumulado = 0f; int idx = 0;
            for (int i = 0; i < segmentos.Count; i++)
            {
                float objetivo = sep * (i + 1);
                while (idx < rastro.Count - 1 && acumulado + Vector3.Distance(rastro[idx], rastro[idx + 1]) < objetivo)
                { acumulado += Vector3.Distance(rastro[idx], rastro[idx + 1]); idx++; }
                var pos = rastro[Mathf.Min(idx, rastro.Count - 1)];
                pos += Vector3.up * Mathf.Sin(fase * 3f - i * 0.6f) * 0.15f;
                segmentos[i].position = Vector3.Lerp(segmentos[i].position, pos, Time.deltaTime * 15f);
                var haciaAtras = (i == 0 ? cabeza.position : segmentos[i - 1].position) - segmentos[i].position;
                if (haciaAtras.sqrMagnitude > 0.001f) segmentos[i].rotation = Quaternion.LookRotation(haciaAtras);
            }
        }

        void Update()
        {
            fase += Time.deltaTime;
            if (!Activo || atrapando) return;
            var j = ControlJugador.I; if (j == null) return;
            tiempo += Time.deltaTime;
            var objetivo = j.transform.position + Vector3.up * 1.2f;
            var c = cabeza.position;
            float dx = objetivo.x - c.x;
            // cada vez más rápido; si te alejas mucho, acelera para no perderte (más tensión)
            float v = Mathf.Min(Velocidad + tiempo * 0.05f, 5.4f);
            if (dx > 20f) v = 7.5f;
            var nueva = new Vector3(c.x + Mathf.Min(v * Time.deltaTime, Mathf.Max(0f, dx)), Mathf.MoveTowards(c.y, objetivo.y + Mathf.Sin(fase * 2.2f) * 0.8f, 3.5f * Time.deltaTime), 0);
            Mover(nueva);
            AbrirBoca(dx < 5f ? 0.9f : 0.25f + Mathf.Sin(fase * 4f) * 0.15f);
            ojosM.SetColor("_EmissionColor", new Color(1f, 0.25f, 0.1f) * (3f + Mathf.Sin(fase * 10f) * 1.5f));
            if (retumbo != null) retumbo.volume = Mathf.Lerp(retumbo.volume, Mathf.Clamp01(1.2f - dx / 18f) * 0.9f, Time.deltaTime * 3f);
            if (Random.value < Time.deltaTime * 0.25f) Sonido.Fx("leon_grunido", 0.8f, 0.55f);
            // ¡te alcanza!
            if (Mathf.Abs(dx) < 1.4f && Mathf.Abs(objetivo.y - c.y) < 2f) { atrapando = true; AlAtrapar?.Invoke(); }
        }

        /// <summary>Te atrapa con las fauces, te sacude y te lanza al vacío.</summary>
        public IEnumerator Atrapar(Transform victima)
        {
            atrapando = true;
            var cc = victima.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            Sonido.Fx("leon_mordisco", 1f, 0.7f);
            AbrirBoca(0.1f);
            // la sujeta en la boca y la sacude
            for (float t = 0; t < 1.1f; t += Time.deltaTime)
            {
                var c = cabeza.position;
                Mover(c + new Vector3(Mathf.Sin(t * 25f) * 0.06f, Mathf.Sin(t * 18f) * 0.1f + 0.6f * Time.deltaTime * 3f, 0));
                victima.position = Boca + Vector3.down * 0.8f;
                victima.rotation = Quaternion.Euler(Mathf.Sin(t * 30f) * 25f, 90f, Mathf.Sin(t * 22f) * 35f);
                yield return null;
            }
            // ¡y la lanza hacia abajo, al vacío!
            Sonido.Fx("leon_rugido", 1f, 0.55f);
            AbrirBoca(1f);
            var vel = new Vector3(4f, 9f, 0);
            for (float t = 0; t < 2.2f; t += Time.deltaTime)
            {
                vel += Vector3.down * 20f * Time.deltaTime;
                victima.position += vel * Time.deltaTime;
                victima.Rotate(new Vector3(400f, 0, 250f) * Time.deltaTime, Space.World);
                Mover(cabeza.position + Vector3.up * 1.5f * Time.deltaTime);
                yield return null;
            }
        }

        /// <summary>Se rinde: ruge y se hunde de vuelta en el vacío.</summary>
        public IEnumerator Hundirse()
        {
            Activo = false;
            Sonido.Fx("leon_rugido", 0.9f, 0.5f);
            var ini = cabeza.position;
            for (float t = 0; t < 2.5f; t += Time.deltaTime)
            {
                AbrirBoca(0.6f + Mathf.Sin(t * 15f) * 0.3f);
                Mover(ini + new Vector3(t * 1.5f, -t * t * 3.5f, 0));
                if (retumbo != null) retumbo.volume = Mathf.Lerp(retumbo.volume, 0f, Time.deltaTime * 2f);
                yield return null;
            }
            Destroy(gameObject);
        }

        /// <summary>Lo coloca de nuevo detrás de ti (si reapareces en un punto de control).</summary>
        public void Recolocar(Vector3 p)
        {
            cabeza.position = p;
            for (int i = 0; i < rastro.Count; i++) rastro[i] = p + Vector3.left * i * 0.12f + Vector3.down * i * 0.05f;
            foreach (var sg in segmentos) sg.position = p + Vector3.down * 3f;
            atrapando = false;
            tiempo = 0f;
        }
    }
}
