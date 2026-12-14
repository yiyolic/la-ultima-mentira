using System.Collections;
using UnityEngine;

namespace LUM
{
    /// <summary>Plataforma que va y viene; lleva al jugador encima.</summary>
    public class PlataformaMovil : MonoBehaviour
    {
        public Vector3 Recorrido = new Vector3(4, 0, 0);
        public float Periodo = 4f;
        Vector3 origen, ultima;
        float t;

        void Start() { origen = transform.position; ultima = origen; t = Random.value * Periodo; }

        void FixedUpdate() { }

        void Update()
        {
            t += Time.deltaTime;
            var pos = origen + Recorrido * (0.5f - 0.5f * Mathf.Cos(t / Periodo * Mathf.PI * 2f));
            var delta = pos - transform.position;
            transform.position = pos;
            var j = ControlJugador.I;
            if (j == null || !j.EnSuelo) return;
            RaycastHit hit;
            if (Physics.Raycast(j.transform.position + Vector3.up * 0.3f, Vector3.down, out hit, 0.8f, ~(1 << 2), QueryTriggerInteraction.Ignore)
                && (hit.transform == transform || hit.transform.IsChildOf(transform)))
            {
                var cc = j.GetComponent<CharacterController>();
                if (cc != null) cc.Move(delta);
            }
        }
    }
}
