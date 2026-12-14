using UnityEngine;

namespace LUM
{
    /// <summary>Oleaje de tormenta: desplaza los vértices de una malla plana con ondas de Gerstner sencillas.</summary>
    [RequireComponent(typeof(MeshFilter))]
    public class MarOlas : MonoBehaviour
    {
        [System.Serializable]
        public struct Ola
        {
            public Vector2 Direccion;
            public float Longitud;
            public float Altura;
            public float Velocidad;
        }

        public Ola[] Olas =
        {
            new Ola { Direccion = new Vector2(0.2f, -1f), Longitud = 14f, Altura = 0.9f, Velocidad = 4.5f },
            new Ola { Direccion = new Vector2(-0.6f, -0.8f), Longitud = 7f, Altura = 0.45f, Velocidad = 3.2f },
            new Ola { Direccion = new Vector2(0.9f, -0.4f), Longitud = 3.5f, Altura = 0.18f, Velocidad = 2.2f },
        };

        Mesh mesh;
        Vector3[] baseV, v;

        void Start()
        {
            mesh = GetComponent<MeshFilter>().mesh;
            mesh.MarkDynamic();
            baseV = mesh.vertices;
            v = new Vector3[baseV.Length];
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < baseV.Length; i++)
            {
                var p = baseV[i];
                float y = 0f, dx = 0f, dz = 0f;
                foreach (var o in Olas)
                {
                    var d = o.Direccion.normalized;
                    float k = 2f * Mathf.PI / Mathf.Max(0.1f, o.Longitud);
                    float f = k * (d.x * p.x + d.y * p.z) - t * o.Velocidad * k;
                    y += Mathf.Sin(f) * o.Altura;
                    float c = Mathf.Cos(f) * o.Altura * 0.5f;
                    dx += d.x * c;
                    dz += d.y * c;
                }
                v[i] = new Vector3(p.x + dx, p.y + y, p.z + dz);
            }
            mesh.vertices = v;
            mesh.RecalculateNormals();
        }
    }
}
