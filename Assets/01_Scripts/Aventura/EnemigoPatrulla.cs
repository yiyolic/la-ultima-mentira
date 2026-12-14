using System.Collections;
using UnityEngine;

namespace LUM
{
    /// <summary>Bicho del precipicio: camina (o flota) de un lado a otro. Si lo pisas, muere; si te toca, pierdes un corazón.</summary>
    public class EnemigoPatrulla : MonoBehaviour
    {
        public float Rango = 2.5f, Velocidad = 1.4f;
        public bool Volador;
        public Vector3 Eje = Vector3.right;
        public float Radio = 0.55f, Alto = 1f;
        PersonajeEspacio pe;
        Vector3 origen;
        float fase;
        bool muerto;

        void Start()
        {
            origen = transform.position;
            pe = GetComponent<PersonajeEspacio>();
            fase = Random.value * 6f;
            if (pe != null) pe.Bucle(Volador ? "Flying_Idle" : "Walk");
        }

        void Update()
        {
            if (muerto) return;
            fase += Time.deltaTime;
            float x = Mathf.Sin(fase * Velocidad / Mathf.Max(0.5f, Rango)) * Rango;
            var antes = transform.position;
            var pos = origen + Eje.normalized * x + Vector3.up * (Volador ? Mathf.Sin(fase * 1.7f) * 0.9f : 0f);
            transform.position = pos;
            var paso = pos - antes; paso.y = 0;
            if (paso.sqrMagnitude > 0.0000005f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(paso.normalized + (Eje == Vector3.right ? new Vector3(0, 0, -0.3f) : Vector3.zero)), Time.deltaTime * 8f);

            var j = ControlJugador.I;
            if (j == null) return;
            var jp = j.transform.position;
            var centro = transform.position + Vector3.up * Alto * 0.5f;
            float dxp = new Vector2(jp.x - centro.x, jp.z - centro.z).magnitude;
            float pies = jp.y, cabezaBicho = transform.position.y + Alto;
            if (dxp < Radio + 0.35f && pies < cabezaBicho + 0.15f && pies + 1.7f > transform.position.y)
            {
                // ¿cae desde arriba? pisotón
                if (j.VelY < -0.5f && pies > cabezaBicho - 0.45f) { j.Rebote(9f); Matar(true); }
                else if (!j.Invencible && DirectorSaltos.I != null) DirectorSaltos.I.Herido(transform.position);
            }
        }

        /// <summary>Muere el bicho (pisotón o disparo).</summary>
        public void Matar(bool pisoton) { if (!muerto) StartCoroutine(Aplastado(pisoton)); }

        IEnumerator Aplastado(bool pisoton)
        {
            muerto = true;
            Sonido.Fx("muerte_alien", 0.9f);
            var f = Reparto.Buscar(GetComponent<PersonajeEspacio>() != null ? GetComponent<PersonajeEspacio>().Id : "");
            Proyectil.Salpicar(transform.position + Vector3.up * Alto * 0.5f, f != null ? f.Color : Color.white, 14, 0.7f);
            Aventura.D.Doblones += 5;
            if (DirectorSaltos.I != null) DirectorSaltos.I.Puntos(transform.position, "+5");
            if (pe != null) pe.Una("Death");
            var esc = transform.localScale;
            for (float t = 0; t < 1; t += Time.deltaTime / 0.35f) { transform.localScale = new Vector3(esc.x * (1 + t * 0.3f), esc.y * (1 - t * 0.85f), esc.z); yield return null; }
            Destroy(gameObject, 0.1f);
        }
    }
}
