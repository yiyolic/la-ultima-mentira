using System.Collections;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Bruto de empuje: patrulla y, si te acercas, levanta el puño (aviso) y te lanza por los aires.
    /// No quita vida… pero puede tirarte a unos pinchos o al vacío.
    /// </summary>
    public class Empujador : MonoBehaviour
    {
        public float Rango = 2f, Velocidad = 1.2f, Alcance = 1.9f, Fuerza = 13f;
        /// <summary>Dirección de la patrulla (en 3D puede ir en cualquier dirección horizontal).</summary>
        public Vector3 Eje = Vector3.right;
        PersonajeEspacio pe;
        Vector3 origen;
        float fase, enfriar;
        bool golpeando;
        int vida = 3;

        void Start()
        {
            pe = GetComponent<PersonajeEspacio>();
            origen = transform.position;
            fase = Random.value * 6f;
            if (pe != null) pe.Bucle("Walk");
        }

        void Update()
        {
            if (golpeando) return;
            enfriar -= Time.deltaTime;
            var j = ControlJugador.I;
            if (j != null && enfriar <= 0f)
            {
                var d = j.transform.position - transform.position;
                d.y = 0;
                if (Mathf.Abs(j.transform.position.y - transform.position.y) < 1.6f && d.magnitude < Alcance) { StartCoroutine(Golpe(j)); return; }
            }
            fase += Time.deltaTime;
            float x = Mathf.Sin(fase * Velocidad / Mathf.Max(0.5f, Rango)) * Rango;
            var antes = transform.position;
            transform.position = origen + Eje.normalized * x;
            var paso = transform.position - antes; paso.y = 0;
            if (paso.sqrMagnitude > 0.0000005f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(paso.normalized + (Eje == Vector3.right ? new Vector3(0, 0, -0.3f) : Vector3.zero)), Time.deltaTime * 8f);
            if (pe != null) pe.Bucle("Walk");
        }

        IEnumerator Golpe(ControlJugador j)
        {
            golpeando = true;
            var h = j.transform.position - transform.position; h.y = 0;
            if (h.sqrMagnitude < 0.01f) h = Vector3.right;
            h.Normalize();
            transform.rotation = Quaternion.LookRotation(h);
            // aviso: se para y prepara el puñetazo
            if (pe != null) pe.Bucle("Idle");
            Sonido.Fx("crujido_1", 0.6f, 0.8f);
            yield return new WaitForSeconds(0.45f);
            if (pe != null) pe.Una("Punch");
            yield return new WaitForSeconds(0.2f);
            var d = j.transform.position - transform.position;
            float alto = d.y; d.y = 0;
            if (d.magnitude < Alcance + 0.4f && Mathf.Abs(alto) < 1.8f)
            {
                Sonido.Fx("impacto", 0.9f);
                var dir = d.sqrMagnitude > 0.01f ? d.normalized : h;
                j.Empujar(dir * Fuerza + Vector3.up * 9f);
                if (DirectorSaltos.I != null) DirectorSaltos.I.Puntos(transform.position, "¡PUM!");
            }
            yield return new WaitForSeconds(0.6f);
            enfriar = 1.2f;
            golpeando = false;
        }

        /// <summary>Tres disparos lo tumban.</summary>
        public void Recibir()
        {
            vida--;
            if (pe != null) pe.Una("HitRecieve_1");
            if (vida <= 0)
            {
                Sonido.Fx("muerte_alien", 0.9f, 0.7f);
                Aventura.D.Doblones += 10;
                if (pe != null) pe.Una("Death");
                enabled = false;
                Destroy(gameObject, 1.2f);
            }
        }
    }
}
