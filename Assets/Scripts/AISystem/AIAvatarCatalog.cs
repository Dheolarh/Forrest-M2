using System;
using System.Collections.Generic;
using UnityEngine;

namespace Forest.AISystem
{
    [Serializable]
    public struct AvatarEntry
    {
        public string name;
        public Sprite avatar;
    }

    [CreateAssetMenu(fileName = "AIAvatarCatalog", menuName = "Forest/AI/Avatar Catalog")]
    public sealed class AIAvatarCatalog : ScriptableObject
    {
        [Header("Paired Avatars (Name + Sprite)")]
        [SerializeField] private List<AvatarEntry> entries = new List<AvatarEntry>();

        [Header("Legacy Lists (Fallback)")]
        [SerializeField] private List<Sprite> avatars = new List<Sprite>();

        [SerializeField] private string[] shortNames =
        {
            "Lucy", "John", "Maya", "Liam",
            "Zoe", "Noah", "Emma", "Leo",
            "Aria", "Eli", "Nora", "Sam",
            "Lily", "Max", "Ruby", "Owen"
        };

        public IReadOnlyList<AvatarEntry> Entries => entries;
        public IReadOnlyList<Sprite> Avatars => avatars;
        public IReadOnlyList<string> ShortNames => shortNames;
    }
}
