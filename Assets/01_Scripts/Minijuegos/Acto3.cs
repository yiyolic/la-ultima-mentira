using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using URandom = UnityEngine.Random;

namespace LUM
{
    // ═══════════════════════ 13. EL PIRATA FANTASMA ═══════════════════════
    public class MJFantasma : MinijuegoBase
    {
        public override string Id => "fantasma";
        protected override string Reglas =>
            "El tesoro está en una casilla del mapa. El fantasma responde sí o no a tus preguntas… pero puede mentir UNA vez.\n" +
            "Haz tus preguntas con cabeza y cava en la casilla correcta. Gana 2 de 3 excavaciones.";

        int n, tesoro, mentira;
        class Registro { public string texto; public System.Func<int, bool> cond; public bool resp, fueMentira; }
        readonly List<Registro> log = new List<Registro>();

        protected override string Pista()
        {
            var v = log.FirstOrDefault(x => !x.fueMentira);
            return v != null ? "La respuesta a «" + v.texto + "» fue verdad." : null;
        }

        int Contradicciones(int c) => log.Count(x => x.cond(c) != x.resp);

        protected override IEnumerator Jugar()
        {
            n = Jefe ? 4 : 3;
            int aciertos = 0, fallos = 0;
            for (int ronda = 1; ronda <= 3 + FallosExtra && aciertos < 2 && fallos < 2 + FallosExtra; ronda++)
            {
                tesoro = URandom.Range(0, n * n);
                int budget = Jefe ? 7 : 5;
                bool miente = D >= 3 || URandom.value < 0.6f;
                mentira = miente ? URandom.Range(0, budget) : -1;
                log.Clear();
                Estado("Excavación " + ronda + "/3");
                Marcador("Aciertos " + aciertos + " · Fallos " + fallos);
                Dice("«Pregúntame, mortal…»");
                for (int q = 0; q < budget; q++)
                {
                    Pintar(false);
                    var ops = new List<string>();
                    for (int i = 0; i < n; i++) ops.Add("¿Fila " + (i + 1) + "?");
                    for (int i = 0; i < n; i++) ops.Add("¿Columna " + (i + 1) + "?");
                    ops.Add("¿Esquina?");
                    ops.Add("*Cavar ya");
                    yield return Opciones("Pregunta " + (q + 1) + " de " + budget + ".", ops.ToArray());
                    if (Eleccion == ops.Count - 1) break;
                    string texto = ops[Eleccion];
                    System.Func<int, bool> cond;
                    if (Eleccion < n) { int f = Eleccion; cond = c => c / n == f; }
                    else if (Eleccion < 2 * n) { int col = Eleccion - n; cond = c => c % n == col; }
                    else cond = c => (c / n == 0 || c / n == n - 1) && (c % n == 0 || c % n == n - 1);
                    bool verdad = cond(tesoro);
                    bool esMentira = q == mentira;
                    bool resp = esMentira ? !verdad : verdad;
                    log.Add(new Registro { texto = texto, cond = cond, resp = resp, fueMentira = esMentira });
                    Dice("«" + (resp ? "Sí." : "No.") + "»");
                    EventosJuego.PublicarAnuncio(1, q, esMentira);
                    Tic(esMentira);
                    yield return Pausa(0.5f);
                }
                Pintar(true);
                yield return OpcionesT("Elige dónde cavar.", 0f);
                int c2 = Eleccion - 100;
                bool bien = c2 == tesoro;
                if (bien) aciertos++; else fallos++;
                Mensaje(bien ? "<color=#9fe6c8>¡Tesoro!</color>" : "<color=#ff8a70>Nada… estaba en la fila " + (tesoro / n + 1) + ", columna " + (tesoro % n + 1) + ".</color>");
                yield return Opciones(null, "Seguir");
            }
            Fin(aciertos >= 2, MotivoDerrota.Otro, "Repite la pregunta clave: si la respuesta cambia, ya sabes cuál era la mentira.", aciertos);
        }

        void Pintar(bool cavar)
        {
            UIKit.Vaciar(Mesa);
            var g = UIKit.RT("Rejilla", Mesa);
            UIKit.Anclar(g, 0.03f, 0.04f, 0.55f, 0.96f);
            var grid = g.gameObject.AddComponent<GridLayoutGroup>();
            float tam = n == 3 ? 150 : 115;
            grid.cellSize = new Vector2(tam, tam);
            grid.spacing = new Vector2(10, 10);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = n;
            grid.childAlignment = TextAnchor.MiddleCenter;
            for (int c = 0; c < n * n; c++)
            {
                int k = Contradicciones(c);
                Color col = D <= 1 ? (k == 0 ? UIKit.Oro : k == 1 ? UIKit.Madera : UIKit.Gris) : UIKit.Madera;
                string label = (c / n + 1) + "," + (c % n + 1);
                var b = UIKit.Boton(g, label, col, () => { }, 26);
                int valor = 100 + c;
                b.onClick.AddListener(() => Elegir(valor));
                b.interactable = cavar;
            }
            var t = MesaTexto(string.Join("\n", log.Select((x, i) => (i + 1) + ". " + x.texto + " → " + (x.resp ? "Sí" : "No"))), 26, 0.58f, 0.04f, 0.98f, 0.96f);
            t.alignment = TextAnchor.UpperLeft;
        }
    }

    // ═══════════════════════ 14. BOTÍN COMPARTIDO ═══════════════════════
    public class MJBotin : MinijuegoBase
    {
        public override string Id => "botin";
        protected override string Reglas =>
            "Cada ronda hay un cofre de 10 monedas. Primero cada uno DICE qué hará; luego elegís en secreto: compartir o robar.\n" +
            "Los dos comparten: 5 y 5. Uno roba: 10 para él. Los dos roban: 1 y 1. Gana quien acabe con más.";

        int pj, pr, mentirasJ;
        float confianza = 0.7f;
        bool roboJ;

        protected override IEnumerator Jugar()
        {
            int rondas = Jefe ? 8 : 6;
            if (Maestro) pj = 10;
            for (int r = 1; r <= rondas; r++)
            {
                Estado("Cofre " + r + "/" + rondas);
                Marcador("Tú " + pj + " · " + pr + " " + R.Nombre);
                UIKit.Vaciar(Mesa);
                MesaTexto("COFRE DE 10 MONEDAS", 44);

                yield return Opciones("Primero, ¿qué le dices?", "«Compartiré.»", "«Esta vez robo.»");
                bool digoRobar = Eleccion == 1;
                yield return Piensa();
                // plan del rival
                bool ultimo = r == rondas;
                bool roba = (roboJ && R.Calculo > 0.3f) || URandom.value < Farol(0.22f) || (ultimo && D >= 2 && URandom.value < 0.7f);
                if (digoRobar && confianza > 0.5f) roba = true;
                bool mienteR = roba && URandom.value < 0.8f;
                Dice(roba && !mienteR ? "«Lo siento, esta vez me lo llevo.»" : "«Compartiré, palabra de pirata.»");
                EventosJuego.PublicarAnuncio(1, r, mienteR);
                Tic(mienteR);

                yield return Opciones("Ahora elige en secreto:", "*Compartir", "!Robar");
                bool robo = Eleccion == 1;
                if (robo != digoRobar) { mentirasJ++; confianza = Mathf.Max(0.1f, confianza - 0.3f); }
                else confianza = Mathf.Min(0.95f, confianza + 0.05f);
                roboJ = robo;

                int dj, dr;
                if (!robo && !roba) { dj = 5; dr = 5; }
                else if (robo && !roba) { dj = 10; dr = 0; }
                else if (!robo) { dj = 0; dr = 10; }
                else { dj = 1; dr = 1; }
                pj += dj; pr += dr;
                EventosJuego.PublicarRevelacion(1, mienteR);
                UIKit.Vaciar(Mesa);
                MesaTexto("Tú: " + (robo ? "<color=#ff8a70>ROBAR</color>" : "<color=#9fe6c8>COMPARTIR</color>") + "     " + R.Nombre + ": " +
                          (roba ? "<color=#ff8a70>ROBAR</color>" : "<color=#9fe6c8>COMPARTIR</color>") + "\n\n+" + dj + "  /  +" + dr, 40);
                if (Audio != null) Audio.Coin();
                Marcador("Tú " + pj + " · " + pr + " " + R.Nombre);
                yield return Opciones(null, "Siguiente cofre");
            }
            Fin(pj > pr, MotivoDerrota.Otro,
                mentirasJ >= 3 ? "Si mientes siempre, deja de compartir contigo." : "Si te roba una vez, ten cuidado con su próxima promesa.", (pj - pr) / 5);
        }
    }

    // ═══════════════════════ 15. RULETA DEL CAÑÓN ═══════════════════════
    public class MJCanon : MinijuegoBase
    {
        public override string Id => "canon";
        public override bool SoportaMultijugador => true;
        protected override string Reglas =>
            "Por turnos, uno carga de 0 a 3 balas en un cañón de 6 recámaras y DICE cuántas cargó.\n" +
            "El otro puede aguantar el disparo o gritar «¡Mentiroso!». Si acusa y era mentira, pierde vida el que cargó; si era verdad, el que acusó.\nCada uno tiene 3 vidas.";

        int vj, vr, mentirasJ, turnosJ, acusacionesJ;

        protected override string Pista() => null;

        protected override IEnumerator Jugar()
        {
            vj = 3 + VidasExtra; vr = Jefe ? 4 : 3;
            int max = vj;
            for (int t = 0; vj > 0 && vr > 0; t++)
            {
                bool cargaJ = t % 2 == 0;
                Estado("Turno " + (t + 1));
                Marcador(NombreJ + " " + Corazones(vj, max) + "   " + NombreR + " " + Corazones(vr, Jefe ? 4 : 3));
                UIKit.Vaciar(Mesa);
                Dice("");
                int balas, dice; bool acusa;
                if (cargaJ || MP)
                {
                    string quien = cargaJ ? NombreJ : NombreR;
                    yield return PasarA(quien);
                    Cañon(-1);
                    yield return Opciones(quien + ": ¿cuántas balas cargas?", "0", "1", "2", "3");
                    balas = Eleccion;
                    yield return Opciones("¿Cuántas DICES que cargaste?", "«0»", "«1»", "«2»", "«3»");
                    dice = Eleccion;
                    if (cargaJ) { turnosJ++; if (dice != balas) mentirasJ++; }
                }
                else
                {
                    yield return Piensa();
                    balas = URandom.value < 0.25f + 0.1f * D ? 3 : URandom.Range(0, 4);
                    bool miente = URandom.value < Farol(0.45f);
                    dice = miente ? (balas >= 2 ? URandom.Range(0, 2) : URandom.Range(2, 4)) : balas;
                    Tic(dice != balas);
                }
                bool mienteCarga = dice != balas;
                EventosJuego.PublicarAnuncio(cargaJ ? 0 : 1, dice, mienteCarga);
                string otro = cargaJ ? NombreR : NombreJ;
                if (!cargaJ || MP)
                {
                    if (MP) yield return PasarA(otro);
                    UIKit.Vaciar(Mesa);
                    Cañon(-1);
                    if (!MP) Dice("«He cargado " + dice + ".»");
                    else Mensaje((cargaJ ? NombreJ : NombreR) + " dice que cargó " + dice + ".");
                    yield return Opciones(otro + ": ¿aguantas o acusas?", "Aguantar", "!¡MENTIROSO!");
                    acusa = Eleccion == 1;
                    if (!cargaJ) { if (acusa) acusacionesJ++; }
                }
                else
                {
                    Dice("");
                    yield return Piensa();
                    float[] baseP = { 0.55f, 0.4f, 0.25f, 0.3f };
                    float tasa = turnosJ > 1 ? mentirasJ / (float)turnosJ : 0.4f;
                    float p = baseP[dice] * R.Sospecha * (0.7f + tasa);
                    if (mienteCarga) p = Mathf.Max(p, Pilla(0.3f));
                    acusa = URandom.value < Mathf.Clamp01(p);
                    Dice(acusa ? "«¡MENTIROSO!»" : "«Aguanto.»");
                }
                Cañon(balas);
                if (acusa)
                {
                    if (Audio != null) Audio.Accuse();
                    EventosJuego.PublicarAcusacion(cargaJ ? 1 : 0, cargaJ ? 0 : 1);
                    EventosJuego.PublicarRevelacion(cargaJ ? 0 : 1, mienteCarga);
                    bool pierdeCargador = mienteCarga;
                    bool pierdeJ = cargaJ == pierdeCargador;
                    if (pierdeJ) vj--; else vr--;
                    Mensaje("Había " + balas + " balas: " + (mienteCarga ? "¡era mentira!" : "decía la verdad.") + " Pierde vida " + (pierdeJ ? NombreJ : NombreR) + ".");
                }
                else
                {
                    bool impacto = URandom.Range(0, 6) < balas;
                    if (Audio != null) { if (balas > 0) Audio.Shot(); }
                    if (impacto) { if (cargaJ) vr--; else vj--; }
                    Mensaje("Había " + balas + " balas. " + (impacto ? "<color=#ff8a70>¡BUM! Impacto a " + otro + ".</color>" : "Clic… recámara vacía."));
                }
                Marcador(NombreJ + " " + Corazones(vj, max) + "   " + NombreR + " " + Corazones(vr, Jefe ? 4 : 3));
                yield return Opciones(null, "Siguiente turno");
            }
            Fin(vj > 0, MotivoDerrota.Otro,
                acusacionesJ >= 4 ? "Acusas demasiado: cuando dice «3», muchas veces es verdad." : "Aguanta cuando diga números altos; acusa los «0» sospechosos.",
                vj, (vj > 0 ? NombreJ : NombreR) + " gana");
        }

        void Cañon(int balas)
        {
            UIKit.Vaciar(Mesa);
            var fila = FilaMesa(0.25f, 0.75f);
            for (int i = 0; i < 6; i++)
            {
                bool llena = balas >= 0 && i < balas;
                Ficha(fila.transform, balas < 0 ? "?" : llena ? "BALA" : "-", llena ? new Color(0.25f, 0.25f, 0.25f) : UIKit.Papel, 150, 150, 28, llena ? Color.white : UIKit.Tinta);
            }
        }
    }

    // ═══════════════════════ 16. EL JUICIO DEL ALMIRANTE ═══════════════════════
    public class MJJuicio : MinijuegoBase
    {
        public override string Id => "juicio";
        protected override string Reglas =>
            "Estás acusado. Conoces lo que de verdad hiciste esa noche. El almirante te hará 5 preguntas y luego repetirá algunas.\n" +
            "Decir la verdad sobre algo que te incrimina sube la sospecha; mentir funciona… hasta que un testigo te contradice o cambias tu versión.\nSi la sospecha llega a 100, pierdes.";

        static readonly string[] Preg = { "¿Dónde estabas?", "¿A qué hora?", "¿Con quién?", "¿Qué llevabas?", "¿Quién te vio?" };
        static readonly string[][] Ops =
        {
            new[] { "En la bodega", "En la cocina", "En cubierta" },
            new[] { "A medianoche", "Al ocaso", "Al amanecer" },
            new[] { "Solo", "Con el grumete", "Con el cocinero" },
            new[] { "Un saco", "Nada", "Una lámpara" },
            new[] { "Nadie", "El vigía", "El loro" },
        };
        readonly int[] verdad = new int[5], resp = new int[5];
        readonly bool[] incrimina = new bool[5], revelada = new bool[5];
        float sospecha;
        float Limite => Maestro ? 250f : 100f;
        readonly List<string> actas = new List<string>();

        protected override string Pista()
        {
            for (int i = 0; i < 5; i++) if (resp[i] >= 0 && actas.Count > 0) return "A «" + Preg[i] + "» respondiste: " + Ops[i][resp[i]] + ".";
            return null;
        }

        void Sumar(float v, string motivo)
        {
            sospecha = Mathf.Clamp(sospecha + v * (0.8f + 0.1f * D), 0, Limite);
            if (!string.IsNullOrEmpty(motivo)) Mensaje(motivo);
            Marcador("Sospecha: <color=" + (sospecha >= Limite * 0.7f ? "#ff7a66" : "#ffcc66") + ">" + Mathf.RoundToInt(sospecha) + "</color>/" + Mathf.RoundToInt(Limite));
        }

        protected override IEnumerator Jugar()
        {
            for (int i = 0; i < 5; i++) { resp[i] = -1; verdad[i] = URandom.Range(0, 3); }
            verdad[0] = 0; verdad[1] = 0; verdad[3] = 0;   // bodega, medianoche, un saco
            incrimina[0] = incrimina[1] = incrimina[3] = true;
            var testigos = Enumerable.Range(0, 5).OrderBy(_ => URandom.value).Take(Jefe ? 3 : 1 + D / 2).ToList();
            var cuando = testigos.Select(_ => URandom.Range(0, 5)).ToList();

            UIKit.Vaciar(Mesa);
            MesaTexto("<color=#ffcc66>LO QUE PASÓ DE VERDAD</color> (solo lo sabes tú):\n\n" +
                      string.Join("\n", Enumerable.Range(0, 5).Select(i => Preg[i] + " " + Ops[i][verdad[i]] + (incrimina[i] ? " <color=#ff8a70>(te incrimina)</color>" : ""))), 28);
            Dice("«Que comience el juicio.»");
            yield return Opciones("Memorízalo.", "Estoy listo");
            Sumar(0, "");

            for (int q = 0; q < 5; q++)
            {
                Estado("Pregunta " + (q + 1) + "/5");
                PintarActas();
                Dice("«" + Preg[q] + "»");
                yield return Opciones("Responde:", Ops[q]);
                resp[q] = Eleccion;
                actas.Add(Preg[q] + " " + Ops[q][resp[q]]);
                bool mientes = resp[q] != verdad[q];
                EventosJuego.PublicarAnuncio(0, q, mientes);
                if (!mientes && incrimina[q]) Sumar(30, "<color=#ff8a70>Esa respuesta te compromete.</color>");
                else if (mientes && revelada[q]) Sumar(45, "<color=#ff8a70>¡Eso contradice a un testigo!</color>");
                else if (mientes) Sumar(4, "El almirante toma nota…");
                else Sumar(-3, "Respuesta tranquila.");
                // testigos que declaran tras esta pregunta
                for (int k = 0; k < testigos.Count; k++)
                {
                    if (cuando[k] != q) continue;
                    int cat = testigos[k];
                    revelada[cat] = true;
                    Dice("Testigo: «" + Preg[cat].Trim('¿', '?') + ": " + Ops[cat][verdad[cat]] + ".»");
                    actas.Add("<color=#9fe6c8>Testigo: " + Ops[cat][verdad[cat]] + "</color>");
                    if (resp[cat] >= 0 && resp[cat] != verdad[cat]) Sumar(35, "<color=#ff8a70>¡Un testigo contradice lo que dijiste!</color>");
                    yield return Pausa(1.6f);
                }
                if (sospecha >= Limite) break;
                yield return Pausa(0.9f);
            }

            // repreguntas
            if (sospecha < Limite)
            {
                actas.Clear();
                var repetir = Enumerable.Range(0, 5).OrderBy(_ => URandom.value).Take(Jefe ? 3 : 2).ToList();
                foreach (int q in repetir)
                {
                    Estado("Contrainterrogatorio");
                    PintarActas(D >= 2);
                    Dice("«Repítame: " + Preg[q] + "»");
                    yield return Opciones("Responde:", Ops[q]);
                    if (Eleccion != resp[q]) Sumar(40, "<color=#ff8a70>¡Antes dijo otra cosa!</color>");
                    else Sumar(-5, "Coherente.");
                    if (sospecha >= Limite) break;
                    yield return Pausa(0.8f);
                }
            }
            bool libre = sospecha < Limite;
            Dice(libre ? "«…Queda usted libre.»" : "«¡Culpable!»");
            yield return Pausa(1f);
            Fin(libre, MotivoDerrota.Otro, "Una mentira debe ser simple y siempre la misma. Y nunca contra un testigo.", Mathf.RoundToInt((Limite - sospecha) / 25));
        }

        void PintarActas(bool ocultar = false)
        {
            UIKit.Vaciar(Mesa);
            var t = MesaTexto(ocultar ? "<i>Tus respuestas ya no están a la vista. Recuerda lo que dijiste.</i>" :
                              "<color=#ffcc66>ACTAS DEL JUICIO</color>\n" + string.Join("\n", actas.Skip(Mathf.Max(0, actas.Count - 8))), 26);
            t.alignment = TextAnchor.UpperCenter;
        }
    }

    // ═══════════════════════ 17. EL JURAMENTO ═══════════════════════
    public class MJJuramento : MinijuegoBase
    {
        public override string Id => "juramento";
        protected override string Reglas =>
            "Cuatro piratas en una balsa: cada ronda uno cae por la borda por votación.\n" +
            "Antes de votar, cada uno JURA a quién votará. Luego se vota en secreto… y se ve quién rompió su juramento.\nSobrevive hasta quedar entre los 2 últimos.";

        class P { public string Nombre; public CapitanDef Def; public bool Vivo = true; public float Confianza = 0.7f; public int Jura = -1; }
        readonly List<P> ps = new List<P>();
        float[,] enemistad;

        protected override IEnumerator Jugar()
        {
            ps.Add(new P { Nombre = "Tú" });
            foreach (var d in Capitanes.Todos().Where(c => c != Ctx.Jugador).Take(3)) ps.Add(new P { Nombre = d.Nombre, Def = d });
            enemistad = new float[ps.Count, ps.Count];
            for (int i = 0; i < ps.Count; i++) for (int j = 0; j < ps.Count; j++) enemistad[i, j] = URandom.Range(0f, 1.3f);
            float amenazaJ = Jefe ? 0.6f : 0.12f * D;
            int salvadas = FallosExtra;
            for (int ronda = 1; ps.Count(p => p.Vivo) > 2; ronda++)
            {
                var vivos = Enumerable.Range(0, ps.Count).Where(i => ps[i].Vivo).ToList();
                Estado("Ronda " + ronda);
                // juramentos de los bots
                var rompera = new Dictionary<int, bool>();
                foreach (int i in vivos.Where(i => i != 0))
                {
                    int objetivo = MejorObjetivo(i, vivos, amenazaJ);
                    bool rompe = URandom.value < Farol(0.3f) * (ps[i].Def.Farol + 0.5f);
                    rompera[i] = rompe;
                    ps[i].Jura = rompe ? Azar(vivos.Where(x => x != i && x != objetivo).ToList()) : objetivo;
                }
                Pintar(vivos, null);
                yield return Opciones("¿A quién JURAS que votarás?", vivos.Where(i => i != 0).Select(i => ps[i].Nombre).ToArray());
                ps[0].Jura = vivos.Where(i => i != 0).ElementAt(Eleccion);
                foreach (int i in vivos.Where(i => i != 0)) { if (rompera[i]) Tic(true, ps[i].Def); }
                Pintar(vivos, null);
                yield return Opciones("Ahora, tu voto secreto:", vivos.Where(i => i != 0).Select(i => ps[i].Nombre).ToArray());
                int miVoto = vivos.Where(i => i != 0).ElementAt(Eleccion);

                var votos = new Dictionary<int, int> { { 0, miVoto } };
                foreach (int i in vivos.Where(i => i != 0))
                {
                    int v = rompera[i] ? MejorObjetivo(i, vivos, amenazaJ) : ps[i].Jura;
                    if (!ps[v].Vivo || v == i) v = MejorObjetivo(i, vivos, amenazaJ);
                    votos[i] = v;
                }
                var cuenta = vivos.ToDictionary(i => i, i => votos.Values.Count(v => v == i));
                int maxV = cuenta.Values.Max();
                var empatados = cuenta.Where(kv => kv.Value == maxV).Select(kv => kv.Key).ToList();
                int cae = Jefe && empatados.Contains(0) ? 0 : Azar(empatados);
                if (cae == 0 && salvadas > 0)
                {
                    salvadas--;
                    var otros = cuenta.Where(kv => kv.Key != 0).OrderByDescending(kv => kv.Value).ToList();
                    cae = otros[0].Key;
                    Dice("<color=#2c7a5c>Control maestro: te salvas (quedan " + salvadas + ").</color>");
                }
                ps[cae].Vivo = false;
                // confianza: quien rompe su juramento pierde confianza
                foreach (var kv in votos)
                {
                    bool rompio = ps[kv.Key].Jura != kv.Value;
                    ps[kv.Key].Confianza = Mathf.Clamp01(ps[kv.Key].Confianza + (rompio ? -0.35f : 0.1f));
                    if (rompio) EventosJuego.PublicarRevelacion(kv.Key, true);
                }
                if (ps[0].Jura != miVoto) amenazaJ += 0.2f;
                Pintar(vivos, votos);
                Mensaje("<color=#ff8a70>" + ps[cae].Nombre + " cae por la borda.</color>");
                if (Audio != null) Audio.Hit(cae != 0);
                yield return Opciones(null, "Seguir");
                if (cae == 0) break;
            }
            bool vivo = ps[0].Vivo;
            Fin(vivo, MotivoDerrota.Otro, "Rompe tu juramento solo cuando de verdad cambie la votación.", vivo ? 2 : 0);
        }

        int MejorObjetivo(int yo, List<int> vivos, float amenazaJ)
        {
            int mejor = -1; float punt = -99;
            foreach (int c in vivos)
            {
                if (c == yo) continue;
                float s = enemistad[yo, c] + (1f - ps[c].Confianza) * 2f + (c == 0 ? amenazaJ : 0f) + URandom.Range(0f, 0.5f);
                if (ps[0].Jura == c && ps[0].Confianza > 0.5f) s += 0.45f;
                if (s > punt) { punt = s; mejor = c; }
            }
            return mejor;
        }

        void Pintar(List<int> vivos, Dictionary<int, int> votos)
        {
            UIKit.Vaciar(Mesa);
            var fila = FilaMesa(0.08f, 0.92f);
            for (int i = 0; i < ps.Count; i++)
            {
                var p = ps[i];
                string txt = p.Nombre + "\n\n" + (!p.Vivo && !vivos.Contains(i) ? "<color=#a33>(al agua)</color>" :
                    (p.Jura >= 0 && i != 0 ? "Jura votar a:\n<color=#7a4a10>" + ps[p.Jura].Nombre + "</color>" : i == 0 && p.Jura >= 0 ? "Juras votar a:\n" + ps[p.Jura].Nombre : "")) +
                    (votos != null && votos.ContainsKey(i) ? "\n\nVotó a:\n<b>" + ps[votos[i]].Nombre + "</b>" + (votos[i] != p.Jura ? "\n<color=#a33>¡ROMPIÓ SU JURAMENTO!</color>" : "") : "") +
                    (i != 0 ? "\n\n<size=18>Confianza " + Mathf.RoundToInt(p.Confianza * 100) + "%</size>" : "");
                Ficha(fila.transform, txt, p.Vivo ? UIKit.Papel : new Color(0.5f, 0.5f, 0.5f), 300, 400, 22);
            }
        }
    }

    // ═══════════════════════ 18. EL MOTÍN (FINAL) ═══════════════════════
    public class MJMotin : MinijuegoBase
    {
        public override string Id => "motin";
        protected override string Reglas =>
            "Hay un traidor en tu tripulación. Cada noche sabotea algo. Cada mañana todos cuentan dónde estaban: el traidor miente.\n" +
            "Puedes presionar a uno al día (se le nota más el tic) y acusar. Acusar a un inocente cuesta caro. Si hay demasiados sabotajes, pierdes el barco.";

        static readonly string[] Lugares = { "Cubierta", "Bodega", "Cocina", "Santabárbara" };
        class T { public string Nombre; public CapitanDef Def; public bool Fuera; public int Lugar, Dice, VioA = -1; }
        readonly List<T> ts = new List<T>();
        readonly List<string> diario = new List<string>();
        int traidor, sabotajes;

        protected override string Pista()
        {
            var i = Enumerable.Range(0, ts.Count).Where(x => x != traidor && !ts[x].Fuera).OrderBy(_ => URandom.value).FirstOrDefault();
            return ts.Count > 0 ? ts[i].Nombre + " es leal." : null;
        }

        protected override IEnumerator Jugar()
        {
            bool historia = Ctx.Modo == Modo.Historia;
            foreach (var d in Capitanes.Todos().Where(c => c != Ctx.Jugador).Take(historia ? 3 : 4)) ts.Add(new T { Nombre = d.Nombre, Def = d });
            if (historia) ts.Insert(URandom.Range(0, ts.Count + 1), new T { Nombre = Capitanes.Maw.Nombre, Def = Capitanes.Maw });
            // en la Historia el traidor es siempre Maw (el giro del Acto 3)
            traidor = historia ? ts.FindIndex(t => t.Def == Capitanes.Maw) : URandom.Range(0, ts.Count);
            int limite = (Jefe ? 3 : 4) + FallosExtra;
            for (int noche = 1; sabotajes < limite; noche++)
            {
                // noche
                int sitio = URandom.Range(0, 4);
                sabotajes++;
                foreach (var t in ts) t.VioA = -1;
                for (int i = 0; i < ts.Count; i++) if (!ts[i].Fuera) ts[i].Lugar = i == traidor ? sitio : URandom.Range(0, 4);
                diario.Add("<color=#ffcc66>Noche " + noche + "</color>: sabotaje en la " + Lugares[sitio].ToLower() + ".");
                float pVer = 0.75f - 0.1f * D;
                for (int i = 0; i < ts.Count; i++)
                {
                    var t = ts[i];
                    if (t.Fuera) continue;
                    if (i == traidor)
                    {
                        t.Dice = (sitio + URandom.Range(1, 4)) % 4;
                        if (URandom.value < 0.4f) t.VioA = Azar(Enumerable.Range(0, ts.Count).Where(j => j != i && !ts[j].Fuera).ToList());
                    }
                    else
                    {
                        t.Dice = t.Lugar;
                        var junto = Enumerable.Range(0, ts.Count).Where(j => j != i && !ts[j].Fuera && ts[j].Lugar == t.Lugar).ToList();
                        if (junto.Count > 0 && URandom.value < pVer) t.VioA = Azar(junto);
                    }
                    diario.Add(t.Nombre + ": «Estaba en la " + Lugares[t.Dice].ToLower() + "." + (t.VioA >= 0 ? " Vi a " + ts[t.VioA].Nombre + " allí." : "") + "»");
                }
                if (sabotajes >= limite) break;

                // mañana
                bool presionado = false;
                while (true)
                {
                    Estado("Mañana " + noche);
                    Marcador("Sabotajes: " + sabotajes + "/" + limite);
                    Pintar();
                    Dice("");
                    var vivos = Enumerable.Range(0, ts.Count).Where(i => !ts[i].Fuera).ToList();
                    var ops = new List<string>();
                    if (!presionado) ops.Add("Presionar a alguien");
                    ops.Add("!Acusar a alguien");
                    ops.Add("Esperar a la noche");
                    yield return Opciones("¿Qué haces, capitán?", ops.ToArray());
                    string op = ops[Eleccion].TrimStart('!');
                    if (op.StartsWith("Esperar")) break;
                    yield return Opciones(op.StartsWith("Presionar") ? "¿A quién presionas?" : "¿A quién acusas?", vivos.Select(i => ts[i].Nombre).ToArray());
                    int x = vivos[Eleccion];
                    if (op.StartsWith("Presionar"))
                    {
                        presionado = true;
                        Dice(ts[x].Nombre + ": «¡Yo no he sido!»");
                        bool visto = Tic(x == traidor, ts[x].Def) || (x == traidor && URandom.value < 0.25f && Tic(true, ts[x].Def));
                        if (!visto) Mensaje(ts[x].Nombre + " aguanta la mirada.");
                        yield return Opciones(null, "Seguir");
                        continue;
                    }
                    EventosJuego.PublicarAcusacion(0, x);
                    if (x == traidor)
                    {
                        Mensaje("<color=#9fe6c8>¡" + ts[x].Nombre + " era el traidor! El motín ha terminado.</color>");
                        Dice(ts[x].Nombre + ": «…Maldición.»");
                        yield return Opciones(null, "Ver resultado");
                        Fin(true, MotivoDerrota.Ninguno, null, limite - sabotajes + 1);
                        yield break;
                    }
                    ts[x].Fuera = true;
                    sabotajes++;
                    Mensaje("<color=#ff8a70>" + ts[x].Nombre + " era leal. La tripulación se indigna (+1 sabotaje).</color>");
                    diario.Add("<color=#ff8a70>Acusaste a " + ts[x].Nombre + ": era inocente.</color>");
                    yield return Opciones(null, "Seguir");
                    if (sabotajes >= limite) break;
                }
            }
            Mensaje("<color=#ff8a70>El traidor era " + ts[traidor].Nombre + ". Ha tomado el barco.</color>");
            yield return Opciones(null, "Ver resultado");
            Fin(false, MotivoDerrota.Otro, "Busca al que otros nunca ven donde él dice estar.");
        }

        void Pintar()
        {
            UIKit.Vaciar(Mesa);
            var t = MesaTexto(string.Join("\n", diario.Skip(Mathf.Max(0, diario.Count - 12))), 23, 0.02f, 0.02f, 0.98f, 0.98f);
            t.alignment = TextAnchor.UpperLeft;
        }
    }
}
