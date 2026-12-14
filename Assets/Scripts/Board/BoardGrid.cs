using System;
using System.Collections.Generic;
using System.Text;

namespace Forest.Board
{
    public sealed class BoardGrid
    {
        public const int Size = 10;
        private readonly char[,] _cells = new char[Size, Size];
        private readonly HashSet<BoardCoordinate> _consumedSpecialCells = new();
        public BoardDefinition Definition { get; }
        public bool StarterBonusAwarded { get; private set; }
        public int PlacedTilesCount { get; private set; }

        public BoardGrid(BoardDefinition definition)
        {
            Definition = definition;
            Clear();
        }

        public void Clear()
        {
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    _cells[c, r] = ' ';
                }
            }
            PlacedTilesCount = 0;
            StarterBonusAwarded = false;
            _consumedSpecialCells.Clear();
        }

        public char GetLetter(int col, int row)
        {
            if (col < 0 || col >= Size || row < 0 || row >= Size) return ' ';
            return _cells[col, row];
        }

        public bool IsEmpty(int col, int row) => GetLetter(col, row) == ' ';

        public bool PlaceHelperTile(int col, int row, char letter)
        {
            if (col < 0 || col >= Size || row < 0 || row >= Size || !IsEmpty(col, row))
            {
                return false;
            }

            _cells[col, row] = char.ToUpperInvariant(letter);
            PlacedTilesCount++;
            return true;
        }

        public bool RemoveHelperTile(int col, int row)
        {
            if (col < 0 || col >= Size || row < 0 || row >= Size || IsEmpty(col, row))
            {
                return false;
            }

            _cells[col, row] = ' ';
            if (PlacedTilesCount > 0)
            {
                PlacedTilesCount--;
            }
            return true;
        }

        public PlacementValidationResult ValidatePlacement(
            IReadOnlyList<TilePlacement> placements,
            WordDictionary dictionary,
            string activeCardName,
            bool isActiveCardJoker = false,
            bool allowTinyWords = true)
        {
            var result = new PlacementValidationResult();

            if (placements == null || placements.Count == 0)
            {
                result.ErrorMessage = "No tiles placed.";
                return result;
            }

            // 1. Boundary and vacancy check
            var newCoords = new HashSet<BoardCoordinate>();
            for (int i = 0; i < placements.Count; i++)
            {
                var p = placements[i];
                if (p.Col < 0 || p.Col >= Size || p.Row < 0 || p.Row >= Size)
                {
                    result.ErrorMessage = $"Tile {p.Letter} at ({p.Col}, {p.Row}) is out of bounds.";
                    return result;
                }

                if (!IsEmpty(p.Col, p.Row))
                {
                    result.ErrorMessage = $"Cell ({p.Col}, {p.Row}) is already occupied.";
                    return result;
                }

                var coord = new BoardCoordinate(p.Col, p.Row);
                if (!newCoords.Add(coord))
                {
                    result.ErrorMessage = $"Duplicate placement at ({p.Col}, {p.Row}).";
                    return result;
                }
            }

            // 2. Alignment: single straight line (horizontal or vertical)
            bool isHorizontal = true;
            bool isVertical = true;

            int firstCol = placements[0].Col;
            int firstRow = placements[0].Row;

            for (int i = 1; i < placements.Count; i++)
            {
                if (placements[i].Row != firstRow) isHorizontal = false;
                if (placements[i].Col != firstCol) isVertical = false;
            }

            if (!isHorizontal && !isVertical)
            {
                result.ErrorMessage = "Tiles must be placed in a single straight horizontal or vertical line.";
                return result;
            }

            // If 1 tile, it could be either horizontal or vertical.
            // Check which orientation forms a multi-letter word with existing tiles.
            if (placements.Count == 1)
            {
                bool hasAdjacentHoriz = (firstCol > 0 && !IsEmpty(firstCol - 1, firstRow)) ||
                                        (firstCol < Size - 1 && !IsEmpty(firstCol + 1, firstRow));
                bool hasAdjacentVert = (firstRow > 0 && !IsEmpty(firstCol, firstRow - 1)) ||
                                       (firstRow < Size - 1 && !IsEmpty(firstCol, firstRow + 1));

                if (hasAdjacentVert && !hasAdjacentHoriz)
                {
                    isHorizontal = false;
                }
                else
                {
                    isHorizontal = true;
                }
            }

            // Create temporary test grid
            char[,] testGrid = (char[,])_cells.Clone();
            for (int i = 0; i < placements.Count; i++)
            {
                testGrid[placements[i].Col, placements[i].Row] = placements[i].Letter;
            }

            // 3. Contiguity of the main line
            int minCol = Size, maxCol = -1;
            int minRow = Size, maxRow = -1;

            for (int i = 0; i < placements.Count; i++)
            {
                int c = placements[i].Col;
                int r = placements[i].Row;
                if (c < minCol) minCol = c;
                if (c > maxCol) maxCol = c;
                if (r < minRow) minRow = r;
                if (r > maxRow) maxRow = r;
            }

            if (isHorizontal)
            {
                // Expand span along row to include contiguous letters before and after
                while (minCol > 0 && testGrid[minCol - 1, firstRow] != ' ') minCol--;
                while (maxCol < Size - 1 && testGrid[maxCol + 1, firstRow] != ' ') maxCol++;

                for (int c = minCol; c <= maxCol; c++)
                {
                    if (testGrid[c, firstRow] == ' ')
                    {
                        result.ErrorMessage = "Placement leaves gaps along the word.";
                        return result;
                    }
                }

                var sb = new StringBuilder();
                var mainWord = new FormedWordInfo(string.Empty, true, minCol, firstRow);
                for (int c = minCol; c <= maxCol; c++)
                {
                    sb.Append(testGrid[c, firstRow]);
                    mainWord.Coordinates.Add(new BoardCoordinate(c, firstRow));
                }

                if (sb.Length > 1)
                {
                    var wordWithText = new FormedWordInfo(sb.ToString(), true, minCol, firstRow);
                    for (int c = minCol; c <= maxCol; c++)
                    {
                        wordWithText.Coordinates.Add(new BoardCoordinate(c, firstRow));
                    }
                    result.FormedWords.Add(wordWithText);
                }
            }
            else
            {
                // Expand span along column
                while (minRow > 0 && testGrid[firstCol, minRow - 1] != ' ') minRow--;
                while (maxRow < Size - 1 && testGrid[firstCol, maxRow + 1] != ' ') maxRow++;

                for (int r = minRow; r <= maxRow; r++)
                {
                    if (testGrid[firstCol, r] == ' ')
                    {
                        result.ErrorMessage = "Placement leaves gaps along the word.";
                        return result;
                    }
                }

                var sb = new StringBuilder();
                var mainWord = new FormedWordInfo(string.Empty, false, firstCol, minRow);
                for (int r = minRow; r <= maxRow; r++)
                {
                    sb.Append(testGrid[firstCol, r]);
                    mainWord.Coordinates.Add(new BoardCoordinate(firstCol, r));
                }

                if (sb.Length > 1)
                {
                    var wordWithText = new FormedWordInfo(sb.ToString(), false, firstCol, minRow);
                    for (int r = minRow; r <= maxRow; r++)
                    {
                        wordWithText.Coordinates.Add(new BoardCoordinate(firstCol, r));
                    }
                    result.FormedWords.Add(wordWithText);
                }
            }

            // 4. Extract perpendicular cross-words formed at each newly placed tile
            for (int i = 0; i < placements.Count; i++)
            {
                int c = placements[i].Col;
                int r = placements[i].Row;

                if (isHorizontal)
                {
                    // Check vertical cross-word at column c
                    int topR = r;
                    int botR = r;
                    while (topR > 0 && testGrid[c, topR - 1] != ' ') topR--;
                    while (botR < Size - 1 && testGrid[c, botR + 1] != ' ') botR++;

                    if (botR > topR)
                    {
                        var crossSb = new StringBuilder();
                        var crossWord = new FormedWordInfo(string.Empty, false, c, topR);
                        for (int currR = topR; currR <= botR; currR++)
                        {
                            crossSb.Append(testGrid[c, currR]);
                            crossWord.Coordinates.Add(new BoardCoordinate(c, currR));
                        }
                        var finalCross = new FormedWordInfo(crossSb.ToString(), false, c, topR);
                        for (int currR = topR; currR <= botR; currR++)
                        {
                            finalCross.Coordinates.Add(new BoardCoordinate(c, currR));
                        }
                        result.FormedWords.Add(finalCross);
                    }
                }
                else
                {
                    // Check horizontal cross-word at row r
                    int leftC = c;
                    int rightC = c;
                    while (leftC > 0 && testGrid[leftC - 1, r] != ' ') leftC--;
                    while (rightC < Size - 1 && testGrid[rightC + 1, r] != ' ') rightC++;

                    if (rightC > leftC)
                    {
                        var crossSb = new StringBuilder();
                        var crossWord = new FormedWordInfo(string.Empty, true, leftC, r);
                        for (int currC = leftC; currC <= rightC; currC++)
                        {
                            crossSb.Append(testGrid[currC, r]);
                            crossWord.Coordinates.Add(new BoardCoordinate(currC, r));
                        }
                        var finalCross = new FormedWordInfo(crossSb.ToString(), true, leftC, r);
                        for (int currC = leftC; currC <= rightC; currC++)
                        {
                            finalCross.Coordinates.Add(new BoardCoordinate(currC, r));
                        }
                        result.FormedWords.Add(finalCross);
                    }
                }
            }

            if (result.FormedWords.Count == 0)
            {
                result.ErrorMessage = "A play must form at least one word of 2 or more letters.";
                return result;
            }

            // 5. First-word starter rule vs. Connectivity rule
            bool isFirstPlay = PlacedTilesCount == 0;
            if (isFirstPlay)
            {
                bool coversStarter = false;
                for (int w = 0; w < result.FormedWords.Count; w++)
                {
                    var coords = result.FormedWords[w].Coordinates;
                    for (int k = 0; k < coords.Count; k++)
                    {
                        if (coords[k] == Definition.StarterCoordinate)
                        {
                            coversStarter = true;
                            break;
                        }
                    }
                    if (coversStarter) break;
                }

                if (!coversStarter)
                {
                    string globalStarter = BoardCoordinates.ToGlobalCoordinate(
                        Definition.BoardId,
                        Definition.StarterCoordinate.Col,
                        Definition.StarterCoordinate.Row);
                    result.ErrorMessage = $"The first word on Board {Definition.BoardId} must cross its starter square ({globalStarter}).";
                    return result;
                }

                result.CrossesStarter = true;
            }
            else
            {
                // Must connect to at least one existing tile on the board
                bool connects = false;
                for (int i = 0; i < placements.Count; i++)
                {
                    int c = placements[i].Col;
                    int r = placements[i].Row;

                    if ((c > 0 && !IsEmpty(c - 1, r) && !newCoords.Contains(new BoardCoordinate(c - 1, r))) ||
                        (c < Size - 1 && !IsEmpty(c + 1, r) && !newCoords.Contains(new BoardCoordinate(c + 1, r))) ||
                        (r > 0 && !IsEmpty(c, r - 1) && !newCoords.Contains(new BoardCoordinate(c, r - 1))) ||
                        (r < Size - 1 && !IsEmpty(c, r + 1) && !newCoords.Contains(new BoardCoordinate(c, r + 1))))
                    {
                        connects = true;
                        break;
                    }
                }

                if (!connects)
                {
                    result.ErrorMessage = "New tiles must connect to an existing word on the board.";
                    return result;
                }
            }

            // 6. Dictionary validation for every newly formed word
            WordCardMatchKind bestMatch = WordCardMatchKind.Invalid;
            string bestWord = string.Empty;
            for (int i = 0; i < result.FormedWords.Count; i++)
            {
                string word = result.FormedWords[i].Word;
                WordCardMatchKind match = dictionary.EvaluateWordForCard(word, activeCardName, isActiveCardJoker);
                if (match == WordCardMatchKind.Invalid)
                {
                    result.ErrorMessage = $"'{word}' is not in the Forrest dictionary.";
                    return result;
                }

                if (match == WordCardMatchKind.TinyWord && !allowTinyWords)
                {
                    result.ErrorMessage = $"'{word}' is a Tiny Word (Level 3 only).";
                    return result;
                }

                if (match > bestMatch)
                {
                    bestMatch = match;
                    bestWord = word;
                }
            }

            result.BestCardMatch = bestMatch;
            result.MatchedCardWord = bestWord;

            // 7. Check unconsumed special cells activated by this placement
            for (int i = 0; i < placements.Count; i++)
            {
                var c = new BoardCoordinate(placements[i].Col, placements[i].Row);
                if (_consumedSpecialCells.Contains(c)) continue;

                var cellType = Definition.GetCellType(c.Col, c.Row);
                if (cellType != CellType.Plain)
                {
                    result.SpecialCellActivated = c;
                    result.ActivatedSpecialCells.Add(c);
                }

                switch (cellType)
                {
                    case CellType.Fox:
                        result.ReachesFox = true;
                        break;
                    case CellType.Tree:
                        result.ReachesTree = true;
                        break;
                    case CellType.Vine:
                        result.VineCount++;
                        result.VineBonusPoints += TileValues.GetLetterScore(placements[i].Letter);
                        break;
                }
            }

            result.IsValid = true;
            return result;
        }

        public void CommitPlacement(IReadOnlyList<TilePlacement> placements, PlacementValidationResult validation)
        {
            for (int i = 0; i < placements.Count; i++)
            {
                _cells[placements[i].Col, placements[i].Row] = placements[i].Letter;
                PlacedTilesCount++;
            }

            if (validation != null)
            {
                if (validation.CrossesStarter)
                {
                    StarterBonusAwarded = true;
                }

                for (int i = 0; i < validation.ActivatedSpecialCells.Count; i++)
                {
                    _consumedSpecialCells.Add(validation.ActivatedSpecialCells[i]);
                }
            }
        }

        public void CommitPlacement(IReadOnlyList<TilePlacement> placements, bool crossesStarter)
        {
            for (int i = 0; i < placements.Count; i++)
            {
                _cells[placements[i].Col, placements[i].Row] = placements[i].Letter;
                PlacedTilesCount++;
            }

            if (crossesStarter)
            {
                StarterBonusAwarded = true;
            }
        }
    }
}
