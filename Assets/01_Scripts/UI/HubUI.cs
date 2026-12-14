using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LUM
{
    /// <summary>
    /// Pantalla de inicio tipo «hub»: perfil arriba, opciones a la izquierda, personaje y modos
    /// en el centro, personajes / trofeos / perfil a la derecha.
    /// </summary>
    public class HubUI : MonoBehaviour
    {
        public static HubUI I { get; private set; }
        /// <summary>Si no es null, al abrir el hub se abre directamente esa ventana ("historia").</summary>
        public static string AbrirEn;

        GameManager gm;
        Canvas lienzo;
        RectTransform raiz, ventana;

        public static void Abrir(GameManager gm)
        {
            AplicarOpciones();
            if (I != null) Destroy(I.gameObject);
            var go = new GameObject("UI_Hub");
            I = go.AddComponent<HubUI>();
            I.gm = gm;
            I.Construir();
            if (AbrirEn == "historia") I.VentanaHistoria();
            AbrirEn = null;
        }

        public static void Cerrar()
        {
            if (I != null && I.gm != null && I.gm.World != null) I.gm.World.SalirMenu();
            if (I != null) Destroy(I.gameObject);
            I = null;
        }

        public static void AplicarOpciones()
        {
            var d = Perfil.D;
            AudioListener.volume = Mathf.Clamp01(d.Volumen);
            if (d.Calidad >= 0 && d.Calidad < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != d.Calidad)
                QualitySettings.SetQualityLevel(d.Calidad, true);
#if !UNITY_EDITOR
            Screen.fullScreen = d.PantallaCompleta;
#endif
        }

        void OnDestroy() { if (I == this) I = null; if (lienzo != null) Destroy(lienzo.gameObject); }

        // ───────────── Pantalla principal ─────────────

        void Construir()
        {
            lienzo = UIKit.Lienzo("UI_Hub_Lienzo", 5);
            raiz = (RectTransform)lienzo.transform;
            var d = Perfil.D;
            Escena3D();
            var velo = UIKit.Caja(raiz, new Color(0, 0, 0, 0.28f), "VeloInferior");
            velo.sprite = null; velo.raycastTarget = false;
            UIKit.Anclar(velo.rectTransform, 0, 0, 1, 0.3f);

            // Barra superior: perfil, nivel, doblones
            var top = UIKit.Caja(raiz, new Color(0.05f, 0.03f, 0.02f, 0.72f), "BarraSuperior");
            UIKit.Anclar(top.rectTransform, 0.01f, 0.885f, 0.85f, 0.985f);
            var perfil = UIKit.Texto(top.transform, "<color=#ffcc66>" + d.Nombre.ToUpper() + "</color>   <size=24>Nivel " + Perfil.Nivel + " · " + Perfil.Rango + "</size>" +
                (d.ControlMaestro ? "   <size=20><color=#9fe6c8>CONTROL MAESTRO</color></size>" : ""), 32, TextAnchor.MiddleLeft, UIKit.Papel, FontStyle.Bold);
            UIKit.Anclar(perfil.rectTransform, 0.02f, 0.35f, 0.6f, 1f);
            var barra = UIKit.Caja(top.transform, UIKit.Gris, "BarraNivel");
            UIKit.Anclar(barra.rectTransform, 0.02f, 0.14f, 0.45f, 0.3f);
            var rel = UIKit.Caja(barra.transform, UIKit.Oro, "Relleno");
            rel.rectTransform.anchorMin = Vector2.zero;
            rel.rectTransform.anchorMax = new Vector2(Mathf.Max(0.03f, Perfil.ProgresoNivel), 1);
            rel.rectTransform.offsetMin = rel.rectTransform.offsetMax = Vector2.zero;
            var dob = UIKit.Texto(top.transform, "Doblones: <color=#ffcc66>" + d.Doblones + "</color>    Puntos: " + d.Puntos, 28, TextAnchor.MiddleRight);
            UIKit.Anclar(dob.rectTransform, 0.5f, 0, 0.98f, 1);

            // Izquierda: opciones
            var izq = UIKit.Columna(raiz, 14, "Opciones");
            UIKit.Anclar((RectTransform)izq.transform, 0.015f, 0.2f, 0.17f, 0.85f);
            Etiqueta(izq.transform, "OPCIONES");
            Lateral(izq.transform, "SONIDO", VentanaSonido);
            Lateral(izq.transform, "GRÁFICOS", VentanaGraficos);
            Lateral(izq.transform, "CONTROLES", VentanaControles);
            Lateral(izq.transform, "REGLAS", VentanaReglas);
            if (Perfil.PuedeMaestro)
            {
                var cm = UIKit.Boton(izq.transform, "CONTROL MAESTRO\n<size=18>" + (d.ControlMaestro ? "ACTIVADO: +5 vidas" : "desactivado") + "</size>",
                    d.ControlMaestro ? UIKit.Verde : UIKit.Gris, () =>
                    {
                        Perfil.D.ControlMaestro = !Perfil.D.ControlMaestro;
                        Perfil.Guardar();
                        Abrir(gm);
                    }, 22);
                UIKit.Tam(cm, 0, 92);
            }

            // Derecha: colección
            var der = UIKit.Columna(raiz, 14, "Coleccion");
            UIKit.Anclar((RectTransform)der.transform, 0.83f, 0.3f, 0.985f, 0.85f);
            Etiqueta(der.transform, "COLECCIÓN");
            Lateral(der.transform, "PERSONAJES", () => { Cerrar(); gm.UI.ShowPersonajes(false, null); });
            Lateral(der.transform, "TROFEOS  " + d.Trofeos.Count + "/" + Trofeos.Lista.Length, VentanaTrofeos);
            Lateral(der.transform, "PERFIL", VentanaPerfil);

            // Centro: título, personaje y modos
            var titulo = UIKit.Texto(raiz, "LA ÚLTIMA MENTIRA", 78, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(titulo.rectTransform, 0.2f, 0.74f, 0.8f, 0.86f);
            var sub = UIKit.Texto(raiz, "Mentiroso: todo por el tesoro", 28, TextAnchor.MiddleCenter);
            UIKit.Anclar(sub.rectTransform, 0.2f, 0.69f, 0.8f, 0.75f);

            var pj = Progreso.Elegido;
            var nom = UIKit.Texto(raiz, pj.Nombre.ToUpper(), 30, TextAnchor.MiddleCenter, pj.Color, FontStyle.Bold);
            UIKit.Fijar(nom.rectTransform, 0.5f, 0.3f, 600, 44);

            var modos = UIKit.Fila(raiz, 22, "Modos");
            UIKit.Anclar((RectTransform)modos.transform, 0.18f, 0.12f, 0.82f, 0.27f);
            Grande(modos.transform, "HISTORIA", Historia.Completada ? "Completada" : Historia.Etiqueta(), UIKit.Oro, PulsarHistoria);
            Grande(modos.transform, "ARCADE", "Rivales sin fin", UIKit.Madera, VentanaArcade);
            Grande(modos.transform, "MULTIJUGADOR", "En este equipo", UIKit.Madera, VentanaMultijugador);

            var ent = UIKit.Boton(raiz, "ENTRENAMIENTO (cartas con pistas)", UIKit.Gris, () =>
            {
                Cerrar();
                gm.UI.ShowPersonajes(true, c => gm.Comenzar(GameManager.NuevoEntrenamiento(c, 1)));
            }, 22);
            UIKit.Fijar(ent.GetComponent<RectTransform>(), 0.5f, 0.055f, 560, 56);
        }

        /// <summary>Tu pirata en 3D sentado a la mesa del camarote, con los rivales detrás y cámara de cine.</summary>
        void Escena3D()
        {
            var w = gm != null ? gm.World : null;
            if (w == null || w.Cam == null) return;
            var yo = Progreso.Elegido;
            var ps = new List<Pirate> { new Pirate { Index = 0, Name = yo.Nombre, IsHuman = false, Def = yo, Color = yo.Color, Personaje = w.IndicePersonaje(yo) } };
            int k = 1;
            foreach (var c in Capitanes.Lista)
            {
                if (c == yo || k > 3) continue;
                ps.Add(new Pirate { Index = k, Name = c.Nombre, IsHuman = false, Def = c, Color = c.Color, Personaje = w.IndicePersonaje(c) });
                k++;
            }
            w.SentarMenu(ps);
            w.enabled = false;   // la cámara la lleva el menú
            var cam = w.Cam.GetComponent<CamaraMenu>();
            if (cam == null) cam = w.Cam.gameObject.AddComponent<CamaraMenu>();
            var cuerpo = w.LimitesPersonaje(0);
            float alto = Mathf.Clamp(cuerpo.size.y, 1f, 6f);
            cam.Objetivo = cuerpo.center + Vector3.up * alto * 0.05f;
            cam.Centro = new Vector3(0f, w.AlturaMesa, 0f);
            cam.Distancia = Mathf.Clamp(alto * 1.2f, 2.4f, 4.6f);
            cam.Altura = alto * 0.08f;
        }

        static void Etiqueta(Transform p, string s) => UIKit.Tam(UIKit.Texto(p, s, 24, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold), 0, 40);

        static void Lateral(Transform p, string s, Action a) => UIKit.Tam(UIKit.Boton(p, s, UIKit.Madera, a, 24), 0, 76);

        static void Grande(Transform p, string titulo, string sub, Color c, Action a)
        {
            var b = UIKit.Boton(p, "", c, a, 30);
            UIKit.Tam(b, 380, 160);
            var t = b.GetComponentInChildren<Text>();
            t.text = titulo + "\n<size=18>" + sub + "</size>";
            t.fontSize = 36;
        }

        void PulsarHistoria()
        {
            if (!Perfil.D.TutorialVisto) { Tutorial(0); return; }
            if (Historia.Completada) { VentanaHistoria(); return; }
            Flujo.Historia();
        }

        // ───────────── Ventanas ─────────────

        RectTransform Ventana(string titulo, float w = 1300, float h = 860)
        {
            if (ventana != null) Destroy(ventana.gameObject);
            var velo = UIKit.Caja(raiz, new Color(0, 0, 0, 0.6f), "Velo");
            velo.sprite = null;
            ventana = velo.rectTransform;
            UIKit.Anclar(ventana, 0, 0, 1, 1);
            var panel = UIKit.Caja(ventana, UIKit.Panel, "Ventana");
            UIKit.Fijar(panel.rectTransform, 0.5f, 0.5f, w, h);
            var t = UIKit.Texto(panel.transform, titulo, 44, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Anclar(t.rectTransform, 0, 0.88f, 1, 0.99f);
            var volver = UIKit.Boton(panel.transform, "VOLVER", UIKit.Gris, CerrarVentana, 24);
            UIKit.Fijar(volver.GetComponent<RectTransform>(), 0.5f, 0.06f, 300, 70);
            var cuerpo = UIKit.RT("Cuerpo", panel.transform);
            UIKit.Anclar(cuerpo, 0.03f, 0.13f, 0.97f, 0.87f);
            return cuerpo;
        }

        void CerrarVentana()
        {
            if (ventana != null) Destroy(ventana.gameObject);
            ventana = null;
        }

        // Historia: mapa de los 3 actos
        public void VentanaHistoria()
        {
            var c = Ventana("MAPA DE LA HISTORIA", 1700, 960);
            var info = UIKit.Texto(c, Historia.Etiqueta(), 26, TextAnchor.MiddleCenter, UIKit.Papel);
            UIKit.Anclar(info.rectTransform, 0, 0.92f, 1, 1);
            for (int acto = 1; acto <= 3; acto++)
            {
                var col = UIKit.Columna(c, 8, "Acto" + acto);
                UIKit.Anclar((RectTransform)col.transform, (acto - 1) / 3f + 0.005f, 0.1f, acto / 3f - 0.005f, 0.91f);
                UIKit.Tam(UIKit.Texto(col.transform, "ACTO " + acto + "\n<size=20>" + CatalogoMinijuegos.NombreActo[acto] + "</size>", 30, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold), 0, 70);
                foreach (var m in CatalogoMinijuegos.DelActo(acto))
                {
                    int idx = m.Orden - 1;
                    bool hecho = Perfil.De(m.Id).Superado;
                    bool actual = !Historia.Completada && idx == Perfil.D.HistoriaIdx;
                    string estado = hecho ? "<color=#9fe6c8>superado</color>" : actual ? "<color=#ffcc66>" + (Historia.EnJefe ? "JEFE" : "combate " + (Perfil.D.Combate + 1) + "/3") + "</color>" : "bloqueado";
                    var id = m.Id;
                    var b = UIKit.Boton(col.transform, m.Orden + ". " + m.Nombre + "\n<size=17>" + estado + "</size>",
                        actual ? UIKit.Oro : hecho ? UIKit.Verde : UIKit.Gris,
                        () => { if (actual) Flujo.Historia(); else if (hecho) Flujo.Libre(id, 2); }, 21);
                    b.interactable = actual || hecho;
                    UIKit.Tam(b, 0, 96);
                }
            }
            var jugar = UIKit.Boton(c, Historia.Completada ? "HISTORIA COMPLETA" : "JUGAR", UIKit.Oro, () => { if (!Historia.Completada) Flujo.Historia(); }, 28);
            UIKit.Anclar(jugar.GetComponent<RectTransform>(), 0.38f, 0.0f, 0.62f, 0.08f);
        }

        void VentanaArcade()
        {
            var c = Ventana("ARCADE", 1500, 900);
            var t = UIKit.Texto(c, "Elige un minijuego desbloqueado. Cada victoria trae un rival más duro; cada 5, un jefe.", 24, TextAnchor.MiddleCenter);
            UIKit.Anclar(t.rectTransform, 0, 0.9f, 1, 1);
            Rejilla(c, 0.0f, 0.88f, CatalogoMinijuegos.Todos.ToList(), m =>
            {
                bool libre = Perfil.Disponible(m.Id) && GestorMinijuegos.EstaDisponible(m.Id);
                return (m.Nombre + "\n<size=17>" + (libre ? "Récord: " + Perfil.De(m.Id).MejorArcade : "Supéralo en la Historia") + "</size>", libre, () => Flujo.Arcade(m.Id));
            });
        }

        void VentanaMultijugador()
        {
            var c = Ventana("MULTIJUGADOR", 1500, 900);
            var t = UIKit.Texto(c, "Varios jugadores en este equipo, por turnos. Solo aparecen los minijuegos que ya superaste.", 24, TextAnchor.MiddleCenter);
            UIKit.Anclar(t.rectTransform, 0, 0.9f, 1, 1);
            var lista = CatalogoMinijuegos.Todos.Where(m => GestorMinijuegos.MultijugadorIds.Contains(m.Id)).ToList();
            Rejilla(c, 0.0f, 0.88f, lista, m =>
            {
                bool libre = Perfil.Disponible(m.Id);
                return (m.Nombre + "\n<size=17>" + (libre ? GestorMinijuegos.JugadoresTexto(m.Id) : "Supéralo en la Historia") + "</size>", libre, () => ElegirJugadores(m.Id));
            });
        }

        void ElegirJugadores(string id)
        {
            int max = GestorMinijuegos.MaxJugadores(id);
            var c = Ventana("¿CUÁNTOS JUGADORES?", 900, 600);
            var fila = UIKit.Fila(c, 20);
            UIKit.Anclar((RectTransform)fila.transform, 0, 0.3f, 1, 0.7f);
            for (int n = 2; n <= max; n++)
            {
                int k = n;
                UIKit.Tam(UIKit.Boton(fila.transform, n + " JUGADORES", UIKit.Oro, () => Flujo.Multijugador(id, k), 26), 240, 120);
            }
        }

        void Rejilla(RectTransform c, float y0, float y1, List<MinijuegoConfig> lista, Func<MinijuegoConfig, (string, bool, Action)> celda)
        {
            var rt = UIKit.RT("Rejilla", c);
            UIKit.Anclar(rt, 0, y0, 1, y1);
            var g = rt.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(330, 100);
            g.spacing = new Vector2(14, 12);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 4;
            g.childAlignment = TextAnchor.UpperCenter;
            foreach (var m in lista)
            {
                var (texto, libre, accion) = celda(m);
                var b = UIKit.Boton(rt, texto, libre ? UIKit.Madera : UIKit.Gris, () => { if (libre) accion(); }, 21);
                b.interactable = libre;
            }
        }

        void VentanaTrofeos()
        {
            var c = Ventana("TROFEOS", 1500, 900);
            var rt = UIKit.RT("Rejilla", c);
            UIKit.Anclar(rt, 0, 0, 1, 1);
            var g = rt.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(330, 120);
            g.spacing = new Vector2(14, 12);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 4;
            foreach (var t in Trofeos.Lista)
            {
                bool tiene = Trofeos.Tiene(t.Id);
                var img = UIKit.Caja(rt, tiene ? UIKit.Oro : UIKit.Gris, "Trofeo");
                var tx = UIKit.Texto(img.transform, (tiene ? "+ " : "") + t.Nombre + "\n<size=17>" + t.Desc + "</size>", 22, TextAnchor.MiddleCenter, tiene ? Color.white : new Color(0.7f, 0.7f, 0.7f));
                UIKit.Anclar(tx.rectTransform, 0, 0, 1, 1, 8);
            }
        }

        void VentanaPerfil()
        {
            var d = Perfil.D;
            var c = Ventana("PERFIL", 1300, 900);
            int superados = d.Minijuegos.Count(m => m.Superado);
            var sb = new System.Text.StringBuilder();
            sb.Append("<color=#ffcc66>" + d.Nombre.ToUpper() + "</color> · Nivel " + Perfil.Nivel + " · " + Perfil.Rango + "\n");
            sb.Append("Partidas: " + d.Partidas + "   Victorias: " + d.Victorias + "   Derrotas: " + d.Derrotas + "\n");
            sb.Append("Minijuegos superados: " + superados + "/18   Trofeos: " + d.Trofeos.Count + "/" + Trofeos.Lista.Length + "\n\n");
            sb.Append("<color=#ffcc66>FORMAS DE MENTIR</color>\n");
            for (int i = 0; i < Perfil.NivelHabilidad.Length; i++)
            {
                bool tiene = Perfil.Nivel >= Perfil.NivelHabilidad[i];
                sb.Append((tiene ? "<color=#9fe6c8>+ " : "<color=#888888>Nivel " + Perfil.NivelHabilidad[i] + ": ") + Perfil.NombreHabilidad[i] + "</color> — " + Perfil.DescHabilidad[i] + "\n");
            }
            var t = UIKit.Texto(c, sb.ToString(), 26, TextAnchor.UpperLeft);
            UIKit.Anclar(t.rectTransform, 0.03f, 0.18f, 0.97f, 1f);

            var fila = UIKit.Fila(c, 16);
            UIKit.Anclar((RectTransform)fila.transform, 0, 0, 1, 0.14f);
            UIKit.Tam(UIKit.Boton(fila.transform, "VER TUTORIAL", UIKit.Madera, () => Tutorial(0, false), 22), 300, 70);
            UIKit.Tam(UIKit.Boton(fila.transform, "BORRAR PROGRESO", UIKit.Peligro, ConfirmarBorrado, 22), 300, 70);
        }

        void ConfirmarBorrado()
        {
            var c = Ventana("¿BORRAR TODO EL PROGRESO?", 1000, 560);
            var t = UIKit.Texto(c, "Se perderán nivel, doblones, trofeos y el avance de la Historia.", 26, TextAnchor.MiddleCenter);
            UIKit.Anclar(t.rectTransform, 0, 0.5f, 1, 1);
            var b = UIKit.Boton(c, "SÍ, BORRAR", UIKit.Peligro, () => { Perfil.Borrar(); Abrir(gm); }, 26);
            UIKit.Fijar(b.GetComponent<RectTransform>(), 0.5f, 0.25f, 340, 80);
        }

        // Opciones
        void VentanaSonido()
        {
            var c = Ventana("SONIDO", 1000, 560);
            Deslizador(c, 0.6f, "Volumen general", Perfil.D.Volumen, 0f, 1f, v => { Perfil.D.Volumen = v; AudioListener.volume = v; });
        }

        void VentanaGraficos()
        {
            var c = Ventana("GRÁFICOS", 1200, 640);
            var t = UIKit.Texto(c, "Calidad", 26, TextAnchor.MiddleCenter, UIKit.OroTexto);
            UIKit.Anclar(t.rectTransform, 0, 0.82f, 1, 1);
            var fila = UIKit.Fila(c, 12);
            UIKit.Anclar((RectTransform)fila.transform, 0, 0.5f, 1, 0.8f);
            var nombres = QualitySettings.names;
            int actual = QualitySettings.GetQualityLevel();
            for (int i = 0; i < nombres.Length; i++)
            {
                int k = i;
                UIKit.Tam(UIKit.Boton(fila.transform, nombres[i], k == actual ? UIKit.Oro : UIKit.Madera, () =>
                {
                    Perfil.D.Calidad = k;
                    QualitySettings.SetQualityLevel(k, true);
                    Perfil.Guardar();
                    VentanaGraficos();
                }, 20), 180, 80);
            }
            var pc = UIKit.Boton(c, "PANTALLA COMPLETA: " + (Perfil.D.PantallaCompleta ? "SÍ" : "NO"), UIKit.Madera, () =>
            {
                Perfil.D.PantallaCompleta = !Perfil.D.PantallaCompleta;
                Screen.fullScreen = Perfil.D.PantallaCompleta;
                Perfil.Guardar();
                VentanaGraficos();
            }, 22);
            UIKit.Fijar(pc.GetComponent<RectTransform>(), 0.5f, 0.25f, 460, 76);
        }

        void VentanaControles()
        {
            var c = Ventana("CONTROLES", 1200, 760);
            Deslizador(c, 0.75f, "Sensibilidad de la mirada", Perfil.D.SensibilidadRaton, 0.3f, 1.8f, v => Perfil.D.SensibilidadRaton = v);
            var t = UIKit.Texto(c,
                "Ratón: mira alrededor de la mesa.\nArrastra una carta hacia delante para jugarla.\nClic en los botones para decidir en los minijuegos.\nEsc o MENÚ: pausa.", 26, TextAnchor.MiddleCenter);
            UIKit.Anclar(t.rectTransform, 0, 0, 1, 0.5f);
        }

        void VentanaReglas()
        {
            var c = Ventana("CÓMO SE JUEGA", 1400, 900);
            var t = UIKit.Texto(c,
                "<color=#ffcc66>HISTORIA</color>: 3 actos y 18 minijuegos de mentir. Cada uno tiene 3 combates y un jefe.\n" +
                "Ganas un combate: avanzas. Pierdes: retrocedes uno. Al jefe hay que ganarle 3 veces seguidas.\n\n" +
                "<color=#ffcc66>ARCADE</color>: juega cualquier minijuego superado contra rivales cada vez más duros.\n\n" +
                "<color=#ffcc66>MULTIJUGADOR</color>: varios jugadores en este equipo, por turnos.\n\n" +
                "<color=#ffcc66>PUNTOS</color>: perder da pocos, ganar da más. Subes de nivel y desbloqueas formas de mentir.\n\n" +
                "<color=#ffcc66>CARTAS DEL MENTIROSO</color>: " + Rules.RulesText.Replace("\n", " "), 24, TextAnchor.UpperLeft);
            UIKit.Anclar(t.rectTransform, 0.02f, 0, 0.98f, 1);
        }

        void Deslizador(RectTransform c, float y, string etiqueta, float valor, float min, float max, Action<float> cambio)
        {
            var t = UIKit.Texto(c, etiqueta, 26, TextAnchor.MiddleCenter, UIKit.OroTexto);
            UIKit.Anclar(t.rectTransform, 0, y, 1, y + 0.12f);
            var rt = UIKit.RT("Deslizador", c);
            UIKit.Anclar(rt, 0.15f, y - 0.12f, 0.85f, y - 0.02f);
            var fondo = UIKit.Caja(rt, UIKit.Gris, "Fondo");
            UIKit.Anclar(fondo.rectTransform, 0, 0.35f, 1, 0.65f);
            var area = UIKit.RT("Relleno", rt);
            UIKit.Anclar(area, 0, 0.35f, 1, 0.65f);
            var fill = UIKit.Caja(area, UIKit.Oro, "Fill");
            UIKit.Anclar(fill.rectTransform, 0, 0, 1, 1);
            var zona = UIKit.RT("ZonaAsa", rt);
            UIKit.Anclar(zona, 0, 0, 1, 1);
            var asa = UIKit.Caja(zona, UIKit.Papel, "Asa");
            asa.rectTransform.sizeDelta = new Vector2(36, 0);
            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = asa.rectTransform;
            s.targetGraphic = asa;
            s.minValue = min;
            s.maxValue = max;
            s.value = valor;
            s.onValueChanged.AddListener(v => { cambio(v); Perfil.Guardar(); });
        }

        // ───────────── Tutorial ─────────────

        static readonly string[] Pasos =
        {
            "Bienvenido a <color=#ffcc66>La Última Mentira</color>.\nAquí todo se gana mintiendo… o descubriendo al que miente.",
            "La <color=#ffcc66>Historia</color> tiene 3 actos y 18 minijuegos.\nCada minijuego: 3 combates y un jefe.",
            "Ganas un combate: avanzas.\nPierdes: retrocedes uno.\nAl <color=#ff8a70>jefe</color> hay que ganarle 3 veces seguidas.",
            "Observa a los rivales: cada capitán tiene un <color=#9fe6c8>tic</color> que a veces lo delata cuando miente.",
            "Cada partida suma <color=#ffcc66>puntos</color>: perder da pocos, ganar da más.\nAl subir de nivel desbloqueas nuevas formas de mentir.",
            "Si pierdes, te diremos en una frase qué hacer mejor.\n¡Zarpamos!",
        };

        void Tutorial(int paso, bool jugarAlFinal = true)
        {
            var c = Ventana("TUTORIAL " + (paso + 1) + "/" + Pasos.Length, 1200, 700);
            var t = UIKit.Texto(c, Pasos[paso], 36, TextAnchor.MiddleCenter);
            UIKit.Anclar(t.rectTransform, 0.02f, 0.2f, 0.98f, 1);
            bool ultimo = paso == Pasos.Length - 1;
            var b = UIKit.Boton(c, ultimo ? (jugarAlFinal ? "¡ZARPAR!" : "ENTENDIDO") : "SIGUIENTE", UIKit.Oro, () =>
            {
                if (!ultimo) { Tutorial(paso + 1, jugarAlFinal); return; }
                Perfil.D.TutorialVisto = true;
                Perfil.Guardar();
                if (jugarAlFinal) Flujo.Historia();
                else CerrarVentana();
            }, 28);
            UIKit.Fijar(b.GetComponent<RectTransform>(), 0.5f, 0.08f, 360, 84);
        }
    }
}
