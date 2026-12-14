using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LUM
{
    public enum Origen { Historia, Arcade, Multijugador, Libre, Aventura }

    /// <summary>Qué partida se va a jugar tras recargar la escena.</summary>
    public class Lanzamiento
    {
        public Origen Origen;
        public string MinijuegoId;
        public ContextoMinijuego Ctx;
        public int RachaArcade;      // victorias seguidas en esta carrera de Arcade
        public int PuntosArcade;     // puntos acumulados en esta carrera
        public int Humanos = 2;      // Multijugador
    }

    /// <summary>
    /// Une modos y minijuegos: lanza la partida, aplica puntos y avance,
    /// y enseña la pantalla de resultado con «Continuar / Reintentar / Menú».
    /// </summary>
    public static class Flujo
    {
        public static Lanzamiento Pendiente;
        static Lanzamiento actual;
        /// <summary>true mientras se juega la mesa de cartas de la aventura (MENÚ vuelve al barco).</summary>
        public static bool EnAventura;

        // ───────────── Lanzadores ─────────────

        public static void Lanzar(Lanzamiento l)
        {
            Pendiente = l;
            GameManager.Pendiente = null;
            var m = CatalogoMinijuegos.Buscar(l.MinijuegoId);
            // cada minijuego se juega en la escena de su acto (Acto1_Taberna, Acto2_Cubierta, Acto3_Isla)
            Escenas.Cargar(m != null ? Escenas.De(m.Escenario) : null);
        }

        public static void Historia()
        {
            var m = LUM.Historia.Actual;
            if (m == null) return;
            Lanzar(new Lanzamiento { Origen = Origen.Historia, MinijuegoId = m.Id, Ctx = LUM.Historia.ContextoActual(Progreso.Elegido) });
        }

        /// <summary>Repetir un minijuego ya superado desde el mapa de la Historia (da puntos, no cambia el avance).</summary>
        public static void Libre(string id, int combate)
        {
            var m = CatalogoMinijuegos.Buscar(id);
            Lanzar(new Lanzamiento { Origen = Origen.Libre, MinijuegoId = id, Ctx = LUM.Historia.Contexto(m, combate, Progreso.Elegido, Modo.Arcade) });
        }

        public static void Arcade(string id, int racha = 0, int puntos = 0)
        {
            var m = CatalogoMinijuegos.Buscar(id);
            int combate = Mathf.Min(racha / 2, 2);
            bool jefe = racha > 0 && racha % 5 == 4;
            var ctx = LUM.Historia.Contexto(m, jefe ? 3 : combate, Progreso.Elegido, Modo.Arcade);
            // rival al azar en cada ronda
            var lista = new List<CapitanDef>(Capitanes.Lista);
            lista.Remove(Progreso.Elegido);
            ctx.Rivales[0] = lista[(racha + Random.Range(0, lista.Count)) % lista.Count];
            Lanzar(new Lanzamiento { Origen = Origen.Arcade, MinijuegoId = id, Ctx = ctx, RachaArcade = racha, PuntosArcade = puntos });
        }

        public static void Multijugador(string id, int humanos)
        {
            var ctx = new ContextoMinijuego { Modo = Modo.Multijugador, Humanos = humanos, Dificultad = 2 };
            ctx.Rivales.Add(Capitanes.Lista[0]);
            Lanzar(new Lanzamiento { Origen = Origen.Multijugador, MinijuegoId = id, Ctx = ctx, Humanos = humanos });
        }

        // ───────────── Arranque (lo llama GameManager.Start) ─────────────

        public static void Iniciar(GameManager gm, Lanzamiento l)
        {
            actual = l;
            gm.UI.OcultarHUD();
            gm.StartCoroutine(Preludio(gm, l, CatalogoMinijuegos.Buscar(l.MinijuegoId)));
        }

        /// <summary>Drama antes de jugar: intro del acto, escena del minijuego o presentación del jefe.</summary>
        static IEnumerator Preludio(GameManager gm, Lanzamiento l, MinijuegoConfig m)
        {
            yield return null;
            var rival = l.Ctx != null && l.Ctx.Rivales.Count > 0 ? l.Ctx.Rivales[0] : null;
            if (l.Origen == Origen.Aventura)
            {
                // desafío de 4 partidas: cartel fijo con la partida, y la explicación sólo la primera vez
                MarcadorDesafio();
                if (DesafioMesa.EsTutorial) yield return DialogoUI.Mostrar(GuionAventura.TutorialMesa());
                else if (DesafioMesa.Aviso != null) gm.UI.Banner(DesafioMesa.Aviso.ToUpper(), 2.2f);
                DesafioMesa.Aviso = null;
            }
            else if (l.Origen == Origen.Historia)
            {
                if (!Perfil.D.ActosVistos.Contains(m.Acto))
                {
                    Perfil.D.ActosVistos.Add(m.Acto);
                    Perfil.Guardar();
                    yield return DialogoUI.Mostrar(Guion.IntroActo(m.Acto), rival);
                }
                if (Perfil.D.Combate == 0 && Perfil.D.RachaJefe == 0)
                    yield return DialogoUI.Mostrar(Guion.Antes(m.Orden), rival);
                else if (LUM.Historia.EnJefe && Perfil.D.RachaJefe == 0)
                    yield return DialogoUI.Mostrar(Guion.AntesJefe(m.Orden), rival);
            }
            Arrancar(gm, l, m);
        }

        static void Arrancar(GameManager gm, Lanzamiento l, MinijuegoConfig m)
        {
            gm.Gestor.Terminado -= AlTerminar;
            gm.Gestor.Terminado += AlTerminar;
            gm.Gestor.Cargar(m, l.Ctx);
        }

        static void AlTerminar(ResultadoMinijuego r)
        {
            var gm = GameManager.I;
            if (gm == null) return;
            gm.Gestor.Terminado -= AlTerminar;
            gm.StartCoroutine(Resultado(gm, actual, r));
        }

        // ───────────── Resultado ─────────────

        static IEnumerator Resultado(GameManager gm, Lanzamiento l, ResultadoMinijuego r)
        {
            if (l.Origen == Origen.Aventura)
            {
                // el avance se guarda al momento (aunque salgas antes de ver la pantalla)
                Perfil.Aplicar(r, true);
                Perfil.Guardar();
                var res = DesafioMesa.Resolver(r.Victoria);
                yield return new WaitForSeconds(2.2f);
                PantallaDesafio(gm, res, r.Victoria);
                yield break;
            }
            yield return new WaitForSeconds(r.MinijuegoId == "cartas" ? 2.2f : 1.4f);

            var novedades = new List<string>();
            string avance = "";
            bool mp = l.Origen == Origen.Multijugador;
            if (mp) r.Puntos = 0;
            var rec = Perfil.Aplicar(r, !mp);
            novedades.AddRange(rec.Novedades);

            int racha = l.RachaArcade;
            if (l.Origen == Origen.Historia)
            {
                var a = LUM.Historia.Aplicar(r, novedades);
                avance = a.Texto;
                if (a.ActoTerminado)
                {
                    novedades.Insert(0, LUM.Historia.FinActo[a.Acto]);
                    yield return DialogoUI.Mostrar(Guion.FinActo(a.Acto), l.Ctx != null && l.Ctx.Rivales.Count > 0 ? l.Ctx.Rivales[0] : null);
                }
            }
            else if (l.Origen == Origen.Arcade)
            {
                if (r.Victoria) racha++;
                var p = Perfil.De(r.MinijuegoId);
                if (racha > p.MejorArcade) { p.MejorArcade = racha; novedades.Add("¡Nuevo récord de racha: " + racha + "!"); }
                avance = "Racha: " + racha + " · Récord: " + p.MejorArcade;
            }
            if (!mp) Trofeos.Comprobar(r, novedades, racha);
            Perfil.Guardar();

            PantallaResultado(gm, l, r, rec, avance, novedades, racha);
        }

        // ───────────── Desafío de la mesa (aventura) ─────────────

        /// <summary>«Partida X de 4» siempre visible arriba, en el centro.</summary>
        static void MarcadorDesafio()
        {
            var canvas = UIKit.Lienzo("UI_Desafio", 6);
            var caja = UIKit.Caja(canvas.transform, new Color(0.05f, 0.03f, 0.02f, 0.82f), "Partida");
            caja.raycastTarget = false;
            UIKit.Anclar(caja.rectTransform, 0.33f, 0.915f, 0.67f, 0.985f);
            int n = DesafioMesa.Actual;
            var t = UIKit.Texto(caja.transform, "PARTIDA " + n + " DE " + DesafioMesa.Total +
                "\n<size=20><color=#e8d9b8>" + DesafioMesa.Descripcion(n) + "</color></size>", 30, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold);
            t.raycastTarget = false;
            UIKit.Anclar(t.rectTransform, 0, 0, 1, 1);
            // y el valor que toca jugar (A, 2, 3…) justo debajo, en el centro
            if (GameManager.I != null && GameManager.I.UI != null) GameManager.I.UI.ValorAlCentro();
        }

        /// <summary>Fin de una partida del desafío: si ganaste o perdiste, y a qué partida pasas.</summary>
        static void PantallaDesafio(GameManager gm, (string titulo, string detalle, bool completado) res, bool victoria)
        {
            var canvas = UIKit.Lienzo("UI_ResultadoDesafio", 8);
            var raiz = (RectTransform)canvas.transform;
            var velo = UIKit.Caja(raiz, new Color(0, 0, 0, 0.55f), "Velo");
            velo.sprite = null;
            UIKit.Anclar(velo.rectTransform, 0, 0, 1, 1);
            var panel = UIKit.Caja(raiz, UIKit.Panel, "Panel");
            UIKit.Fijar(panel.rectTransform, 0.5f, 0.5f, 1000, 520);
            var t = UIKit.Texto(panel.transform, res.titulo, 54, TextAnchor.MiddleCenter, victoria ? UIKit.OroTexto : new Color(1f, 0.45f, 0.38f), FontStyle.Bold);
            UIKit.Anclar(t.rectTransform, 0.03f, 0.68f, 0.97f, 0.95f);
            // las cuatro partidas, con la siguiente marcada
            var sb = new System.Text.StringBuilder();
            int sig = res.completado ? 0 : DesafioMesa.Actual;
            for (int i = 1; i <= DesafioMesa.Total; i++)
            {
                string c = i == sig ? "<color=#ffcc66>[ " + i + " ]</color>" : res.completado || i < sig ? "<color=#7fd18b>" + i + "</color>" : "<color=#8a7a66>" + i + "</color>";
                sb.Append(c).Append(i < DesafioMesa.Total ? "   ·   " : "");
            }
            var mapa = UIKit.Texto(panel.transform, sb.ToString(), 36, TextAnchor.MiddleCenter, UIKit.Papel, FontStyle.Bold);
            UIKit.Anclar(mapa.rectTransform, 0.05f, 0.52f, 0.95f, 0.66f);
            var cuerpo = UIKit.Texto(panel.transform, res.detalle, 30, TextAnchor.MiddleCenter, UIKit.Papel);
            UIKit.Anclar(cuerpo.rectTransform, 0.06f, 0.28f, 0.94f, 0.52f);

            var fila = UIKit.Fila(panel.transform, 20);
            UIKit.Anclar((RectTransform)fila.transform, 0.05f, 0.05f, 0.95f, 0.24f);
            System.Action<string, Color, System.Action> B = (etq, col, acc) => UIKit.Tam(UIKit.Boton(fila.transform, etq, col, acc, 26), 360, 90);
            if (res.completado) B("RECLAMAR EL PREMIO", UIKit.Oro, () => LUM.Aventura.VolverDeMesa(true));
            else
            {
                B("SIGUIENTE PARTIDA", UIKit.Oro, DesafioMesa.Siguiente);
                B("VOLVER AL BARCO", UIKit.Gris, () => gm.IrAlMenu());
            }
        }

        static void PantallaResultado(GameManager gm, Lanzamiento l, ResultadoMinijuego r, Perfil.Recompensa rec, string avance, List<string> novedades, int racha)
        {
            var canvas = UIKit.Lienzo("UI_Resultado", 8);
            var raiz = (RectTransform)canvas.transform;
            var velo = UIKit.Caja(raiz, new Color(0, 0, 0, 0.55f), "Velo");
            velo.sprite = null;
            UIKit.Anclar(velo.rectTransform, 0, 0, 1, 1);
            var panel = UIKit.Caja(raiz, UIKit.Panel, "Panel");
            UIKit.Fijar(panel.rectTransform, 0.5f, 0.5f, 1100, 760);

            bool mp = l.Origen == Origen.Multijugador;
            string titulo = mp ? (string.IsNullOrEmpty(r.Detalle) ? "FIN DE LA PARTIDA" : r.Detalle.ToUpper())
                          : r.Victoria ? "¡VICTORIA!" : "DERROTA";
            var t = UIKit.Texto(panel.transform, titulo, 64, TextAnchor.MiddleCenter, r.Victoria || mp ? UIKit.OroTexto : new Color(1f, 0.45f, 0.38f), FontStyle.Bold);
            UIKit.Anclar(t.rectTransform, 0, 0.84f, 1, 0.98f);

            var sb = new System.Text.StringBuilder();
            if (!mp)
            {
                sb.Append("<color=#ffcc66>+" + rec.Puntos + " puntos   +" + rec.Doblones + " doblones</color>\n");
                sb.Append("Nivel " + Perfil.Nivel + " · " + Perfil.Rango + "\n");
            }
            if (!string.IsNullOrEmpty(avance)) sb.Append("\n" + avance + "\n");
            if (!r.Victoria && !mp)
            {
                string c = Consejos.Para(r);
                if (!string.IsNullOrEmpty(c)) sb.Append("\n<color=#9fe6c8>Consejo: " + c + "</color>\n");
            }
            foreach (var n in novedades) sb.Append("\n<color=#ffd98a>+ " + n + "</color>");
            var cuerpo = UIKit.Texto(panel.transform, sb.ToString(), 28, TextAnchor.UpperCenter);
            UIKit.Anclar(cuerpo.rectTransform, 0.05f, 0.2f, 0.95f, 0.83f);

            // barra de nivel
            if (!mp)
            {
                var barra = UIKit.Caja(panel.transform, UIKit.Gris, "Barra");
                UIKit.Anclar(barra.rectTransform, 0.2f, 0.17f, 0.8f, 0.2f);
                var relleno = UIKit.Caja(barra.transform, UIKit.Oro, "Relleno");
                relleno.rectTransform.anchorMin = Vector2.zero;
                relleno.rectTransform.anchorMax = new Vector2(Mathf.Max(0.03f, Perfil.ProgresoNivel), 1);
                relleno.rectTransform.offsetMin = relleno.rectTransform.offsetMax = Vector2.zero;
            }

            var fila = UIKit.Fila(panel.transform, 20);
            UIKit.Anclar((RectTransform)fila.transform, 0.04f, 0.03f, 0.96f, 0.15f);
            System.Action<string, Color, System.Action> B = (etq, col, acc) => UIKit.Tam(UIKit.Boton(fila.transform, etq, col, acc, 26), 300, 90);

            switch (l.Origen)
            {
                case Origen.Historia:
                    if (LUM.Historia.Completada) B("¡HISTORIA COMPLETA!", UIKit.Oro, () => gm.IrAlMenu());
                    else B("CONTINUAR", UIKit.Oro, Historia);
                    B("MAPA", UIKit.Madera, () => { HubUI.AbrirEn = "historia"; gm.IrAlMenu(); });
                    break;
                case Origen.Arcade:
                    if (r.Victoria) B("SIGUIENTE RIVAL", UIKit.Oro, () => Arcade(r.MinijuegoId, racha, l.PuntosArcade + rec.Puntos));
                    else B("OTRA CARRERA", UIKit.Oro, () => Arcade(r.MinijuegoId));
                    break;
                case Origen.Multijugador:
                    B("REVANCHA", UIKit.Oro, () => Multijugador(r.MinijuegoId, l.Humanos));
                    break;
                default:
                    B("REPETIR", UIKit.Oro, () => Lanzar(l));
                    break;
            }
            B("MENÚ", UIKit.Gris, () => gm.IrAlMenu());
        }
    }
}
