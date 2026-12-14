using UnityEngine;

namespace LUM
{
    /// <summary>Hace parpadear suavemente la llama de un farol (luz y brillo del vidrio).</summary>
    public class FarolParpadeo : MonoBehaviour
    {
        public Light Luz;
        public Renderer Llama;
        public float Intensidad = 2.2f;
        [Range(0f, 1f)] public float Variacion = 0.25f;
        public float Velocidad = 7f;

        float semilla;
        Material mat;
        Color emision;

        void Start()
        {
            semilla = Random.value * 100f;
            if (Llama != null)
            {
                mat = Llama.material;
                emision = mat.GetColor("_EmissionColor");
            }
        }

        void Update()
        {
            float n = Mathf.PerlinNoise(semilla, Time.time * Velocidad);
            float k = 1f - Variacion + n * Variacion * 2f;
            if (Luz != null) Luz.intensity = Intensidad * k;
            if (mat != null) mat.SetColor("_EmissionColor", emision * k);
        }
    }
}
