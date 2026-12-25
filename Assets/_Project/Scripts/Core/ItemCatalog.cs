using System;
using UnityEngine;

namespace StepVerse
{
    [Serializable]
    public sealed class ItemDefinition
    {
        public string id, name, setId;
        public ItemSlot slot;
        public ItemRarity rarity;
        public Sprite sprite;
    }

    [CreateAssetMenu(menuName = "The Next Stop/Item Catalog")]
    public sealed class ItemCatalog : ScriptableObject
    {
        public ItemDefinition[] items;
    }
}
