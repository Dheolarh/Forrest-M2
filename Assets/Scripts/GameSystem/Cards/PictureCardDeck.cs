using System.Collections.Generic;
using UnityEngine;

namespace Forest.GameSystem.Cards
{
    public sealed class PictureCardDeck
    {
        private readonly List<PictureCardDefinition> seedlingSack = new List<PictureCardDefinition>(32);
        private readonly List<PictureCardDefinition> fivePointSack = new List<PictureCardDefinition>(16);
        private readonly List<PictureCardDefinition> higherSack = new List<PictureCardDefinition>(24);
        private readonly List<PictureCardDefinition> usedCards = new List<PictureCardDefinition>(60);
        private PictureCardDefinition jokerCard;

        public int RemainingCount => seedlingSack.Count + fivePointSack.Count + higherSack.Count + (jokerCard != null ? 1 : 0);
        public int UsedCount => usedCards.Count;

        public PictureCardDeck(PictureCardCatalog catalog, bool includeJoker)
        {
            if (catalog == null || catalog.Cards == null)
            {
                return;
            }

            IReadOnlyList<PictureCardDefinition> all = catalog.Cards;
            for (int i = 0; i < all.Count; i++)
            {
                PictureCardDefinition card = all[i];
                if (card == null)
                {
                    continue;
                }

                if (card.isJoker)
                {
                    if (includeJoker)
                    {
                        jokerCard = card;
                    }
                    continue;
                }

                if (card.trickinessLevel == CardTrickinessLevel.Seedling || card.pointValue <= 4)
                {
                    seedlingSack.Add(card);
                }
                else if (card.pointValue == 5)
                {
                    fivePointSack.Add(card);
                }
                else
                {
                    higherSack.Add(card);
                }
            }

            Shuffle(seedlingSack);
            Shuffle(fivePointSack);
            Shuffle(higherSack);
        }

        // Level 1 draws easy (3 or 4 pt) cards first and falls back to 5-pt cards only if easy cards run out.
        public List<PictureCardDefinition> DrawCards(int count, bool preferEasyFirst = true)
        {
            var drawn = new List<PictureCardDefinition>(count);
            for (int i = 0; i < count; i++)
            {
                PictureCardDefinition next = DrawSingle(preferEasyFirst);
                if (next == null)
                {
                    break;
                }

                drawn.Add(next);
            }

            return drawn;
        }

        public PictureCardDefinition DrawSingle(bool preferEasyFirst = true)
        {
            if (preferEasyFirst)
            {
                if (seedlingSack.Count > 0)
                {
                    return PopLast(seedlingSack);
                }

                if (fivePointSack.Count > 0)
                {
                    return PopLast(fivePointSack);
                }

                if (higherSack.Count > 0)
                {
                    return PopLast(higherSack);
                }

                return PopJoker();
            }

            int total = seedlingSack.Count + fivePointSack.Count + higherSack.Count + (jokerCard != null ? 1 : 0);
            if (total == 0)
            {
                return null;
            }

            int pick = Random.Range(0, total);
            if (pick < seedlingSack.Count)
            {
                return RemoveAtSwapBack(seedlingSack, pick);
            }

            pick -= seedlingSack.Count;
            if (pick < fivePointSack.Count)
            {
                return RemoveAtSwapBack(fivePointSack, pick);
            }

            pick -= fivePointSack.Count;
            if (pick < higherSack.Count)
            {
                return RemoveAtSwapBack(higherSack, pick);
            }

            return PopJoker();
        }

        public void MarkUsed(PictureCardDefinition card)
        {
            if (card != null && !usedCards.Contains(card))
            {
                usedCards.Add(card);
            }
        }

        public void GetAvailableCards(List<PictureCardDefinition> buffer, bool includeJoker = false)
        {
            if (buffer == null) return;
            buffer.Clear();
            buffer.AddRange(seedlingSack);
            buffer.AddRange(fivePointSack);
            buffer.AddRange(higherSack);
            if (includeJoker && jokerCard != null)
            {
                buffer.Add(jokerCard);
            }
        }

        public bool TryTakeSpecificCard(PictureCardDefinition target)
        {
            if (target == null) return false;
            if (seedlingSack.Remove(target)) return true;
            if (fivePointSack.Remove(target)) return true;
            if (higherSack.Remove(target)) return true;
            if (jokerCard == target)
            {
                jokerCard = null;
                return true;
            }
            return false;
        }

        public void AddToUsed(PictureCardDefinition card)
        {
            if (card != null && !usedCards.Contains(card))
            {
                usedCards.Add(card);
            }
        }

        private PictureCardDefinition PopJoker()
        {
            if (jokerCard == null)
            {
                return null;
            }

            PictureCardDefinition card = jokerCard;
            jokerCard = null;
            return card;
        }

        private static PictureCardDefinition PopLast(List<PictureCardDefinition> list)
        {
            int last = list.Count - 1;
            PictureCardDefinition card = list[last];
            list.RemoveAt(last);
            return card;
        }

        private static PictureCardDefinition RemoveAtSwapBack(List<PictureCardDefinition> list, int index)
        {
            PictureCardDefinition card = list[index];
            int last = list.Count - 1;
            list[index] = list[last];
            list.RemoveAt(last);
            return card;
        }

        private static void Shuffle(List<PictureCardDefinition> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int swapIndex = Random.Range(0, i + 1);
                (list[i], list[swapIndex]) = (list[swapIndex], list[i]);
            }
        }
    }
}
