using System;
using UnityEngine;
using UnityEngine.UI;

namespace LUM
{
    /// <summary>
    /// Piezas de interfaz construidas por código (hub, resultados, minijuegos).
    /// Los colores y la fuente salen de aquí, así Codex puede cambiar el aspecto en un solo sitio.
    /// </summary>
    public static class UIKit
    {
        public static readonly Color Panel = new Color(0.05f, 0.03f, 0.02f, 0.96f);
        public static readonly Color PanelClaro = new Color(0.16f, 0.11f, 0.07f, 0.95f);
        public static readonly Color Madera = new Color(0.36f, 0.22f, 0.12f, 1f);
        public static readonly Color Oro = new Color(0.68f, 0.48f, 0.16f, 1f);
        public static readonly Color OroTexto = new Color(1f, 0.8f, 0.4f, 1f);
        public static readonly Color Peligro = new Color(0.55f, 0.1f, 0.08f, 1f);
        public static readonly Color Gris = new Color(0.2f, 0.17f, 0.15f, 1f);
        public static readonly Color Verde = new Color(0.15f, 0.38f, 0.22f, 1f);
        public static readonly Color Papel = new Color(0.95f, 0.9f, 0.8f, 1f);
        public static readonly Color Tinta = new Color(0.16f, 0.1f, 0.05f, 1f);

        static Font fuente;
        static Sprite redondo;

        public static Font Fuente
        {
            get
            {
                if (fuente == null && GameManager.I != null && GameManager.I.UI != null) fuente = GameManager.I.UI.Fuente;
                if (fuente == null && RecursosAventura.I != null) fuente = RecursosAventura.I.Fuente;
                if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return fuente;
            }
        }

        public static Sprite Redondo
        {
            get
            {
                if (redondo == null && GameManager.I != null && GameManager.I.UI != null) redondo = GameManager.I.UI.Redondo;
                if (redondo == null) redondo = GameUI.MakeRoundSprite();
                return redondo;
            }
        }

        /// <summary>Marco de Kenney (Fantasy UI Borders) para diálogos y paneles.</summary>
        public static Sprite MarcoDialogo => GameManager.I != null && GameManager.I.UI != null && GameManager.I.UI.MarcoDialogo != null ? GameManager.I.UI.MarcoDialogo
            : RecursosAventura.I != null ? RecursosAventura.I.Marco : null;

        public static Canvas Lienzo(string nombre, int orden)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = orden;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.5f;
            return c;
        }

        public static RectTransform RT(string nombre, Transform padre)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Anclas relativas (0..1) con márgenes en píxeles.</summary>
        public static RectTransform Anclar(RectTransform rt, float x0, float y0, float x1, float y1, float margen = 0)
        {
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = new Vector2(margen, margen);
            rt.offsetMax = new Vector2(-margen, -margen);
            return rt;
        }

        /// <summary>Tamaño fijo centrado en un punto relativo.</summary>
        public static RectTransform Fijar(RectTransform rt, float ax, float ay, float w, float h, float px = 0, float py = 0)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(px, py);
            return rt;
        }

        public static Image Caja(Transform padre, Color c, string nombre = "Caja")
        {
            var rt = RT(nombre, padre);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Redondo;
            img.type = Image.Type.Sliced;
            img.color = c;
            return img;
        }

        public static Text Texto(Transform padre, string s, int tam, TextAnchor ancla = TextAnchor.MiddleCenter, Color? c = null, FontStyle estilo = FontStyle.Normal)
        {
            var rt = RT("Texto", padre);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Fuente;
            t.text = s;
            t.fontSize = tam;
            t.alignment = ancla;
            t.color = c ?? Papel;
            t.fontStyle = estilo;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.75f);
            sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        public static Button Boton(Transform padre, string etiqueta, Color fondo, Action alPulsar, int tam = 26)
        {
            var img = Caja(padre, fondo, "Boton");
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
            cb.disabledColor = new Color(0.4f, 0.4f, 0.42f, 0.6f);
            b.colors = cb;
            var t = Texto(img.transform, etiqueta, tam, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Anclar(t.rectTransform, 0, 0, 1, 1, 6);
            img.gameObject.AddComponent<BotonArcade>();
            b.onClick.AddListener(() =>
            {
                if (GameManager.I != null && GameManager.I.Audio != null) GameManager.I.Audio.Click();
                alPulsar?.Invoke();
            });
            return b;
        }

        public static HorizontalLayoutGroup Fila(Transform padre, float espacio = 14, string nombre = "Fila")
        {
            var rt = RT(nombre, padre);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = espacio;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            return h;
        }

        public static VerticalLayoutGroup Columna(Transform padre, float espacio = 10, string nombre = "Columna")
        {
            var rt = RT(nombre, padre);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = espacio;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static T Tam<T>(T c, float ancho, float alto) where T : Component
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (ancho > 0) { le.preferredWidth = ancho; le.minWidth = ancho; }
            if (alto > 0) { le.preferredHeight = alto; le.minHeight = alto; }
            return c;
        }

        public static Image Retrato(Transform padre, CapitanDef c)
        {
            var marco = Caja(padre, c != null ? c.Color : Gris, "Retrato");
            var img = Caja(marco.transform, new Color(0.12f, 0.1f, 0.09f), "Imagen");
            Anclar(img.rectTransform, 0, 0, 1, 1, 6);
            var s = c != null && GameManager.I != null && GameManager.I.UI != null ? GameManager.I.UI.RetratoDe(c) : null;
            if (s != null) { img.sprite = s; img.type = Image.Type.Simple; img.preserveAspect = true; img.color = Color.white; }
            else
            {
                var t = Texto(img.transform, c != null ? c.Nombre.Substring(0, 1) : "?", 90, TextAnchor.MiddleCenter, c != null ? c.Color : Papel, FontStyle.Bold);
                Anclar(t.rectTransform, 0, 0, 1, 1);
            }
            return marco;
        }

        public static void Vaciar(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var g = t.GetChild(i).gameObject;
                g.SetActive(false);
                UnityEngine.Object.Destroy(g);
            }
        }

        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
        public static string Col(string s, Color c) => "<color=" + Hex(c) + ">" + s + "</color>";
    }
}
