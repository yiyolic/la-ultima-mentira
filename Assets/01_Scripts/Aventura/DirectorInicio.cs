using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LUM
{
    /// <summary>
    /// Pantalla de inicio: los cuatro astronautas pirata en un planeta con la barcaza al fondo,
    /// cámara de cine, y elección de personaje en 3D.
    /// </summary>
    public class DirectorInicio : DirectorBase
    {
        readonly List<PersonajeEspacio> pjs = new List<PersonajeEspacio>();
        RectTransform panelMenu, panelElegir;
        Text nombre, estilo;
        int sel;
        bool eligiendo;
        float t;

        IEnumerator Start()
        {
            HUD.Ocultar(true);
            HUD.Negro(1f);
            if (RecursosAventura.I != null) Musica(RecursosAventura.I.MusicaPuerto);
            for (int i = 0; i < Reparto.Protagonistas.Length; i++)
            {
                var m = Marca("Pedestal" + i);
                pjs.Add(Reparto.Crear(Reparto.Protagonistas[i].Id, m.position, m.eulerAngles.y));
            }
            var prev = Reparto.Prota;
            sel = Mathf.Max(0, System.Array.IndexOf(Reparto.Protagonistas, prev));
            Cam.Plano(P("CamTitulo"), P("MiraTitulo"), true);
            ConstruirUI();
            StartCoroutine(SaludosAlAzar());
            yield return HUD.Fundido(0f, 1.5f);
        }

        IEnumerator SaludosAlAzar()
        {
            string[] g = { "Wave", "Yes", "Punch", "Idle_Gun" };
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(2f, 4f));
                if (!eligiendo) pjs[Random.Range(0, pjs.Count)].Una(g[Random.Range(0, g.Length)]);
            }
        }

        void ConstruirUI()
        {
            var lienzo = UIKit.Lienzo("UI_Inicio", 6);
            var raiz = (RectTransform)lienzo.transform;

            // menú principal
            panelMenu = UIKit.RT("Menu", raiz);
            UIKit.Anclar(panelMenu, 0, 0, 1, 1);
            var titulo = UIKit.Texto(panelMenu, "LA ÚLTIMA MENTIRA", 104, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(titulo.rectTransform, 0.05f, 0.76f, 0.95f, 0.93f);
            titulo.gameObject.AddComponent<Outline>().effectColor = new Color(0.15f, 0.05f, 0.02f, 0.9f);
            var sub = UIKit.Texto(panelMenu, "Una aventura de piratas del espacio · Miente para sobrevivir", 32, TextAnchor.MiddleCenter, UIKit.Papel, FontStyle.Italic);
            UIKit.Anclar(sub.rectTransform, 0.1f, 0.7f, 0.9f, 0.77f);

            var col = UIKit.Caja(panelMenu, new Color(0.04f, 0.02f, 0.06f, 0.72f), "Botones");
            UIKit.Anclar(col.rectTransform, 0.035f, 0.06f, 0.29f, 0.5f);
            var lay = col.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(26, 26, 22, 22); lay.spacing = 12; lay.childForceExpandHeight = true; lay.childControlHeight = true; lay.childControlWidth = true;
            Boton(col.transform, "NUEVA AVENTURA", UIKit.Oro, () => Elegir(true));
            if (Aventura.HayPartida) Boton(col.transform, "CONTINUAR  ·  " + Reparto.Prota.Nombre, UIKit.Madera, () => StartCoroutine(Salir(Aventura.Continuar)));
            Boton(col.transform, "MESA DE CARTAS (clásico)", UIKit.Madera, () => StartCoroutine(Salir(() => Aventura.Ir(Aventura.EscCartasClasico))));
            Boton(col.transform, "SALIR", UIKit.Gris, () => Application.Quit());

            // elección de personaje
            panelElegir = UIKit.RT("Elegir", raiz);
            UIKit.Anclar(panelElegir, 0, 0, 1, 1);
            var cab = UIKit.Texto(panelElegir, "ELIGE A TU PIRATA", 64, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(cab.rectTransform, 0.1f, 0.85f, 0.9f, 0.96f);
            var ficha = UIKit.Caja(panelElegir, new Color(0.04f, 0.02f, 0.06f, 0.8f), "Ficha");
            UIKit.Anclar(ficha.rectTransform, 0.62f, 0.26f, 0.97f, 0.78f);
            nombre = UIKit.Texto(ficha.transform, "", 52, TextAnchor.UpperLeft, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(nombre.rectTransform, 0.06f, 0.62f, 0.94f, 0.95f);
            estilo = UIKit.Texto(ficha.transform, "", 30, TextAnchor.UpperLeft, UIKit.Papel);
            UIKit.Anclar(estilo.rectTransform, 0.06f, 0.08f, 0.94f, 0.6f);
            var izq = UIKit.Boton(panelElegir, "◀", UIKit.Madera, () => Mover(-1), 48);
            UIKit.Fijar(izq.GetComponent<RectTransform>(), 0.07f, 0.5f, 110, 110);
            var der = UIKit.Boton(panelElegir, "▶", UIKit.Madera, () => Mover(1), 48);
            UIKit.Fijar(der.GetComponent<RectTransform>(), 0.55f, 0.5f, 110, 110);
            var ok = UIKit.Boton(panelElegir, "¡ZARPAR CON ESTE PIRATA!", UIKit.Oro, () => StartCoroutine(Salir(() => Aventura.Nueva(Reparto.Protagonistas[sel].Id))), 30);
            UIKit.Fijar(ok.GetComponent<RectTransform>(), 0.795f, 0.16f, 620, 96);
            var vol = UIKit.Boton(panelElegir, "Volver", UIKit.Gris, () => Elegir(false), 24);
            UIKit.Fijar(vol.GetComponent<RectTransform>(), 0.795f, 0.07f, 240, 60);
            panelElegir.gameObject.SetActive(false);
        }

        static void Boton(Transform p, string s, Color c, System.Action a)
        {
            var b = UIKit.Boton(p, s, c, a, 30);
            var le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 78;
        }

        void Elegir(bool si)
        {
            eligiendo = si;
            panelMenu.gameObject.SetActive(!si);
            panelElegir.gameObject.SetActive(si);
            if (si) Mostrar();
            else Cam.Plano(P("CamTitulo"), P("MiraTitulo"), false, 1.6f);
        }

        void Mover(int d)
        {
            sel = (sel + d + pjs.Count) % pjs.Count;
            Sonido.Fx("clic_madera");
            Mostrar();
        }

        void Mostrar()
        {
            var f = Reparto.Protagonistas[sel];
            var pj = pjs[sel];
            nombre.text = f.Nombre.ToUpper() + "\n<size=34><color=#" + ColorUtility.ToHtmlStringRGB(f.Color) + ">«" + f.Apodo + "»</color></size>";
            estilo.text = f.Estilo + "\n\n<size=24><color=#c9b98f>En la mesa: " + f.Def.Estilo + "</color></size>";
            var cab = pj.Cabeza;
            var frente = pj.transform.forward;
            // el pirata va a la izquierda de la ficha (entre las flechas), no detrás del texto:
            // la cámara se desplaza hacia la ficha y mira de frente, así el personaje queda en el tercio izquierdo
            var lado = -pj.transform.right * 1.1f;
            Cam.Plano(cab + frente * 3.6f + lado + Vector3.down * 0.15f, cab + lado + Vector3.down * 0.5f, false, 2.6f);
            pj.Una("Wave");
        }

        void Update()
        {
            t += Time.deltaTime;
            if (!eligiendo && Cam.Tipo == CamaraAventura.Modo.Cine)
                Cam.Plano(P("CamTitulo") + new Vector3(Mathf.Sin(t * 0.15f) * 2f, Mathf.Sin(t * 0.21f) * 0.4f, 0), P("MiraTitulo"), false, 0.6f);
            var k = Keyboard.current;
            if (eligiendo && k != null)
            {
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Mover(-1);
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Mover(1);
            }
        }

        IEnumerator Salir(System.Action a)
        {
            var pj = pjs[sel];
            if (eligiendo) pj.Una("Yes");
            HUD.Ocultar(false);
            yield return HUD.Fundido(1f, 0.8f);
            a();
        }
    }
}
