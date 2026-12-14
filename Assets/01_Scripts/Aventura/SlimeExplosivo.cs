using System.Collections;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Slime explosivo: si te acercas, avisa (se hincha, parpadea en rojo y pita) y revienta.
    /// Si te pilla la explosión pierdes un corazón y sales despedido. Se puede pisar o disparar antes.
    /// </summary>
    public class SlimeExplosivo : MonoBehaviour
    {
        public float RadioAviso = 3.4f, RadioExplosion = 2.6f, Aviso = 1.1f;
        PersonajeEspacio pe;
        Light luz;
        bool armado, muerto;
        Vector3 escala, origen;
        float fase;

        void Start()
        {
            pe = GetComponent<PersonajeEspacio>();
            escala = transform.localScale;
            origen = transform.position;
            luz = new GameObject("Brillo").AddComponent<Light>();
            luz.transform.SetParent(transform, false);
            luz.transform.localPosition = Vector3.up * 0.6f;
            luz.type = LightType.Point; luz.range = 3f; luz.intensity = 1.2f; luz.color = new Color(0.5f, 1f, 0.4f);
            fase = Random.value * 5f;
        }

        void Update()
        {
            if (muerto) return;
            var j = ControlJugador.I;
            if (!armado)
            {
                // se balancea en su sitio
                fase += Time.deltaTime;
                transform.position = origen + Vector3.right * Mathf.Sin(fase * 1.3f) * 0.4f;
                if (j != null && Vector3.Distance(j.transform.position, transform.position) < RadioAviso) StartCoroutine(Explotar());
                else Pisoton(j);
            }
        }

        void Pisoton(ControlJugador j)
        {
            if (j == null) return;
            var d = j.transform.position - transform.position;
            var hz = d; hz.y = 0;
            if (hz.magnitude < 0.75f && d.y > 0.3f && d.y < 1.3f && j.VelY < -0.5f) Morir(true);
        }

        IEnumerator Explotar()
        {
            armado = true;
            Sonido.Fx("acusacion", 0.6f, 1.6f);
            if (pe != null) pe.Una("HitReact");
            // aviso: parpadea en rojo y se hincha
            for (float t = 0; t < Aviso && !muerto; t += Time.deltaTime)
            {
                float k = t / Aviso;
                bool on = Mathf.Repeat(t * (4f + 10f * k), 1f) > 0.5f;
                luz.color = on ? new Color(1f, 0.15f, 0.1f) : new Color(1f, 0.8f, 0.2f);
                luz.intensity = 2f + 6f * k;
                transform.localScale = escala * (1f + 0.45f * k + (on ? 0.05f : 0f));
                yield return null;
            }
            if (muerto) yield break;
            Estallido(transform.position + Vector3.up * 0.5f, RadioExplosion);
            var j = ControlJugador.I;
            if (j != null)
            {
                var d = j.transform.position + Vector3.up * 0.8f - (transform.position + Vector3.up * 0.4f);
                if (d.magnitude < RadioExplosion && !j.Invencible)
                {
                    if (DirectorSaltos.I != null) DirectorSaltos.I.Herido(transform.position);
                    var dir = d; dir.y = 0; if (ControlJugador.I.Tipo == ControlJugador.Modo.Lateral) dir.z = 0; if (dir.sqrMagnitude < 0.01f) dir = Vector3.right;
                    j.Empujar(dir.normalized * 9f + Vector3.up * 9f);
                }
            }
            muerto = true;
            Destroy(gameObject);
        }

        /// <summary>Muere sin hacer daño (pisado o de un disparo).</summary>
        public void Morir(bool pisado)
        {
            if (muerto) return;
            muerto = true;
            StopAllCoroutines();
            if (pisado && ControlJugador.I != null) ControlJugador.I.Rebote(9f);
            Sonido.Fx("muerte_alien", 0.8f, 1.3f);
            Aventura.D.Doblones += 3;
            Estallido(transform.position + Vector3.up * 0.4f, 0.8f);
            Destroy(gameObject);
        }

        public static void Estallido(Vector3 pos, float radio)
        {
            Sonido.Fx("canon", 0.7f, 1.4f);
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = pos;
            var m = Kit.Lit(new Color(1f, 0.5f, 0.15f), 0.3f, 0f);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(6f, 2.5f, 0.6f));
            go.GetComponent<Renderer>().sharedMaterial = m;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.2f); l.range = radio * 3f; l.intensity = 8f;
            go.AddComponent<Onda>().Radio = radio;
        }

        class Onda : MonoBehaviour
        {
            public float Radio = 2f;
            float t;
            void Update()
            {
                t += Time.deltaTime / 0.35f;
                transform.localScale = Vector3.one * Radio * 2f * Mathf.Clamp01(t);
                var l = GetComponent<Light>(); if (l != null) l.intensity = 8f * (1f - t);
                if (t >= 1f) Destroy(gameObject);
            }
        }
    }
}
