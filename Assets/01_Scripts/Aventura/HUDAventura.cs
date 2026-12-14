using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LUM
{
    /// <summary>
    /// Interfaz de la aventura: vidas (corazones), credibilidad (monedas), doblones, objetivo,
    /// aviso de interacción «E», elecciones de diálogo, fundidos y pantalla de «te han disparado».
    /// </summary>
    public class HUDAventura : MonoBehaviour
    {
        public static HUDAventura I;
        Canvas lienzo, encima;
        RectTransform raiz, raizEncima, eleccion;
        Text vidas, cred, oro, objetivo, aviso, toast, titulo, contador;
        Image fundido, objetivoFondo, avisoFondo;
        float toastT;
        public bool MostrarCredibilidad = true;
        public static bool Eligiendo;
        /// <summary>true mientras hay una pantalla a pantalla completa (muerte) que necesita el cursor.</summary>
        public static bool EnPantalla;

        public static HUDAventura Crear()
        {
            if (I != null) return I;
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var go = new GameObject("HUD_Aventura");
            I = go.AddComponent<HUDAventura>();
            I.Construir();
            return I;
        }

        void OnDestroy() { if (I == this) I = null; }

        void Construir()
        {
            lienzo = UIKit.Lienzo("HUD_Lienzo", 4);
            lienzo.transform.SetParent(transform, false);
            raiz = (RectTransform)lienzo.transform;

            var barra = UIKit.Caja(raiz, new Color(0.03f, 0.02f, 0.05f, 0.62f), "Estado");
            barra.raycastTarget = false;
            UIKit.Anclar(barra.rectTransform, 0.012f, 0.885f, 0.33f, 0.985f);
            vidas = UIKit.Texto(barra.transform, "", 40, TextAnchor.MiddleLeft, new Color(1f, 0.35f, 0.4f), FontStyle.Bold);
            UIKit.Anclar(vidas.rectTransform, 0.04f, 0f, 0.42f, 1f);
            cred = UIKit.Texto(barra.transform, "", 34, TextAnchor.MiddleLeft, new Color(0.55f, 0.9f, 1f), FontStyle.Bold);
            UIKit.Anclar(cred.rectTransform, 0.4f, 0f, 0.7f, 1f);
            oro = UIKit.Texto(barra.transform, "", 30, TextAnchor.MiddleRight, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(oro.rectTransform, 0.66f, 0f, 0.96f, 1f);

            objetivoFondo = UIKit.Caja(raiz, new Color(0.03f, 0.02f, 0.05f, 0.62f), "Objetivo");
            objetivoFondo.raycastTarget = false;
            UIKit.Anclar(objetivoFondo.rectTransform, 0.35f, 0.905f, 0.88f, 0.975f);
            objetivo = UIKit.Texto(objetivoFondo.transform, "", 28, TextAnchor.MiddleCenter, UIKit.Papel);
            UIKit.Anclar(objetivo.rectTransform, 0.02f, 0f, 0.98f, 1f);

            contador = UIKit.Texto(raiz, "", 54, TextAnchor.MiddleCenter, new Color(1f, 0.3f, 0.25f), FontStyle.Bold);
            UIKit.Anclar(contador.rectTransform, 0.35f, 0.8f, 0.88f, 0.9f);
            contador.raycastTarget = false;

            avisoFondo = UIKit.Caja(raiz, new Color(0.05f, 0.03f, 0.02f, 0.85f), "Aviso");
            avisoFondo.raycastTarget = false;
            UIKit.Fijar(avisoFondo.rectTransform, 0.5f, 0.2f, 720, 76);
            aviso = UIKit.Texto(avisoFondo.transform, "", 30, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(aviso.rectTransform, 0, 0, 1, 1);
            avisoFondo.gameObject.SetActive(false);

            toast = UIKit.Texto(raiz, "", 34, TextAnchor.MiddleCenter, UIKit.Papel, FontStyle.Bold);
            UIKit.Anclar(toast.rectTransform, 0.2f, 0.66f, 0.8f, 0.76f);
            toast.raycastTarget = false;

            // capa de encima (fundidos, títulos y pantalla de muerte): por delante de todo
            encima = UIKit.Lienzo("HUD_Encima", 9);
            encima.transform.SetParent(transform, false);
            raizEncima = (RectTransform)encima.transform;

            titulo = UIKit.Texto(raizEncima, "", 84, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(titulo.rectTransform, 0.05f, 0.42f, 0.95f, 0.6f);
            titulo.raycastTarget = false;

            var salir = UIKit.Boton(raiz, "MENÚ", new Color(0.3f, 0.1f, 0.08f, 0.9f), () => MenuPausa.Pausa(), 22);
            UIKit.Fijar(salir.GetComponent<RectTransform>(), 0.95f, 0.94f, 150, 56);

            fundido = UIKit.Caja(raizEncima, Color.black, "Fundido");
            fundido.transform.SetAsFirstSibling();
            fundido.sprite = null;
            fundido.raycastTarget = false;
            UIKit.Anclar(fundido.rectTransform, 0, 0, 1, 1);
            fundido.color = new Color(0, 0, 0, 0);
            Refrescar();
        }

        void Update()
        {
            toast.enabled = !DialogoUI.Activo && !Eligiendo;
            if (toastT > 0) { toastT -= Time.unscaledDeltaTime; toast.color = new Color(toast.color.r, toast.color.g, toast.color.b, Mathf.Clamp01(toastT * 2f)); }
            Refrescar();
        }

        public void Refrescar()
        {
            var d = Aventura.D;
            vidas.text = new string('♥', Mathf.Max(0, d.Vidas)) + "<color=#5a2a30>" + new string('♥', Mathf.Max(0, Aventura.MaxVidas - d.Vidas)) + "</color>";
            cred.text = MostrarCredibilidad ? "◆ " + new string('●', Mathf.Max(0, d.Credibilidad)) + "<color=#2c4650>" + new string('●', Mathf.Max(0, Aventura.MaxCredibilidad - d.Credibilidad)) + "</color>" : "";
            oro.text = d.Doblones + " doblones";
            objetivoFondo.gameObject.SetActive(!string.IsNullOrEmpty(objetivo.text) && !DialogoUI.Activo);
        }

        /// <summary>Cuenta atrás en rojo bajo el objetivo (vacío = se oculta).</summary>
        public void Contador(string s) { contador.text = DialogoUI.Activo ? "" : s ?? ""; }

        public void Objetivo(string s) { objetivo.text = string.IsNullOrEmpty(s) ? "" : "OBJETIVO · " + s; }

        public void Aviso(string s)
        {
            bool on = !string.IsNullOrEmpty(s) && !DialogoUI.Activo;
            avisoFondo.gameObject.SetActive(on);
            if (on) aviso.text = s;
        }

        public void Toast(string s, Color? c = null, float dur = 2.5f)
        {
            toast.text = s;
            var col = c ?? UIKit.Papel;
            toast.color = col;
            toastT = dur;
        }

        public IEnumerator Fundido(float a, float dur = 0.6f)
        {
            float ini = fundido.color.a;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / dur)
            {
                fundido.color = new Color(0, 0, 0, Mathf.Lerp(ini, a, t));
                yield return null;
            }
            fundido.color = new Color(0, 0, 0, a);
        }

        public void Negro(float a) { fundido.color = new Color(0, 0, 0, a); }

        public IEnumerator Titulo(string s, float dur = 2.6f, string sub = null)
        {
            titulo.text = s + (sub != null ? "\n<size=34><color=#f2e6cc>" + sub + "</color></size>" : "");
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float a = Mathf.Clamp01(t * 2f) * Mathf.Clamp01((dur - t) * 2f);
                titulo.color = new Color(UIKit.OroTexto.r, UIKit.OroTexto.g, UIKit.OroTexto.b, a);
                yield return null;
            }
            titulo.text = "";
        }

        /// <summary>Elección de diálogo (botones grandes). resultado[0] recibe el índice elegido.</summary>
        public IEnumerator Elegir(string pregunta, string[] opciones, int[] resultado)
        {
            resultado[0] = -1;
            Eligiendo = true;
            var velo = UIKit.Caja(raiz, new Color(0, 0, 0, 0.55f), "Eleccion");
            velo.sprite = null;
            eleccion = velo.rectTransform;
            UIKit.Anclar(eleccion, 0, 0, 1, 1);
            var p = UIKit.Texto(eleccion, pregunta, 38, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(p.rectTransform, 0.1f, 0.62f, 0.9f, 0.74f);
            float alto = 0.085f, y0 = 0.56f;
            for (int i = 0; i < opciones.Length; i++)
            {
                int k = i;
                string txt = opciones[i];
                var col = txt.StartsWith("!") ? new Color(0.45f, 0.12f, 0.1f) : txt.StartsWith("*") ? new Color(0.35f, 0.25f, 0.05f) : UIKit.Madera;
                txt = txt.TrimStart('!', '*');
                var b = UIKit.Boton(eleccion, (i + 1) + ".  " + txt, col, () => resultado[0] = k, 28);
                var rt = b.GetComponent<RectTransform>();
                UIKit.Anclar(rt, 0.22f, y0 - (i + 1) * (alto + 0.015f), 0.78f, y0 - (i + 1) * (alto + 0.015f) + alto);
            }
            float creado = Time.unscaledTime;
            while (resultado[0] < 0)
            {
                var k = UnityEngine.InputSystem.Keyboard.current;
                if (k != null && Time.unscaledTime - creado > 0.3f)
                    for (int i = 0; i < opciones.Length && i < 9; i++)
                        if (k[(UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + i)].wasPressedThisFrame) resultado[0] = i;
                yield return null;
            }
            Sonido.Fx("clic_madera");
            Destroy(velo.gameObject);
            eleccion = null;
            Eligiendo = false;
        }

        /// <summary>
        /// Caja para escribir libremente (la pregunta a los porteros). resultado[0] recibe el texto, o null si se cancela.
        /// Enter = enviar · Esc = cancelar.
        /// </summary>
        public IEnumerator Escribir(string titulo, string ayuda, string[] resultado)
        {
            resultado[0] = null;
            Eligiendo = true;
            var velo = UIKit.Caja(raiz, new Color(0, 0, 0, 0.6f), "Escribir");
            velo.sprite = null;
            velo.raycastTarget = true;
            UIKit.Anclar(velo.rectTransform, 0, 0, 1, 1);
            var t = UIKit.Texto(velo.transform, titulo, 40, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(t.rectTransform, 0.1f, 0.64f, 0.9f, 0.74f);
            var a = UIKit.Texto(velo.transform, ayuda, 24, TextAnchor.MiddleCenter, new Color(0.85f, 0.8f, 0.7f, 0.9f));
            UIKit.Anclar(a.rectTransform, 0.12f, 0.57f, 0.88f, 0.64f);

            var caja = UIKit.Caja(velo.transform, new Color(0.95f, 0.9f, 0.8f, 1f), "Pregunta");
            UIKit.Anclar(caja.rectTransform, 0.14f, 0.43f, 0.86f, 0.55f);
            var txt = UIKit.Texto(caja.transform, "", 32, TextAnchor.MiddleLeft, UIKit.Tinta, FontStyle.Bold);
            txt.supportRichText = false;
            var sombra = txt.GetComponent<Shadow>(); if (sombra != null) Destroy(sombra);
            UIKit.Anclar(txt.rectTransform, 0, 0, 1, 1, 18);
            var ph = UIKit.Texto(caja.transform, "Escribe tu pregunta…", 30, TextAnchor.MiddleLeft, new Color(0.45f, 0.38f, 0.3f, 0.8f), FontStyle.Italic);
            UIKit.Anclar(ph.rectTransform, 0, 0, 1, 1, 18);
            var campo = caja.gameObject.AddComponent<InputField>();
            campo.textComponent = txt;
            campo.placeholder = ph;
            campo.targetGraphic = caja;
            campo.lineType = InputField.LineType.MultiLineSubmit;
            campo.characterLimit = 200;
            campo.caretColor = UIKit.Tinta;
            campo.customCaretColor = true;

            bool enviar = false, cancelar = false;
            var bOk = UIKit.Boton(velo.transform, "PREGUNTAR  (Enter)", UIKit.Oro, () => enviar = true, 28);
            UIKit.Anclar(bOk.GetComponent<RectTransform>(), 0.30f, 0.32f, 0.49f, 0.40f);
            var bNo = UIKit.Boton(velo.transform, "MEJOR ME LO PIENSO  (Esc)", UIKit.Gris, () => cancelar = true, 24);
            UIKit.Anclar(bNo.GetComponent<RectTransform>(), 0.51f, 0.32f, 0.70f, 0.40f);

            if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(caja.gameObject);
            campo.ActivateInputField();
            float creado = Time.unscaledTime;
            while (true)
            {
                var k = UnityEngine.InputSystem.Keyboard.current;
                if (k != null && Time.unscaledTime - creado > 0.3f)
                {
                    if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) enviar = true;
                    if (k.escapeKey.wasPressedThisFrame) cancelar = true;
                }
                if (cancelar) break;
                if (enviar)
                {
                    if (!string.IsNullOrWhiteSpace(campo.text)) { resultado[0] = campo.text.Trim(); break; }
                    enviar = false;
                    campo.ActivateInputField();
                }
                yield return null;
            }
            Sonido.Fx("clic_madera");
            Destroy(velo.gameObject);
            Eligiendo = false;
        }

        /// <summary>Pantalla de muerte con «Reintentar».</summary>
        public IEnumerator Muerte(string motivo, Action reintentar, string titular = "TE HAN DISPARADO")
        {
            Aviso(null);
            EnPantalla = true;
            yield return Fundido(0.85f, 0.8f);
            bool listo = false;
            var panel = UIKit.RT("Muerte", raizEncima);
            UIKit.Anclar(panel, 0, 0, 1, 1);
            var t = UIKit.Texto(panel, titular, 92, TextAnchor.MiddleCenter, new Color(0.9f, 0.2f, 0.2f), FontStyle.Bold);
            UIKit.Anclar(t.rectTransform, 0.05f, 0.56f, 0.95f, 0.72f);
            var m = UIKit.Texto(panel, motivo, 34, TextAnchor.MiddleCenter, UIKit.Papel, FontStyle.Italic);
            UIKit.Anclar(m.rectTransform, 0.1f, 0.44f, 0.9f, 0.56f);
            var b = UIKit.Boton(panel, "REINTENTAR", UIKit.Oro, () => listo = true, 32);
            UIKit.Fijar(b.GetComponent<RectTransform>(), 0.5f, 0.32f, 420, 90);
            var bm = UIKit.Boton(panel, "Menú", UIKit.Gris, () => Aventura.Menu(), 24);
            UIKit.Fijar(bm.GetComponent<RectTransform>(), 0.5f, 0.21f, 240, 60);
            float t0 = Time.unscaledTime;
            while (!listo)
            {
                var k = UnityEngine.InputSystem.Keyboard.current;
                if (k != null && Time.unscaledTime - t0 > 0.6f && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) listo = true;
                yield return null;
            }
            Destroy(panel.gameObject);
            EnPantalla = false;
            reintentar?.Invoke();
        }

        public void TituloTexto(string s) => titulo.text = s;
        public void Ocultar(bool ocultar) => lienzo.enabled = !ocultar;
    }
}
