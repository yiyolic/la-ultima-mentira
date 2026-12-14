using UnityEngine;
using UnityEngine.InputSystem;

namespace LUM
{
    /// <summary>
    /// Cámara de la aventura. Seguir: detrás del jugador (arrastra con el botón derecho para girar).
    /// Lateral: de lado para las plataformas. Cine: plano fijo que mandan los directores.
    /// </summary>
    public class CamaraAventura : MonoBehaviour
    {
        public enum Modo { Seguir, Lateral, Cine }
        public Modo Tipo = Modo.Cine;
        public Transform Objetivo;
        public float Distancia = 5.5f, Altura = 2.4f;
        public static CamaraAventura I;

        float yaw, pitch = 20f;
        bool soltado;
        public static float Sensibilidad = 1f;
        /// <summary>Esconde el puntero en los planos de cine (p. ej. cuando el ratón es tu mano en el Manotazo).</summary>
        public static bool OcultarCursor;

        void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        Vector3 cinePos, cineMira, miraActual;
        float suavidadCine = 2.2f;
        Camera cam;

        void Awake() { I = this; cam = GetComponent<Camera>(); }
        void OnDestroy() { if (I == this) I = null; }

        public void Seguir(Transform t, float yawInicial)
        {
            Objetivo = t; Tipo = Modo.Seguir; yaw = yawInicial;
        }

        /// <summary>Inclinación de la cámara en tercera persona (grados hacia abajo).</summary>
        public float Inclinacion { get => pitch; set => pitch = Mathf.Clamp(value, -10f, 60f); }
        /// <summary>Si no tocas el ratón un rato, la cámara se coloca sola detrás del jugador cuando avanza.</summary>
        public bool AutoDetras;
        /// <summary>Inclinación lateral de la cámara (en grados) para los planos de cine: mareo, primera persona…</summary>
        public float Roll;
        float sinRaton;

        /// <summary>Plano de cine: la cámara va hacia pos mirando a mira. corte = salto inmediato.</summary>
        public void Plano(Vector3 pos, Vector3 mira, bool corte = false, float suavidad = 2.2f)
        {
            Tipo = Modo.Cine; cinePos = pos; cineMira = mira; suavidadCine = suavidad;
            if (corte) { transform.position = pos; miraActual = mira; transform.rotation = Quaternion.LookRotation(mira - pos); }
        }

        public void Lateral(Transform t) { Objetivo = t; Tipo = Modo.Lateral; }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (Tipo == Modo.Cine)
            {
                bool ocultar = OcultarCursor && !MenuPausa.Abierto;
                Cursor.lockState = ocultar ? CursorLockMode.Confined : CursorLockMode.None; Cursor.visible = !ocultar;
                transform.position = Vector3.Lerp(transform.position, cinePos, 1f - Mathf.Exp(-suavidadCine * dt));
                miraActual = Vector3.Lerp(miraActual, cineMira, 1f - Mathf.Exp(-suavidadCine * 1.4f * dt));
                if ((miraActual - transform.position).sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(miraActual - transform.position) * Quaternion.Euler(0, 0, Roll);
                return;
            }
            if (Objetivo == null) return;
            if (Tipo == Modo.Lateral)
            {
                var p = Objetivo.position;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                // vista de lado casi horizontal: se ve el borde de las plataformas, no su suelo
                var dest = new Vector3(p.x + 3f, p.y + 1.7f, p.z - 15f);
                transform.position = Vector3.Lerp(transform.position, dest, 1f - Mathf.Exp(-5f * dt));
                var mira = new Vector3(transform.position.x, transform.position.y - 0.6f, p.z);
                transform.rotation = Quaternion.LookRotation(mira - transform.position);
                return;
            }
            // tercera persona: el ratón mueve la cámara (cursor oculto mientras juegas; Esc lo suelta)
            var m = Mouse.current;
            var kb = Keyboard.current;
            bool interfaz = MenuPausa.Abierto || DialogoUI.Activo || HUDAventura.Eligiendo || HUDAventura.EnPantalla || (ControlJugador.I != null && ControlJugador.I.Bloqueado);
            if (kb != null && kb.escapeKey.wasPressedThisFrame) soltado = !soltado;
            if (m != null && m.leftButton.wasPressedThisFrame && soltado && !interfaz
                && (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())) soltado = false;
            bool capturar = !interfaz && !soltado && Application.isFocused;
            Cursor.lockState = capturar ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capturar;
            if (m != null && (capturar || m.rightButton.isPressed) && !DialogoUI.Activo)
            {
                var d = m.delta.ReadValue();
                if (d.sqrMagnitude > 4f) sinRaton = 0f;
                yaw += d.x * 0.14f * Sensibilidad;
                pitch = Mathf.Clamp(pitch - d.y * 0.1f * Sensibilidad, -10f, 60f);
            }
            var k = Keyboard.current;
            if (k != null && !DialogoUI.Activo) { if (k.qKey.isPressed) yaw -= 90f * dt; if (k.rKey.isPressed) yaw += 90f * dt; }
            sinRaton += dt;
            if (AutoDetras && sinRaton > 1.2f && ControlJugador.I != null && !ControlJugador.I.Bloqueado)
            {
                var cc = ControlJugador.I.GetComponent<CharacterController>();
                var v = cc != null ? cc.velocity : Vector3.zero; v.y = 0;
                // solo si avanza (no si viene hacia la cámara)
                if (v.sqrMagnitude > 4f)
                {
                    float objetivo = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                    float dif = Mathf.DeltaAngle(yaw, objetivo);
                    if (Mathf.Abs(dif) < 120f) yaw += dif * (1f - Mathf.Exp(-1.3f * dt));
                }
            }
            var rot = Quaternion.Euler(pitch, yaw, 0);
            var foco = Objetivo.position + Vector3.up * 1.5f;
            var deseada = foco - rot * Vector3.forward * Distancia;
            // que las paredes no tapen al jugador
            RaycastHit hit;
            if (Physics.SphereCast(foco, 0.25f, deseada - foco, out hit, Distancia, ~(1 << 2), QueryTriggerInteraction.Ignore))
                deseada = foco + (deseada - foco).normalized * Mathf.Max(0.8f, hit.distance - 0.1f);
            transform.position = Vector3.Lerp(transform.position, deseada, 1f - Mathf.Exp(-10f * dt));
            transform.rotation = Quaternion.LookRotation(foco - transform.position);
            miraActual = foco;
        }
    }
}
