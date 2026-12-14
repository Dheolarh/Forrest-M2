using System;
using System.Collections.Generic;
using Forest.Board;
using Forest.GameSystem;

namespace Forest.AISystem
{
    public sealed class AIPlayCandidate
    {
        public string Word { get; }
        public WordCardMatchKind MatchKind { get; }
        public List<TilePlacement> Placements { get; }

        public AIPlayCandidate(string word, WordCardMatchKind matchKind, List<TilePlacement> placements)
        {
            Word = word;
            MatchKind = matchKind;
            Placements = placements;
        }
    }

    public static class AIWordSolver
    {
        private const int MaxCandidatesPerPass = 12;

        public static AIPlayCandidate TryFindPlay(
            BoardGrid grid,
            WordDictionary dictionary,
            string activeCardName,
            bool isJoker,
            IReadOnlyList<char> aiTiles,
            Random rng)
        {
            if (grid == null || dictionary == null || aiTiles == null || aiTiles.Count == 0)
            {
                return null;
            }

            int[] tileCounts = CountLetters(aiTiles);

            int minLength = MatchSession.CurrentLevel == GameLevel.Level3 ? 2 : 3;

            if (!isJoker && !string.IsNullOrEmpty(activeCardName))
            {
                AIPlayCandidate target = FindCandidate(
                    dictionary.GetTargetWords(activeCardName),
                    WordCardMatchKind.TargetWord,
                    minLength,
                    grid,
                    dictionary,
                    tileCounts,
                    rng);
                if (target != null) return target;

                AIPlayCandidate link = FindCandidate(
                    dictionary.GetCardLinkWords(activeCardName),
                    WordCardMatchKind.CardLink,
                    minLength,
                    grid,
                    dictionary,
                    tileCounts,
                    rng);
                if (link != null) return link;
            }

            return FindCandidate(
                dictionary.MasterWords,
                isJoker ? WordCardMatchKind.TargetWord : WordCardMatchKind.MasterOnly,
                minLength,
                grid,
                dictionary,
                tileCounts,
                rng);
        }

        private static AIPlayCandidate FindCandidate(
            IReadOnlyCollection<string> words,
            WordCardMatchKind matchKind,
            int minLength,
            BoardGrid grid,
            WordDictionary dictionary,
            int[] tileCounts,
            Random rng)
        {
            if (words == null || words.Count == 0) return null;

            List<AIPlayCandidate> candidates = new List<AIPlayCandidate>(MaxCandidatesPerPass);
            int[] scratchCounts = new int[26];
            bool firstPlay = grid.PlacedTilesCount == 0;
            BoardCoordinate starter = grid.Definition.StarterCoordinate;

            foreach (string raw in words)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string word = raw.Trim().ToUpperInvariant();
                if (word.Length < minLength || word.Length > BoardGrid.Size) continue;

                if (firstPlay)
                {
                    if (TryBuildPlacements(word, starter.Col, starter.Row, true, true, grid, dictionary, tileCounts, scratchCounts, out var hPlacements))
                    {
                        candidates.Add(new AIPlayCandidate(word, matchKind, hPlacements));
                        if (candidates.Count >= MaxCandidatesPerPass) break;
                    }
                    if (TryBuildPlacements(word, starter.Col, starter.Row, false, true, grid, dictionary, tileCounts, scratchCounts, out var vPlacements))
                    {
                        candidates.Add(new AIPlayCandidate(word, matchKind, vPlacements));
                        if (candidates.Count >= MaxCandidatesPerPass) break;
                    }
                    continue;
                }

                bool addedForWord = false;
                for (int r = 0; r < BoardGrid.Size && !addedForWord; r++)
                {
                    for (int c = 0; c < BoardGrid.Size && !addedForWord; c++)
                    {
                        if (TryBuildPlacements(word, c, r, true, false, grid, dictionary, tileCounts, scratchCounts, out var hPlacements))
                        {
                            candidates.Add(new AIPlayCandidate(word, matchKind, hPlacements));
                            addedForWord = true;
                        }
                        else if (TryBuildPlacements(word, c, r, false, false, grid, dictionary, tileCounts, scratchCounts, out var vPlacements))
                        {
                            candidates.Add(new AIPlayCandidate(word, matchKind, vPlacements));
                            addedForWord = true;
                        }
                    }
                }

                if (candidates.Count >= MaxCandidatesPerPass) break;
            }

            if (candidates.Count == 0) return null;
            int pick = rng != null ? rng.Next(candidates.Count) : 0;
            return candidates[pick];
        }

        private static bool TryBuildPlacements(
            string word,
            int startCol,
            int startRow,
            bool horizontal,
            bool firstPlay,
            BoardGrid grid,
            WordDictionary dictionary,
            int[] tileCounts,
            int[] neededCounts,
            out List<TilePlacement> placements)
        {
            placements = null;
            int len = word.Length;
            int endCol = horizontal ? startCol + len - 1 : startCol;
            int endRow = horizontal ? startRow : startRow + len - 1;
            if (endCol >= BoardGrid.Size || endRow >= BoardGrid.Size) return false;

            int beforeCol = horizontal ? startCol - 1 : startCol;
            int beforeRow = horizontal ? startRow : startRow - 1;
            if (beforeCol >= 0 && beforeRow >= 0 && !grid.IsEmpty(beforeCol, beforeRow)) return false;

            int afterCol = horizontal ? endCol + 1 : endCol;
            int afterRow = horizontal ? endRow : endRow + 1;
            if (afterCol < BoardGrid.Size && afterRow < BoardGrid.Size && !grid.IsEmpty(afterCol, afterRow)) return false;

            Array.Clear(neededCounts, 0, 26);
            bool connectsToExisting = firstPlay;
            int placedCount = 0;

            for (int i = 0; i < len; i++)
            {
                int c = horizontal ? startCol + i : startCol;
                int r = horizontal ? startRow : startRow + i;
                char targetChar = word[i];
                int idx = targetChar - 'A';
                if (idx < 0 || idx >= 26) return false;

                char existing = grid.GetLetter(c, r);
                if (existing != ' ')
                {
                    if (existing != targetChar) return false;
                    connectsToExisting = true;
                }
                else
                {
                    neededCounts[idx]++;
                    if (neededCounts[idx] > tileCounts[idx]) return false;
                    placedCount++;

                    if (!firstPlay)
                    {
                        if (HasOrthogonalNeighbor(grid, c, r)) connectsToExisting = true;
                        if (!IsPerpendicularWordValid(grid, dictionary, c, r, targetChar, horizontal)) return false;
                    }
                }
            }

            if (placedCount == 0 || !connectsToExisting || !dictionary.IsValidWord(word))
            {
                return false;
            }

            placements = new List<TilePlacement>(placedCount);
            for (int i = 0; i < len; i++)
            {
                int c = horizontal ? startCol + i : startCol;
                int r = horizontal ? startRow : startRow + i;
                if (grid.IsEmpty(c, r))
                {
                    placements.Add(new TilePlacement(c, r, word[i]));
                }
            }

            return placements.Count > 0;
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
            if (mainHorizontal)
            {
                bool hasPerp = (row > 0 && !grid.IsEmpty(col, row - 1)) || (row < BoardGrid.Size - 1 && !grid.IsEmpty(col, row + 1));
                if (!hasPerp) return true;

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
                bool hasPerp = (col > 0 && !grid.IsEmpty(col - 1, row)) || (col < BoardGrid.Size - 1 && !grid.IsEmpty(col + 1, row));
                if (!hasPerp) return true;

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

        private static int[] CountLetters(IReadOnlyList<char> letters)
        {
            int[] counts = new int[26];
            for (int i = 0; i < letters.Count; i++)
            {
                int idx = char.ToUpperInvariant(letters[i]) - 'A';
                if (idx >= 0 && idx < 26) counts[idx]++;
            }
            return counts;
        }
    }
}
