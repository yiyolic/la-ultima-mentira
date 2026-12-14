using UnityEngine;

namespace LUM
{
    /// <summary>Asset con las texturas de las 53 caras (52 + joker) y el dorso, guardadas en 02_Sprites/Cartas.</summary>
    [CreateAssetMenu(menuName = "La Última Mentira/Mazo Arte", fileName = "MazoArte")]
    public class MazoArte : ScriptableObject
    {
        public Texture2D[] Caras = new Texture2D[53];
        public Texture2D Dorso;

        public static int IndexOf(Card c) => c.IsJoker ? 52 : (int)c.Suit * 13 + (c.Rank - 1);

        public Texture Face(Card c)
        {
            int i = IndexOf(c);
            if (Caras != null && i < Caras.Length && Caras[i] != null) return Caras[i];
            return CardArt.Face(c);
        }
    }
}
