using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace LUM
{
    /// <summary>
    /// Objeto 3D de un minijuego que se puede pulsar con el ratón (una concha, un dado, una botella…).
    /// Al pasar el ratón por encima crece un poco; al pulsar llama a AlPulsar(Valor).
    /// </summary>
    public class ClicMundo : MonoBehaviour
    {
        public int Valor;
        public Action<int> AlPulsar;
        public Func<bool> Activo;
        Vector3 escalaBase;
        bool encima;

        void Awake() { escalaBase = transform.localScale; }

        public void ReiniciarEscala() { escalaBase = transform.localScale; }

        bool PuedePulsar() => AlPulsar != null && (Activo == null || Activo());

        void Update()
        {
            var mouse = Mouse.current;
            var w = GameManager.I != null ? GameManager.I.World : null;
            if (mouse == null || w == null || w.Cam == null) return;
            bool hit = false;
            if (PuedePulsar() && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                var ray = w.Cam.ScreenPointToRay(mouse.position.ReadValue());
                RaycastHit h;
                hit = Physics.Raycast(ray, out h, 50f) && (h.collider.transform == transform || h.collider.transform.IsChildOf(transform));
            }
            if (hit != encima)
            {
                encima = hit;
                transform.localScale = hit ? escalaBase * 1.1f : escalaBase;
            }
            if (hit && mouse.leftButton.wasPressedThisFrame) AlPulsar(Valor);
        }

        void OnDisable() { if (encima) { encima = false; transform.localScale = escalaBase; } }
    }
}
