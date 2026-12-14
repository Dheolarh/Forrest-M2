using System.Collections.Generic;

namespace Forest.GameSystem.Cards
{
    public sealed class PlayerCardHand
    {
        private readonly List<PictureCardDefinition> cards = new List<PictureCardDefinition>(8);
        private readonly List<PictureCardDefinition> usedCards = new List<PictureCardDefinition>(8);

        public IReadOnlyList<PictureCardDefinition> Cards => cards;
        public IReadOnlyList<PictureCardDefinition> UsedCards => usedCards;
        public int SelectedIndex { get; private set; } = -1;
        public bool HasReceivedSecondBatch { get; private set; }

        public PictureCardDefinition ActiveCard =>
            (SelectedIndex >= 0 && SelectedIndex < cards.Count) ? cards[SelectedIndex] : null;

        public void SetInitialCards(IReadOnlyList<PictureCardDefinition> dealtCards)
        {
            cards.Clear();
            usedCards.Clear();
            HasReceivedSecondBatch = false;
            if (dealtCards != null)
            {
                for (int i = 0; i < dealtCards.Count; i++)
                {
                    if (dealtCards[i] != null)
                    {
                        cards.Add(dealtCards[i]);
                    }
                }
            }

            SelectedIndex = cards.Count > 0 ? 0 : -1;
        }

        public bool SelectIndex(int index)
        {
            if (index < 0 || index >= cards.Count)
            {
                return false;
            }

            SelectedIndex = index;
            return true;
        }

        public bool MoveToFront(int index)
        {
            if (index < 0 || index >= cards.Count)
            {
                return false;
            }

            if (index > 0)
            {
                (cards[0], cards[index]) = (cards[index], cards[0]);
            }

            SelectedIndex = 0;
            return true;
        }

        public bool RemoveCardAt(int index, out PictureCardDefinition removed)
        {
            if (index < 0 || index >= cards.Count)
            {
                removed = null;
                return false;
            }

            removed = cards[index];
            cards.RemoveAt(index);

            if (cards.Count == 0)
            {
                SelectedIndex = -1;
            }
            else if (SelectedIndex >= cards.Count)
            {
                SelectedIndex = cards.Count - 1;
            }

            return true;
        }

        public bool FinishActiveCard(out PictureCardDefinition finishedCard)
        {
            if (!RemoveCardAt(SelectedIndex, out finishedCard) || finishedCard == null)
            {
                finishedCard = null;
                return false;
            }

            usedCards.Add(finishedCard);
            return true;
        }

        public void AddCard(PictureCardDefinition card)
        {
            if (card == null)
            {
                return;
            }

            cards.Add(card);
            if (SelectedIndex < 0)
            {
                SelectedIndex = 0;
            }
        }

        public void AddCards(IReadOnlyList<PictureCardDefinition> newCards, bool markSecondBatch = false)
        {
            if (newCards != null)
            {
                for (int i = 0; i < newCards.Count; i++)
                {
                    AddCard(newCards[i]);
                }
            }

            if (markSecondBatch)
            {
                HasReceivedSecondBatch = true;
            }
        }
    }
}
