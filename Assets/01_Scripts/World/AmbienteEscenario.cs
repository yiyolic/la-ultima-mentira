using UnityEngine;
using UnityEngine.Rendering;

namespace LUM
{
    /// <summary>Luz ambiente, niebla y lámpara de mesa propias de cada escenario (taberna, cubierta, isla).</summary>
    public class AmbienteEscenario : MonoBehaviour
    {
        public Color Ambiente = new Color(0.3f, 0.26f, 0.24f);
        public bool Niebla;
        public Color ColorNiebla = new Color(0.05f, 0.06f, 0.08f);
        public float DensidadNiebla = 0.02f;
        public Color ColorLampara = new Color(1f, 0.78f, 0.55f);
        public float IntensidadLampara = 9f;
        [Tooltip("Relámpagos de tormenta: destellos de esta luz cada pocos segundos.")]
        public Light Relampago;

        float proximo;

        public void Aplicar(Light lamparaMesa)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Ambiente;
            RenderSettings.fog = Niebla;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = ColorNiebla;
            RenderSettings.fogDensity = DensidadNiebla;
            if (lamparaMesa != null)
            {
                lamparaMesa.color = ColorLampara;
                lamparaMesa.intensity = IntensidadLampara;
            }
            proximo = Time.time + Random.Range(4f, 9f);
        }

        void Update()
        {
            if (Relampago == null) return;
            if (Time.time >= proximo)
            {
                proximo = Time.time + Random.Range(5f, 12f);
                StartCoroutine(Destello());
            }
        }

        System.Collections.IEnumerator Destello()
        {
            float baseI = 0f;
            for (int k = 0; k < 2; k++)
            {
                Relampago.intensity = Random.Range(2.5f, 4f);
                yield return new WaitForSeconds(0.06f);
                Relampago.intensity = baseI;
                yield return new WaitForSeconds(0.09f);
            }
            if (GameManager.I != null && GameManager.I.Audio != null) GameManager.I.Audio.Thunder(0.4f, 0.6f);
        }
    }
}
