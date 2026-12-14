using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    public static class Rules
    {
        public const int StartLives = 3; // solo decora los prefabs antiguos; el juego usa credibilidad
        public const int StartCredibility = 3;
        public const int MaxCardsPerPlay = 4;
        public const int CardsPerPlayer = 7;
        public const float AccuseSeconds = 8f;

        static readonly string[] Singular = { "", "as", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve", "diez", "jota", "reina", "rey" };
        static readonly string[] Plural = { "", "ases", "doses", "treses", "cuatros", "cincos", "seises", "sietes", "ochos", "nueves", "dieces", "jotas", "reinas", "reyes" };
        static readonly string[] Numbers = { "", "una", "dos", "tres", "cuatro" };

        public static readonly string[] AbilityNames = { "Radar", "Intercambio", "Sabotaje", "Escudo" };
        public static readonly string[] AbilityDesc =
        {
            "Ves la mano de un rival",
            "Cambias 1 carta con la pila",
            "Un rival pierde su turno",
            "Ignoras tu próxima pérdida de credibilidad",
        };

        public static string RankSymbol(int r)
        {
            switch (r)
            {
                case 1: return "A";
                case 11: return "J";
                case 12: return "Q";
                case 13: return "K";
                default: return r.ToString();
            }
        }

        public static string SuitSymbol(Suit s)
        {
            switch (s)
            {
                case Suit.Hearts: return "♥";
                case Suit.Diamonds: return "♦";
                case Suit.Clubs: return "♣";
                case Suit.Spades: return "♠";
                default: return "*";
            }
        }

        public static string RankPlural(int r) => Plural[r];
        public static int NextRank(int r) => r >= 13 ? 1 : r + 1;

        /// <summary>Texto del anuncio: «dos sietes», «una reina», «un as».</summary>
        public static string Announce(int count, int rank)
        {
            if (count == 1)
            {
                bool fem = rank == 11 || rank == 12;
                return (fem ? "una " : "un ") + Singular[rank];
            }
            return Numbers[Mathf.Clamp(count, 1, 4)] + " " + Plural[rank];
        }

        public static List<Card> BuildDeck()
        {
            var deck = new List<Card>();
            int id = 0;
            for (int s = 0; s < 4; s++)
                for (int r = 1; r <= 13; r++)
                    deck.Add(new Card(id++, (Suit)s, r));
            for (int j = 0; j < 4; j++) deck.Add(new Card(id++, Suit.Joker, 0));
            return deck;
        }

        public static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int k = Random.Range(0, i + 1);
                T tmp = list[i]; list[i] = list[k]; list[k] = tmp;
            }
        }

        public const string RulesText =
            "Cada pirata recibe <b>7 cartas</b>. El valor avanza A → 2 → … → K.\n" +
            "En tu turno pones 1–4 cartas boca abajo y dices que son del valor. Puedes mentir.\n" +
            "Los <b>jokers</b> valen siempre.\n\n" +
            "<b>¡Mentiroso!</b> Si era mentira, el mentiroso pierde 1 de credibilidad. Si era verdad, la pierde quien acusó. " +
            "El ganador del duelo ataca y el perdedor se lleva la pila.\n" +
            "Sin credibilidad quedas fuera.\n\n" +
            "<b>Comodín:</b> cada vez que juegas un joker ganas 1 uso del comodín de tu personaje.\n\n" +
            "<b>Gana</b> quien se queda sin cartas o el último en pie.";
    }
}
