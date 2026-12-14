using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using URandom = UnityEngine.Random;

namespace LUM
{
    /// <summary>
    /// Inteligencia de los capitanes. Cada uno miente y acusa a su manera (ver <see cref="CapitanDef"/>):
    /// el jugador tiene que descubrir su patrón y su «tic».
    /// </summary>
    public static class BotBrain
    {
        static float R => URandom.value;

        /// <summary>Usa el comodín si tiene cargas y conviene. Devuelve true si lo usó.</summary>
        public static bool TryAbility(Pirate b, GameManager gm)
        {
            if (b.Cargas <= 0 || !b.Comodin.HasValue) return false;
            var rivals = gm.Rivals(b);
            if (rivals.Count == 0) return false;
            int rank = gm.CurrentRank;

            switch (b.Comodin.Value)
            {
                case Ability.Sabotaje:
                {
                    var low = rivals.OrderBy(r => r.Hand.Count).First();
                    if (low.Hand.Count <= 4 || R < 0.25f) { gm.UseSabotage(b, low); return true; }
                    break;
                }
                case Ability.Intercambio:
                {
                    var good = gm.Pile.Where(c => c.IsValidFor(rank)).ToList();
                    var bad = b.Hand.Where(c => !c.IsValidFor(rank)).ToList();
                    if (good.Count > 0 && bad.Count > 0 && (!b.Hand.Any(c => c.IsValidFor(rank)) || R < 0.4f))
                    {
                        gm.UseSwap(b, bad[URandom.Range(0, bad.Count)], good[0]);
                        return true;
                    }
                    break;
                }
                case Ability.Radar:
                {
                    var t = rivals.OrderBy(r => r.Hand.Count).First();
                    if (!b.RadarIntel.ContainsKey(t.Index) && (t.Hand.Count <= 5 || R < 0.35f)) { gm.UseRadar(b, t); return true; }
                    break;
                }
                case Ability.Escudo:
                    if (!b.Escudo && (b.Credibility <= 2 || R < 0.3f)) { gm.UseEscudo(b); return true; }
                    break;
            }
            return false;
        }

        /// <summary>Elige de 1 a 4 cartas para jugar según la forma de mentir del capitán.</summary>
        public static List<Card> ChoosePlay(Pirate b, int rank, int ultimaJugadaHumana)
        {
            var d = b.Def;
            var hand = b.Hand;
            var natural = hand.Where(c => !c.IsJoker && c.Rank == rank).ToList();
            var jokers = hand.Where(c => c.IsJoker).ToList();
            var bad = hand.Where(c => !c.IsValidFor(rank)).OrderByDescending(c => Distance(rank, c)).ThenBy(_ => R).ToList();
            var play = new List<Card>();

            // Puede ganar diciendo la verdad
            if (hand.Count <= Rules.MaxCardsPerPlay && bad.Count == 0)
                return hand.ToList();

            if (natural.Count > 0)
            {
                play.AddRange(natural.Take(4));
                // el Navegante guarda los jokers; los demás los sueltan al final
                if (play.Count < 4 && hand.Count - play.Count <= jokers.Count + (d.Calculo > 0.8f ? 0 : 1))
                    play.AddRange(jokers.Take(4 - play.Count));
                // farol: cuela cartas falsas entre las buenas
                int extra = d.Farol > 0.3f ? 2 : 1;
                for (int i = 0; i < extra && play.Count < 4 && bad.Count > i; i++)
                    if (R < d.Farol) play.Add(bad[i]);
            }
            else if (jokers.Count > 0 && (R < 0.7f || hand.Count <= 5))
            {
                play.Add(jokers[0]);
                if (bad.Count > 0 && R < d.Farol) play.Add(bad[0]);
            }
            else
            {
                // Hay que mentir
                int k = d.CartasAlMentir;
                if (d.Imita && ultimaJugadaHumana > 0) k = ultimaJugadaHumana;
                k = Mathf.Clamp(k + (R < 0.3f ? URandom.Range(-1, 2) : 0), 1, 4);
                var pool = bad.Count > 0 ? bad : hand.ToList();
                play.AddRange(pool.Take(Mathf.Min(k, pool.Count)));
            }

            if (play.Count == 0) play.Add(hand[0]);
            return play.Distinct().Take(Rules.MaxCardsPerPlay).ToList();
        }

        static int Distance(int rank, Card c)
        {
            if (c.IsJoker) return -1;
            int d = c.Rank - rank;
            if (d <= 0) d += 13;
            return d;
        }

        /// <summary>¿Grita «¡Mentiroso!»? <paramref name="dificultad"/> 0..1 sube en las últimas etapas.</summary>
        public static bool ShouldAccuse(Pirate bot, Pirate player, int count, int rank, bool lastCard, GameManager gm, float dificultad)
        {
            var d = bot.Def;
            int own = bot.Hand.Count(c => c.IsValidFor(rank));
            int vistas = gm.Reveladas.Count(c => c.IsValidFor(rank)); // cartas válidas ya vistas en duelos y descartes
            int total = gm.Deck.Count(c => c.IsValidFor(rank));           // 8 con jokers, 4 sin ellos
            int maxPossible = total - own - Mathf.RoundToInt(vistas * d.Calculo);
            if (count > maxPossible) return R < 0.7f + 0.3f * d.Calculo; // mentira casi segura

            float p = 0.08f + 0.14f * (count - 1) + (own / 8f) * 0.5f * (0.5f + d.Calculo);

            if (bot.RadarIntel.TryGetValue(player.Index, out var snap))
            {
                int had = snap.Count(c => c.IsValidFor(rank));
                p += count > had ? 0.7f : -0.35f;
            }

            if (lastCard) p += 0.45f;
            else if (player.Hand.Count <= 2) p += 0.15f;
            if (bot.Credibility == 1) p *= bot.Escudo ? 0.9f : 0.55f;
            p *= d.Sospecha * (0.9f + 0.25f * dificultad);
            return R < Mathf.Clamp01(p);
        }
    }
}
