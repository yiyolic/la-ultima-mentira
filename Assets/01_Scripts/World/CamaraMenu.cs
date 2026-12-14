using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Cámara cinematográfica del menú: se desliza despacio frente a tu pirata,
    /// con la mesa y los rivales detrás, y se acerca un poco con el ratón.
    /// </summary>
    public class CamaraMenu : MonoBehaviour
    {
        public Vector3 Objetivo;      // tu pirata (a la altura del pecho)
        public Vector3 Centro;        // centro de la mesa
        public float Distancia = 3.2f, Altura = 0.55f;
        float t;

        void LateUpdate()
        {
            t += Time.deltaTime;
            var haciaCentro = Centro - Objetivo; haciaCentro.y = 0f;
            if (haciaCentro.sqrMagnitude < 0.01f) haciaCentro = Vector3.forward;
            haciaCentro.Normalize();
            // la cámara está al otro lado de la mesa mirando a tu pirata, con un vaivén lento
            float vaiven = Mathf.Sin(t * 0.18f) * 22f;
            var dir = Quaternion.Euler(0f, vaiven, 0f) * haciaCentro;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            float mx = 0f;
            if (mouse != null) mx = Mathf.Clamp01(mouse.position.ReadValue().x / Mathf.Max(1, Screen.width)) * 2f - 1f;
            var lateral = Vector3.Cross(Vector3.up, dir) * (mx * 0.35f + 0.6f);
            var pos = Objetivo + dir * Distancia + Vector3.up * (Altura + Mathf.Sin(t * 0.5f) * 0.05f) + lateral;
            transform.position = Vector3.Lerp(transform.position, pos, t < 0.1f ? 1f : Time.deltaTime * 2f);
            var mira = Objetivo + Vector3.up * 0.1f - lateral * 0.55f;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mira - transform.position), t < 0.1f ? 1f : Time.deltaTime * 3f);
        }
    }
}
