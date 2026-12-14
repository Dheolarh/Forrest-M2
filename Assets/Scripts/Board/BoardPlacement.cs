using System.Collections.Generic;

namespace Forest.Board
{
    public readonly struct TilePlacement
    {
        public readonly int Col;
        public readonly int Row;
        public readonly char Letter;

        public TilePlacement(int col, int row, char letter)
        {
            Col = col;
            Row = row;
            Letter = char.ToUpperInvariant(letter);
        }
    }

    public sealed class FormedWordInfo
    {
        public string Word { get; }
        public bool IsHorizontal { get; }
        public int StartCol { get; }
        public int StartRow { get; }
        public List<BoardCoordinate> Coordinates { get; } = new();

        public FormedWordInfo(string word, bool isHorizontal, int startCol, int startRow)
        {
            Word = word;
            IsHorizontal = isHorizontal;
            StartCol = startCol;
            StartRow = startRow;
        }
    }

    public sealed class PlacementValidationResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public List<FormedWordInfo> FormedWords { get; } = new();
        public bool CrossesStarter { get; set; }
        public bool ReachesFox { get; set; }
        public bool ReachesTree { get; set; }
        public int VineCount { get; set; }
        public int VineBonusPoints { get; set; }
        public List<BoardCoordinate> ActivatedSpecialCells { get; } = new();
        public BoardCoordinate SpecialCellActivated { get; set; } = new(-1, -1);
        public WordCardMatchKind BestCardMatch { get; set; } = WordCardMatchKind.Invalid;
        public string MatchedCardWord { get; set; } = string.Empty;
    }
}
