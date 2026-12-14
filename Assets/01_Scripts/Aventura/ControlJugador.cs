using UnityEngine;
using UnityEngine.InputSystem;

namespace LUM
{
    /// <summary>
    /// Control del protagonista. Libre: en tercera persona, como un Zelda (WASD / flechas, Shift corre).
    /// Lateral: plataformas de lado, como un Mario (A/D, Espacio salta, caer sobre un bicho lo aplasta).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ControlJugador : MonoBehaviour
    {
        public enum Modo { Libre, Lateral }
        public Modo Tipo = Modo.Libre;
        public float Velocidad = 3.4f, VelocidadCorrer = 6.2f, Salto = 11.5f, Gravedad = 25f;
        public float PlanoZ;                 // en modo lateral el jugador no sale de este plano
        public bool Bloqueado;
        /// <summary>Salto corto si sueltas Espacio pronto (también en 3D, para las plataformas del Abismo).</summary>
        public bool SaltoVariable;
        public static ControlJugador I;
        /// <summary>Entrada simulada (piloto automático de pruebas).</summary>
        public static bool Piloto; public static Vector2 PilotoMov; public static bool PilotoSalto;

        CharacterController cc;
        PersonajeEspacio pe;
        Vector3 vel;
        float coyote, buffer, invencible;
        bool enSuelo;
        Vector3 empuje;

        public bool EnSuelo => enSuelo;
        public float VelY => vel.y;
        public bool Invencible => invencible > 0f;

        void Awake()
        {
            I = this;
            cc = GetComponent<CharacterController>();
            pe = GetComponent<PersonajeEspacio>();
        }

        void OnDestroy() { if (I == this) I = null; }

        public void Teletransportar(Vector3 pos, float yaw)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            cc.enabled = true;
            vel = Vector3.zero;
            empuje = Vector3.zero;
        }

        public void Rebote(float fuerza) { vel.y = fuerza; enSuelo = false; }

        float frenoEmpuje = 18f;

        /// <summary>Golpe que te lanza por los aires (no quita vida): los brutos y las explosiones.</summary>
        public void Empujar(Vector3 impulso)
        {
            var h = impulso; h.y = 0;
            empuje = h;
            frenoEmpuje = 7f;
            vel.y = Mathf.Max(vel.y, impulso.y);
            enSuelo = false;
            if (pe != null) pe.Una("HitReact");
        }

        public void Golpeado(Vector3 desde)
        {
            invencible = 1.3f;
            var d = transform.position - desde; d.y = 0;
            if (d.sqrMagnitude < 0.01f) d = -transform.forward;
            empuje = d.normalized * 6f;
            vel.y = 5f;
            if (pe != null) pe.Una("HitReact");
        }

        void Update()
        {
            if (invencible > 0) invencible -= Time.deltaTime;
            var k = Keyboard.current;
            bool libre = !Bloqueado && !DialogoUI.Activo;
            Vector2 mov = Vector2.zero;
            bool correr = false, saltar = false;
            if (k != null && libre)
            {
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) mov.x -= 1;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) mov.x += 1;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) mov.y += 1;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) mov.y -= 1;
                correr = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                saltar = k.spaceKey.wasPressedThisFrame;
            }

            if (Piloto && libre) { mov = PilotoMov; saltar = PilotoSalto; PilotoSalto = false; }
            Vector3 dir;
            if (Tipo == Modo.Lateral) dir = new Vector3(mov.x, 0, 0);
            else
            {
                var cam = Camera.main;
                Vector3 fw = cam != null ? cam.transform.forward : Vector3.forward, rt = cam != null ? cam.transform.right : Vector3.right;
                fw.y = 0; rt.y = 0; fw.Normalize(); rt.Normalize();
                dir = fw * mov.y + rt * mov.x;
            }
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            float v = (correr || Tipo == Modo.Lateral) ? VelocidadCorrer : Velocidad;
            if (Tipo == Modo.Lateral) v = correr ? VelocidadCorrer * 1.25f : VelocidadCorrer * 0.85f;
            var horizontal = dir * v + empuje;
            empuje = Vector3.MoveTowards(empuje, Vector3.zero, frenoEmpuje * Time.deltaTime);
            if (empuje.sqrMagnitude < 0.01f) frenoEmpuje = 18f;

            // salto con margen (coyote) y memoria de la pulsación (buffer)
            enSuelo = cc.isGrounded;
            if (enSuelo) { coyote = 0.13f; if (vel.y < 0) vel.y = -2f; } else coyote -= Time.deltaTime;
            if (saltar) buffer = 0.15f; else buffer -= Time.deltaTime;
            if (buffer > 0 && coyote > 0)
            {
                vel.y = Salto; buffer = 0; coyote = 0;
                if (pe != null) { pe.Desbloquear(); pe.Bucle("Jump", 0.05f); }
                Sonido.Fx("recoger_1", 0.4f, 1.4f);
            }
            // salto corto si sueltas pronto
            if (k != null && !Piloto && !k.spaceKey.isPressed && vel.y > 2f && (Tipo == Modo.Lateral || SaltoVariable)) vel.y -= Gravedad * 0.9f * Time.deltaTime;
            vel.y -= Gravedad * Time.deltaTime;

            var mover = horizontal + Vector3.up * vel.y;
            cc.Move(mover * Time.deltaTime);
            if (Tipo == Modo.Lateral && Mathf.Abs(transform.position.z - PlanoZ) > 0.01f)
            {
                cc.enabled = false;
                transform.position = new Vector3(transform.position.x, transform.position.y, PlanoZ);
                cc.enabled = true;
            }

            if (dir.sqrMagnitude > 0.01f)
            {
                var obj = Quaternion.LookRotation(Tipo == Modo.Lateral ? new Vector3(dir.x, 0, -0.35f) : dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, obj, Time.deltaTime * 12f);
            }

            if (pe != null)
            {
                if (!cc.isGrounded && vel.y < -3f || !cc.isGrounded && vel.y > 0.5f) pe.Bucle(vel.y > 0 ? "Jump" : "Jump_Idle", 0.1f);
                else if (dir.sqrMagnitude > 0.01f) pe.Bucle(correr || Tipo == Modo.Lateral ? "Run" : "Walk");
                else pe.Bucle("Idle");
            }

            // disparo: clic izquierdo, o J / F (manteniendo, dispara en ráfaga). En 2D, W apunta hacia arriba y S (en el aire) hacia abajo
            var raton = Mouse.current;
            cadencia -= Time.deltaTime;
            bool clic = raton != null && raton.leftButton.wasPressedThisFrame
                && (Cursor.lockState == CursorLockMode.Locked || UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject());
            bool tecla = k != null && (k.jKey.isPressed || k.fKey.isPressed);
            apuntaArriba = libre && k != null && (k.wKey.isPressed || k.upArrowKey.isPressed);
            apuntaAbajo = libre && k != null && (k.sKey.isPressed || k.downArrowKey.isPressed) && !cc.isGrounded;
            moviendo = Mathf.Abs(mov.x) > 0.1f;
            if (libre && cadencia <= 0f && (clic || tecla)) Disparar();
            if (Tipo == Modo.Lateral) Mira(libre);

            // parpadeo mientras es invencible
            if (invencible > 0)
            {
                bool vis = Mathf.Repeat(Time.time * 14f, 1f) > 0.35f;
                foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = vis;
            }
            else if (invencibleAntes) foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = true;
            invencibleAntes = invencible > 0;
        }
        bool invencibleAntes;
        float cadencia;
        bool apuntaArriba, apuntaAbajo, moviendo;
        Transform mira;

        /// <summary>Hacia dónde dispara en 2D: adelante, en diagonal (W + moverse), arriba (W quieto) o abajo (S en el aire).</summary>
        Vector3 DireccionLateral()
        {
            float f = transform.forward.x >= 0 ? 1f : -1f;
            if (apuntaArriba) return moviendo ? new Vector3(f, 1f, 0).normalized : Vector3.up;
            if (apuntaAbajo) return moviendo ? new Vector3(f, -1f, 0).normalized : Vector3.down;
            return new Vector3(f, 0, 0);
        }

        /// <summary>Punto de mira que brilla delante del pirata en 2D (muestra hacia dónde va a disparar).</summary>
        void Mira(bool visible)
        {
            if (mira == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(go.GetComponent<Collider>());
                go.name = "Mira";
                go.transform.localScale = Vector3.one * 0.14f;
                var m = Kit.Lit(new Color(0.4f, 1f, 0.9f), 0.8f, 0f);
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(1.2f, 4f, 3.6f));
                var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mira = go.transform;
            }
            var d = DireccionLateral();
            mira.gameObject.SetActive(visible);
            mira.position = transform.position + Vector3.up * 1.05f + d * 1.5f + Vector3.forward * -0.3f;
            mira.localScale = Vector3.one * (0.12f + Mathf.Sin(Time.time * 8f) * 0.02f);
        }

        void OnDisable() { if (mira != null) mira.gameObject.SetActive(false); }

        void Disparar()
        {
            cadencia = 0.22f;
            Vector3 dir;
            if (Tipo == Modo.Lateral) dir = DireccionLateral();
            else
            {
                var cam = Camera.main;
                dir = cam != null ? cam.transform.forward : transform.forward;
                dir.y = Mathf.Clamp(dir.y, -0.15f, 0.25f);
                var plano = new Vector3(dir.x, 0, dir.z);
                if (plano.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(plano);
            }
            if (pe != null) pe.Una("Shoot");
            var origen = transform.position + Vector3.up * 1.05f + transform.forward * 0.55f + transform.right * 0.25f;
            if (Tipo == Modo.Lateral) origen = transform.position + Vector3.up * 1.05f + dir * 0.6f;
            BalaJugador.Disparar(pe, origen, dir);
        }
    }
}
