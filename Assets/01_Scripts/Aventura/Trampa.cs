using UnityEngine;

namespace LUM
{
    /// <summary>Pinchos: si los tocas pierdes un corazón y rebotas.</summary>
    public class Trampa : MonoBehaviour
    {
        public float Ancho = 1.6f, Alto = 0.6f, Fondo = 99f;
        float enfriar;

        void Update()
        {
            enfriar -= Time.deltaTime;
            var j = ControlJugador.I;
            if (j == null || enfriar > 0f || j.Invencible) return;
            var d = transform.InverseTransformDirection(j.transform.position - transform.position);
            if (Mathf.Abs(d.x) < Ancho * 0.5f && Mathf.Abs(d.z) < Fondo * 0.5f && d.y > -0.2f && d.y < Alto)
            {
                enfriar = 1f;
                Sonido.Fx("dolor_2", 0.9f);
                if (DirectorSaltos.I != null) DirectorSaltos.I.Herido(transform.position - transform.right * Mathf.Sign(d.x + 0.001f));
                j.Rebote(10f);
            }
        }
    }
}
