using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LUM
{
    /// <summary>Una línea de diálogo. Quien: TU, MAW, NAVEGANTE, MANTIS, ESPECTRAL, GRUMETE, FANTASMA, ALMIRANTE, RIVAL o NARRADOR.</summary>
    public struct Linea
    {
        public string Quien, Texto;
        public bool Impacto;   // golpe dramático: destello, trueno y temblor
        public string Id;      // voz grabada: Resources/Voces/<Id> (si no existe, solo texto)
        public Linea(string quien, string texto, bool impacto = false) { Quien = quien; Texto = texto; Impacto = impacto; Id = null; }
        public Linea(string id, string quien, string texto, bool impacto) { Quien = quien; Texto = texto; Impacto = impacto; Id = id; }
    }

    /// <summary>
    /// Escenas de diálogo con bandas de cine, retrato, marco de Kenney y texto que se escribe solo.
    /// Clic, Espacio o Intro: avanzar. SALTAR: termina la escena.
    /// </summary>
    public class DialogoUI : MonoBehaviour
    {
        Canvas lienzo;
        RectTransform caja, retratoMarco;
        Image retratoImg, destello;
        Text nombre, texto, flecha, inicial;
        bool clic, saltar, auto;
        /// <summary>true mientras hay un diálogo en pantalla (el jugador no se mueve).</summary>
        public static bool Activo;
        /// <summary>Quién está hablando ahora y hasta cuándo (para mover bocas de personajes hechos a mano).</summary>
        public static string Hablando;
        public static float HablaHasta;
        /// <summary>Se llama al empezar cada línea (para cortes de cámara y gestos en las cinemáticas).</summary>
        public static System.Action<int, Linea> AlLinea;

        public static IEnumerator Mostrar(IList<Linea> lineas, CapitanDef rival = null) => Mostrar(lineas, rival, false);

        /// <summary>
        /// Quita cualquier diálogo en pantalla (por ejemplo si la escena que lo mostraba se cortó a medias):
        /// si no, el diálogo se quedaría "abierto" y el jugador no podría moverse.
        /// </summary>
        public static void Cancelar()
        {
            foreach (var d in FindObjectsByType<DialogoUI>(FindObjectsInactive.Include)) if (d != null) Destroy(d.gameObject);
            AlLinea = null;
            Sonido.CallarVoz();
            Activo = false;
        }

        /// <summary>auto = cinemática: las líneas pasan solas (al acabar la voz o el tiempo de lectura).</summary>
        public static IEnumerator Mostrar(IList<Linea> lineas, CapitanDef rival, bool auto)
        {
            if (lineas == null || lineas.Count == 0) yield break;
            var go = new GameObject("UI_Dialogo");
            var d = go.AddComponent<DialogoUI>();
            d.auto = auto;
            Activo = true;
            d.Construir();
            for (int i = 0; i < lineas.Count; i++)
            {
                if (d.saltar) break;
                if (AlLinea != null) AlLinea(i, lineas[i]);
                yield return d.Decir(lineas[i], rival);
            }
            AlLinea = null;
            Sonido.CallarVoz();
            Activo = false;
            Destroy(go);
        }

        // ───────────── Construcción ─────────────

        void Construir()
        {
            lienzo = UIKit.Lienzo("UI_Dialogo_Lienzo", 7);
            lienzo.transform.SetParent(transform, false);
            var raiz = (RectTransform)lienzo.transform;

            // capa que recoge el clic en toda la pantalla
            var velo = UIKit.Caja(raiz, new Color(0, 0, 0, 0.25f), "Velo");
            velo.sprite = null;
            UIKit.Anclar(velo.rectTransform, 0, 0, 1, 1);
            var bv = velo.gameObject.AddComponent<Button>();
            bv.transition = Selectable.Transition.None;
            bv.onClick.AddListener(() => clic = true);

            // bandas de cine
            foreach (var y in new[] { 0f, 0.92f })
            {
                var banda = UIKit.Caja(raiz, Color.black, "Banda");
                banda.sprite = null;
                banda.raycastTarget = false;
                UIKit.Anclar(banda.rectTransform, 0, y, 1, y + 0.08f);
            }

            // retrato
            retratoMarco = UIKit.Caja(raiz, UIKit.Oro, "Retrato").rectTransform;
            retratoMarco.GetComponent<Image>().raycastTarget = false;
            UIKit.Anclar(retratoMarco, 0.04f, 0.1f, 0.2f, 0.62f);
            retratoImg = UIKit.Caja(retratoMarco, new Color(0.12f, 0.08f, 0.06f), "Imagen");
            retratoImg.raycastTarget = false;
            UIKit.Anclar(retratoImg.rectTransform, 0, 0, 1, 1, 8);
            inicial = UIKit.Texto(retratoImg.transform, "", 120, TextAnchor.MiddleCenter, UIKit.Papel, FontStyle.Bold);
            UIKit.Anclar(inicial.rectTransform, 0, 0, 1, 1);

            // caja de texto con marco
            caja = UIKit.Caja(raiz, new Color(0.06f, 0.035f, 0.02f, 0.94f), "Caja").rectTransform;
            caja.GetComponent<Image>().raycastTarget = false;
            UIKit.Anclar(caja, 0.21f, 0.1f, 0.96f, 0.36f);
            var marcoSprite = UIKit.MarcoDialogo;
            if (marcoSprite != null)
            {
                var marco = UIKit.RT("Marco", caja).gameObject.AddComponent<Image>();
                marco.sprite = marcoSprite;
                marco.type = Image.Type.Sliced;
                marco.fillCenter = false;
                marco.pixelsPerUnitMultiplier = 0.3f;
                marco.color = UIKit.Oro;
                marco.raycastTarget = false;
                UIKit.Anclar(marco.rectTransform, 0, 0, 1, 1, -6);
            }
            nombre = UIKit.Texto(caja, "", 34, TextAnchor.UpperLeft, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(nombre.rectTransform, 0.03f, 0.7f, 0.8f, 0.94f);
            texto = UIKit.Texto(caja, "", 32, TextAnchor.UpperLeft, UIKit.Papel);
            UIKit.Anclar(texto.rectTransform, 0.03f, 0.08f, 0.97f, 0.7f);
            flecha = UIKit.Texto(caja, "»", 44, TextAnchor.LowerRight, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(flecha.rectTransform, 0.9f, 0.04f, 0.985f, 0.3f);

            var saltarBtn = UIKit.Boton(raiz, "SALTAR", UIKit.Gris, () => saltar = true, 20);
            UIKit.Fijar(saltarBtn.GetComponent<RectTransform>(), 0.9f, 0.04f, 200, 52);

            destello = UIKit.Caja(raiz, new Color(1, 1, 1, 0), "Destello");
            destello.sprite = null;
            destello.raycastTarget = false;
            UIKit.Anclar(destello.rectTransform, 0, 0, 1, 1);
        }

        // ───────────── Línea ─────────────

        IEnumerator Decir(Linea l, CapitanDef rival)
        {
            string quien = (l.Quien ?? "NARRADOR").ToUpperInvariant();
            CapitanDef def = Personaje(quien, rival);
            var ficha = quien == "PROTA" ? Reparto.Prota : Reparto.Buscar(quien.ToLowerInvariant());
            if (def == null && ficha != null) def = ficha.Def;
            bool narrador = quien == "NARRADOR";
            retratoMarco.gameObject.SetActive(!narrador);
            if (!narrador)
            {
                retratoMarco.GetComponent<Image>().color = def != null ? def.Color : UIKit.Oro;
                var s = ficha != null ? Reparto.Retrato(ficha.Id) : null;
                if (s == null) s = def != null && GameManager.I != null && GameManager.I.UI != null ? GameManager.I.UI.RetratoDe(def) : null;
                retratoImg.sprite = s;
                retratoImg.type = Image.Type.Simple;
                retratoImg.preserveAspect = true;
                retratoImg.color = s != null ? Color.white : new Color(0.12f, 0.08f, 0.06f);
                inicial.text = s == null && def != null ? def.Nombre.Substring(0, 1) : "";
                inicial.color = def != null ? def.Color : UIKit.Papel;
            }
            nombre.text = narrador ? "" : ficha != null && ficha.Papel == Papel.Protagonista ? ficha.Nombre + " «" + ficha.Apodo + "»"
                : (quien == "TU" ? (def != null ? def.Nombre : "Tú") : def != null ? def.Nombre : quien);
            nombre.color = def != null ? Color.Lerp(def.Color, Color.white, 0.35f) : UIKit.OroTexto;
            texto.fontStyle = narrador ? FontStyle.Italic : FontStyle.Normal;
            texto.alignment = narrador ? TextAnchor.MiddleCenter : TextAnchor.UpperLeft;
            texto.color = l.Impacto ? new Color(1f, 0.55f, 0.45f) : UIKit.Papel;

            if (l.Impacto) StartCoroutine(Impacto());

            // voz grabada (si existe) y texto que se escribe solo
            float durVoz = Sonido.Voz(l.Id ?? Sonido.IdDeTexto(quien, l.Texto), quien);
            float inicio = Time.unscaledTime;
            string full = l.Texto ?? "";
            Hablando = quien;
            HablaHasta = Time.unscaledTime + Mathf.Max(durVoz, full.Length / 42f + 0.3f);
            float vis = 0;
            clic = false;
            flecha.enabled = false;
            while (vis < full.Length && !saltar)
            {
                if (!auto && (clic || Tecla())) { clic = false; vis = full.Length; break; }
                vis += Time.unscaledDeltaTime * (l.Impacto ? 26f : 42f);
                int antes = texto.text.Length;
                texto.text = full.Substring(0, Mathf.Min(full.Length, (int)vis));
                // sin voz grabada: pitidos suaves al escribirse, con el tono de cada personaje
                if (durVoz <= 0f && texto.text.Length > antes && !char.IsWhiteSpace(full[texto.text.Length - 1])) Sonido.Pitido(quien);
                yield return null;
            }
            texto.text = full;
            flecha.enabled = true;
            clic = false;
            yield return null;
            float t = 0;
            // en cinemática pasa sola: cuando acaba la voz, o tras el tiempo de lectura
            float espera = Mathf.Max(durVoz - (Time.unscaledTime - inicio) + 0.35f, 1.1f + full.Length * 0.035f);
            while (!saltar && (auto ? t < espera : (!clic && !Tecla())))
            {
                t += Time.unscaledDeltaTime;
                flecha.color = new Color(UIKit.OroTexto.r, UIKit.OroTexto.g, UIKit.OroTexto.b, 0.5f + 0.5f * Mathf.Sin(t * 6f));
                yield return null;
            }
            clic = false;
            if (GameManager.I != null && GameManager.I.Audio != null) GameManager.I.Audio.Click();
        }

        static bool Tecla()
        {
            var k = Keyboard.current;
            return k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
        }

        IEnumerator Impacto()
        {
            if (GameManager.I != null && GameManager.I.Audio != null) GameManager.I.Audio.Thunder(0f, 0.8f);
            var basePos = caja.anchoredPosition;
            for (float t = 0; t < 0.45f; t += Time.unscaledDeltaTime)
            {
                destello.color = new Color(1, 1, 1, Mathf.Lerp(0.75f, 0f, t / 0.45f));
                caja.anchoredPosition = basePos + Random.insideUnitCircle * 14f * (1f - t / 0.45f);
                yield return null;
            }
            destello.color = new Color(1, 1, 1, 0);
            caja.anchoredPosition = basePos;
        }

        static CapitanDef Personaje(string quien, CapitanDef rival)
        {
            switch (quien)
            {
                case "TU": return Progreso.Elegido;
                case "RIVAL": return rival;
                case "MAW": return Capitanes.Maw;
                case "FANTASMA": return Capitanes.Fantasma;
                case "ALMIRANTE": return Capitanes.Almirante;
                case "GRUMETE": return Capitanes.Grumete;
                case "NAVEGANTE": return Capitanes.Buscar("navegante");
                case "MANTIS": return Capitanes.Buscar("corsario");
                case "ESPECTRAL": return Capitanes.Buscar("espectral");
                case "RAPE": return Capitanes.Buscar("bruto");
                default: return null;
            }
        }
    }
}
