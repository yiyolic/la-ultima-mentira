using UnityEngine;

namespace LUM
{
    /// <summary>Ondula una malla de tela (bandera pirata) colgada por su borde superior.</summary>
    [RequireComponent(typeof(MeshFilter))]
    public class OndularTela : MonoBehaviour
    {
        public float Amplitud = 0.12f;
        public float Frecuencia = 2.2f;
        public float Velocidad = 1.6f;

        Mesh mesh;
        Vector3[] baseV, v;
        float alto;

        void Start()
        {
            var mf = GetComponent<MeshFilter>();
            mesh = mf.mesh; // copia propia
            baseV = mesh.vertices;
            v = new Vector3[baseV.Length];
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var p in baseV) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
            alto = Mathf.Max(0.01f, maxY - minY);
        }

        void Update()
        {
            float t = Time.time * Velocidad;
            for (int i = 0; i < baseV.Length; i++)
            {
                var p = baseV[i];
                float suelto = Mathf.Clamp01(-p.y / alto); // 0 arriba (fijo), 1 abajo
                float ola = Mathf.Sin(p.x * Frecuencia + t) * 0.6f + Mathf.Sin(p.x * Frecuencia * 1.7f - t * 1.3f + p.y) * 0.4f;
                v[i] = new Vector3(p.x, p.y, p.z + ola * Amplitud * suelto);
            }
            mesh.vertices = v;
            mesh.RecalculateNormals();
        }
    }
}
