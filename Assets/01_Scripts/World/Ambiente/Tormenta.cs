using System.Collections;
using UnityEngine;

namespace LUM
{
    /// <summary>Relámpagos aleatorios: ilumina el mar y el cielo y dispara el trueno con retraso.</summary>
    public class Tormenta : MonoBehaviour
    {
        public Light LuzRelampago;
        public Renderer Cielo;
        public Vector2 Intervalo = new Vector2(14f, 32f);
        public bool ConNiebla = true;
        public Color ColorNiebla = new Color(0.03f, 0.05f, 0.08f);

        Material cieloMat;
        Color cieloBase;

        void Start()
        {
            if (ConNiebla)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = ColorNiebla;
                RenderSettings.fogStartDistance = 40f;
                RenderSettings.fogEndDistance = 260f;
            }
            if (Cielo != null)
            {
                cieloMat = Cielo.material;
                cieloBase = cieloMat.GetColor("_BaseColor");
            }
            if (LuzRelampago != null) LuzRelampago.intensity = 0f;
            StartCoroutine(Ciclo());
        }

        IEnumerator Ciclo()
        {
            yield return new WaitForSeconds(Random.Range(4f, 8f));
            while (true)
            {
                yield return Relampago();
                yield return new WaitForSeconds(Random.Range(Intervalo.x, Intervalo.y));
            }
        }

        IEnumerator Relampago()
        {
            float fuerza = Random.Range(0.6f, 1f);
            var audio = GameManager.I != null ? GameManager.I.Audio : null;
            if (audio != null) audio.Thunder(Random.Range(0.3f, 1.4f), Mathf.Lerp(0.5f, 1f, fuerza));
            int destellos = Random.Range(2, 4);
            for (int i = 0; i < destellos; i++)
            {
                Set(fuerza * Random.Range(0.6f, 1f));
                yield return new WaitForSeconds(Random.Range(0.04f, 0.1f));
                Set(0f);
                yield return new WaitForSeconds(Random.Range(0.05f, 0.18f));
            }
        }

        void Set(float k)
        {
            if (LuzRelampago != null) LuzRelampago.intensity = k * 3.5f;
            if (cieloMat != null) cieloMat.SetColor("_BaseColor", Color.Lerp(cieloBase, new Color(1.6f, 1.7f, 2f), k * 0.6f));
        }
    }
}
