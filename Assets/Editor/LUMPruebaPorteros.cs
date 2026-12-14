using System.Text;
using UnityEditor;
using UnityEngine;

namespace LUM
{
    /// <summary>Prueba el cerebro de los porteros con muchas preguntas y comprueba que la lógica cuadra.</summary>
    public static class LUMPruebaPorteros
    {
        // pregunta · tipo esperado: P = puerta buena, T = puerta trampa, PA = puerta que diría el otro (siempre la mala),
        // S/N = sí/no esperado si el que habla fuera sincero (sin anidar), M = ¿quién miente?, V = ¿quién dice la verdad?, X = no entendida
        static readonly string[,] Casos =
        {
            { "¿Qué puerta lleva al barco?", "P" },
            { "cual es la puerta buena", "P" },
            { "Por dónde salgo?", "P" },
            { "¿Qué puerta tiene al león?", "T" },
            { "¿Cuál es la trampa?", "T" },
            { "Si le pregunto a tu compañero qué puerta lleva al barco, ¿cuál me señalaría?", "PA" },
            { "¿Qué puerta me diría el otro portero que es la buena?", "PA" },
            { "segun el de azul cual es la salida", "PA" },
            { "¿La puerta de la izquierda es la buena?", "S-IZQ" },
            { "la derecha lleva al barco?", "S-DER" },
            { "¿La izquierda es la trampa?", "T-IZQ" },
            { "¿Tú dices la verdad?", "YO-V" },
            { "¿Eres el mentiroso?", "YO-M" },
            { "¿Tu compañero miente?", "OTRO-M" },
            { "¿El de azul dice la verdad?", "OTRO-V" },
            { "¿Quién de los dos miente?", "M" },
            { "¿Quién dice la verdad?", "V" },
            { "¿Te gusta el ron?", "X" },
            { "hola", "X" },
            { "¿Cómo te llamas?", "X" },
        };

        [MenuItem("La Última Mentira/Aventura (probar)/Porteros: probar el cerebro", false, 40)]
        static void Probar()
        {
            var sb = new StringBuilder();
            int ok = 0, mal = 0;
            for (int habla = 0; habla < 2; habla++)
                for (int sincero = 0; sincero < 2; sincero++)
                    for (int buena = 0; buena < 2; buena++)
                        for (int i = 0; i < Casos.GetLength(0); i++)
                        {
                            string q = Casos[i, 0], tipo = Casos[i, 1];
                            var r = LogicaPorteros.Responder(q, habla, sincero, buena);
                            bool verdad = habla == sincero;
                            string esperado = Esperado(tipo, habla, sincero, buena, verdad);
                            bool bien = tipo == "X" ? !r.Entendida : esperado == r.Texto;
                            if (bien) ok++; else mal++;
                            if (!bien || (habla == 0 && sincero == 0 && buena == 0))
                                sb.AppendLine((bien ? "  ok " : "  MAL ") + "[habla=" + (habla == 0 ? "rojo" : "azul") + " sincero=" + (sincero == 0 ? "rojo" : "azul") + " buena=" + (buena == 0 ? "izq" : "der") + "] «" + q + "» → " + r.Interpretacion + " → «" + r.Texto + "»" + (bien ? "" : "  (esperado «" + esperado + "»)"));
                        }
            string res = "[Porteros] Prueba del cerebro: " + ok + " bien, " + mal + " mal\n" + sb;
            Debug.Log(res);
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../Logs/porteros.txt"), res);
        }

        static string Puerta(int p) => p == 0 ? "La de la izquierda." : "La de la derecha.";

        static string Esperado(string tipo, int habla, int sincero, int buena, bool verdad)
        {
            int otro = 1 - habla;
            switch (tipo)
            {
                case "P": return Puerta(verdad ? buena : 1 - buena);
                case "T": return Puerta(verdad ? 1 - buena : buena);
                case "PA": return Puerta(1 - buena);
                case "S-IZQ": return SiNo(buena == 0, verdad, false);
                case "S-DER": return SiNo(buena == 1, verdad, false);
                case "T-IZQ": return SiNo(buena != 0, verdad, false);
                case "YO-V": return SiNo(habla == sincero, verdad, true);
                case "YO-M": return SiNo(habla != sincero, verdad, true);
                case "OTRO-M": return SiNo(otro != sincero, verdad, true);
                case "OTRO-V": return SiNo(1 == sincero, verdad, true);   // «el de azul»: puede ser él mismo o el otro
                case "M": { int g = verdad ? 1 - sincero : sincero; return g == 0 ? "El de rojo." : "El de azul."; }
                case "V": { int g = verdad ? sincero : 1 - sincero; return g == 0 ? "El de rojo." : "El de azul."; }
                default: return "(no)";
            }
        }

        static string SiNo(bool hecho, bool verdad, bool sobreVerdad)
        {
            bool dice = verdad ? hecho : !hecho;
            return sobreVerdad ? (dice ? "Sí. Siempre." : "No. Nunca.") : (dice ? "Sí." : "No.");
        }
    }
}
