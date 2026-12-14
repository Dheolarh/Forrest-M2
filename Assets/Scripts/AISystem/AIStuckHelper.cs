using System;
using System.Collections.Generic;
using Forest.Board;
using Forest.GameSystem;

namespace Forest.AISystem
{
    public readonly struct AIStuckHelpResult
    {
        public bool Found { get; }
        public bool IsCardLink { get; }
        public string Word { get; }
        public char StarterLetter { get; }
        public int Col { get; }
        public int Row { get; }
        public bool IsHorizontal { get; }
        public string Message { get; }

        public AIStuckHelpResult(
            bool found,
            bool isCardLink,
            string word,
            char starterLetter,
            int col,
            int row,
            bool isHorizontal,
            string message)
        {
            Found = found;
            IsCardLink = isCardLink;
            Word = word;
            StarterLetter = starterLetter;
            Col = col;
            Row = row;
            IsHorizontal = isHorizontal;
            Message = message;
        }

        public static AIStuckHelpResult NotFound()
        {
            return new AIStuckHelpResult(false, false, string.Empty, ' ', -1, -1, true, "Sorry, I can't help right now.");
        }
    }

    public static class AIStuckHelper
    {
        public static AIStuckHelpResult TryFindHelp(
            BoardGrid playerGrid,
            WordDictionary dictionary,
            string activeCardName,
            IReadOnlyList<char> playerTiles,
            IReadOnlyList<char> aiTiles)
        {
            if (playerGrid == null || dictionary == null || playerTiles == null || aiTiles == null || aiTiles.Count == 0)
            {
                return AIStuckHelpResult.NotFound();
            }

            int[] aiCounts = CountLetters(aiTiles);
            int[] playerCounts = CountLetters(playerTiles);

            IReadOnlyCollection<string> cardLinks = dictionary.GetCardLinkWords(activeCardName);
            if (TryFindInWordSet(cardLinks, isCardLink: true, playerGrid, dictionary, aiCounts, playerCounts, out AIStuckHelpResult linkResult))
            {
                return linkResult;
            }

            if (TryFindInWordSet(dictionary.MasterWords, isCardLink: false, playerGrid, dictionary, aiCounts, playerCounts, out AIStuckHelpResult masterResult))
            {
                return masterResult;
            }

            return AIStuckHelpResult.NotFound();
        }

        private static bool TryFindInWordSet(
            IReadOnlyCollection<string> words,
            bool isCardLink,
            BoardGrid grid,
            WordDictionary dictionary,
            int[] aiCounts,
            int[] playerCounts,
            out AIStuckHelpResult result)
        {
            result = default;
            if (words == null || words.Count == 0)
            {
                return false;
            }

            int[] scratchCounts = new int[26];
            bool firstPlay = grid.PlacedTilesCount == 0;
            BoardCoordinate starter = grid.Definition.StarterCoordinate;

            int minLength = MatchSession.CurrentLevel == GameLevel.Level3 ? 2 : 3;

            foreach (string rawWord in words)
            {
                if (string.IsNullOrWhiteSpace(rawWord)) continue;
                string word = rawWord.Trim().ToUpperInvariant();
                if (word.Length < minLength || word.Length > BoardGrid.Size) continue;

                int firstIdx = word[0] - 'A';
                if (firstIdx < 0 || firstIdx >= 26 || aiCounts[firstIdx] <= 0) continue;

                if (firstPlay)
                {
                    if (TryFitWordAt(word, starter.Col, starter.Row, true, true, grid, dictionary, playerCounts, scratchCounts))
                    {
                        result = BuildFoundResult(isCardLink, word, starter.Col, starter.Row, true);
                        return true;
                    }
                    if (TryFitWordAt(word, starter.Col, starter.Row, false, true, grid, dictionary, playerCounts, scratchCounts))
                    {
                        result = BuildFoundResult(isCardLink, word, starter.Col, starter.Row, false);
                        return true;
                    }
                    continue;
                }

                for (int r = 0; r < BoardGrid.Size; r++)
                {
                    for (int c = 0; c < BoardGrid.Size; c++)
                    {
                        if (!grid.IsEmpty(c, r)) continue;

                        if (TryFitWordAt(word, c, r, true, false, grid, dictionary, playerCounts, scratchCounts))
                        {
                            result = BuildFoundResult(isCardLink, word, c, r, true);
                            return true;
                        }

                        if (TryFitWordAt(word, c, r, false, false, grid, dictionary, playerCounts, scratchCounts))
                        {
                            result = BuildFoundResult(isCardLink, word, c, r, false);
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static AIStuckHelpResult BuildFoundResult(bool isCardLink, string word, int col, int row, bool isHorizontal)
        {
            string msg = $"You can play a {word.Length}-letter word that starts with '{word[0]}'.";
            return new AIStuckHelpResult(true, isCardLink, word, word[0], col, row, isHorizontal, msg);
        }

        private static bool TryFitWordAt(
            string word,
            int startCol,
            int startRow,
            bool horizontal,
            bool firstPlay,
            BoardGrid grid,
            WordDictionary dictionary,
            int[] playerCounts,
            int[] neededCounts)
        {
            int len = word.Length;
            int endCol = horizontal ? startCol + len - 1 : startCol;
            int endRow = horizontal ? startRow : startRow + len - 1;
            if (endCol >= BoardGrid.Size || endRow >= BoardGrid.Size) return false;

            // Ensure the word doesn't accidentally extend an existing tile before start or after end.
            int beforeCol = horizontal ? startCol - 1 : startCol;
            int beforeRow = horizontal ? startRow : startRow - 1;
            if (beforeCol >= 0 && beforeRow >= 0 && !grid.IsEmpty(beforeCol, beforeRow)) return false;

            int afterCol = horizontal ? endCol + 1 : endCol;
            int afterRow = horizontal ? endRow : endRow + 1;
            if (afterCol < BoardGrid.Size && afterRow < BoardGrid.Size && !grid.IsEmpty(afterCol, afterRow)) return false;

            Array.Clear(neededCounts, 0, 26);
            bool connectsToExisting = firstPlay;
            int playerPlacedCount = 0;

            for (int i = 0; i < len; i++)
            {
                int c = horizontal ? startCol + i : startCol;
                int r = horizontal ? startRow : startRow + i;
                char targetChar = word[i];
                int charIdx = targetChar - 'A';
                if (charIdx < 0 || charIdx >= 26) return false;

                char existing = grid.GetLetter(c, r);
                if (i == 0)
                {
                    if (existing != ' ') return false;
                    if (!firstPlay)
                    {
                        if (HasOrthogonalNeighbor(grid, c, r)) connectsToExisting = true;
                        if (!IsPerpendicularWordValid(grid, dictionary, c, r, targetChar, horizontal)) return false;
                    }
                    continue;
                }

                if (existing != ' ')
                {
                    if (existing != targetChar) return false;
                    connectsToExisting = true;
                }
                else
                {
                    neededCounts[charIdx]++;
                    if (neededCounts[charIdx] > playerCounts[charIdx]) return false;
                    playerPlacedCount++;

                    if (!firstPlay)
                    {
                        if (HasOrthogonalNeighbor(grid, c, r)) connectsToExisting = true;
                        if (!IsPerpendicularWordValid(grid, dictionary, c, r, targetChar, horizontal)) return false;
                    }
                }
            }

            return playerPlacedCount > 0 && connectsToExisting && dictionary.IsValidWord(word);
        }

        private static bool HasOrthogonalNeighbor(BoardGrid grid, int col, int row)
        {
            return (col > 0 && !grid.IsEmpty(col - 1, row))
                || (col < BoardGrid.Size - 1 && !grid.IsEmpty(col + 1, row))
                || (row > 0 && !grid.IsEmpty(col, row - 1))
                || (row < BoardGrid.Size - 1 && !grid.IsEmpty(col, row + 1));
        }

        private static bool IsPerpendicularWordValid(
            BoardGrid grid,
            WordDictionary dictionary,
            int col,
            int row,
            char placedChar,
            bool mainHorizontal)
        {
            if (!HasPerpendicularNeighbor(grid, col, row, mainHorizontal))
            {
                return true;
            }

            if (mainHorizontal)
            {
                int minR = row;
                int maxR = row;
                while (minR > 0 && !grid.IsEmpty(col, minR - 1)) minR--;
                while (maxR < BoardGrid.Size - 1 && !grid.IsEmpty(col, maxR + 1)) maxR++;

                Span<char> buf = stackalloc char[maxR - minR + 1];
                for (int r = minR; r <= maxR; r++)
                {
                    buf[r - minR] = (r == row) ? placedChar : grid.GetLetter(col, r);
                }
                return dictionary.IsValidWord(new string(buf));
            }
            else
            {
                int minC = col;
                int maxC = col;
                while (minC > 0 && !grid.IsEmpty(minC - 1, row)) minC--;
                while (maxC < BoardGrid.Size - 1 && !grid.IsEmpty(maxC + 1, row)) maxC++;

                Span<char> buf = stackalloc char[maxC - minC + 1];
                for (int c = minC; c <= maxC; c++)
                {
                    buf[c - minC] = (c == col) ? placedChar : grid.GetLetter(c, row);
                }
                return dictionary.IsValidWord(new string(buf));
            }
        }

        private static bool HasPerpendicularNeighbor(BoardGrid grid, int col, int row, bool horizontal)
        {
            if (horizontal)
            {
                return (row > 0 && !grid.IsEmpty(col, row - 1))
                    || (row < BoardGrid.Size - 1 && !grid.IsEmpty(col, row + 1));
            }
            return (col > 0 && !grid.IsEmpty(col - 1, row))
                || (col < BoardGrid.Size - 1 && !grid.IsEmpty(col + 1, row));
        }

        private static int[] CountLetters(IReadOnlyList<char> letters)
        {
            int[] counts = new int[26];
            for (int i = 0; i < letters.Count; i++)
            {
                char upper = char.ToUpperInvariant(letters[i]);
                int idx = upper - 'A';
                if (idx >= 0 && idx < 26)
                {
                    counts[idx]++;
                }
            }
            return counts;
        }
    }
}
