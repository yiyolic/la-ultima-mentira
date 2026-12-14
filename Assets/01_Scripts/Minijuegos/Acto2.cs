using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using URandom = UnityEngine.Random;

namespace LUM
{
    // ═══════════════════════ 7. EL MAPA FALSO ═══════════════════════
    public class MJMapa : MinijuegoBase
    {
        public override string Id => "mapa";
        protected override string Reglas =>
            "Dos capitanes te venden un mapa del tesoro. Uno es falso: se diferencia del verdadero en un detalle.\n" +
            "Tienes una nota con algunos datos del mapa bueno. Pregunta, revisa los mapas y compra el bueno.\nCompra bien 2 de 3 veces.";

        static readonly string[] Atrib = { "Isla", "Rumbo", "Marca", "Pasos" };
        static readonly string[][] Vals =
        {
            new[] { "Volcán", "Palmeras", "Acantilados", "Manglares" },
            new[] { "Norte", "Sur", "Este", "Oeste" },
            new[] { "Calavera", "Cruz", "Ancla", "Estrella" },
            new[] { "20 pasos", "30 pasos", "40 pasos", "50 pasos" },
        };
        int[] verdad = new int[4], falso = new int[4];
        int k, mentiroso;  // atributo cambiado · 0 = A miente, 1 = B miente
        CapitanDef[] cap = new CapitanDef[2];
        readonly List<string> registro = new List<string>();

        protected override string Pista() => "Uno de los dos miente sobre «" + Atrib[k] + "».";

        protected override IEnumerator Jugar()
        {
            cap[0] = R;
            cap[1] = Capitanes.Lista.FirstOrDefault(c => c != R && c != Ctx.Jugador) ?? Capitanes.Grumete;
            int aciertos = 0, fallos = 0;
            for (int ronda = 1; ronda <= 3 + FallosExtra && aciertos < 2 && fallos < 2 + FallosExtra; ronda++)
            {
                Estado("Mapa " + ronda + "/3");
                Marcador("Aciertos " + aciertos + " · Fallos " + fallos);
                for (int i = 0; i < 4; i++) verdad[i] = URandom.Range(0, 4);
                verdad.CopyTo(falso, 0);
                k = URandom.Range(0, 4);
                falso[k] = (verdad[k] + URandom.Range(1, 4)) % 4;
                mentiroso = URandom.Range(0, 2);
                var nota = Enumerable.Range(0, 4).OrderBy(_ => URandom.value).Take(D >= 4 ? 1 : 2).ToList();
                int preguntas = D >= 3 ? 3 : 4, revisiones = D >= 4 ? 0 : 1;
                registro.Clear();
                Dice("");
                while (true)
                {
                    Pintar(nota, preguntas, revisiones);
                    var ops = new List<string>();
                    if (preguntas > 0) { ops.Add("Preguntar a " + cap[0].Nombre); ops.Add("Preguntar a " + cap[1].Nombre); }
                    if (revisiones > 0) { ops.Add("Revisar mapa de " + cap[0].Nombre); ops.Add("Revisar mapa de " + cap[1].Nombre); }
                    ops.Add("*Comprar a " + cap[0].Nombre); ops.Add("*Comprar a " + cap[1].Nombre);
                    yield return Opciones("¿Qué haces?", ops.ToArray());
                    string op = ops[Eleccion].TrimStart('*');
                    int quien = op.EndsWith(cap[0].Nombre) ? 0 : 1;
                    if (op.StartsWith("Comprar"))
                    {
                        bool bien = quien != mentiroso;
                        if (bien) aciertos++; else fallos++;
                        Mensaje(bien ? "<color=#9fe6c8>¡Era el mapa bueno!</color>" : "<color=#ff8a70>Mapa falso: " + Atrib[k] + " era " + Vals[k][verdad[k]] + ".</color>");
                        EventosJuego.PublicarRevelacion(mentiroso, true);
                        yield return Opciones(null, "Seguir");
                        break;
                    }
                    yield return Opciones("¿Sobre qué?", Atrib);
                    int at = Eleccion;
                    int[] mapa = quien == mentiroso ? falso : verdad;
                    if (op.StartsWith("Revisar"))
                    {
                        revisiones--;
                        registro.Add("Revisas el mapa de " + cap[quien].Nombre + ": " + Atrib[at] + " = <color=#ffcc66>" + Vals[at][mapa[at]] + "</color>");
                    }
                    else
                    {
                        preguntas--;
                        int resp = mapa[at];
                        bool miente = false;
                        if (quien == mentiroso && nota.Contains(at)) { resp = verdad[at]; miente = resp != mapa[at]; }
                        Dice(cap[quien].Nombre + ": «" + Atrib[at] + ": " + Vals[at][resp] + ".»");
                        EventosJuego.PublicarAnuncio(quien, at, miente);
                        Tic(miente, cap[quien]);
                        registro.Add(cap[quien].Nombre + " dice: " + Atrib[at] + " = " + Vals[at][resp]);
                    }
                }
            }
            Fin(aciertos >= 2, MotivoDerrota.Otro, "Revisa el detalle que NO está en tu nota: ahí suele estar la trampa.", aciertos);
        }

        void Pintar(List<int> nota, int preguntas, int revisiones)
        {
            UIKit.Vaciar(Mesa);
            string n = "<color=#ffcc66>TU NOTA</color>\n" + string.Join("\n", nota.Select(i => Atrib[i] + ": " + Vals[i][verdad[i]]));
            MesaTexto(n, 28, 0.02f, 0.55f, 0.4f, 0.98f);
            MesaTexto("Preguntas: " + preguntas + "\nRevisiones: " + revisiones, 26, 0.02f, 0.05f, 0.4f, 0.5f);
            var t = MesaTexto(string.Join("\n", registro.Skip(Mathf.Max(0, registro.Count - 7))), 24, 0.42f, 0.02f, 0.98f, 0.98f);
            t.alignment = TextAnchor.UpperLeft;
        }
    }

    // ═══════════════════════ 8. CONTRABANDO EN EL PUERTO ═══════════════════════
    public class MJContrabando : MinijuegoBase
    {
        public override string Id => "contrabando";
        public override bool SoportaMultijugador => true;
        protected override string Reglas =>
            "Por turnos sois contrabandista y guardia. El contrabandista carga ron legal (3) o especias de contrabando (7) y dice algo al guardia.\n" +
            "El guardia revisa o deja pasar. Pillado con contrabando: -4 y +4 al guardia. Revisar a un honrado: el guardia le paga 2.\n6 rondas: gana quien sume más.";

        int pj, pr, contrabandosJ, rondasJ, revisionesJ, rondasGuardiaJ;
        static readonly string[] Frases = { "«Solo llevo ron, lo juro.»", "«Revísame si quieres.»", "«Tengo prisa, déjame pasar.»" };

        protected override string Pista() => null;

        protected override IEnumerator Jugar()
        {
            int rondas = Jefe ? 8 : 6;
            if (Maestro) pj = 10;
            for (int r = 0; r < rondas; r++)
            {
                bool jugadorContrabandista = r % 2 == 0;
                Estado("Ronda " + (r + 1) + "/" + rondas);
                Marcador(NombreJ + " " + pj + " · " + pr + " " + NombreR);
                UIKit.Vaciar(Mesa);
                Dice("");
                bool lleva; int frase; bool revisa;
                if (jugadorContrabandista)
                {
                    yield return PasarA(NombreJ);
                    MesaTexto("Eres el <color=#ffcc66>CONTRABANDISTA</color>.", 36);
                    yield return Opciones("¿Qué cargas?", "Ron legal (3)", "*Especias de contrabando (7)");
                    lleva = Eleccion == 1;
                    yield return Opciones("¿Qué le dices al guardia?", Frases);
                    frase = Eleccion;
                    rondasJ++; if (lleva) contrabandosJ++;
                    EventosJuego.PublicarAnuncio(0, frase, lleva);
                    if (MP)
                    {
                        yield return PasarA(NombreR);
                        UIKit.Vaciar(Mesa);
                        MesaTexto("Eres el <color=#ffcc66>GUARDIA</color>.\n" + NombreJ + " dice: " + Frases[frase], 34);
                        yield return Opciones("¿Revisas su barco?", "!Revisar", "Dejar pasar");
                        revisa = Eleccion == 0;
                    }
                    else
                    {
                        yield return Piensa();
                        float tasa = rondasJ > 1 ? contrabandosJ / (float)rondasJ : 0.5f;
                        float p = 0.3f + 0.05f * D + tasa * 0.35f;
                        if (frase == 1) p *= D >= 3 ? 1.15f : 0.7f;
                        if (lleva) p = Mathf.Max(p, Pilla(p));
                        revisa = URandom.value < p;
                    }
                    Resolver(lleva, revisa, true);
                }
                else
                {
                    if (MP)
                    {
                        yield return PasarA(NombreR);
                        MesaTexto("Eres el <color=#ffcc66>CONTRABANDISTA</color>.", 36);
                        yield return Opciones("¿Qué cargas?", "Ron legal (3)", "*Especias de contrabando (7)");
                        lleva = Eleccion == 1;
                        yield return Opciones("¿Qué le dices al guardia?", Frases);
                        frase = Eleccion;
                        yield return PasarA(NombreJ);
                    }
                    else
                    {
                        yield return Piensa();
                        float tasaRev = rondasGuardiaJ > 0 ? revisionesJ / (float)rondasGuardiaJ : 0.4f;
                        lleva = URandom.value < Farol(0.5f) * (1.2f - tasaRev);
                        frase = lleva ? (URandom.value < 0.4f + 0.1f * D ? 1 : 0) : URandom.Range(0, 3);
                    }
                    UIKit.Vaciar(Mesa);
                    MesaTexto("Eres el <color=#ffcc66>GUARDIA</color>.", 36, 0.02f, 0.5f, 0.98f, 0.98f);
                    Dice(Frases[frase]);
                    EventosJuego.PublicarAnuncio(1, frase, lleva);
                    if (!MP) Tic(lleva);
                    yield return Opciones("¿Revisas su barco?", "!Revisar", "Dejar pasar");
                    revisa = Eleccion == 0;
                    rondasGuardiaJ++; if (revisa) revisionesJ++;
                    Resolver(lleva, revisa, false);
                }
                if (Audio != null) { if (revisa) Audio.Reveal(); else Audio.Coin(); }
                Marcador(NombreJ + " " + pj + " · " + pr + " " + NombreR);
                yield return Opciones(null, "Siguiente ronda");
            }
            Fin(pj > pr, MotivoDerrota.Otro,
                contrabandosJ >= 3 ? "Contrabandeas siempre: el guardia aprende. Alterna." : "Como guardia, fíjate en su tic antes de revisar.",
                (pj - pr) / 4, pj == pr ? "Empate" : (pj > pr ? NombreJ : NombreR) + " gana");
        }

        void Resolver(bool lleva, bool revisa, bool jugadorContrabandista)
        {
            int dC, dG; string txt;
            if (!revisa) { dC = lleva ? 7 : 3; dG = 0; txt = lleva ? "Las especias pasaron sin problema (+7)." : "Pasó el ron legal (+3)."; }
            else if (lleva) { dC = -4; dG = 4; txt = "¡Pillado con contrabando! (-4 / +4 al guardia)"; }
            else { dC = 2; dG = -2; txt = "Solo llevaba ron: el guardia paga 2."; }
            if (jugadorContrabandista) { pj += dC; pr += dG; } else { pr += dC; pj += dG; }
            EventosJuego.PublicarRevelacion(jugadorContrabandista ? 0 : 1, lleva);
            UIKit.Vaciar(Mesa);
            MesaTexto("Llevaba: " + (lleva ? "<color=#ff8a70>ESPECIAS</color>" : "<color=#9fe6c8>RON</color>") + "\n" + (revisa ? "Revisado." : "Pasó.") + "\n\n" + txt, 36);
        }
    }

    // ═══════════════════════ 9. LA BOTELLA CON MENSAJE ═══════════════════════
    public class MJBotella : MinijuegoBase
    {
        public override string Id => "botella";
        protected override string Reglas =>
            "Llegan 3 botellas con mensajes sobre dónde está el tesoro. Sabes cuántas dicen la verdad, pero no cuáles.\n" +
            "Razona y elige la isla correcta antes de que se acabe el tiempo. Acierta 2 de 3.";

        static readonly string[] Islas = { "Calavera", "Coral", "Niebla" };
        struct Frase { public int Tipo, X; }   // 0 está en X · 1 no está en X · 2 botella X miente · 3 botella X dice verdad
        Frase[] frases = new Frase[3];
        int K, tesoro, mascaraOk;

        protected override string Pista() => "La botella " + (1) + ((mascaraOk & 1) != 0 ? " dice la verdad." : " miente.");

        bool Cierta(int i, int t, int mask)
        {
            var f = frases[i];
            switch (f.Tipo)
            {
                case 0: return t == f.X;
                case 1: return t != f.X;
                case 2: return (mask & (1 << f.X)) == 0;
                default: return (mask & (1 << f.X)) != 0;
            }
        }

        int Soluciones(out int t0, out int m0)
        {
            t0 = -1; m0 = 0; int n = 0;
            for (int t = 0; t < 3; t++)
            {
                int hallada = -1;
                for (int mask = 0; mask < 8 && hallada < 0; mask++)
                {
                    int pop = (mask & 1) + ((mask >> 1) & 1) + ((mask >> 2) & 1);
                    if (pop != K) continue;
                    bool cons = true;
                    for (int i = 0; i < 3 && cons; i++) cons = Cierta(i, t, mask) == ((mask & (1 << i)) != 0);
                    if (cons) hallada = mask;
                }
                if (hallada >= 0) { n++; if (n == 1) { t0 = t; m0 = hallada; } }
            }
            return n;
        }

        void Generar()
        {
            for (int intento = 0; intento < 2000; intento++)
            {
                K = URandom.Range(1, 3);
                bool hayIsla = false;
                for (int i = 0; i < 3; i++)
                {
                    int tipo = URandom.Range(0, 4);
                    if (tipo >= 2 && URandom.value < 0.35f) tipo -= 2;
                    int x = tipo < 2 ? URandom.Range(0, 3) : (i + URandom.Range(1, 3)) % 3;
                    frases[i] = new Frase { Tipo = tipo, X = x };
                    if (tipo < 2) hayIsla = true;
                }
                if (!hayIsla) continue;
                if (Soluciones(out tesoro, out mascaraOk) == 1) return;
            }
            // reserva: puzle fijo resoluble
            K = 1; frases[0] = new Frase { Tipo = 0, X = 0 }; frases[1] = new Frase { Tipo = 1, X = 1 }; frases[2] = new Frase { Tipo = 2, X = 0 };
            Soluciones(out tesoro, out mascaraOk);
        }

        string Texto(Frase f) =>
            f.Tipo == 0 ? "«El tesoro está en la isla " + Islas[f.X] + ".»" :
            f.Tipo == 1 ? "«El tesoro NO está en la isla " + Islas[f.X] + ".»" :
            f.Tipo == 2 ? "«La botella " + (f.X + 1) + " miente.»" : "«La botella " + (f.X + 1) + " dice la verdad.»";

        protected override IEnumerator Jugar()
        {
            int aciertos = 0, fallos = 0;
            for (int ronda = 1; ronda <= 3 + FallosExtra && aciertos < 2 && fallos < 2 + FallosExtra; ronda++)
            {
                Generar();
                Estado("Botellas " + ronda + "/3");
                Marcador("Aciertos " + aciertos + " · Fallos " + fallos);
                UIKit.Vaciar(Mesa);
                MesaTexto("Exactamente <color=#ffcc66>" + K + "</color> de las 3 botellas " + (K == 1 ? "dice" : "dicen") + " la verdad.", 32, 0.02f, 0.82f, 0.98f, 0.98f);
                var col = UIKit.Columna(Mesa, 14);
                UIKit.Anclar((RectTransform)col.transform, 0.05f, 0.05f, 0.95f, 0.8f);
                for (int i = 0; i < 3; i++)
                    Ficha(col.transform, "Botella " + (i + 1) + ":  " + Texto(frases[i]), UIKit.Papel, 0, 110, 28);

                // el rival intenta despistarte
                bool miente = URandom.value < Farol(0.55f);
                int dice = miente ? (tesoro + URandom.Range(1, 3)) % 3 : tesoro;
                Dice("«Yo apostaría por " + Islas[dice] + ".»");
                Tic(miente);

                float tiempo = Jefe ? 30f : 70f - 12f * D;
                yield return OpcionesT("¿Dónde está el tesoro?", tiempo, Islas.Select(x => "Isla " + x).ToArray());
                bool bien = Eleccion == tesoro;
                if (bien) aciertos++; else fallos++;
                Mensaje(bien ? "<color=#9fe6c8>¡Correcto! Estaba en " + Islas[tesoro] + ".</color>" :
                        (Eleccion < 0 ? "<color=#ff8a70>Se acabó el tiempo. " : "<color=#ff8a70>No. ") + "Estaba en " + Islas[tesoro] + ".</color>");
                yield return Opciones(null, "Seguir");
            }
            Fin(aciertos >= 2, fallos >= 2 && Eleccion < 0 ? MotivoDerrota.Tiempo : MotivoDerrota.Otro,
                "Supón que una isla es la buena y comprueba si cuadra el número de botellas que dicen verdad.", aciertos);
        }
    }

    // ═══════════════════════ 10. LA TORMENTA ═══════════════════════
    public class MJTormenta : MinijuegoBase
    {
        public override string Id => "tormenta";
        protected override string Reglas =>
            "En plena tormenta, 4 marineros te dicen hacia dónde apunta la brújula. Uno es un traidor que miente casi siempre; los demás a veces se equivocan.\n" +
            "Elige rumbo cada ronda (+1 si aciertas). Una vez por partida puedes acusar al traidor: +2 si aciertas, -1 si no. Necesitas 4 puntos.";

        static readonly string[] Dir = { "Norte", "Este", "Sur", "Oeste" };
        static readonly string[] Nombres = { "Gaviota", "Barbanegra", "Tuerto", "Pata de palo" };
        int traidor, puntos;
        bool acusado, traidorFuera;
        readonly int[] aciertos = new int[4], dichos = new int[4];

        protected override string Pista()
        {
            int inocente = Enumerable.Range(0, 4).Where(i => i != traidor).OrderBy(_ => URandom.value).First();
            return Nombres[inocente] + " no es el traidor.";
        }

        protected override IEnumerator Jugar()
        {
            traidor = URandom.Range(0, 4);
            int rondas = (Jefe ? 6 : 5) + FallosExtra, meta = Jefe ? 5 : 4;
            float error = 0.12f + 0.05f * D;
            for (int r = 1; r <= rondas; r++)
            {
                int real = URandom.Range(0, 4);
                var rep = new int[4];
                for (int i = 0; i < 4; i++)
                {
                    bool falla = i == traidor && !traidorFuera ? URandom.value < 1f - 0.1f * D : URandom.value < error;
                    rep[i] = falla ? (real + URandom.Range(1, 4)) % 4 : real;
                }
                Estado("Ronda " + r + "/" + rondas);
                Marcador("Puntos " + puntos + "/" + meta);
                Pintar(rep, -1);
                Dice("«¡Rápido, capitán, decide!»");
                var ops = Dir.ToList();
                if (!acusado) ops.Add("!Acusar al traidor");
                yield return Opciones("¿Qué rumbo tomas?", ops.ToArray());
                if (Eleccion == 4)
                {
                    acusado = true;
                    yield return Opciones("¿Quién es el traidor?", Nombres);
                    bool bien = Eleccion == traidor;
                    EventosJuego.PublicarAcusacion(0, Eleccion);
                    puntos += bien ? 2 : -1;
                    if (bien) traidorFuera = true;
                    Mensaje(bien ? "<color=#9fe6c8>¡Era " + Nombres[traidor] + "! Al calabozo (+2).</color>" : "<color=#ff8a70>" + Nombres[Eleccion] + " era inocente (-1).</color>");
                    yield return Opciones("Ahora, el rumbo:", Dir);
                }
                bool ok = Eleccion == real;
                if (ok) puntos++;
                for (int i = 0; i < 4; i++) { dichos[i]++; if (rep[i] == real) aciertos[i]++; }
                Pintar(rep, real);
                Mensaje((ok ? "<color=#9fe6c8>¡Rumbo correcto!" : "<color=#ff8a70>Rumbo equivocado.") + " La brújula marcaba " + Dir[real] + ".</color>");
                if (Audio != null) Audio.Thunder(0f, 0.5f);
                yield return Opciones(null, "Siguiente");
            }
            Fin(puntos >= meta, MotivoDerrota.Otro, "Anota quién falla siempre: ese es el traidor. Acúsalo pronto.", puntos - meta + 1);
        }

        void Pintar(int[] rep, int real)
        {
            UIKit.Vaciar(Mesa);
            var fila = FilaMesa(0.1f, 0.9f);
            for (int i = 0; i < 4; i++)
            {
                string estado = traidorFuera && i == traidor ? "<color=#ff8a70>(calabozo)</color>" :
                                "«" + Dir[rep[i]] + "»" + (real >= 0 ? (rep[i] == real ? "  <color=#2c7a5c>bien</color>" : "  <color=#a33>mal</color>") : "");
                Ficha(fila.transform, Nombres[i] + "\n\n" + estado + "\n\n<size=20>Aciertos: " + aciertos[i] + "/" + dichos[i] + "</size>", UIKit.Papel, 320, 330, 28);
            }
        }
    }

    // ═══════════════════════ 11. INTERROGATORIO ═══════════════════════
    public class MJInterrogatorio : MinijuegoBase
    {
        public override string Id => "interrogatorio";
        protected override string Reglas =>
            "Un espía cuenta 5 cosas sobre su misión. Algunas son mentira.\n" +
            "Tu informe secreto confirma algunos datos. Puedes repreguntar: quien miente a veces cambia su versión.\nMarca cada frase como VERDAD o MENTIRA. Acierta 4 de 5 (jefe: 5 de 5).";

        static readonly string[] Atrib = { "Barco", "Puerto", "Hora", "Cómplice", "Carga" };
        static readonly string[][] Vals =
        {
            new[] { "La Perla Negra", "La Sirena", "El Tiburón Gris" },
            new[] { "Tortuga", "Nassau", "Port Royal" },
            new[] { "al amanecer", "a mediodía", "a medianoche" },
            new[] { "el Corsario Mantis", "la Navegante", "el Capitán Espectral" },
            new[] { "oro", "pólvora", "mapas" },
        };
        readonly int[] verdad = new int[5], dicho = new int[5], marca = new int[5]; // marca: 0 ? · 1 verdad · 2 mentira
        readonly bool[] miente = new bool[5];
        readonly List<string> notas = new List<string>();

        protected override string Pista()
        {
            for (int i = 0; i < 5; i++) if (marca[i] != (miente[i] ? 2 : 1)) return "Fíjate otra vez en «" + Atrib[i] + "».";
            return "Parece que lo tienes todo bien.";
        }

        protected override IEnumerator Jugar()
        {
            for (int i = 0; i < 5; i++) { verdad[i] = URandom.Range(0, 3); dicho[i] = verdad[i]; }
            int nMentiras = D >= 3 ? 3 : 2;
            foreach (int i in Enumerable.Range(0, 5).OrderBy(_ => URandom.value).Take(nMentiras))
            {
                miente[i] = true;
                dicho[i] = (verdad[i] + URandom.Range(1, 3)) % 3;
            }
            int conocidos = D == 1 ? 3 : D >= 4 ? 1 : 2;
            var dossier = Enumerable.Range(0, 5).OrderBy(_ => URandom.value).Take(conocidos).ToList();
            foreach (var i in dossier) notas.Add("Informe: " + Atrib[i] + " = " + Vals[i][verdad[i]]);
            int repreguntas = D >= 4 ? 1 : 2;

            Estado("Interrogatorio");
            for (int i = 0; i < 5; i++)
            {
                Pintar();
                Dice("«" + Atrib[i] + ": " + Vals[i][dicho[i]] + ".»");
                EventosJuego.PublicarAnuncio(1, i, miente[i]);
                Tic(miente[i]);
                yield return Pausa(1.4f);
            }
            while (true)
            {
                Pintar();
                var ops = new List<string>();
                if (repreguntas > 0) ops.Add("Repreguntar (" + repreguntas + ")");
                ops.Add("*Entregar veredicto");
                Mensaje("Pulsa cada frase para marcarla. Luego entrega el veredicto.");
                yield return Opciones(null, ops.ToArray());
                if (Eleccion >= 100) { int i = Eleccion - 100; marca[i] = marca[i] % 2 + 1; continue; }
                if (ops[Eleccion].StartsWith("Repreguntar"))
                {
                    repreguntas--;
                    yield return Opciones("¿Qué le repreguntas?", Atrib);
                    int i = Eleccion;
                    int nueva = dicho[i];
                    if (miente[i] && URandom.value < 0.6f) nueva = (dicho[i] + URandom.Range(1, 3)) % 3;
                    Dice("«" + Atrib[i] + "… " + Vals[i][nueva] + ".»");
                    Tic(miente[i]);
                    notas.Add("Repregunta: " + Atrib[i] + " = " + Vals[i][nueva] + (nueva != dicho[i] ? " <color=#ff8a70>(¡cambió!)</color>" : ""));
                    continue;
                }
                break;
            }
            int bien = Enumerable.Range(0, 5).Count(i => marca[i] == (miente[i] ? 2 : 1));
            Mensaje("Aciertos: " + bien + "/5");
            for (int i = 0; i < 5; i++) EventosJuego.PublicarRevelacion(1, miente[i]);
            Pintar(true);
            yield return Opciones(null, "Ver resultado");
            Fin(bien >= (Jefe ? 5 : 4) - (Maestro ? 2 : 0), MotivoDerrota.Otro, "Cruza cada frase con el informe y repregunta lo que no puedas comprobar.", bien - 3);
        }

        void Pintar(bool revelar = false)
        {
            UIKit.Vaciar(Mesa);
            var col = UIKit.Columna(Mesa, 8);
            UIKit.Anclar((RectTransform)col.transform, 0.02f, 0.03f, 0.62f, 0.97f);
            for (int i = 0; i < 5; i++)
            {
                string m = marca[i] == 0 ? "?" : marca[i] == 1 ? "VERDAD" : "MENTIRA";
                Color c = marca[i] == 0 ? UIKit.Madera : marca[i] == 1 ? UIKit.Verde : UIKit.Peligro;
                string extra = revelar ? (miente[i] ? "  <color=#ffb0a0>(era mentira)</color>" : "  <color=#b0ffd0>(era verdad)</color>") : "";
                var b = BotonMesa(col.transform, Atrib[i] + ": «" + Vals[i][dicho[i]] + "»  →  " + m + extra, c, 100 + i, 0, 78, 22);
                b.interactable = !revelar;
            }
            var t = MesaTexto(string.Join("\n", notas), 22, 0.64f, 0.03f, 0.98f, 0.97f);
            t.alignment = TextAnchor.UpperLeft;
        }
    }

    // ═══════════════════════ 12. EL TESTIGO ═══════════════════════
    public class MJTestigo : MinijuegoBase
    {
        public override string Id => "testigo";
        protected override string Reglas =>
            "Han robado en el camarote del capitán. Cada sospechoso dice dónde estaba y a quién vio. Los inocentes dicen la verdad; el ladrón miente.\n" +
            "Nadie inocente estaba en el camarote. Encuentra al ladrón. Resuelve 2 de 3 robos.";

        static readonly string[] Lugares = { "Cubierta", "Bodega", "Cocina", "Camarote" };
        class Sosp { public string Nombre; public CapitanDef Def; public int Lugar, Dice, VioA = -1, VioEn = -1; }
        readonly List<Sosp> s = new List<Sosp>();
        int ladron;

        protected override string Pista()
        {
            var i = Enumerable.Range(0, s.Count).Where(x => x != ladron).OrderBy(_ => URandom.value).FirstOrDefault();
            return s.Count > 0 ? s[i].Nombre + " dice la verdad." : null;
        }

        bool Consistente(int c)
        {
            for (int i = 0; i < s.Count; i++)
            {
                if (i == c) continue;
                var h = s[i];
                if (h.Dice == 3) return false;                       // inocente en el camarote: imposible
                if (h.VioA >= 0)
                {
                    int lugarVisto = h.VioA == c ? 3 : s[h.VioA].Dice;
                    if (h.VioEn != h.Dice || lugarVisto != h.VioEn) return false;
                }
                else
                {
                    // «no vi a nadie»: ningún otro inocente en su sitio
                    for (int j = 0; j < s.Count; j++) if (j != i && j != c && s[j].Dice == h.Dice) return false;
                }
            }
            return true;
        }

        void Generar()
        {
            var defs = Capitanes.Todos().Where(c => c != Ctx.Jugador).Take(4).ToList();
            for (int intento = 0; intento < 3000; intento++)
            {
                s.Clear();
                ladron = URandom.Range(0, 4);
                for (int i = 0; i < 4; i++) s.Add(new Sosp { Nombre = defs[i].Nombre, Def = defs[i], Lugar = i == ladron ? 3 : URandom.Range(0, 3) });
                for (int i = 0; i < 4; i++)
                {
                    var p = s[i];
                    if (i != ladron)
                    {
                        p.Dice = p.Lugar;
                        var junto = Enumerable.Range(0, 4).Where(j => j != i && s[j].Lugar == p.Lugar).ToList();
                        if (junto.Count > 0 && URandom.value < 0.85f) { p.VioA = Azar(junto); p.VioEn = p.Lugar; }
                    }
                    else
                    {
                        p.Dice = URandom.Range(0, 3);
                        if (URandom.value < 0.7f) { p.VioA = (i + URandom.Range(1, 4)) % 4; p.VioEn = p.Dice; }
                    }
                }
                int n = 0, unico = -1;
                for (int c = 0; c < 4; c++) if (Consistente(c)) { n++; unico = c; }
                if (n == 1 && unico == ladron) return;
            }
        }

        protected override IEnumerator Jugar()
        {
            int aciertos = 0, fallos = 0;
            for (int caso = 1; caso <= 3 + FallosExtra && aciertos < 2 && fallos < 2 + FallosExtra; caso++)
            {
                Generar();
                Estado("Robo " + caso + "/3");
                Marcador("Resueltos " + aciertos + " · Fallos " + fallos);
                UIKit.Vaciar(Mesa);
                var col = UIKit.Columna(Mesa, 10);
                UIKit.Anclar((RectTransform)col.transform, 0.03f, 0.03f, 0.97f, 0.97f);
                for (int i = 0; i < 4; i++)
                {
                    var p = s[i];
                    string txt = "<color=" + UIKit.Hex(p.Def.Color * 0.6f) + ">" + p.Nombre + "</color>: «Yo estaba en la " + Lugares[p.Dice].ToLower() + ". " +
                                 (p.VioA >= 0 ? "Vi a " + s[p.VioA].Nombre + " allí." : "No vi a nadie.") + "»";
                    Ficha(col.transform, txt, UIKit.Papel, 0, 100, 25);
                }
                Dice("");
                yield return Pausa(0.3f);
                Tic(true, s[ladron].Def);
                float tiempo = Jefe ? 45f : 90f - 15f * D;
                yield return OpcionesT("¿Quién es el ladrón?", tiempo, s.Select(x => x.Nombre).ToArray());
                bool bien = Eleccion == ladron;
                if (Eleccion >= 0) EventosJuego.PublicarAcusacion(0, Eleccion);
                if (bien) aciertos++; else fallos++;
                Mensaje(bien ? "<color=#9fe6c8>¡Atrapado! Era " + s[ladron].Nombre + ".</color>" : "<color=#ff8a70>El ladrón era " + s[ladron].Nombre + ".</color>");
                yield return Opciones(null, "Seguir");
            }
            Fin(aciertos >= 2, MotivoDerrota.Otro, "Busca a quien otro inocente sitúa en un lugar distinto del que él dice.", aciertos);
        }
    }
}
