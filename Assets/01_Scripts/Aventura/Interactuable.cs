using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LUM
{
    /// <summary>
    /// Algo con lo que el jugador puede interactuar: al acercarse aparece «E · texto» y un icono flotante.
    /// </summary>
    public class Interactuable : MonoBehaviour
    {
        public string Texto = "Hablar";
        public string Icono = "";            // texto grande del cartel flotante (p. ej. «♠ APUESTAS»)
        public Sprite IconoSprite;
        public float Radio = 2.2f;
        public float AlturaCartel = 3.2f;
        public Color ColorCartel = new Color(1f, 0.8f, 0.35f);
        public Action AlUsar;
        public bool Activo = true;

        Transform cartel;
        bool cerca;

        void Start()
        {
            if (!string.IsNullOrEmpty(Icono) || IconoSprite != null) CrearCartel();
        }

        void CrearCartel()
        {
            var go = new GameObject("Cartel", typeof(RectTransform), typeof(Canvas));
            cartel = go.transform;
            cartel.SetParent(transform, false);
            cartel.localPosition = Vector3.up * AlturaCartel;
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)cartel;
            rt.sizeDelta = new Vector2(600, 220);
            rt.localScale = Vector3.one * 0.0032f;
            var fondo = UIKit.Caja(cartel, new Color(0.06f, 0.03f, 0.08f, 0.85f), "Fondo");
            UIKit.Anclar(fondo.rectTransform, 0, 0, 1, 1);
            var marco = UIKit.MarcoDialogo;
            if (marco != null)
            {
                var m = UIKit.RT("Marco", fondo.transform).gameObject.AddComponent<Image>();
                m.sprite = marco; m.type = Image.Type.Sliced; m.fillCenter = false; m.pixelsPerUnitMultiplier = 0.4f; m.color = ColorCartel;
                UIKit.Anclar(m.rectTransform, 0, 0, 1, 1, -4);
            }
            float x0 = 0.04f;
            if (IconoSprite != null)
            {
                var img = UIKit.RT("Icono", fondo.transform).gameObject.AddComponent<Image>();
                img.sprite = IconoSprite; img.preserveAspect = true;
                UIKit.Anclar(img.rectTransform, 0.03f, 0.1f, 0.3f, 0.9f);
                x0 = 0.32f;
            }
            var t = UIKit.Texto(fondo.transform, Icono, 54, TextAnchor.MiddleCenter, ColorCartel, FontStyle.Bold);
            UIKit.Anclar(t.rectTransform, x0, 0.05f, 0.97f, 0.95f);
        }

        void Update()
        {
            var j = ControlJugador.I;
            if (cartel != null)
            {
                var cam = Camera.main;
                if (cam != null) cartel.rotation = Quaternion.LookRotation(cartel.position - cam.transform.position);
                cartel.localPosition = Vector3.up * (AlturaCartel + Mathf.Sin(Time.time * 2f) * 0.08f);
                cartel.gameObject.SetActive(Activo && !DialogoUI.Activo && !HUDAventura.Eligiendo);
            }
            if (j == null || !Activo) { if (cerca) Salir(); return; }
            var d = j.transform.position - transform.position; d.y = 0;
            bool ahora = d.magnitude < Radio && !j.Bloqueado && !DialogoUI.Activo;
            if (ahora && !cerca) { cerca = true; Interacciones.Actual = this; }
            if (!ahora && cerca) Salir();
            if (cerca && Interacciones.Actual == this)
            {
                if (HUDAventura.I != null) HUDAventura.I.Aviso("[E]  " + Texto);
                var k = Keyboard.current;
                if (k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                {
                    Salir();
                    Sonido.Fx("clic_madera");
                    AlUsar?.Invoke();
                }
            }
        }

        void Salir()
        {
            cerca = false;
            if (Interacciones.Actual == this) { Interacciones.Actual = null; if (HUDAventura.I != null) HUDAventura.I.Aviso(null); }
        }
    }

    public static class Interacciones { public static Interactuable Actual; }
}
