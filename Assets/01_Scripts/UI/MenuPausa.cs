using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LUM
{
    /// <summary>
    /// Ventanas de la pausa que sirven en todo el juego (aventura y mesa de cartas):
    ///  · CONTROL MAESTRO: con la contraseña se activan vidas extra (+5).
    ///  · AJUSTES DE SONIDO: volumen del sonido de fondo (música y ambiente) y de las voces.
    /// Se dibujan en su propio lienzo, por encima de todo.
    /// </summary>
    public static class MenuPausa
    {
        const string Clave = "LazcanoPro";

        static Canvas lienzo;
        static bool pausaPropia;
        static float escalaAntes = 1f;

        public static bool Abierto => lienzo != null;

        // ───────── pausa de la aventura ─────────

        /// <summary>Pausa de la aventura (botón MENÚ): congela el juego y muestra las opciones.</summary>
        public static void Pausa()
        {
            if (Abierto) return;
            escalaAntes = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            pausaPropia = true;
            MostrarPausa();
        }

        static void MostrarPausa()
        {
            var p = Ventana("PAUSA", 640, 520);
            Boton(p, "CONTINUAR", UIKit.Oro, 0, Reanudar);
            Boton(p, "CONTROL MAESTRO", Perfil.Maestro ? UIKit.Verde : UIKit.Madera, 1, () => Maestro(MostrarPausa, CambioEnAventura));
            Boton(p, "AJUSTES DE SONIDO", UIKit.Madera, 2, () => AjustesSonido(MostrarPausa));
            Boton(p, "MENÚ PRINCIPAL", UIKit.Peligro, 3, () => { Reanudar(); Aventura.Menu(); });
        }

        static void Reanudar()
        {
            Cerrar();
            if (pausaPropia) Time.timeScale = escalaAntes;
            pausaPropia = false;
        }

        static void CambioEnAventura(bool activo)
        {
            var d = Aventura.D;
            d.Vidas = activo ? Aventura.MaxVidas : Mathf.Min(d.Vidas, Aventura.MaxVidas);
            Aventura.Guardar();
        }

        // ───────── control maestro ─────────

        /// <summary>
        /// Ventana del control maestro. <paramref name="volver"/> se llama al salir;
        /// <paramref name="alCambiar"/> recibe true al activarlo y false al desactivarlo (para dar o quitar las vidas ya mismo).
        /// </summary>
        public static void Maestro(Action volver, Action<bool> alCambiar = null)
        {
            var p = Ventana("CONTROL MAESTRO", 760, 560);
            if (Perfil.Maestro)
            {
                var t = UIKit.Texto(p, "<color=#9fe6c8>ACTIVADO</color>\n<size=28>+" + Perfil.VidasMaestro + " vidas en la aventura y en la mesa de cartas</size>", 40, TextAnchor.MiddleCenter);
                UIKit.Anclar(t.rectTransform, 0.05f, 0.5f, 0.95f, 0.8f);
                Boton(p, "DESACTIVAR", UIKit.Peligro, 2, () =>
                {
                    Perfil.D.ControlMaestro = false;
                    Perfil.Guardar();
                    alCambiar?.Invoke(false);
                    Maestro(volver, alCambiar);
                });
                Boton(p, "VOLVER", UIKit.Gris, 3, () => { Cerrar(); volver?.Invoke(); });
                return;
            }

            var guia = UIKit.Texto(p, "Escribe la contraseña:", 30, TextAnchor.MiddleCenter, UIKit.Papel);
            UIKit.Anclar(guia.rectTransform, 0.05f, 0.7f, 0.95f, 0.8f);

            // campo de la contraseña
            var caja = UIKit.Caja(p, new Color(0.95f, 0.9f, 0.8f, 1f), "Clave");
            UIKit.Fijar(caja.rectTransform, 0.5f, 0.6f, 520, 72);
            var txt = UIKit.Texto(caja.transform, "", 34, TextAnchor.MiddleCenter, UIKit.Tinta, FontStyle.Bold);
            txt.supportRichText = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            var sombra = txt.GetComponent<Shadow>(); if (sombra != null) UnityEngine.Object.Destroy(sombra);
            UIKit.Anclar(txt.rectTransform, 0, 0, 1, 1, 12);
            var ph = UIKit.Texto(caja.transform, "contraseña", 28, TextAnchor.MiddleCenter, new Color(0.45f, 0.38f, 0.3f, 0.8f), FontStyle.Italic);
            UIKit.Anclar(ph.rectTransform, 0, 0, 1, 1, 12);
            var campo = caja.gameObject.AddComponent<InputField>();
            campo.textComponent = txt;
            campo.placeholder = ph;
            campo.targetGraphic = caja;
            campo.contentType = InputField.ContentType.Password;
            campo.asteriskChar = '*';
            campo.characterLimit = 32;
            campo.caretColor = UIKit.Tinta;
            campo.customCaretColor = true;

            var msg = UIKit.Texto(p, "", 28, TextAnchor.MiddleCenter, new Color(1f, 0.45f, 0.4f), FontStyle.Bold);
            UIKit.Anclar(msg.rectTransform, 0.05f, 0.4f, 0.95f, 0.5f);

            Action aceptar = () =>
            {
                if (campo.text.Trim() == Clave)
                {
                    Perfil.D.ControlMaestro = true;
                    Perfil.Guardar();
                    alCambiar?.Invoke(true);
                    Maestro(volver, alCambiar);
                }
                else
                {
                    msg.text = "Contraseña incorrecta";
                    campo.text = "";
                    campo.ActivateInputField();
                }
            };
            campo.onEndEdit.AddListener(_ =>
            {
                var kb = Keyboard.current;
                if (kb != null && (kb.enterKey.isPressed || kb.numpadEnterKey.isPressed)) aceptar();
            });
            Boton(p, "ACEPTAR", UIKit.Oro, 2, aceptar);
            Boton(p, "VOLVER", UIKit.Gris, 3, () => { Cerrar(); volver?.Invoke(); });

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(caja.gameObject);
            campo.ActivateInputField();
        }

        // ───────── ajustes de sonido ─────────

        public static void AjustesSonido(Action volver)
        {
            var p = Ventana("AJUSTES DE SONIDO", 820, 560);
            Deslizador(p, 0.62f, "SONIDO DE FONDO  <size=22>(música y ambiente)</size>", Perfil.D.VolumenFondo,
                v => { Perfil.D.VolumenFondo = v; Sonido.AplicarVolumenes(); });
            Deslizador(p, 0.38f, "VOCES", Perfil.D.VolumenVoces,
                v => { Perfil.D.VolumenVoces = v; Sonido.AplicarVolumenes(); });
            Boton(p, "VOLVER", UIKit.Gris, 3, () => { Perfil.Guardar(); Cerrar(); volver?.Invoke(); });
        }

        static void Deslizador(RectTransform p, float y, string etiqueta, float valor, Action<float> cambio)
        {
            var t = UIKit.Texto(p, "", 30, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(t.rectTransform, 0.05f, y + 0.02f, 0.95f, y + 0.12f);
            Action<float> rotulo = v => t.text = etiqueta + "   <color=#f2e6cc>" + Mathf.RoundToInt(v * 100f) + "%</color>";
            rotulo(valor);

            var rt = UIKit.RT("Deslizador", p);
            UIKit.Anclar(rt, 0.12f, y - 0.08f, 0.88f, y + 0.01f);
            var fondo = UIKit.Caja(rt, UIKit.Gris, "Fondo");
            UIKit.Anclar(fondo.rectTransform, 0, 0.3f, 1, 0.7f);
            var area = UIKit.RT("Relleno", rt);
            UIKit.Anclar(area, 0, 0.3f, 1, 0.7f);
            var fill = UIKit.Caja(area, UIKit.Oro, "Fill");
            UIKit.Anclar(fill.rectTransform, 0, 0, 1, 1);
            var zona = UIKit.RT("ZonaAsa", rt);
            UIKit.Anclar(zona, 0, 0, 1, 1);
            var asa = UIKit.Caja(zona, UIKit.Papel, "Asa");
            asa.rectTransform.sizeDelta = new Vector2(38, 0);
            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = asa.rectTransform;
            s.targetGraphic = asa;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.value = valor;
            s.onValueChanged.AddListener(v => { cambio(v); rotulo(v); });
        }

        // ───────── piezas ─────────

        static RectTransform Ventana(string titulo, float w, float h)
        {
            Cerrar();
            lienzo = UIKit.Lienzo("UI_MenuPausa", 200);
            UnityEngine.Object.DontDestroyOnLoad(lienzo.gameObject);
            var oscuro = UIKit.Caja(lienzo.transform, new Color(0, 0, 0, 0.6f), "Oscuro");
            oscuro.sprite = null;
            oscuro.raycastTarget = true;
            UIKit.Anclar(oscuro.rectTransform, 0, 0, 1, 1);
            var panel = UIKit.Caja(lienzo.transform, UIKit.Panel, "Panel");
            UIKit.Fijar(panel.rectTransform, 0.5f, 0.5f, w, h);
            var t = UIKit.Texto(panel.transform, titulo, 56, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold);
            var trt = t.rectTransform;
            trt.anchorMin = new Vector2(0, 1); trt.anchorMax = new Vector2(1, 1);
            trt.offsetMin = new Vector2(20, -110); trt.offsetMax = new Vector2(-20, -24);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return panel.rectTransform;
        }

        /// <summary>Botón en la fila <paramref name="fila"/> (0 = arriba … 3 = abajo) del panel.</summary>
        static void Boton(RectTransform p, string etiqueta, Color c, int fila, Action accion)
        {
            var b = UIKit.Boton(p, etiqueta, c, accion, 30);
            var rt = b.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(440, 70);
            rt.anchoredPosition = new Vector2(0, 30 + (3 - fila) * 86);
        }

        public static void Cerrar()
        {
            if (lienzo != null) UnityEngine.Object.Destroy(lienzo.gameObject);
            lienzo = null;
        }
    }
}
