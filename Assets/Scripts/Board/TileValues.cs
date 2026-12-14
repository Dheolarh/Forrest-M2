using System;
using System.Collections.Generic;

namespace Forest.Board
{
    public static class TileValues
    {
        private static readonly int[] LetterScores = new int[26]
        {
             1, 3, 3, 3, 1, 5, 3, 3, 1, 10, 5, 1, 3,
             1, 1, 3, 15, 1, 1, 1, 1, 5, 5, 10, 5, 15
        };

        private static readonly HashSet<string> TinyWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "AT", "BY", "IN", "OF", "ON", "TO", "UP",
            "ANT", "BEE", "CAT", "DOG", "ELK", "ELM", "EMU", "FIR", "FOX", "LOG", "OAK", "RAT", "SUN"
        };

        public const int TotalBagTiles = 150;

        private static readonly int[] LetterQuantities = new int[26]
        {
            14, 4, 4, 6, 17, 3, 5, 5, 11, 1, 2, 6, 4,
             7, 9, 4, 1, 9, 10, 10, 7, 2, 4, 1, 3, 1
        };

        public static int GetLetterScore(char letter)
        {
            char upper = char.ToUpperInvariant(letter);
            if (upper >= 'A' && upper <= 'Z')
            {
                return LetterScores[upper - 'A'];
            }
            return 0;
        }

        public static int GetLetterQuantity(char letter)
        {
            char upper = char.ToUpperInvariant(letter);
            if (upper >= 'A' && upper <= 'Z')
            {
                return LetterQuantities[upper - 'A'];
            }
            return 0;
        }

        public static List<char> CreateStandardBagList()
        {
            var bag = new List<char>(TotalBagTiles);
            for (int i = 0; i < 26; i++)
            {
                char c = (char)('A' + i);
                int count = LetterQuantities[i];
                for (int j = 0; j < count; j++)
                {
                    bag.Add(c);
                }
            }
            return bag;
        }

        public static int CalculateWordLetterScore(string word)
        {
            if (string.IsNullOrEmpty(word)) return 0;
            int total = 0;
            for (int i = 0; i < word.Length; i++)
            {
                total += GetLetterScore(word[i]);
            }
            return total;
        }

        public static bool IsTinyWord(string word) => !string.IsNullOrEmpty(word) && TinyWords.Contains(word);
    }

    public sealed class TileBag
    {
        private readonly List<char> _tiles = new(TileValues.TotalBagTiles);

        public int RemainingCount => _tiles.Count;

        public TileBag()
        {
            Reset();
        }

        public void Reset()
        {
            _tiles.Clear();
            _tiles.AddRange(TileValues.CreateStandardBagList());
            Shuffle();
        }

        public void Shuffle()
        {
            for (int i = _tiles.Count - 1; i > 0; i--)
            {
                int rnd = UnityEngine.Random.Range(0, i + 1);
                (_tiles[i], _tiles[rnd]) = (_tiles[rnd], _tiles[i]);
            }
        }

        public char Draw()
        {
            if (_tiles.Count == 0) return ' ';
            int lastIndex = _tiles.Count - 1;
            char tile = _tiles[lastIndex];
            _tiles.RemoveAt(lastIndex);
            return tile;
        }

        public void ReturnTile(char tile)
        {
            char upper = char.ToUpperInvariant(tile);
            if (upper >= 'A' && upper <= 'Z')
            {
                _tiles.Add(upper);
            }
        }

        public void GetTileSample(List<char> buffer, int maxCount)
        {
            if (buffer == null) return;
            buffer.Clear();
            int count = Math.Min(maxCount, _tiles.Count);
            for (int i = 0; i < count; i++)
            {
                buffer.Add(_tiles[i]);
            }
        }

        public bool TryTakeSpecific(char tile)
        {
            char upper = char.ToUpperInvariant(tile);
            for (int i = 0; i < _tiles.Count; i++)
            {
                if (_tiles[i] == upper)
                {
                    int last = _tiles.Count - 1;
                    _tiles[i] = _tiles[last];
                    _tiles.RemoveAt(last);
                    return true;
                }
            }
            return false;
        }
    }
}
