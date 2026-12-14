using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Forest.Board
{
    public enum WordCardMatchKind
    {
        Invalid = 0,
        MasterOnly = 1,
        TinyWord = 2,
        CardLink = 3,
        TargetWord = 4
    }

    public sealed class WordDictionary
    {
        [Serializable]
        private sealed class DictionaryJsonData
        {
            public string[] masterWords;
            public string[] tinyWords;
            public CardJsonEntry[] cards;
        }

        [Serializable]
        private sealed class CardJsonEntry
        {
            public string name;
            public string category;
            public bool isJoker;
            public string[] targetWords;
            public string[] acceptedWords;
        }

        private readonly HashSet<string> _allWords = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _tinyWords = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HashSet<string>> _wordsByCard = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HashSet<string>> _targetWordsByCard = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _jokerCards = new(StringComparer.OrdinalIgnoreCase) { "Forrest", "Joker" };
        private readonly Dictionary<string, int> _cardWeights = new(StringComparer.OrdinalIgnoreCase);

        public int TotalWordsCount => _allWords.Count;
        public IReadOnlyCollection<string> MasterWords => _allWords;

        public IReadOnlyCollection<string> GetCardLinkWords(string cardName)
        {
            if (!string.IsNullOrEmpty(cardName) && _wordsByCard.TryGetValue(cardName, out var links))
            {
                return links;
            }
            return Array.Empty<string>();
        }

        public IReadOnlyCollection<string> GetTargetWords(string cardName)
        {
            if (!string.IsNullOrEmpty(cardName) && _targetWordsByCard.TryGetValue(cardName, out var targets))
            {
                return targets;
            }
            return Array.Empty<string>();
        }

        public bool LoadFromJsonText(string jsonText)
        {
            if (string.IsNullOrEmpty(jsonText)) return false;

            var data = JsonUtility.FromJson<DictionaryJsonData>(jsonText);
            if (data == null || data.masterWords == null || data.masterWords.Length == 0) return false;

            _allWords.Clear();
            _tinyWords.Clear();
            _wordsByCard.Clear();
            _targetWordsByCard.Clear();
            _jokerCards.Clear();
            _jokerCards.Add("Forrest");
            _jokerCards.Add("Joker");
            _cardWeights.Clear();

            for (int i = 0; i < data.masterWords.Length; i++)
            {
                string w = data.masterWords[i]?.Trim();
                if (!string.IsNullOrEmpty(w)) _allWords.Add(w);
            }

            if (data.tinyWords != null)
            {
                for (int i = 0; i < data.tinyWords.Length; i++)
                {
                    string w = data.tinyWords[i]?.Trim();
                    if (!string.IsNullOrEmpty(w)) _tinyWords.Add(w);
                }
            }

            if (data.cards != null)
            {
                for (int i = 0; i < data.cards.Length; i++)
                {
                    var card = data.cards[i];
                    if (card == null || string.IsNullOrWhiteSpace(card.name)) continue;

                    string cardName = card.name.Trim();
                    if (card.isJoker) _jokerCards.Add(cardName);

                    if (card.targetWords != null && card.targetWords.Length > 0)
                    {
                        var targetSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        for (int j = 0; j < card.targetWords.Length; j++)
                        {
                            string tw = card.targetWords[j]?.Trim();
                            if (!string.IsNullOrEmpty(tw)) targetSet.Add(tw);
                        }
                        _targetWordsByCard[cardName] = targetSet;
                    }

                    if (card.acceptedWords != null && card.acceptedWords.Length > 0)
                    {
                        var linkSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        for (int j = 0; j < card.acceptedWords.Length; j++)
                        {
                            string aw = card.acceptedWords[j]?.Trim();
                            if (!string.IsNullOrEmpty(aw)) linkSet.Add(aw);
                        }
                        _wordsByCard[cardName] = linkSet;
                    }
                }
            }

            return _allWords.Count > 0;
        }

        public bool LoadFromCsvText(string csvText)
        {
            if (string.IsNullOrEmpty(csvText)) return false;

            _allWords.Clear();
            _wordsByCard.Clear();
            _cardWeights.Clear();

            using var reader = new StringReader(csvText);
            string headerLine = reader.ReadLine(); // Category,Picture Card,Card Weight,word
            if (headerLine == null) return false;

            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                // Category, Picture Card, Card Weight, word
                int firstComma = line.IndexOf(',');
                if (firstComma < 0) continue;

                int secondComma = line.IndexOf(',', firstComma + 1);
                if (secondComma < 0) continue;

                int thirdComma = line.IndexOf(',', secondComma + 1);
                if (thirdComma < 0) continue;

                string category = line.Substring(0, firstComma).Trim();
                string card = line.Substring(firstComma + 1, secondComma - firstComma - 1).Trim();
                string weightStr = line.Substring(secondComma + 1, thirdComma - secondComma - 1).Trim();
                string word = line.Substring(thirdComma + 1).Trim();

                if (string.IsNullOrEmpty(word)) continue;

                _allWords.Add(word);

                if (int.TryParse(weightStr, out int weight))
                {
                    _cardWeights[card] = weight;
                }

                if (!_wordsByCard.TryGetValue(card, out var cardSet))
                {
                    cardSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    _wordsByCard[card] = cardSet;
                }
                cardSet.Add(word);
            }

            return _allWords.Count > 0;
        }

        public bool LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                Debug.LogWarning($"[WordDictionary] Dictionary file not found at: {filePath}");
                return false;
            }

            string text = File.ReadAllText(filePath);
            return LoadFromCsvText(text);
        }

        public bool IsTinyWord(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return false;
            string trimmed = word.Trim();
            return _tinyWords.Contains(trimmed) || TileValues.IsTinyWord(trimmed);
        }

        public bool IsValidWord(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return false;
            string trimmed = word.Trim();
            return _allWords.Contains(trimmed) || IsTinyWord(trimmed);
        }

        public bool IsTargetWord(string word, string cardName, bool isJoker = false)
        {
            if (string.IsNullOrWhiteSpace(word)) return false;
            string trimmed = word.Trim();

            if (isJoker || (!string.IsNullOrEmpty(cardName) && _jokerCards.Contains(cardName)))
            {
                return _allWords.Contains(trimmed);
            }

            return !string.IsNullOrEmpty(cardName)
                && _targetWordsByCard.TryGetValue(cardName, out var targets)
                && targets.Contains(trimmed);
        }

        public bool IsWordValidForCard(string word, string cardName)
        {
            var match = EvaluateWordForCard(word, cardName);
            return match == WordCardMatchKind.TargetWord || match == WordCardMatchKind.CardLink;
        }

        public WordCardMatchKind EvaluateWordForCard(string word, string cardName, bool isJoker = false)
        {
            if (string.IsNullOrWhiteSpace(word)) return WordCardMatchKind.Invalid;
            string trimmed = word.Trim();

            bool inMaster = _allWords.Contains(trimmed);
            bool isTiny = IsTinyWord(trimmed);
            if (!inMaster && !isTiny) return WordCardMatchKind.Invalid;

            if (isJoker || (!string.IsNullOrEmpty(cardName) && _jokerCards.Contains(cardName)))
            {
                return (inMaster || isTiny) ? WordCardMatchKind.TargetWord : WordCardMatchKind.Invalid;
            }

            if (!string.IsNullOrEmpty(cardName))
            {
                if (_targetWordsByCard.TryGetValue(cardName, out var targets) && targets.Contains(trimmed))
                {
                    return WordCardMatchKind.TargetWord;
                }

                if (_wordsByCard.TryGetValue(cardName, out var links) && links.Contains(trimmed))
                {
                    return WordCardMatchKind.CardLink;
                }
            }

            return inMaster ? WordCardMatchKind.MasterOnly : WordCardMatchKind.TinyWord;
        }

        public int GetCardWeight(string cardName)
        {
            if (!string.IsNullOrEmpty(cardName) && _cardWeights.TryGetValue(cardName, out int weight))
            {
                return weight;
            }
            return 0;
        }
    }
}
