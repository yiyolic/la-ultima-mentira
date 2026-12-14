namespace LUM
{
    public enum Suit { Hearts, Diamonds, Clubs, Spades, Joker }
    public enum Ability { Radar = 0, Intercambio = 1, Sabotaje = 2, Escudo = 3 }
    public enum Phase { Menu, Dealing, HumanChoose, Busy, GameOver }

    /// <summary>Una carta de la baraja (52 + 4 jokers).</summary>
    public class Card
    {
        public readonly int Id;
        public readonly Suit Suit;
        public readonly int Rank; // 1..13 (As..K). 0 para joker.

        public Card(int id, Suit suit, int rank) { Id = id; Suit = suit; Rank = rank; }

        public bool IsJoker => Suit == Suit.Joker;
        public bool IsRed => Suit == Suit.Hearts || Suit == Suit.Diamonds;
        public bool IsValidFor(int rank) => IsJoker || Rank == rank;
        public string Short => IsJoker ? "JOKER" : Rules.RankSymbol(Rank) + Rules.SuitSymbol(Suit);

        public string Rich
        {
            get
            {
                if (IsJoker) return "<color=#ffd34d>JOKER</color>";
                return IsRed ? "<color=#ff6b7a>" + Short + "</color>" : "<color=#e8ecff>" + Short + "</color>";
            }
        }
    }
}
