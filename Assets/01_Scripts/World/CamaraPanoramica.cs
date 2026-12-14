using UnityEngine;

namespace LUM
{
    /// <summary>Depuración: la cámara gira despacio alrededor del escenario para revisarlo.</summary>
    public class CamaraPanoramica : MonoBehaviour
    {
        public Vector3 Centro = new Vector3(0f, 1.5f, 8f);
        public float Radio = 22f, Altura = 9f, Velocidad = 9f;
        float angulo = 200f;

        void LateUpdate()
        {
            angulo += Velocidad * Time.deltaTime;
            var r = Quaternion.Euler(0f, angulo, 0f) * new Vector3(0f, 0f, -Radio);
            transform.position = Centro + r + Vector3.up * Altura;
            transform.LookAt(Centro);
        }
    }
}
