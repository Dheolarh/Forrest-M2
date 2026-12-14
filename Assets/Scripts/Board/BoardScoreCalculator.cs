using System.Collections.Generic;
using System.Text;

namespace Forest.Board
{
    public sealed class ScoreBreakdown
    {
        public int TotalScore { get; set; }
        public int LettersSubtotal { get; set; }
        public int PictureCardPoints { get; set; }
        public int StarterBonusPoints { get; set; }
        public int SpecialSquareBonusPoints { get; set; }
        public string AuditDescription { get; set; } = string.Empty;
        public List<string> ScoredWords { get; } = new();
    }

    public static class BoardScoreCalculator
    {
        public static ScoreBreakdown CalculateScore(
            BoardGrid grid,
            PlacementValidationResult validation,
            int cardValue,
            bool isFirstPlayOnBoard,
            int treeBonusCoins = 5,
            bool saidSentence = true,
            bool cardTargetAlreadyClaimed = false,
            bool cardLinkAlreadyClaimed = false,
            int sayItBonusCoins = 2)
        {
            var breakdown = new ScoreBreakdown();
            var sb = new StringBuilder();

            int lettersTotal = 0;
            for (int i = 0; i < validation.FormedWords.Count; i++)
            {
                var formed = validation.FormedWords[i];
                int wordScore = TileValues.CalculateWordLetterScore(formed.Word);
                lettersTotal += wordScore;
                breakdown.ScoredWords.Add($"{formed.Word} ({wordScore} pts)");
            }
            breakdown.LettersSubtotal = lettersTotal;

            int cardPoints = 0;
            int sayItBonus = 0;
            int halfCardWeight = (cardValue + 1) / 2;

            switch (validation.BestCardMatch)
            {
                case WordCardMatchKind.TargetWord:
                    if (!cardTargetAlreadyClaimed && cardValue > 0)
                    {
                        cardPoints = saidSentence ? cardValue : halfCardWeight;
                        sayItBonus = saidSentence ? sayItBonusCoins : 0;
                    }
                    break;
                case WordCardMatchKind.CardLink:
                    if (!cardLinkAlreadyClaimed && cardValue > 0)
                    {
                        cardPoints = halfCardWeight;
                        sayItBonus = saidSentence ? sayItBonusCoins : 0;
                    }
                    break;
            }

            breakdown.PictureCardPoints = cardPoints;

            int mainWordSubtotal = lettersTotal + cardPoints + sayItBonus;
            sb.Append($"{lettersTotal} tile pts");
            if (cardPoints > 0) sb.Append($" + {cardPoints} card pts");
            if (sayItBonus > 0) sb.Append($" + {sayItBonus} Say It");

            int specialBonus = 0;
            int starterBonus = 0;

            // Tiny Word rack-jam plays earn letter tile points only
            if (validation.BestCardMatch != WordCardMatchKind.TinyWord)
            {
                // Vine cell: doubles the letter tile points on that cell
                if (validation.VineBonusPoints > 0)
                {
                    specialBonus += validation.VineBonusPoints;
                    sb.Append($" + {validation.VineBonusPoints} Vine 2x");
                }

                // Tree cell: +5 bonus coins once per word if any letter lands on an unconsumed Tree
                if (validation.ReachesTree && treeBonusCoins > 0)
                {
                    specialBonus += treeBonusCoins;
                    sb.Append($" + {treeBonusCoins} Tree bonus");
                }

                // Starter cell: +8 coins once on the first word on that board
                if (isFirstPlayOnBoard && validation.CrossesStarter && grid.Definition.StarterBonus > 0 && !grid.StarterBonusAwarded)
                {
                    starterBonus = grid.Definition.StarterBonus;
                    breakdown.StarterBonusPoints = starterBonus;
                    sb.Append($" + {starterBonus} Starter bonus");
                }
            }

            breakdown.SpecialSquareBonusPoints = specialBonus;
            breakdown.TotalScore = mainWordSubtotal + specialBonus + starterBonus;

            sb.Append($" = {breakdown.TotalScore} coins");
            if (validation.ReachesFox) sb.Append(" [Fox: Optional 1-Tile Swap]");
            breakdown.AuditDescription = sb.ToString();

            return breakdown;
        }
    }
}
