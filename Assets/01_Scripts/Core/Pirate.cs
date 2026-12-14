using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>Estado de un pirata en la mesa (humano o bot).</summary>
    public class Pirate
    {
        public int Index;
        public string Name;
        public bool IsHuman;
        public Color Color;
        public Color Skin = Color.white;
        public CapitanDef Def = Capitanes.Grumete;
        public int Personaje = -1; // índice en TableWorld.PersonajesPrefabs (-1 = pirata genérico)

        public readonly List<Card> Hand = new List<Card>();
        public int Credibility = Rules.StartCredibility;

        /// <summary>Comodín que este pirata gana al jugar un joker (null = ninguno).</summary>
        public Ability? Comodin;
        public int Cargas;        // usos disponibles del comodín
        public bool Escudo;       // el escudo está activo
        public bool SkipNext;
        public bool Eliminated;

        // Memoria de la IA: manos vistas con el radar (índice de pirata -> cartas)
        public readonly Dictionary<int, List<Card>> RadarIntel = new Dictionary<int, List<Card>>();

        public bool Alive => !Eliminated;
        public bool CanAccuse => Alive;
        public string Hex => "#" + ColorUtility.ToHtmlStringRGB(Color);

        public void SortHand()
        {
            Hand.Sort((a, b) => Key(a).CompareTo(Key(b)));
        }

        static int Key(Card c) => c.IsJoker ? 1000 + c.Id : c.Rank * 10 + (int)c.Suit;
    }
}
