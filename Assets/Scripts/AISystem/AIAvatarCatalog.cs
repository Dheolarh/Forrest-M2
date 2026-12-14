using System.Collections.Generic;
using UnityEngine;

namespace Forest.AISystem
{
    [CreateAssetMenu(fileName = "AIAvatarCatalog", menuName = "Forest/AI/Avatar Catalog")]
    public sealed class AIAvatarCatalog : ScriptableObject
    {
        [SerializeField] private List<Sprite> avatars = new List<Sprite>();

        [SerializeField] private string[] shortNames =
        {
            "Lucy", "John", "Maya", "Liam",
            "Zoe", "Noah", "Emma", "Leo",
            "Aria", "Eli", "Nora", "Sam",
            "Lily", "Max", "Ruby", "Owen"
        };

        public IReadOnlyList<Sprite> Avatars => avatars;
        public IReadOnlyList<string> ShortNames => shortNames;
    }
}
