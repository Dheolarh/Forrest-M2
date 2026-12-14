using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Forest.Board
{
    public sealed class SayItSentenceBank
    {
        [Serializable]
        private struct SayItPayload
        {
            public SayItEntry[] entries;
        }

        [Serializable]
        private struct SayItEntry
        {
            public string word;
            public string[] sentences;
        }

        private readonly Dictionary<string, string[]> _sentencesByWord =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        public int WordCount => _sentencesByWord.Count;

        public static SayItSentenceBank LoadFromResources(string resourcePath = "say_it_sentences")
        {
            SayItSentenceBank bank = new SayItSentenceBank();
            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset != null)
            {
                bank.LoadFromJsonText(asset.text);
            }

            return bank;
        }

        public void LoadFromJsonText(string json)
        {
            _sentencesByWord.Clear();
            if (string.IsNullOrEmpty(json))
            {
                return;
            }

            SayItPayload payload = JsonUtility.FromJson<SayItPayload>(json);
            if (payload.entries == null)
            {
                return;
            }

            for (int i = 0; i < payload.entries.Length; i++)
            {
                SayItEntry entry = payload.entries[i];
                if (string.IsNullOrWhiteSpace(entry.word) || entry.sentences == null || entry.sentences.Length == 0)
                {
                    continue;
                }

                string key = entry.word.Trim().ToUpperInvariant();
                _sentencesByWord[key] = entry.sentences;
            }
        }

        public bool TryGetChallenge(string word, out string targetSentence, out string scrambledSentence)
        {
            targetSentence = string.Empty;
            scrambledSentence = string.Empty;

            if (string.IsNullOrWhiteSpace(word))
            {
                return false;
            }

            string key = word.Trim().ToUpperInvariant();
            if (!_sentencesByWord.TryGetValue(key, out string[] sentences) || sentences == null || sentences.Length == 0)
            {
                return false;
            }

            int index = UnityEngine.Random.Range(0, sentences.Length);
            targetSentence = sentences[index];
            scrambledSentence = ScrambleSentence(targetSentence);
            return true;
        }

        public static string ScrambleSentence(string sentence)
        {
            if (string.IsNullOrWhiteSpace(sentence))
            {
                return string.Empty;
            }

            string[] tokens = sentence.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length <= 1)
            {
                return sentence.Trim();
            }

            string[] shuffled = new string[tokens.Length];
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Array.Copy(tokens, shuffled, tokens.Length);
                for (int i = shuffled.Length - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    string tmp = shuffled[i];
                    shuffled[i] = shuffled[j];
                    shuffled[j] = tmp;
                }

                if (!ArraysEqual(tokens, shuffled))
                {
                    return string.Join(" ", shuffled);
                }
            }

            string first = shuffled[0];
            shuffled[0] = shuffled[1];
            shuffled[1] = first;
            return string.Join(" ", shuffled);
        }

        public static bool IsCorrectSentence(string userInput, string targetSentence)
        {
            string normalizedInput = NormalizeForComparison(userInput);
            string normalizedTarget = NormalizeForComparison(targetSentence);
            return !string.IsNullOrEmpty(normalizedTarget) &&
                   string.Equals(normalizedInput, normalizedTarget, StringComparison.Ordinal);
        }

        public static string NormalizeForComparison(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder(text.Length);
            bool lastWasSpace = true;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(char.ToLowerInvariant(c));
                    lastWasSpace = false;
                }
                else if (char.IsWhiteSpace(c) && !lastWasSpace)
                {
                    sb.Append(' ');
                    lastWasSpace = true;
                }
            }

            if (sb.Length > 0 && sb[sb.Length - 1] == ' ')
            {
                sb.Length--;
            }

            return sb.ToString();
        }

        private static bool ArraysEqual(string[] a, string[] b)
        {
            for (int i = 0; i < a.Length; i++)
            {
                if (!string.Equals(a[i], b[i], StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
