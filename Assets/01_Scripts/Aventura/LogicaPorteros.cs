using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LUM
{
    /// <summary>
    /// El "cerebro" de los porteros del acertijo. Entiende una pregunta escrita libremente en español,
    /// la convierte en lógica (¿de qué puerta habla?, ¿de quién?, ¿pregunta por lo que diría el otro?)
    /// y contesta como contestaría cada portero: el sincero siempre con la verdad, el mentiroso siempre con la mentira.
    ///   · «¿Qué puerta lleva al barco?»                         → puerta (verdad o mentira)
    ///   · «¿La izquierda es la buena?», «¿la derecha es una trampa?» → sí / no
    ///   · «¿Tú dices la verdad?», «¿tu compañero miente?»      → sí / no
    ///   · «¿Quién de los dos miente?»                           → el de rojo / el de azul
    ///   · «Si le pregunto a tu compañero qué puerta es la buena, ¿qué me diría?» → anida la respuesta del otro
    /// Lo que no tiene que ver con las puertas no gasta tu única pregunta.
    /// </summary>
    public static class LogicaPorteros
    {
        public struct Respuesta
        {
            public string Texto;
            /// <summary>Número de la voz grabada (ver <see cref="GuionAventura.IdPortero"/>).</summary>
            public int Voz;
            /// <summary>false = no era una pregunta sobre el acertijo (no cuenta como tu pregunta).</summary>
            public bool Entendida;
            /// <summary>Gesto del portero: "Yes", "No" o "Punch" (señalar).</summary>
            public string Gesto;
            /// <summary>Lo que entendió (para el registro).</summary>
            public string Interpretacion;
        }

        enum Tipo { Nada, Puerta, SiNo, Portero }

        /// <param name="texto">La pregunta tal cual la escribió el jugador.</param>
        /// <param name="habla">Portero al que se pregunta: 0 = rojo, 1 = azul.</param>
        /// <param name="sincero">Quién dice la verdad: 0 = rojo, 1 = azul.</param>
        /// <param name="buena">Puerta que lleva al barco: 0 = izquierda, 1 = derecha.</param>
        public static Respuesta Responder(string texto, int habla, int sincero, int buena, int azar = 0)
        {
            string s = " " + Normalizar(texto) + " ";
            int otro = 1 - habla;
            string miColor = habla == 0 ? "rojo" : "azul", suColor = habla == 0 ? "azul" : "rojo";

            // ── ¿se pregunta por lo que diría alguien? (la pregunta trampa del acertijo)
            bool anidada = Regex.IsMatch(s, @" (diria|dirias|contestaria|contestarias|responderia|responderias|senalaria|senalarias|indicaria|indicarias|elegiria|elegirias|escogeria|escogerias|recomendaria|recomendarias|aconsejaria|aconsejarias)")
                || Regex.IsMatch(s, @" si (le |te )?(pregunt|consult)| segun | que (me )?dira | que (me )?dice ");
            bool mencionaOtro = MencionaOtro(s, suColor);
            int quienResponde = habla;   // a quién se le "pregunta" por dentro
            if (anidada)
            {
                bool aTi = Regex.IsMatch(s, @" (dirias|contestarias|responderias|senalarias|indicarias|elegirias|escogerias|recomendarias|aconsejarias) | si te (pregunt|consult)| tu dirias ");
                quienResponde = mencionaOtro || !aTi ? otro : habla;
            }

            // ── ¿de qué trata la pregunta?
            Tipo tipo = Tipo.Nada;
            int verdadPuerta = -1;           // para Tipo.Puerta: la puerta "correcta" de la pregunta
            bool verdadSiNo = false;         // para Tipo.SiNo
            int verdadPortero = -1;          // para Tipo.Portero
            bool sobreVerdad = false;
            string interp = "";

            bool temaVerdad = Regex.IsMatch(s, @"verdad|sincer|honest|mient|mentir|mentira|mentiros|engan|fiar|confi");
            bool temaPuerta = Regex.IsMatch(s, @"puerta|izquierd|derech|barco|salida|salir|camino|lleva|correct|abrir|abro|entrar|entro|elijo|escojo|cruzar|salgo|sali|escap|huir|huyo| voy | ir |trampa|leon|muerte|peligr|fiera|bestia|monstruo|bote|nave");
            bool izq = s.Contains("izquierd"), der = s.Contains("derech");
            bool mala = Regex.IsMatch(s, @" mala| malas|trampa|muerte|leon|peligr|incorrect|equivocad|muero|morir|mata|monstruo|fiera|bestia|no lleva");
            bool negada = Regex.IsMatch(s, @" no (es|son|lleva|llevan|dice|dices|miente|mientes|eres|esta|seria|va)");
            bool pideCual = Regex.IsMatch(s, @" (cual|cuales|que puerta|que camino|donde|por donde|a donde|adonde|que lado|hacia donde|que entrada|que salida)");

            if (temaVerdad && Regex.IsMatch(s, @" (quien|quienes|cual de|cual es el|de los dos|de ustedes|ustedes dos)"))
            {
                // ¿quién miente? / ¿quién dice la verdad?
                bool pideMentiroso = Regex.IsMatch(s, @"mient|mentir|mentira|mentiros|engan") && !Regex.IsMatch(s, @"verdad|sincer|honest");
                tipo = Tipo.Portero;
                verdadPortero = pideMentiroso ? 1 - sincero : sincero;
                sobreVerdad = true;
                interp = pideMentiroso ? "¿quién miente?" : "¿quién dice la verdad?";
            }
            else if (temaVerdad && !(temaPuerta && (izq || der || pideCual)))
            {
                // ¿tú / tu compañero dices la verdad?
                int sujeto;
                if (mencionaOtro && !anidada) sujeto = otro;
                else if (anidada && quienResponde == otro && !Regex.IsMatch(s, @" (tu|usted|ti) (dices|dirias|eres|mientes|siempre|nunca)| eres | mientes ")) sujeto = otro;
                else if (MencionaColor(s, miColor) || Regex.IsMatch(s, @" (tu|usted|ti|te) | eres | dices | mientes | sincero | honesto ")) sujeto = habla;
                else sujeto = mencionaOtro ? otro : habla;
                bool preguntaMiente = Regex.IsMatch(s, @"mient|mentir|mentira|mentiros|engan") && !Regex.IsMatch(s, @"verdad|sincer|honest");
                bool esSincero = sujeto == sincero;
                verdadSiNo = preguntaMiente ? !esSincero : esSincero;
                if (negada) verdadSiNo = !verdadSiNo;
                tipo = Tipo.SiNo;
                sobreVerdad = true;
                interp = "¿" + (sujeto == habla ? "tú" : "tu compañero") + (preguntaMiente ? (sujeto == habla ? " mientes" : " miente") : (sujeto == habla ? " dices la verdad" : " dice la verdad")) + "?" + (negada ? " (negada)" : "");
            }
            else if (temaPuerta)
            {
                int correcta = mala ? 1 - buena : buena;      // la que cumple lo que pregunta (buena, o la mala si pregunta por la trampa)
                if (pideCual || (izq && der) || (!izq && !der))
                {
                    tipo = Tipo.Puerta;
                    verdadPuerta = correcta;
                    interp = mala ? "¿qué puerta es la trampa?" : "¿qué puerta lleva al barco?";
                }
                else
                {
                    int lado = izq ? 0 : 1;
                    tipo = Tipo.SiNo;
                    verdadSiNo = lado == correcta;
                    if (negada && !s.Contains("no lleva")) verdadSiNo = !verdadSiNo;
                    interp = "¿la " + (lado == 0 ? "izquierda" : "derecha") + (mala ? " es la trampa?" : " es la buena?") + (negada ? " (negada)" : "");
                }
            }

            if (tipo == Tipo.Nada) return NoEntiende(s, azar);
            if (anidada) interp += " · según " + (quienResponde == habla ? "él mismo" : "su compañero");

            // ── lo que contestaría quien responde "por dentro"…
            bool diceVerdadDentro = quienResponde == sincero;
            int puertaDentro = diceVerdadDentro ? verdadPuerta : 1 - verdadPuerta;
            bool siNoDentro = diceVerdadDentro ? verdadSiNo : !verdadSiNo;
            int porteroDentro = diceVerdadDentro ? verdadPortero : 1 - verdadPortero;
            // …y cómo lo cuenta el que habla (si la pregunta iba por otro). Si va por él mismo, cuenta lo que diría, y miente al contarlo si es el mentiroso.
            if (anidada)
            {
                bool hablaVerdad = habla == sincero;
                if (!hablaVerdad) { puertaDentro = 1 - puertaDentro; siNoDentro = !siNoDentro; porteroDentro = 1 - porteroDentro; }
            }

            var r = new Respuesta { Entendida = true, Interpretacion = interp };
            switch (tipo)
            {
                case Tipo.Puerta:
                    r.Texto = puertaDentro == 0 ? "La de la izquierda." : "La de la derecha.";
                    r.Voz = puertaDentro == 0 ? 1 : 2;
                    r.Gesto = "Punch";
                    break;
                case Tipo.SiNo:
                    if (sobreVerdad) { r.Texto = siNoDentro ? "Sí. Siempre." : "No. Nunca."; r.Voz = siNoDentro ? 3 : 4; }
                    else { r.Texto = siNoDentro ? "Sí." : "No."; r.Voz = siNoDentro ? 7 : 8; }
                    r.Gesto = siNoDentro ? "Yes" : "No";
                    break;
                default:
                    r.Texto = porteroDentro == 0 ? "El de rojo." : "El de azul.";
                    r.Voz = porteroDentro == 0 ? 9 : 10;
                    r.Gesto = "Punch";
                    break;
            }
            return r;
        }

        static readonly string[] NoSirve =
        {
            "Eso no tiene nada que ver con las puertas. Pregunta algo que te sirva.",
            "¿Y eso qué? Pregúntame por las puertas, pirata.",
            "No entendí tu pregunta. Hazla más clara.",
        };

        static Respuesta NoEntiende(string s, int azar)
        {
            int i = string.IsNullOrWhiteSpace(s) ? 2 : ((azar % 3) + 3) % 3;
            return new Respuesta { Entendida = false, Texto = NoSirve[i], Voz = 11 + i, Gesto = "No", Interpretacion = "(no entendida)" };
        }

        public static string FraseNoSirve(int i) => NoSirve[i];

        static bool MencionaColor(string s, string color) => Regex.IsMatch(s, @" (el |al |del |portero |guardia )?(de )?" + color + " ");

        static bool MencionaOtro(string s, string suColor) =>
            Regex.IsMatch(s, @"companer|colega|amigo| otro | otra persona| el otro | al otro | del otro | hermano | socio ")
            || MencionaColor(s, suColor)
            || Regex.IsMatch(s, @" (el|ella) (dice|diria|miente|mentiria|es |contestaria|responderia|senalaria) ")
            || Regex.IsMatch(s, @" le pregunt");

        /// <summary>Minúsculas, sin tildes ni signos: «¿Qué PUERTA?» → «que puerta».</summary>
        public static string Normalizar(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            var f = t.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(f.Length);
            foreach (var ch in f)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
            }
            return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
        }
    }
}
