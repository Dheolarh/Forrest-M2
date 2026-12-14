using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Forest.GameSystem.Cards
{
    public enum CardTrickinessLevel
    {
        Seedling = 0, // 3-4 weight
        Sapling = 1,  // 5-7 weight
        Tree = 2,     // 8-10 weight
        Joker = 3     // 20 weight
    }

    [Serializable]
    public sealed class PictureCardDefinition
    {
        public string cardId;
        public string cardName;
        public Sprite sprite;
        [Tooltip("Card weight / coin value (3-10, or 20 for Joker).")]
        [Min(0)] public int pointValue = 3;
        [Tooltip("Trickiness tier: Seedling (3-4), Sapling (5-7), Tree (8-10), Joker (20).")]
        public CardTrickinessLevel trickinessLevel = CardTrickinessLevel.Seedling;
        [Tooltip("Accepted Target Words for this picture card (case-insensitive).")]
        public string[] targetWords;
        public bool isJoker;

        public static CardTrickinessLevel GetTrickinessFromWeight(int weight, bool isJoker = false)
        {
            if (isJoker || weight >= 20) return CardTrickinessLevel.Joker;
            if (weight >= 8) return CardTrickinessLevel.Tree;
            if (weight >= 5) return CardTrickinessLevel.Sapling;
            return CardTrickinessLevel.Seedling;
        }

        public bool IsTargetWord(string word)
        {
            if (string.IsNullOrWhiteSpace(word) || targetWords == null)
            {
                return false;
            }

            string trimmed = word.Trim();
            for (int i = 0; i < targetWords.Length; i++)
            {
                if (string.Equals(targetWords[i], trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }

    [CreateAssetMenu(fileName = "PictureCardCatalog", menuName = "Forest/Cards/Picture Card Catalog")]
    public sealed class PictureCardCatalog : ScriptableObject
    {
        private const string DefaultCardsFolder = "Assets/Art/Images/Picture Cards";

        private static readonly Dictionary<string, int> RulebookWeights = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            // 1: Joker
            { "Joker", 20 }, { "Forrest", 20 },
            // Seedling (3-4)
            { "Tree", 3 }, { "Leaf", 3 }, { "Bee", 3 }, { "River", 3 }, { "Snake", 3 }, { "Toad", 3 }, { "Mouse", 3 }, { "Cow", 3 },
            { "Coconut", 4 }, { "Poop", 4 }, { "Ant", 4 }, { "Monkey", 4 }, { "Banana", 4 }, { "Birds", 4 }, { "Birds In Air", 4 },
            { "Rose", 4 }, { "Deer", 4 }, { "Fox", 4 }, { "Orange", 4 }, { "Wolf", 4 }, { "Mountain Goat", 4 }, { "Lion", 4 },
            // Sapling (5-7)
            { "Earth", 5 }, { "Rainfall", 5 }, { "Gorilla", 5 }, { "Sprout", 5 }, { "Ladybug", 5 }, { "Cashew", 5 },
            { "Boar", 5 }, { "Leopard", 5 }, { "Trunk", 5 }, { "Crocodile", 5 }, { "Frog", 5 }, { "Feather", 5 },
            { "Hare", 5 }, { "Clock", 5 }, { "Camel", 5 },
            { "Thinking Man", 6 }, { "Tree Stump", 6 }, { "Sunrise", 6 }, { "Tortoise", 6 }, { "Squirrel", 6 },
            { "Elephant", 6 }, { "Watermelon", 6 }, { "Eagle", 6 }, { "Monitor Lizard", 6 }, { "People", 6 }, { "Grasshopper", 6 },
            { "Nectar", 7 }, { "Porcupine", 7 }, { "Weaver Bird", 7 }, { "Chimpanzee", 7 }, { "Stag-Beetle", 7 },
            // Tree (8-10)
            { "Pangolin", 8 }, { "Harmattan", 8 }, { "Chameleon", 8 }, { "Hornbill", 8 }, { "Baobab", 8 },
            { "Landscape", 9 },
            { "Location", 10 }
        };

        private static readonly Dictionary<string, string[]> RulebookTargetWords = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "Ant", new[] { "MARCH", "LEGS", "RED" } },
            { "Banana", new[] { "PEEL", "RIPEN", "YELLOW" } },
            { "Baobab", new[] { "HOLLOW", "STORE", "SHADE" } },
            { "Bee", new[] { "WING", "BUZZ", "HONEY" } },
            { "Birds", new[] { "WING", "FLY", "FLOCK" } },
            { "Boar", new[] { "TUSK", "DIG", "MUD" } },
            { "Camel", new[] { "HUMP", "CARRY", "DESERT" } },
            { "Cashew", new[] { "SHELL", "GROW", "ROAST" } },
            { "Chameleon", new[] { "TONGUE", "CHANGE", "BRANCH" } },
            { "Chimpanzee", new[] { "HAND", "SWING", "FRUIT" } },
            { "Clock", new[] { "HAND", "TICK", "TIME" } },
            { "Coconut", new[] { "SHELL", "FALL", "PALM" } },
            { "Cow", new[] { "HORN", "GRAZE", "MILK" } },
            { "Crocodile", new[] { "JAW", "SNAP", "MUD" } },
            { "Deer", new[] { "HOOF", "RUN", "FAWN" } },
            { "Eagle", new[] { "TALON", "SOAR", "SKY" } },
            { "Earth", new[] { "SOIL", "SPIN", "MOON" } },
            { "Elephant", new[] { "TUSK", "SPLASH", "CALF" } },
            { "Feather", new[] { "QUILL", "FLOAT", "BIRD" } },
            { "Frog", new[] { "EYES", "HOP", "TADPOLE" } },
            { "Gorilla", new[] { "FUR", "CLIMB", "TROOP" } },
            { "Grasshopper", new[] { "WINGS", "JUMP", "GRASS" } },
            { "Hare", new[] { "EAR", "HOP", "FIELD" } },
            { "Harmattan", new[] { "DUST", "BLOW", "HAZE" } },
            { "Hornbill", new[] { "BEAK", "CALL", "FRUIT" } },
            { "Ladybug", new[] { "SPOT", "FLY", "LEAF" } },
            { "Landscape", new[] { "HILL", "SPREAD", "SKY" } },
            { "Leaf", new[] { "VEIN", "FALL", "GREEN" } },
            { "Leopard", new[] { "SPOT", "CLIMB", "TREE" } },
            { "Lion", new[] { "MANE", "ROAR", "PRIDE" } },
            { "Location", new[] { "MAP", "FIND", "PLACE" } },
            { "Monitor Lizard", new[] { "CLAW", "BITE", "SLIME" } },
            { "Monkey", new[] { "TAIL", "SWING", "BANANA" } },
            { "Mountain Goat", new[] { "HERD", "CLIMB", "WEED" } },
            { "Mouse", new[] { "MICE", "BITE", "RAT" } },
            { "Nectar", new[] { "FLOWER", "PETAL", "BEE" } },
            { "Orange", new[] { "SWEET", "SEED", "FOOD" } },
            { "Pangolin", new[] { "SCALE", "CURL", "TERMITE" } },
            { "People", new[] { "FACE", "TALK", "FAMILY" } },
            { "Poop", new[] { "SMELL", "FEED", "SOIL" } },
            { "Porcupine", new[] { "QUILL", "DIG", "BURROW" } },
            { "Rainfall", new[] { "DROP", "POUR", "CLOUD" } },
            { "River", new[] { "BANK", "FLOW", "FISH" } },
            { "Rose", new[] { "THORN", "BLOOM", "PETAL" } },
            { "Snake", new[] { "FANG", "CRAWL", "COBRA" } },
            { "Sprout", new[] { "STEM", "GROW", "SEED" } },
            { "Squirrel", new[] { "TAIL", "CLIMB", "NUT" } },
            { "Stag-beetle", new[] { "HORN", "DIG", "LOG" } },
            { "Sunrise", new[] { "LIGHT", "RISE", "DAWN" } },
            { "Thinking Man", new[] { "CHIN", "WONDER", "IDEA" } },
            { "Toad", new[] { "SKIN", "CROAK", "POND" } },
            { "Tortoise", new[] { "SHELL", "CRAWL", "STORY" } },
            { "Tree Stump", new[] { "RING", "ROT", "MOSS" } },
            { "Tree", new[] { "BRANCH", "GROW", "SHADE" } },
            { "Trunk", new[] { "BARK", "WOOD", "ROOT" } },
            { "Watermelon", new[] { "SEED", "GROW", "JUICE" } },
            { "Weaver Bird", new[] { "BEAK", "WEAVE", "NEST" } },
            { "Wolf", new[] { "FUR", "HOWL", "PACK" } }
        };

        [SerializeField] private List<PictureCardDefinition> cards = new List<PictureCardDefinition>(60);

        public IReadOnlyList<PictureCardDefinition> Cards => cards;

#if UNITY_EDITOR
        private void OnValidate()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null)
                {
                    cards[i].trickinessLevel = PictureCardDefinition.GetTrickinessFromWeight(cards[i].pointValue, cards[i].isJoker);
                }
            }
        }
        [ContextMenu("Populate From Picture Cards Folder")]
        private void PopulateFromPictureCardsFolder()
        {
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { DefaultCardsFolder });
            cards.Clear();

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                {
                    continue;
                }

                string name = sprite.name;
                bool isJoker = string.Equals(name, "Joker", StringComparison.OrdinalIgnoreCase)
                               || string.Equals(name, "Forrest", StringComparison.OrdinalIgnoreCase);

                int weight = RulebookWeights.TryGetValue(name, out int mappedWeight) ? mappedWeight : (isJoker ? 20 : 3);
                string[] targets = isJoker
                    ? Array.Empty<string>()
                    : (RulebookTargetWords.TryGetValue(name, out string[] mappedTargets)
                        ? mappedTargets
                        : new[] { name.ToUpperInvariant() });

                cards.Add(new PictureCardDefinition
                {
                    cardId = name.ToLowerInvariant().Replace(' ', '_'),
                    cardName = name,
                    sprite = sprite,
                    pointValue = weight,
                    trickinessLevel = PictureCardDefinition.GetTrickinessFromWeight(weight, isJoker),
                    targetWords = targets,
                    isJoker = isJoker
                });
            }

            cards.Sort((a, b) => string.Compare(a.cardName, b.cardName, StringComparison.OrdinalIgnoreCase));
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }
#endif
    }
}
