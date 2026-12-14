using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LUM
{
    /// <summary>
    /// Escena 6 · El cuarto del capitán y el MANOTAZO, jugado en PRIMERA persona: ves la mesa con los ojos de tu pirata (antes iba detrás de
    /// tu personaje sentado a la mesa y ves su brazo golpear la caja dorada.
    ///
    /// En la caja aparece: moneda (+3), montón (+5), cofre (+10, rarísimo y fugaz), estrella (×2 durante
    /// unos segundos), bomba (atonta 3 s) y MONEDA FALSA (tiembla y tiene el borde morado: golpearla quita 3).
    /// Rachas: tres manotazos buenos seguidos dan +2 extra en cada acierto.
    /// Cinco partidas; la última vale el doble. En las tres últimas el capitán Vórtice hace trampas
    /// contra ti: bebida (borracho), bomba a tu mano, mano ladrona y humo de puro. La bomba y la mano
    /// se avisan: si apartas la mano a tiempo (CLIC DERECHO o E) las esquivas y te llevas +2.
    /// </summary>
    public class DirectorManotazo : DirectorBase
    {
        const int Partidas = 4;
        const float DuracionPartida = 22f;
        const float AtontadoBomba = 3f, AtontadoVacio = 0.7f, RetrasoBorracho = 0.3f;
        const float VentanaDefensa = 1.15f;

        static readonly Color[] Colores =
        {
            new Color(0.95f, 0.18f, 0.12f),   // 0 · tú (rojo)
            new Color(1f, 0.82f, 0.1f),       // 1 · amarillo
            new Color(0.1f, 0.72f, 1f),       // 2 · azul
            new Color(0.72f, 0.32f, 1f),      // 3 · el capitán (morado)
        };
        static readonly string[] Hex = { "#ff4a3a", "#ffd21a", "#25b8ff", "#b85cff" };

        enum Objeto { Nada, Moneda, Monton, Cofre, Estrella, Bomba, Falsa, Garfio }

        class Jugador4
        {
            public string Nombre;
            public PersonajeEspacio Pe;
            public int Puntos, Racha;
            public float AtontadoHasta, DobleHasta;
            public Transform Puno, Brazo, Estrellas, Aura, Manga;
            public string Id;
            public Vector3 Hombro, Reposo, Boton, Fuera;
            public Renderer PunoR;
            public bool Golpeando, Apartado;
        }

        readonly Jugador4[] j = new Jugador4[4];
        readonly List<PersonajeEspacio> publico = new List<PersonajeEspacio>();
        PersonajeEspacio vortice, tripulante;
        Vector3 mesa, dirTu;
        Transform cajaObjetos, pedestal;
        readonly Dictionary<Objeto, GameObject> modelos = new Dictionary<Objeto, GameObject>();
        Light luzCaja;
        Objeto actual = Objeto.Nada;
        int idObjeto;
        bool jugando, borracho, defensaAbierta, defendido;
        // quién juega en cada ronda: 1ª tú y un sirviente; 2ª dos sirvientes; 3ª y 4ª también el capitán
        readonly bool[] activo = { true, true, false, false };
        Vector3 botellaInicio; bool botellaGuardada; GameObject botellaObj;
        CapitanGigante capitanGigante;
        float reloj, sacudida, mirarX, mirarY;
        // tu mano sigue al ratón; si golpeas sin parar te cansas
        Vector3 manoActual, manoObjetivo;
        bool manoLista;
        float cansadoHasta;
        readonly List<float> clics = new List<float>();
        Vector3? ladronEn;
        Transform botonCentro;
        const float RadioBoton = 0.42f, CansancioSeg = 3f, AlturaGolpe = 0.5f, AlturaMano = 0.28f, Alcance = 1.05f;
        const int ClicsParaCansarse = 4;
        const float VentanaCansancio = 1.4f;
        int partida, ultimoTic = -1;

        // interfaz
        Canvas lienzo;
        readonly Text[] marcador = new Text[4];
        readonly Image[] marcoMarcador = new Image[4];
        Text txtReloj, txtPartida, txtCentro, txtAyuda, txtAviso, txtEstado;
        Image humo, vineta;

        // ───────── Arranque ─────────

        IEnumerator Start()
        {
            HUD.Negro(1f);
            if (RecursosAventura.I != null) Musica(RecursosAventura.I.MusicaBarco);
            mesa = P("Mesa");

            var prota = Reparto.Prota;
            var trip = Reparto.Tripulante;
            var otro = Reparto.Rivales.Where(f => f.Id != trip.Id && f.Especie != prota.Especie).FirstOrDefault() ?? Reparto.Rivales[0];
            var fichas = new[] { prota, trip, otro };
            for (int i = 0; i < 3; i++)
            {
                var pe = Reparto.Crear(fichas[i].Id, PosAsiento(i), YawAsiento(i));
                j[i] = new Jugador4 { Nombre = i == 0 ? "TÚ" : fichas[i].Nombre.Split(' ')[0], Pe = pe, Id = fichas[i].Id };
            }
            Prota = j[0].Pe;
            tripulante = j[1].Pe;
            vortice = Reparto.Crear(Reparto.Vortice.Id, P("Capitan"), Yaw("Capitan"));
            // Gordo Vórtice en persona: un capitán gigante hecho a mano, sentado en su trono (con su animación propia)
            if (vortice != null)
            {
                capitanGigante = CapitanGigante.Vestir(vortice, new Vector3(0f, 0.92f, -1.05f));
                capitanGigante.Mirar = Camera.main != null ? Camera.main.transform : null;
            }
            j[3] = new Jugador4 { Nombre = "CAPITÁN", Pe = vortice, Id = Reparto.Vortice.Id };
            dirTu = P("Asiento_0") - mesa; dirTu.y = 0; dirTu.Normalize();

            // público: la tripulación mira y anima desde las paredes
            var mirones = new[] { Reparto.Grog.Id, Reparto.Guardia.Id, Reparto.Porteros[0].Id, Reparto.Porteros[1].Id };
            for (int k = 0; k < mirones.Length; k++)
            {
                var m = GameObject.Find("Marca_Publico_" + k);
                if (m == null) continue;
                var pe = Reparto.Crear(mirones[k], m.transform.position, m.transform.eulerAngles.y);
                if (pe != null) publico.Add(pe);
            }

            ConstruirCaja();
            for (int i = 0; i < 4; i++) ConstruirMano(i);
            ConstruirInterfaz();
            MostrarInterfaz(false);
            Activar(0, 1);   // al principio solo están tu mano y la del sirviente

            Cam.Plano(P("CamSala"), mesa + Vector3.up * 0.8f, true);
            yield return HUD.Fundido(0f, 1f);
            HUD.Objetivo("Demuestra que eres de la tripulación: gana el Manotazo");
            var d0 = Aventura.D;
            if (d0.Paso != PasoAventura.Manotazo) { d0.Paso = PasoAventura.Manotazo; Aventura.Guardar(); }

            bool primera = !d0.ManotazoVisto;
            DialogoUI.AlLinea = (k, l) =>
            {
                if (l.Quien == "TRIPULANTE" && (l.Id == "T03" || l.Id == "T04" || l.Id == "T05"))
                {
                    // mientras lo explica, el botón enseña lo que dice
                    Cam.Plano(mesa + dirTu * 2.2f + Vector3.up * 1.4f, mesa + Vector3.up * 0.4f, false, 2.5f);
                    StartCoroutine(Demostracion(l.Id));
                    tripulante.Una("Yes");
                }
                else if (l.Quien == "TRIPULANTE") { PlanoHombro(Prota, tripulante, 0.8f); tripulante.Una("Yes"); }
                else if (l.Quien == "PROTA") { PlanoHombro(tripulante, Prota, -0.8f); Prota.Una(l.Id == "M03" ? "Yes" : "No"); }
                else if (l.Quien == "VORTICE")
                {
                    if (l.Id == "M06" || l.Id == "M07" || l.Id == "M10")
                    {
                        // mientras lo explica, la caja enseña lo que dice
                        Cam.Plano(mesa + dirTu * 2.4f + Vector3.up * 1.7f, mesa + Vector3.up * 0.3f, false, 2.5f);
                        StartCoroutine(Demostracion(l.Id));
                    }
                    else PlanoCapitan();
                    vortice.Una(Random.value < 0.5f ? "Wave" : "Yes");
                }
                else Cam.Plano(P("CamSala"), mesa + Vector3.up * 0.8f, false, 1.5f);
            };
            yield return Decir(primera ? GuionAventura.ManotazoLlegada() : GuionAventura.ManotazoReglasCortas());
            DialogoUI.AlLinea = null;
            Mostrar(Objeto.Nada, false);
            d0.ManotazoVisto = true;
            Aventura.Guardar();

            yield return Partido();
        }

        IEnumerator Demostracion(string id)
        {
            var orden = id == "T03" ? new[] { Objeto.Moneda, Objeto.Monton, Objeto.Cofre }
                      : id == "T04" ? new[] { Objeto.Bomba, Objeto.Falsa }
                      : id == "T05" ? new[] { Objeto.Estrella }
                      : new[] { Objeto.Garfio };
            foreach (var o in orden)
            {
                if (!DialogoUI.Activo) break;
                Mostrar(o, false);
                yield return new WaitForSeconds(1.3f);
            }
        }

        /// <summary>Plano del capitán gigante desde abajo, por encima de la mesa: se ve enorme y amenazante.</summary>
        void PlanoCapitan()
        {
            if (capitanGigante == null) { PlanoHombro(Prota, vortice, 0.8f); return; }
            var cara = capitanGigante.Cara;
            var dir = cara - mesa; dir.y = 0; dir.Normalize();
            var lado = Vector3.Cross(Vector3.up, dir);
            Cam.Plano(mesa - dir * 0.4f + lado * 0.9f + Vector3.up * 1.6f, cara + Vector3.down * 0.35f, false, 2.5f);
        }

        /// <summary>Dónde se sienta cada uno: 0 tú, 1 y 2 los sirvientes, 3 el capitán (en su trono, al fondo).</summary>
        Vector3 PosAsiento(int i) => i == 3 ? P("Capitan") : P("Asiento_" + (i == 2 ? 3 : i));
        float YawAsiento(int i) => i == 3 ? Yaw("Capitan") : Yaw("Asiento_" + (i == 2 ? 3 : i));

        void Activar(params int[] quienes)
        {
            for (int i = 0; i < 4; i++)
            {
                activo[i] = System.Array.IndexOf(quienes, i) >= 0;
                var x = j[i];
                if (x.Puno != null) x.Puno.gameObject.SetActive(activo[i]);
                if (x.Manga != null) x.Manga.gameObject.SetActive(activo[i]);
                if (marcoMarcador[i] != null) marcoMarcador[i].gameObject.SetActive(activo[i]);
            }
        }

        // ───────── El partido ─────────

        IEnumerator Partido()
        {
            foreach (var x in j) { x.Puntos = 0; x.Racha = 0; x.AtontadoHasta = 0; x.DobleHasta = 0; }
            borracho = false;
            cansadoHasta = 0f;
            HUD.Ocultar(true);
            MostrarInterfaz(true);

            for (partida = 1; partida <= Partidas; partida++)
            {
                switch (partida)
                {
                    case 1: Activar(0, 1); break;                                       // práctica con un sirviente
                    case 2: yield return Escena(GuionAventura.ManotazoRonda2()); Activar(0, 1, 2); break;   // el capitán habla; dos sirvientes
                    case 3: yield return Escena(GuionAventura.ManotazoRonda3()); Activar(0, 1, 2, 3); break; // entra el capitán
                    default:
                        Mostrar(Objeto.Garfio, false);                                     // enseña el garfio mientras lo presenta
                        yield return Escena(GuionAventura.ManotazoRonda4());
                        Mostrar(Objeto.Nada, false);
                        Activar(0, 1, 2, 3); break;                                         // capitán veloz y el garfio
                }

                yield return UnaPartida();

                int lider = Enumerable.Range(0, 4).Where(i => activo[i]).OrderByDescending(i => j[i].Puntos).First();
                if (j[lider].Pe != null) j[lider].Pe.Una("Wave");
                foreach (var pe in publico) pe.Una(Random.value < 0.5f ? "Yes" : "Wave");
                txtCentro.text = "RONDA " + partida + " TERMINADA\n<size=14> </size>\n" + Clasificacion();
                txtCentro.color = UIKit.OroTexto;
                yield return new WaitForSeconds(3f);
                txtCentro.text = "";
            }

            MostrarInterfaz(false);
            HUD.Ocultar(false);
            borracho = false;
            bool gana = j[0].Puntos > j.Skip(1).Max(x => x.Puntos);   // hay que ganar a los sirvientes… y al capitán
            var d = Aventura.D;
            if (gana)
            {
                Sonido.Fx("victoria", 1f);
                foreach (var pe in publico) pe.Una("Wave");
                Prota.Una("Wave");
                StartCoroutine(LluviaDeOro(j[0], 30));
                d.Doblones += j[0].Puntos;
                PlanoCapitan();
                yield return Decir(GuionAventura.ManotazoGanado());
                d.Paso = PasoAventura.FinCapitulo;
                Aventura.Guardar();
                yield return HUD.Fundido(1f, 1.2f);
                yield return HUD.Titulo("FIN DEL CAPÍTULO 1", 3.5f, "Has ganado " + j[0].Puntos + " doblones en el Manotazo");
                Aventura.Menu();
            }
            else
            {
                Sonido.Fx("derrota", 1f);
                vortice.Una("Yes");
                Prota.Una("No");
                PlanoCapitan();
                yield return Decir(GuionAventura.ManotazoPerdido());
                var r = new int[1];
                yield return HUD.Elegir("No has ganado el Manotazo (" + j[0].Puntos + " doblones).", new[] { "Revancha", "Volver al menú" }, r);
                if (r[0] == 0) { yield return Escena(GuionAventura.ManotazoReglasCortas()); yield return Partido(); }
                else Aventura.Menu();
            }
        }

        IEnumerator Escena(List<Linea> lineas)
        {
            MostrarInterfaz(false);
            HUD.Ocultar(false);
            PlanoCapitan();
            vortice.Una("Wave");
            yield return Decir(lineas);
            HUD.Ocultar(true);
            MostrarInterfaz(true);
        }

        IEnumerator UnaPartida()
        {
            reloj = partida == 1 ? 18f : DuracionPartida;
            bool final = partida == Partidas;
            txtPartida.text = "RONDA " + partida + " / " + Partidas + "   ·   "
                + (partida == 1 ? "<color=#9be7ff>PRÁCTICA con un sirviente</color>"
                 : partida == 2 ? "<color=#ffcf7a>Dos sirvientes · la casa invita</color>"
                 : partida == 3 ? "<color=#c99aff>¡El capitán juega! · bebida más seguida</color>"
                 : "<color=#ff8ad8>Capitán VELOZ · ¡GARFIO LADRÓN! · todo vale doble</color>");
            txtCentro.color = Color.white;
            for (int c = 3; c >= 1; c--)
            {
                txtCentro.text = "<size=120>" + c + "</size>";
                Sonido.Fx("clic_madera", 0.9f, 0.9f + 0.1f * (3 - c));
                yield return new WaitForSeconds(0.6f);
            }
            txtCentro.text = "<size=110>¡YA!</size>";
            Sonido.Fx("canon", 0.6f, 1.3f);
            jugando = true;
            StartCoroutine(BorrarCentro(0.5f));

            // la casa invita: en la 2ª una vez; en la 3ª, más seguido
            if (partida == 2) StartCoroutine(Bebida(Random.Range(5f, 9f), 8f));
            if (partida == 3) { StartCoroutine(Bebida(Random.Range(2.5f, 4.5f), 6f)); StartCoroutine(Bebida(Random.Range(11f, 13f), 6f)); }

            while (reloj > 0f)
            {
                float espera = partida == 1 ? Random.Range(1.0f, 1.8f) : Random.Range(0.6f, 1.5f);
                for (float t = 0; t < espera && reloj > 0f; t += Time.deltaTime) yield return null;
                if (reloj <= 0f) break;
                var o = Sortear();
                Mostrar(o);
                int mio = idObjeto;
                for (int i = 1; i < 4; i++) if (activo[i]) StartCoroutine(Bot(i, mio, o));
                float vida = o == Objeto.Cofre ? 0.95f : o == Objeto.Bomba || o == Objeto.Falsa ? 1.5f : partida == 1 ? 2.2f : 1.6f;
                for (float t = 0; t < vida && actual != Objeto.Nada && idObjeto == mio && reloj > 0f; t += Time.deltaTime) yield return null;
                if (idObjeto == mio && actual != Objeto.Nada) Mostrar(Objeto.Nada);
            }
            jugando = false;
            borracho = false;
            txtAviso.text = "";
            Mostrar(Objeto.Nada);
        }

        /// <summary>El capitán te invita a una copa en mitad de la ronda: un rato borracho (la mano no obedece).</summary>
        IEnumerator Bebida(float cuando, float dura)
        {
            for (float t = 0; t < cuando; t += Time.deltaTime) { if (!jugando) yield break; yield return null; }
            HUD.Toast("VÓRTICE: «¡Bebe, bebe! Invita la casa…»", new Color(0.8f, 0.6f, 1f), 2.5f);
            if (capitanGigante != null) capitanGigante.Gesto("Brindis"); else if (vortice != null) vortice.Una("Wave");
            yield return Beber();
            if (!jugando) yield break;
            borracho = true;
            Sonido.Fx("recoger_2", 0.9f, 0.7f);
            for (float t = 0; t < dura; t += Time.deltaTime) { if (!jugando) break; yield return null; }
            if (jugando) Flotar("Se te pasa la borrachera…", new Color(0.8f, 0.9f, 1f), 0.9f);
            borracho = false;
        }

        Objeto Sortear()
        {
            float r = Random.value;
            if (partida == Partidas && r < 0.13f) return Objeto.Garfio;   // el nuevo: roba 10 monedas
            if (partida == Partidas) r = 0.13f + r * 0.87f;
            if (r < 0.40f) return Objeto.Moneda;
            if (r < 0.58f) return Objeto.Monton;
            if (r < 0.64f) return Objeto.Cofre;
            if (r < 0.70f) return Objeto.Estrella;
            if (r < 0.86f) return Objeto.Bomba;
            return Objeto.Falsa;
        }

        IEnumerator BorrarCentro(float t) { yield return new WaitForSeconds(t); if (txtCentro.text.Contains("¡YA!")) txtCentro.text = ""; }

        // ───────── Cada fotograma ─────────

        void Update()
        {
            if (j[0] == null || lienzo == null) return;
            var kb = Keyboard.current; var ms = Mouse.current;
            bool libre = !DialogoUI.Activo && !HUDAventura.Eligiendo;

            if (jugando && libre)
            {
                reloj -= Time.deltaTime;
                txtReloj.text = Mathf.CeilToInt(Mathf.Max(0, reloj)).ToString();
                txtReloj.color = reloj < 5f ? new Color(1f, 0.4f, 0.3f) : Color.white;
                int seg = Mathf.CeilToInt(reloj);
                if (reloj < 5f && seg != ultimoTic && seg > 0) { ultimoTic = seg; Sonido.Fx("clic_madera", 0.7f, 1.9f); txtReloj.rectTransform.localScale = Vector3.one * 1.35f; }
                txtReloj.rectTransform.localScale = Vector3.Lerp(txtReloj.rectTransform.localScale, Vector3.one, Time.deltaTime * 8f);

                bool golpe = (kb != null && kb.spaceKey.wasPressedThisFrame) || (ms != null && ms.leftButton.wasPressedThisFrame);
                bool aparta = (kb != null && kb.eKey.wasPressedThisFrame) || (ms != null && ms.rightButton.wasPressedThisFrame);
                if (aparta) StartCoroutine(Apartar(j[0]));
                MoverManoConRaton(ms);
                if (golpe) IntentarGolpe();
            }
            else manoLista = false;
            // la cabeza sigue un poco a tu mano
            {
                var lado0 = Vector3.Cross(Vector3.up, dirTu);
                float objX = jugando && manoLista ? Mathf.Clamp(Vector3.Dot(manoActual - mesa, lado0) * 3.2f, -9f, 9f) : 0f;
                mirarX = Mathf.Lerp(mirarX, objX, Time.deltaTime * 3f);
                mirarY = Mathf.Lerp(mirarY, 0f, Time.deltaTime * 3f);
            }
            CamaraAventura.OcultarCursor = jugando && lienzo.enabled && Application.isFocused;

            if (lienzo.enabled) CamaraPrimeraPersona();
            else if (protaOculto) MostrarProta(true);

            for (int i = 0; i < 4; i++)
            {
                var x = j[i];
                string extra = Time.time < x.DobleHasta ? "  <color=#fff07a>×2</color>" : x.Racha >= 3 ? "  <color=#ff9a3a>racha " + x.Racha + "</color>" : "";
                marcador[i].text = "<size=20>" + x.Nombre + "</size>\n" + x.Puntos + "<size=22>" + extra + "</size>";
                bool at = Time.time < x.AtontadoHasta;
                if (x.Estrellas != null) { x.Estrellas.gameObject.SetActive(at); x.Estrellas.Rotate(0, 540f * Time.deltaTime, 0, Space.World); }
                if (x.Aura != null) x.Aura.gameObject.SetActive(Time.time < x.DobleHasta);
                if (x.PunoR != null)
                    x.PunoR.material.SetColor("_BaseColor", at ? Color.Lerp(Color.white, new Color(1f, 0.4f, 0.4f), 0.5f + 0.5f * Mathf.Sin(Time.time * 12f))
                        : Time.time < x.DobleHasta ? Color.Lerp(Color.white, new Color(1f, 0.95f, 0.4f), 0.5f + 0.5f * Mathf.Sin(Time.time * 8f)) : Color.white);
                if (!x.Golpeando)
                {
                    Vector3 meta = x.Apartado ? x.Fuera : x.Reposo + Vector3.up * Mathf.Sin(Time.time * 2f + i) * 0.03f;
                    if (i == 0 && manoLista && !x.Apartado)
                    {
                        meta = manoActual;
                        if (Time.time < cansadoHasta) meta += Vector3.down * 0.12f + Vector3.right * Mathf.Sin(Time.time * 3f) * 0.03f;   // mano caída de cansancio
                    }
                    x.Puno.position = Vector3.Lerp(x.Puno.position, meta, Time.deltaTime * (i == 0 ? 22f : 14f));
                }
                ActualizarBrazo(x);
            }
            var yo = j[0];
            txtEstado.text = Time.time < cansadoHasta ? "<color=#ffb04a>CANSADO… recuperando el aliento " + (cansadoHasta - Time.time).ToString("0.0") + " s</color>"
                           : Time.time < yo.AtontadoHasta ? "<color=#ff6a5a>ATONTADO " + (yo.AtontadoHasta - Time.time).ToString("0.0") + " s</color>"
                           : borracho && jugando ? "<color=#c99aff>~ BORRACHO: tu mano no te obedece ~</color>"
                           : Time.time < yo.DobleHasta ? "<color=#fff07a>★ ×2 durante " + (yo.DobleHasta - Time.time).ToString("0.0") + " s</color>" : "";

            if (pedestal != null)
            {
                if (actual == Objeto.Cofre) cajaObjetos.Rotate(0, 60f * Time.deltaTime, 0, Space.World);
                else if (actual != Objeto.Nada) cajaObjetos.Rotate(Vector3.Cross(Vector3.up, dirTu), (actual == Objeto.Falsa ? 140f : 220f) * Time.deltaTime, Space.World);
                cajaObjetos.localScale = Vector3.Lerp(cajaObjetos.localScale, Vector3.one, Time.deltaTime * 10f);
                if (actual == Objeto.Falsa) cajaObjetos.localPosition = new Vector3(Mathf.Sin(Time.time * 47f) * 0.025f, AlturaGolpe + 0.12f, Mathf.Cos(Time.time * 39f) * 0.02f);
                else cajaObjetos.localPosition = Vector3.Lerp(cajaObjetos.localPosition, new Vector3(0, actual == Objeto.Nada ? 0.3f : AlturaGolpe + 0.12f + Mathf.Sin(Time.time * 3f) * 0.04f, 0), Time.deltaTime * 18f);
                if (botonCentro != null)
                {
                    botonCentro.localScale = Vector3.Lerp(botonCentro.localScale, new Vector3(0.36f, 0.16f, 0.36f), Time.deltaTime * 12f);
                    // se ilumina cuando tu mano está justo encima: ahí el manotazo cuenta
                    var sobre = manoActual - mesa; sobre.y = 0;
                    bool encima = jugando && manoLista && sobre.magnitude - Alcance <= RadioBoton - 0.18f;   // al alcance de tu manotazo
                    var mr = botonCentro.GetComponent<Renderer>().material;
                    mr.SetColor("_EmissionColor", encima ? new Color(1.4f, 0.8f, 0.1f) * (1f + 0.3f * Mathf.Sin(Time.time * 12f)) : new Color(0.6f, 0.05f, 0.02f));
                }
                if (luzCaja != null) luzCaja.intensity = Mathf.Lerp(luzCaja.intensity, actual == Objeto.Nada ? 0.4f : 3.2f, Time.deltaTime * 10f);
            }
            if (vineta != null) vineta.color = new Color(0.35f, 0f, 0.45f, borracho && jugando ? 0.2f + 0.08f * Mathf.Sin(Time.time * 2f) : 0f);
        }

        bool protaOculto;
        Vector3? ojosFP;
        float fovNormal = -1f;

        /// <summary>Esconde o muestra el cuerpo del pirata (en primera persona no debe taparte la vista; su brazo y su guante sí se ven).</summary>
        void MostrarProta(bool si)
        {
            protaOculto = !si;
            if (Prota != null) foreach (var r in Prota.GetComponentsInChildren<Renderer>()) r.enabled = si;
            var c = Camera.main;
            if (c != null)
            {
                if (fovNormal < 0f) fovNormal = c.fieldOfView;
                c.fieldOfView = si ? fovNormal : 68f;
            }
            if (si && Cam != null) Cam.Roll = 0f;
        }

        void CamaraPrimeraPersona()
        {
            // los ojos de tu pirata: sentado a la mesa, mirando a la caja dorada; tu brazo y tu guante entran por abajo a la derecha
            if (!protaOculto) MostrarProta(false);
            var lado = Vector3.Cross(Vector3.up, dirTu);
            if (ojosFP == null) ojosFP = (Prota != null ? Prota.Cabeza : mesa + dirTu * 2.6f + Vector3.up * 1.6f) - Vector3.up * 0.06f;
            var ojos = ojosFP.Value;
            var pos = mesa + dirTu * 1.95f + Vector3.up * 1.15f;   // inclinado sobre la mesa: el botón queda cerca y tu mano, debajo del premio
            var mira = mesa + Vector3.up * 0.32f;
            // el ratón deja mirar un poco alrededor (a los rivales, al capitán)
            var dir = mira - pos;
            dir = Quaternion.AngleAxis(mirarX * 2.6f, Vector3.up) * dir;
            dir = Quaternion.AngleAxis(-mirarY * 2.2f, lado) * dir;
            mira = pos + dir;
            float roll = 0f;
            if (borracho && jugando)
            {
                // borracho: todo se balancea y se inclina
                pos += new Vector3(Mathf.Sin(Time.time * 1.3f) * 0.12f, Mathf.Sin(Time.time * 0.9f) * 0.07f, Mathf.Cos(Time.time * 1.1f) * 0.1f);
                mira += new Vector3(Mathf.Sin(Time.time * 1.7f) * 0.35f, Mathf.Sin(Time.time * 1.2f) * 0.12f, Mathf.Cos(Time.time * 1.4f) * 0.25f);
                roll = Mathf.Sin(Time.time * 0.8f) * 9f;
            }
            // al golpear, la cabeza se inclina un poco hacia la caja
            if (j[0] != null && j[0].Golpeando) pos += (mesa - pos).normalized * 0.12f;
            if (sacudida > 0f) { pos += Random.insideUnitSphere * sacudida * 0.6f; roll += Random.Range(-4f, 4f) * sacudida; sacudida = Mathf.Max(0f, sacudida - Time.deltaTime * 0.6f); }
            Cam.Roll = roll;
            Cam.Plano(pos, mira, true);
        }

        void OnDisable() { CamaraAventura.OcultarCursor = false; }

        // ───────── Golpes ─────────

        /// <summary>Tu guante sigue al ratón sobre la mesa. Borracho: va con retraso y se tambalea.</summary>
        void MoverManoConRaton(Mouse ms)
        {
            var cam = Camera.main;
            if (cam == null || ms == null) return;
            float alto = mesa.y + AlturaMano;
            var rayo = cam.ScreenPointToRay(ms.position.ReadValue());
            var plano = new Plane(Vector3.up, new Vector3(0, alto, 0));
            float d;
            if (plano.Raycast(rayo, out d)) manoObjetivo = rayo.GetPoint(d);
            // dentro de la mesa y al alcance de tu brazo
            var c = manoObjetivo - mesa; c.y = 0;
            if (c.magnitude > 1.95f) c = c.normalized * 1.95f;
            // la mano espera fuera del botón (no tapa el premio); el golpe es el que se lanza hacia él
            if (c.magnitude < 0.62f) { c = c + dirTu * 0.62f; c = (c.sqrMagnitude > 0.0001f ? c.normalized : dirTu) * 0.62f; }   // siempre de tu lado del botón
            manoObjetivo = new Vector3(mesa.x + c.x, alto, mesa.z + c.z);
            var r = manoObjetivo - j[0].Reposo; r.y = 0;
            if (r.magnitude > 2.4f) manoObjetivo = j[0].Reposo + r.normalized * 2.4f;
            var meta = manoObjetivo;
            float rapidez = 30f;
            if (borracho)
            {
                meta += new Vector3(Mathf.Sin(Time.time * 2.3f) * 0.32f, 0, Mathf.Cos(Time.time * 1.7f) * 0.28f)
                      + new Vector3(Mathf.Sin(Time.time * 5.1f) * 0.08f, 0, Mathf.Sin(Time.time * 4.3f) * 0.08f);
                rapidez = 3.2f;
            }
            if (!manoLista) { manoActual = j[0].Puno.position; manoLista = true; }
            manoActual = Vector3.Lerp(manoActual, meta, 1f - Mathf.Exp(-rapidez * Time.deltaTime));
        }

        /// <summary>Clic: manotazo donde está tu mano. Solo cuenta si cae sobre el botón. Golpear sin parar te cansa.</summary>
        void IntentarGolpe()
        {
            var x = j[0];
            if (Time.time < cansadoHasta) { Flotar("¡CANSADO!", new Color(1f, 0.7f, 0.3f), 0.6f); return; }
            if (Time.time < x.AtontadoHasta) { Flotar("¡ATONTADO!", Colores[0], 0.7f); return; }
            if (x.Golpeando) return;
            // cansancio: demasiados golpes seguidos
            clics.Add(Time.time);
            clics.RemoveAll(t => Time.time - t > VentanaCansancio);
            if (clics.Count >= ClicsParaCansarse)
            {
                clics.Clear();
                cansadoHasta = Time.time + CansancioSeg;
                x.AtontadoHasta = Mathf.Max(x.AtontadoHasta, cansadoHasta);
                x.Racha = 0;
                Flotar("¡TE CANSASTE!  3 s sin poder robar", new Color(1f, 0.7f, 0.3f), 1.2f);
                Sonido.Fx("dolor_2", 0.8f, 0.8f);
                if (x.Pe != null) x.Pe.Una("HitReact");
                return;
            }
            if (borracho) { StartCoroutine(GolpeRetrasado()); return; }
            GolpeEnMano();
        }

        void GolpeEnMano()
        {
            var x = j[0];
            var punto = manoLista ? manoActual : x.Puno.position;
            // ¿le das a la mano ladrona del capitán?
            if (ladronEn.HasValue && Vector3.Distance(new Vector3(punto.x, 0, punto.z), new Vector3(ladronEn.Value.x, 0, ladronEn.Value.z)) < 0.8f)
            {
                defendido = true;
                StartCoroutine(AnimarGolpe(x, ladronEn.Value));
                return;
            }
            // el manotazo es un choque hacia delante: la mano se lanza hacia el objeto (hasta ~1 m)
            var h = punto - mesa; h.y = 0;
            var haciaCentro = -h;
            float avance = Mathf.Min(Alcance, Mathf.Max(0f, haciaCentro.magnitude - 0.18f));
            var llega = punto + (haciaCentro.sqrMagnitude > 0.0001f ? haciaCentro.normalized * avance : Vector3.zero);
            llega.y = mesa.y + AlturaGolpe;   // la mano se lanza hacia delante y un poco hacia arriba, contra el premio
            var final = llega - mesa; final.y = 0;
            if (final.magnitude <= RadioBoton) { Golpe(0, llega); return; }
            // no llegas: choque en el aire
            StartCoroutine(AnimarGolpe(x, llega));
            Sonido.Fx("clic_madera", 0.4f, 0.5f);
            x.Racha = 0;
        }

        IEnumerator GolpeRetrasado()
        {
            yield return new WaitForSeconds(RetrasoBorracho);
            if (jugando && Time.time >= j[0].AtontadoHasta) GolpeEnMano();
        }

        IEnumerator Bot(int i, int mio, Objeto o)
        {
            if (Time.time < j[i].AtontadoHasta) yield break;
            bool capitan = i == 3;
            float prob = o == Objeto.Bomba ? 0.07f : o == Objeto.Falsa ? (capitan ? 0.05f : 0.28f) : o == Objeto.Cofre ? 0.85f : o == Objeto.Garfio ? (capitan ? 0.97f : 0.7f) : 0.8f;
            if (capitan) prob = Mathf.Max(prob, o == Objeto.Bomba || o == Objeto.Falsa ? prob : partida >= 4 ? 0.95f : 0.9f);   // el capitán casi nunca deja pasar el oro
            if (partida == 1) prob *= 0.75f;
            if (Random.value > prob) yield break;
            float reaccion = capitan ? (partida >= 4 ? Random.Range(0.15f, 0.3f) : Random.Range(0.28f, 0.52f))   // 3ª: rápido · 4ª: velocísimo
                           : partida == 1 ? Random.Range(0.85f, 1.4f) : Random.Range(0.5f, 1.05f);
            yield return new WaitForSeconds(reaccion * (o == Objeto.Falsa ? 1.2f : 1f));
            if (jugando && idObjeto == mio && actual != Objeto.Nada && Time.time >= j[i].AtontadoHasta) Golpe(i);
        }

        void Golpe(int i, Vector3? destino = null)
        {
            var x = j[i];
            x.Apartado = false;
            StartCoroutine(AnimarGolpe(x, destino ?? x.Boton));
            if (cajaObjetos != null && actual != Objeto.Nada) cajaObjetos.localScale = Vector3.one * 1.45f;   // ¡choque!
            if (x.Pe != null) x.Pe.Una("Punch");
            Sonido.Fx("clic_madera", 1f, 0.75f + 0.1f * i);
            int mult = (partida == Partidas ? 2 : 1) * (Time.time < x.DobleHasta ? 2 : 1);
            switch (actual)
            {
                case Objeto.Moneda:
                case Objeto.Monton:
                case Objeto.Cofre:
                    {
                        int v = actual == Objeto.Moneda ? 3 : actual == Objeto.Monton ? 5 : 10;
                        x.Racha++;
                        int bonus = x.Racha >= 3 ? 2 : 0;
                        int total = v * mult + bonus;
                        x.Puntos += total;
                        bool cofre = actual == Objeto.Cofre;
                        Sonido.Fx("monedas", 1f, cofre ? 0.8f : 1f);
                        Flotar("+" + total + (bonus > 0 ? "  ¡RACHA!" : "") + (mult > 1 ? "  ×" + mult : ""), Colores[i], cofre ? 1.4f : 1f);
                        StartCoroutine(LluviaDeOro(x, actual == Objeto.Moneda ? 4 : actual == Objeto.Monton ? 7 : 14));
                        if (cofre) { sacudida = 0.08f; foreach (var pe in publico) pe.Una("Wave"); }
                        Reaccion(i, true);
                        Mostrar(Objeto.Nada);
                        break;
                    }
                case Objeto.Estrella:
                    x.DobleHasta = Time.time + 6f;
                    x.Racha++;
                    Sonido.Fx("recoger_1", 1f, 1.3f);
                    Flotar("★ ¡×2 DURANTE 6 s!", Colores[i], 1.2f);
                    Reaccion(i, true);
                    Mostrar(Objeto.Nada);
                    break;
                case Objeto.Bomba:
                    Mostrar(Objeto.Nada);
                    x.Racha = 0;
                    Explotar(x.Boton + Vector3.up * 0.2f, x, AtontadoBomba);
                    Flotar(i == 0 ? "¡BOOM! Atontado 3 s" : "¡BOOM!", Colores[i], 1.2f);
                    Reaccion(i, false);
                    break;
                case Objeto.Garfio:
                    {
                        // el garfio le roba 10 monedas al que más tiene (sin contarte a ti)
                        Mostrar(Objeto.Nada);
                        int victima = Enumerable.Range(0, 4).Where(k => k != i && activo[k]).OrderByDescending(k => j[k].Puntos).First();
                        int roba = Mathf.Min(10, j[victima].Puntos);
                        j[victima].Puntos -= roba;
                        x.Puntos += roba;
                        x.Racha++;
                        Sonido.Fx("cadenas", 1f, 0.9f);
                        Sonido.Fx("monedas", 0.8f, 0.7f);
                        Flotar((i == 0 ? "¡GARFIO! Le robas " : j[i].Nombre + " roba ") + roba + (i == 0 ? " a " + j[victima].Nombre : victima == 0 ? " ¡A TI!" : " a " + j[victima].Nombre), Colores[i], 1.3f);
                        if (roba > 0) StartCoroutine(LluviaDeOro(x, roba));
                        if (j[victima].Pe != null) j[victima].Pe.Una("HitReact");
                        sacudida = Mathf.Max(sacudida, victima == 0 ? 0.12f : 0.05f);
                        Reaccion(i, i == 0);
                        break;
                    }
                case Objeto.Falsa:
                    Mostrar(Objeto.Nada);
                    x.Racha = 0;
                    int quita = Mathf.Min(3, x.Puntos);
                    x.Puntos -= quita;
                    Sonido.Fx("risa_3", 0.9f);
                    Flotar("¡MONEDA FALSA!  −" + quita, new Color(0.75f, 0.45f, 1f), 1.1f);
                    Reaccion(i, false);
                    break;
                default:
                    if (i == 0) { x.Racha = 0; x.AtontadoHasta = Time.time + AtontadoVacio; Flotar("¡Caja vacía!", Colores[0], 0.8f); Sonido.Fx("dolor_2", 0.7f); }
                    break;
            }
        }

        void Reaccion(int i, bool bien)
        {
            for (int k = 0; k < 4; k++)
            {
                if (k == i || j[k].Pe == null) continue;
                if (!bien && Random.value < 0.6f) j[k].Pe.Una("Yes");          // se ríen
                else if (bien && Random.value < 0.3f) j[k].Pe.Una("No");       // fastidio
            }
            if (!bien && i == 0 && vortice != null) vortice.Una("Yes");
            if (Random.value < 0.35f && publico.Count > 0) publico[Random.Range(0, publico.Count)].Una(bien ? "Wave" : "Yes");
        }

        void Explotar(Vector3 pos, Jugador4 x, float atontado)
        {
            SlimeExplosivo.Estallido(pos, 0.9f);
            Sonido.Fx("impacto", 1f);
            sacudida = x == j[0] ? 0.22f : 0.08f;
            x.AtontadoHasta = Time.time + atontado;
            if (x.Pe != null) x.Pe.Una("HitReact");
        }

        IEnumerator Apartar(Jugador4 x)
        {
            if (x.Golpeando || x.Apartado) yield break;
            x.Apartado = true;
            if (defensaAbierta && x == j[0]) defendido = true;
            yield return new WaitForSeconds(0.7f);
            x.Apartado = false;
        }

        // ───────── Trampas del capitán ─────────

        IEnumerator AvisoDefensa(string texto)
        {
            defendido = false;
            defensaAbierta = true;
            txtAviso.text = texto + (texto.Contains("BOMBA") ? "\n<size=30>¡QUITA LA MANO DE AHÍ!  muévela  o  CLIC DERECHO / E</size>"
                                                              : "\n<size=30>¡DALE UN MANOTAZO A ESA MANO!  (o CLIC DERECHO / E)</size>");
            Sonido.Fx("acusacion", 0.8f, 1.2f);
            float ventana = borracho ? VentanaDefensa * 0.85f : VentanaDefensa;
            for (float t = 0; t < ventana && !defendido; t += Time.deltaTime)
            {
                txtAviso.color = Color.Lerp(new Color(1f, 0.3f, 0.2f), Color.white, Mathf.PingPong(t * 6f, 1f));
                yield return null;
            }
            defensaAbierta = false;
            txtAviso.text = "";
        }

        IEnumerator TrampaBomba(float cuando)
        {
            for (float t = 0; t < cuando; t += Time.deltaTime) { if (!jugando) yield break; yield return null; }
            HUD.Toast(GuionAventura.CapBomba, new Color(1f, 0.6f, 0.5f), 3f);
            vortice.Una("Punch");
            var b = Instantiate(modelos[Objeto.Bomba]);
            b.SetActive(true);
            b.transform.localScale = Vector3.one * 1.4f;
            var ini = P("Capitan") + Vector3.up * 2f;
            StartCoroutine(AvisoDefensa("¡EL CAPITÁN TE LANZA UNA BOMBA!"));
            var fin = j[0].Puno.position; fin.y = mesa.y + AlturaGolpe;
            for (float k = 0; k < 1f; k += Time.deltaTime / VentanaDefensa)
            {
                b.transform.position = Vector3.Lerp(ini, fin, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2f;
                b.transform.Rotate(300f * Time.deltaTime, 200f * Time.deltaTime, 0);
                yield return null;
            }
            Destroy(b);
            var lejos = j[0].Puno.position - fin; lejos.y = 0;
            if (defendido || j[0].Apartado || lejos.magnitude > 0.75f)
            {
                SlimeExplosivo.Estallido(fin, 0.6f);
                Sonido.Fx("impacto", 0.7f);
                j[0].Puntos += 2;
                Flotar("¡ESQUIVADA!  +2", new Color(0.6f, 1f, 0.6f), 1.2f);
                vortice.Una("No");
            }
            else
            {
                Explotar(fin, j[0], AtontadoBomba);
                Flotar("¡BOMBA DEL CAPITÁN! Atontado 3 s", Colores[0], 1.2f);
            }
        }

        IEnumerator TrampaLadron(float cuando)
        {
            for (float t = 0; t < cuando; t += Time.deltaTime) { if (!jugando) yield break; yield return null; }
            HUD.Toast(GuionAventura.CapLadron, new Color(0.8f, 0.6f, 1f), 3f);
            var mano = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(mano.GetComponent<Collider>());
            mano.transform.localScale = new Vector3(0.45f, 0.35f, 0.45f);
            mano.GetComponent<Renderer>().material = Mat(Reparto.Vortice.Color, 0.6f);
            var ini = P("Capitan") + Vector3.up * 1.6f;
            var fin = j[0].Reposo + Vector3.up * 0.15f;
            StartCoroutine(AvisoDefensa("¡UNA MANO VA A POR TUS MONEDAS!"));
            for (float k = 0; k < 1f && !defendido; k += Time.deltaTime / (VentanaDefensa * 1.35f))
            {
                mano.transform.position = Vector3.Lerp(ini, fin, k * k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f;
                ladronEn = mano.transform.position;
                yield return null;
            }
            ladronEn = null;
            if (defendido)
            {
                Sonido.Fx("impacto", 0.8f, 1.3f);
                j[0].Puntos += 2;
                Flotar("¡MANOTAZO AL LADRÓN!  +2", new Color(0.6f, 1f, 0.6f), 1.2f);
                if (!j[0].Golpeando) StartCoroutine(AnimarGolpe(j[0], mano.transform.position));
                vortice.Una("HitReact");
            }
            else
            {
                int roba = Mathf.Min(6, j[0].Puntos);
                j[0].Puntos -= roba;
                Sonido.Fx("moneda_caida", 1f);
                Flotar(roba > 0 ? "−" + roba + "  ¡TE ROBAN!" : "¡Bolsillos vacíos!", new Color(0.8f, 0.6f, 1f), 1.1f);
                vortice.Una("Yes");
            }
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.45f) { mano.transform.position = Vector3.Lerp(fin, ini, k); yield return null; }
            Destroy(mano);
        }

        IEnumerator TrampaHumo(float cuando)
        {
            for (float t = 0; t < cuando; t += Time.deltaTime) { if (!jugando) yield break; yield return null; }
            HUD.Toast(GuionAventura.CapHumo, new Color(0.8f, 0.8f, 0.8f), 3f);
            humo.gameObject.SetActive(true);
            for (float t = 0; t < 2.8f && jugando; t += Time.deltaTime)
            {
                float a = t < 0.3f ? t / 0.3f : t > 2.3f ? (2.8f - t) / 0.5f : 1f;
                humo.color = new Color(0.6f, 0.6f, 0.63f, 0.92f * a);
                humo.rectTransform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * 3f));
                yield return null;
            }
            humo.gameObject.SetActive(false);
        }

        /// <summary>La botella de grog del capitán se desliza por la mesa hasta ti… y te la bebes.</summary>
        IEnumerator Beber()
        {
            if (botellaObj == null) botellaObj = GameObject.Find("Botella_Grog");
            var botella = botellaObj;
            if (botella != null)
            {
                if (!botellaGuardada) { botellaInicio = botella.transform.position; botellaGuardada = true; }
                botella.transform.position = botellaInicio;
                botella.SetActive(true);
                var ini = botella.transform.position;
                var fin = j[0].Reposo + Vector3.up * 0.05f;
                fin.y = ini.y;
                Sonido.Fx("crujido_1", 0.7f, 1.4f);
                for (float k = 0; k < 1f; k += Time.deltaTime / 0.9f)
                {
                    botella.transform.position = Vector3.Lerp(ini, fin, 1f - (1f - k) * (1f - k));
                    botella.transform.Rotate(0, 360f * Time.deltaTime, 0);
                    yield return null;
                }
                Prota.Una("Yes");
                Sonido.Fx("recoger_2", 1f, 0.6f);
                for (float k = 0; k < 1f; k += Time.deltaTime / 0.5f)
                {
                    botella.transform.position = Vector3.Lerp(fin, Prota.Cabeza, k);
                    yield return null;
                }
                botella.SetActive(false);
                Flotar("¡GLUP, GLUP… HIP!", new Color(0.8f, 0.6f, 1f), 1.2f);
                yield return new WaitForSeconds(0.8f);
            }
        }

        // ───────── Efectos ─────────

        IEnumerator LluviaDeOro(Jugador4 x, int n)
        {
            var mOro = Mat(new Color(1f, 0.75f, 0.15f), 0.8f);
            var piezas = new List<Transform>();
            var vel = new List<Vector3>();
            for (int k = 0; k < n; k++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(c.GetComponent<Collider>());
                c.GetComponent<Renderer>().sharedMaterial = mOro;
                c.transform.position = mesa + Vector3.up * 0.4f;
                c.transform.localScale = new Vector3(0.14f, 0.012f, 0.14f);
                c.transform.rotation = Random.rotation;
                piezas.Add(c.transform);
                var haciaJ = x.Reposo - mesa; haciaJ.y = 0;
                vel.Add(haciaJ.normalized * Random.Range(1.2f, 2.4f) + Random.insideUnitSphere * 0.8f + Vector3.up * Random.Range(2.5f, 4f));
            }
            for (float t = 0; t < 1.1f; t += Time.deltaTime)
            {
                for (int k = 0; k < piezas.Count; k++)
                {
                    vel[k] += Vector3.down * 9f * Time.deltaTime;
                    var p = piezas[k].position + vel[k] * Time.deltaTime;
                    if (p.y < mesa.y + 0.02f) { p.y = mesa.y + 0.02f; vel[k] = new Vector3(vel[k].x * 0.5f, -vel[k].y * 0.35f, vel[k].z * 0.5f); }
                    piezas[k].position = p;
                    piezas[k].Rotate(400f * Time.deltaTime, 0, 300f * Time.deltaTime);
                }
                yield return null;
            }
            foreach (var p in piezas) Destroy(p.gameObject);
        }

        // ───────── La caja y las manos ─────────

        static Material Mat(Color c, float brillo = 0f)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh);
            m.SetColor("_BaseColor", c);
            m.color = c;
            if (brillo > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * brillo); }
            return m;
        }

        GameObject Pieza(PrimitiveType tipo, Transform padre, Vector3 posLocal, Vector3 escala, Material m, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(tipo);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        void ConstruirCaja()
        {
            var raiz = new GameObject("CajaManotazo").transform;
            raiz.position = mesa;
            var oro = Mat(new Color(1f, 0.78f, 0.1f), 0.25f);
            var blanco = Mat(new Color(0.97f, 0.97f, 0.95f), 0.15f);
            var metal = Mat(new Color(0.78f, 0.78f, 0.82f), 0.05f);
            var tornillo = Mat(new Color(0.55f, 0.42f, 0.05f));
            // un botón pequeño en el centro: base dorada, anillo oscuro y la cúpula roja que todos quieren aplastar
            var oscuro = Mat(new Color(0.12f, 0.07f, 0.05f), 0.4f);
            var rojoBoton = Mat(new Color(0.9f, 0.12f, 0.08f), 0.7f);
            rojoBoton.EnableKeyword("_EMISSION"); rojoBoton.SetColor("_EmissionColor", new Color(0.6f, 0.05f, 0.02f));
            Pieza(PrimitiveType.Cylinder, raiz, new Vector3(0, 0.02f, 0), new Vector3(0.78f, 0.02f, 0.78f), oro);
            Pieza(PrimitiveType.Cylinder, raiz, new Vector3(0, 0.05f, 0), new Vector3(0.6f, 0.03f, 0.6f), oscuro);
            Pieza(PrimitiveType.Cylinder, raiz, new Vector3(0, 0.08f, 0), new Vector3(0.48f, 0.02f, 0.48f), metal);
            botonCentro = Pieza(PrimitiveType.Sphere, raiz, new Vector3(0, 0.1f, 0), new Vector3(0.36f, 0.16f, 0.36f), rojoBoton).transform;
            botonCentro.name = "BotonCentral";
            for (int k = 0; k < 8; k++)
            {
                float an = k * 45f * Mathf.Deg2Rad;   // remaches alrededor
                Pieza(PrimitiveType.Sphere, raiz, new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)) * 0.34f + Vector3.up * 0.045f, Vector3.one * 0.045f, tornillo);
            }
            pedestal = raiz;
            cajaObjetos = new GameObject("Objetos").transform;
            cajaObjetos.SetParent(raiz, false);
            cajaObjetos.localPosition = new Vector3(0, 0.3f, 0);
            luzCaja = new GameObject("LuzCaja").AddComponent<Light>();
            luzCaja.transform.SetParent(raiz, false);
            luzCaja.transform.localPosition = new Vector3(0, 0.9f, 0);
            luzCaja.type = LightType.Point; luzCaja.range = 3.5f; luzCaja.intensity = 0.4f; luzCaja.color = new Color(1f, 0.9f, 0.6f);

            var mOro = Mat(new Color(1f, 0.72f, 0.12f), 0.6f);
            var mFalsa = Mat(new Color(0.85f, 0.62f, 0.2f), 0.35f);
            var mMorado = Mat(new Color(0.6f, 0.15f, 0.9f), 1.2f);
            var rojo = Mat(new Color(0.9f, 0.18f, 0.08f), 0.25f);
            var negro = Mat(new Color(0.1f, 0.08f, 0.07f));
            var chispaM = Mat(new Color(1f, 0.85f, 0.3f), 3f);
            var madera = Mat(new Color(0.5f, 0.28f, 0.12f));
            var estrellaM = Mat(new Color(1f, 0.95f, 0.35f), 1.6f);

            var moneda = Nuevo(Objeto.Moneda);
            Pieza(PrimitiveType.Cylinder, moneda, Vector3.zero, new Vector3(0.6f, 0.045f, 0.6f), mOro);
            Pieza(PrimitiveType.Cube, moneda, new Vector3(0, 0.05f, 0), new Vector3(0.22f, 0.02f, 0.14f), Mat(new Color(1f, 0.55f, 0.05f), 0.6f));

            var monton = Nuevo(Objeto.Monton);
            Pieza(PrimitiveType.Cylinder, monton, new Vector3(-0.17f, 0f, -0.1f), new Vector3(0.42f, 0.04f, 0.42f), mOro);
            Pieza(PrimitiveType.Cylinder, monton, new Vector3(0.18f, 0.03f, -0.08f), new Vector3(0.42f, 0.04f, 0.42f), mOro);
            Pieza(PrimitiveType.Cylinder, monton, new Vector3(0f, 0.06f, 0.19f), new Vector3(0.42f, 0.04f, 0.42f), mOro);

            var cofre = Nuevo(Objeto.Cofre);
            Pieza(PrimitiveType.Cube, cofre, new Vector3(0, 0.12f, 0), new Vector3(0.62f, 0.3f, 0.42f), madera);
            var tapa = Pieza(PrimitiveType.Cylinder, cofre, new Vector3(0, 0.27f, 0), new Vector3(0.42f, 0.31f, 0.42f), madera);
            tapa.transform.localRotation = Quaternion.Euler(0, 0, 90);
            Pieza(PrimitiveType.Cube, cofre, new Vector3(0, 0.15f, 0), new Vector3(0.66f, 0.06f, 0.46f), mOro);
            Pieza(PrimitiveType.Cube, cofre, new Vector3(0, 0.2f, 0.22f), new Vector3(0.1f, 0.12f, 0.04f), mOro);

            var estrella = Nuevo(Objeto.Estrella);
            for (int k = 0; k < 5; k++)
            {
                var punta = Pieza(PrimitiveType.Cube, estrella, Vector3.zero, new Vector3(0.12f, 0.08f, 0.5f), estrellaM, k * 72f);
                punta.transform.localPosition = Quaternion.Euler(0, k * 72f, 0) * new Vector3(0, 0.05f, 0.16f);
            }
            Pieza(PrimitiveType.Cylinder, estrella, new Vector3(0, 0.05f, 0), new Vector3(0.3f, 0.05f, 0.3f), estrellaM);

            var bomba = Nuevo(Objeto.Bomba);
            for (int k = 0; k < 3; k++)
            {
                var c = Pieza(PrimitiveType.Cylinder, bomba, new Vector3((k - 1) * 0.16f, 0.08f, 0), new Vector3(0.15f, 0.22f, 0.15f), rojo);
                c.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            Pieza(PrimitiveType.Cube, bomba, new Vector3(0, 0.08f, 0), new Vector3(0.5f, 0.16f, 0.07f), negro);
            Pieza(PrimitiveType.Sphere, bomba, new Vector3(0, 0.18f, 0.27f), Vector3.one * 0.09f, chispaM);
            var chispa = new GameObject("Chispa").AddComponent<Light>();
            chispa.transform.SetParent(bomba, false);
            chispa.transform.localPosition = new Vector3(0, 0.35f, 0.25f);
            chispa.type = LightType.Point; chispa.color = new Color(1f, 0.5f, 0.15f); chispa.range = 2.5f; chispa.intensity = 4f;

            // la mentira: parece una moneda… pero tiembla y tiene el borde morado
            var falsa = Nuevo(Objeto.Falsa);
            Pieza(PrimitiveType.Cylinder, falsa, Vector3.zero, new Vector3(0.66f, 0.03f, 0.66f), mMorado);
            Pieza(PrimitiveType.Cylinder, falsa, new Vector3(0, 0.01f, 0), new Vector3(0.58f, 0.045f, 0.58f), mFalsa);
            Pieza(PrimitiveType.Sphere, falsa, new Vector3(0, 0.05f, 0), new Vector3(0.18f, 0.04f, 0.18f), Mat(new Color(0.3f, 0.05f, 0.4f), 0.5f));

            // el garfio ladrón: una bolsa oscura con un garfio dorado
            var garfio = Nuevo(Objeto.Garfio);
            var bolsaM = Mat(new Color(0.22f, 0.08f, 0.26f), 0.3f);
            var garfioM = Mat(new Color(1f, 0.8f, 0.25f), 1.1f);
            Pieza(PrimitiveType.Sphere, garfio, new Vector3(0, 0.05f, 0), new Vector3(0.46f, 0.4f, 0.46f), bolsaM);
            Pieza(PrimitiveType.Cylinder, garfio, new Vector3(0, 0.26f, 0), new Vector3(0.2f, 0.05f, 0.2f), Mat(new Color(0.12f, 0.05f, 0.1f)));
            Pieza(PrimitiveType.Cube, garfio, new Vector3(0, 0.46f, 0), new Vector3(0.06f, 0.36f, 0.06f), garfioM);
            Pieza(PrimitiveType.Cube, garfio, new Vector3(0.1f, 0.62f, 0), new Vector3(0.24f, 0.06f, 0.06f), garfioM);
            Pieza(PrimitiveType.Cube, garfio, new Vector3(0.2f, 0.55f, 0), new Vector3(0.06f, 0.16f, 0.06f), garfioM);
            Pieza(PrimitiveType.Sphere, garfio, new Vector3(-0.12f, 0.08f, 0.2f), Vector3.one * 0.08f, garfioM);   // monedas que asoman
            Pieza(PrimitiveType.Sphere, garfio, new Vector3(0.1f, 0.13f, 0.2f), Vector3.one * 0.07f, garfioM);
            var luzG = new GameObject("LuzGarfio").AddComponent<Light>();
            luzG.transform.SetParent(garfio, false); luzG.transform.localPosition = Vector3.up * 0.4f;
            luzG.type = LightType.Point; luzG.color = new Color(1f, 0.4f, 0.85f); luzG.range = 2.2f; luzG.intensity = 3f;

            Mostrar(Objeto.Nada, false);
        }

        Transform Nuevo(Objeto o)
        {
            var go = new GameObject(o.ToString());
            go.transform.SetParent(cajaObjetos, false);
            modelos[o] = go;
            return go.transform;
        }

        void ConstruirMano(int i)
        {
            var x = j[i];
            var a = PosAsiento(i) - mesa; a.y = 0; a.Normalize();
            var lado = Vector3.Cross(Vector3.up, a);
            var asiento = PosAsiento(i);
            x.Hombro = asiento - a * 0.45f + Vector3.up * 1.3f + lado * 0.28f;
            x.Reposo = new Vector3(mesa.x, mesa.y + (i == 0 ? AlturaMano : AlturaGolpe), mesa.z) + a * (i == 0 ? 0.95f : 1.5f);
            x.Fuera = x.Reposo + a * 0.7f + Vector3.up * 0.35f;
            x.Boton = new Vector3(mesa.x, mesa.y + AlturaGolpe, mesa.z) + a * 0.2f;
            var brazo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(brazo.GetComponent<Collider>());
            brazo.name = "Brazo_" + i;
            brazo.GetComponent<Renderer>().material = Mat(Colores[i], 0.2f);
            brazo.GetComponent<Renderer>().enabled = false;   // de todos se ve solo la mano
            x.Brazo = brazo.transform;
            var puno = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(puno.GetComponent<Collider>());
            puno.name = "Puno_" + i;
            puno.transform.localScale = new Vector3(0.38f, 0.32f, 0.38f);
            x.PunoR = puno.GetComponent<Renderer>();
            x.PunoR.material = Mat(Color.white, 0.08f);
            x.Puno = puno.transform;
            x.Puno.position = x.Reposo;
            // guante de dibujo animado: nudillos, pulgar y el puño blanco de la manga
            var blanco = Mat(new Color(0.95f, 0.95f, 0.95f));
            Pieza(PrimitiveType.Sphere, x.Puno, new Vector3(0.45f, 0.05f, 0.1f), new Vector3(0.38f, 0.32f, 0.5f), blanco);
            var manga = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(manga.GetComponent<Collider>());
            manga.name = "Manga_" + i;
            manga.transform.localScale = new Vector3(0.3f, 0.06f, 0.3f);
            manga.GetComponent<Renderer>().sharedMaterial = blanco;
            x.Manga = manga.transform;
            for (int k = 0; k < 3; k++)
                Pieza(PrimitiveType.Sphere, x.Puno, new Vector3((k - 1) * 0.28f, 0.3f, -0.3f), Vector3.one * 0.32f, blanco);
            // estrellas de atontado
            x.Estrellas = new GameObject("Estrellas_" + i).transform;
            x.Estrellas.SetParent(x.Puno, false);
            x.Estrellas.localPosition = Vector3.up * 1.1f;
            var estrella = Mat(new Color(1f, 0.9f, 0.15f), 1.8f);
            for (int k = 0; k < 3; k++)
            {
                float ang = k * 120f * Mathf.Deg2Rad;
                Pieza(PrimitiveType.Sphere, x.Estrellas, new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 1.6f, Vector3.one * 0.5f, estrella);
            }
            x.Estrellas.gameObject.SetActive(false);
            // aura dorada del ×2
            x.Aura = new GameObject("Aura_" + i).transform;
            x.Aura.SetParent(x.Puno, false);
            var luzAura = x.Aura.gameObject.AddComponent<Light>();
            luzAura.type = LightType.Point; luzAura.color = new Color(1f, 0.9f, 0.3f); luzAura.range = 1.6f; luzAura.intensity = 5f;
            x.Aura.gameObject.SetActive(false);
            ActualizarBrazo(x);
        }

        void ActualizarBrazo(Jugador4 x)
        {
            if (x.Brazo == null) return;
            var desde = x.Hombro; var hasta = x.Puno.position - (x.Puno.position - x.Hombro).normalized * 0.12f;
            var v = hasta - desde;
            x.Brazo.position = (desde + hasta) * 0.5f;
            x.Brazo.rotation = Quaternion.FromToRotation(Vector3.up, v.normalized);
            x.Brazo.localScale = new Vector3(0.2f, v.magnitude * 0.5f, 0.2f);
            if (x.Manga != null)
            {
                x.Manga.position = hasta - v.normalized * 0.06f;
                x.Manga.rotation = x.Brazo.rotation;
            }
        }

        IEnumerator AnimarGolpe(Jugador4 x, Vector3 destino)
        {
            if (x.Golpeando) yield break;
            x.Golpeando = true;
            var desde = x.Puno.position;
            var dir = destino - desde; dir.y = 0;
            var atras = desde - (dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.zero) * 0.15f;
            // coge impulso un instante…
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.04f) { x.Puno.position = Vector3.Lerp(desde, atras, k); yield return null; }
            // …y sale disparada en línea recta, como un choque
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.07f) { x.Puno.position = Vector3.Lerp(atras, destino, k * k); yield return null; }
            x.Puno.position = destino;
            // aplastada por el choque (se achata en la dirección del golpe)
            var esc = x.Puno.localScale;
            x.Puno.localScale = new Vector3(0.46f, 0.36f, 0.26f);
            if (x == j[0]) sacudida = Mathf.Max(sacudida, 0.05f);
            yield return new WaitForSeconds(0.09f);
            x.Puno.localScale = new Vector3(0.38f, 0.32f, 0.38f);
            var vuelta = x == j[0] && manoLista ? manoActual : x.Reposo;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.16f) { x.Puno.position = Vector3.Lerp(destino, vuelta, 1f - (1f - k) * (1f - k)); yield return null; }
            x.Golpeando = false;
        }

        void Mostrar(Objeto o, bool sonar = true)
        {
            actual = o;
            idObjeto++;
            foreach (var kv in modelos) kv.Value.SetActive(kv.Key == o);
            if (cajaObjetos != null) cajaObjetos.rotation = Quaternion.LookRotation(dirTu);   // de cara a ti
            if (o != Objeto.Nada && cajaObjetos != null) cajaObjetos.localPosition = new Vector3(0, 0.25f, 0);   // sale del botón de un salto
            if (!sonar) return;
            if (o == Objeto.Bomba) Sonido.Fx("cadenas", 0.6f, 1.6f);
            else if (o == Objeto.Cofre) Sonido.Fx("recoger_2", 1f, 0.8f);
            else if (o == Objeto.Estrella) Sonido.Fx("recoger_1", 0.8f, 1.5f);
            else if (o != Objeto.Nada) Sonido.Fx("clic_madera", 0.5f, 1.6f);
        }

        // ───────── Interfaz ─────────

        void ConstruirInterfaz()
        {
            lienzo = UIKit.Lienzo("ManotazoUI", 40);
            var raiz = lienzo.transform;

            vineta = UIKit.Caja(raiz, new Color(0.35f, 0f, 0.45f, 0f), "Borrachera");
            UIKit.Anclar(vineta.rectTransform, 0, 0, 1, 1);
            vineta.raycastTarget = false;

            humo = UIKit.Caja(raiz, new Color(0.6f, 0.6f, 0.63f, 0f), "Humo");
            UIKit.Fijar(humo.rectTransform, 0.5f, 0.55f, 900, 760);
            humo.raycastTarget = false;
            humo.type = Image.Type.Simple;
            humo.gameObject.SetActive(false);

            // marcador arriba, de izquierda a derecha: tú, amarillo, (reloj), azul, verde
            var xs = new[] { 0.17f, 0.34f, 0.66f, 0.83f };
            for (int i = 0; i < 4; i++)
            {
                marcoMarcador[i] = UIKit.Caja(raiz, Colores[i], "Marcador_" + i);
                UIKit.Fijar(marcoMarcador[i].rectTransform, xs[i], 0.92f, 270, 100);
                var dentro = UIKit.Caja(marcoMarcador[i].transform, new Color(0.12f, 0.08f, 0.06f, 0.95f), "Dentro");
                UIKit.Anclar(dentro.rectTransform, 0, 0, 1, 1, 5);
                var foto = Reparto.Retrato(j[i].Id);
                if (foto != null)
                {
                    var img = UIKit.Caja(dentro.transform, Color.white, "Retrato");
                    img.sprite = foto; img.type = Image.Type.Simple; img.preserveAspect = true;
                    UIKit.Anclar(img.rectTransform, 0, 0, 0.36f, 1, 4);
                }
                marcador[i] = UIKit.Texto(dentro.transform, "0", 40, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
                UIKit.Anclar(marcador[i].rectTransform, foto != null ? 0.3f : 0f, 0, 1, 1, 4);
            }
            var cajaReloj = UIKit.Caja(raiz, new Color(0.12f, 0.08f, 0.06f, 0.95f), "Reloj");
            UIKit.Fijar(cajaReloj.rectTransform, 0.5f, 0.92f, 150, 96);
            txtReloj = UIKit.Texto(cajaReloj.transform, "22", 52, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            UIKit.Anclar(txtReloj.rectTransform, 0, 0, 1, 1);
            txtPartida = UIKit.Texto(raiz, "", 28, TextAnchor.MiddleCenter, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Fijar(txtPartida.rectTransform, 0.5f, 0.835f, 1300, 50);

            txtCentro = UIKit.Texto(raiz, "", 60, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            UIKit.Fijar(txtCentro.rectTransform, 0.5f, 0.56f, 1300, 520);
            txtAviso = UIKit.Texto(raiz, "", 46, TextAnchor.MiddleCenter, new Color(1f, 0.3f, 0.2f), FontStyle.Bold);
            UIKit.Fijar(txtAviso.rectTransform, 0.5f, 0.3f, 1400, 140);
            txtEstado = UIKit.Texto(raiz, "", 30, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            UIKit.Fijar(txtEstado.rectTransform, 0.5f, 0.15f, 1200, 50);
            txtAyuda = UIKit.Texto(raiz,
                "RATÓN: mueve tu mano · CLIC: ¡MANOTAZO! (sobre el botón)   CLIC DERECHO / E: apartar   <color=#ffb04a>¡No golpees sin parar: te cansas 3 s!</color>\n" +
                "<color=#ffd21a>Moneda +3 · Montón +5 · Cofre +10 · ★ ×2</color>   <color=#ff6a5a>Bomba: ¡quieto!</color>   <color=#c99aff>Moneda falsa (tiembla): −3</color>   <color=#ff8ad8>Garfio (ronda 4): roba 10</color>",
                22, TextAnchor.MiddleCenter, UIKit.Papel);
            UIKit.Fijar(txtAyuda.rectTransform, 0.5f, 0.06f, 1500, 70);
            foreach (var t in new[] { txtCentro, txtAviso, txtEstado, txtPartida })
            {
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0, 0, 0, 0.85f); o.effectDistance = new Vector2(3, -3);
            }
        }

        void MostrarInterfaz(bool si) { if (lienzo != null) lienzo.enabled = si; }

        string Clasificacion()
        {
            var orden = Enumerable.Range(0, 4).Where(i => activo[i]).OrderByDescending(i => j[i].Puntos).ToList();
            return string.Join("\n", orden.Select((i, k) => "<size=36>" + (k + 1) + "º  <color=" + Hex[i] + ">" + j[i].Nombre + "  ·  " + j[i].Puntos + "</color></size>"));
        }

        void Flotar(string s, Color c, float tam = 1f) => StartCoroutine(FlotarCo(s, c, tam));

        IEnumerator FlotarCo(string s, Color c, float tam)
        {
            var t = UIKit.Texto(lienzo.transform, s, Mathf.RoundToInt(52 * tam), TextAnchor.MiddleCenter, c, FontStyle.Bold);
            UIKit.Fijar(t.rectTransform, 0.5f, 0.5f, 1200, 110, 0, 60);
            var sombra = t.gameObject.AddComponent<Outline>();
            sombra.effectColor = new Color(0, 0, 0, 0.85f); sombra.effectDistance = new Vector2(3, -3);
            for (float k = 0; k < 1f; k += Time.deltaTime)
            {
                float pop = k < 0.15f ? Mathf.Lerp(0.6f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, Mathf.Min(1f, (k - 0.15f) / 0.2f));
                t.rectTransform.localScale = Vector3.one * pop;
                t.rectTransform.anchoredPosition = new Vector2(0, 60 + 150 * k);
                var col = c; col.a = 1f - k * k;
                t.color = col;
                yield return null;
            }
            Destroy(t.gameObject);
        }
    }
}
