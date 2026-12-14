using System.Collections;
using UnityEngine;

namespace LUM
{
    /// <summary>Doblón o corazón flotante que se recoge al tocarlo.</summary>
    public class Recogible : MonoBehaviour
    {
        public bool Corazon;
        public int Valor = 1;
        Vector3 basePos;
        void Start() { basePos = transform.position; }
        void Update()
        {
            transform.Rotate(0, 140f * Time.deltaTime, 0, Space.World);
            transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 3f + basePos.x) * 0.12f;
            var j = ControlJugador.I;
            if (j == null) return;
            if ((j.transform.position + Vector3.up * 0.9f - transform.position).sqrMagnitude < 0.8f)
            {
                var d = Aventura.D;
                if (Corazon) { d.Vidas = Mathf.Min(Aventura.MaxVidas, d.Vidas + 1); Sonido.Fx("recoger_2", 0.9f); }
                else { d.Doblones += Valor; Sonido.Fx("moneda_caida", 0.6f, 1.3f); }
                Destroy(gameObject);
            }
        }
    }
}
