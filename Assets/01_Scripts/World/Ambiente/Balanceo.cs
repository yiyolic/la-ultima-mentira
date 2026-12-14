using UnityEngine;

namespace LUM
{
    /// <summary>Balanceo suave por el oleaje (faroles colgantes, timón, cuerdas).</summary>
    public class Balanceo : MonoBehaviour
    {
        public Vector3 Eje = Vector3.forward;
        public float Amplitud = 4f;
        public float Periodo = 5f;
        public float Desfase;

        Quaternion inicial;

        void Start()
        {
            inicial = transform.localRotation;
            if (Desfase == 0f) Desfase = Random.value * Periodo;
        }

        void Update()
        {
            float a = Mathf.Sin((Time.time + Desfase) * Mathf.PI * 2f / Mathf.Max(0.1f, Periodo)) * Amplitud;
            transform.localRotation = inicial * Quaternion.AngleAxis(a, Eje);
        }
    }
}
