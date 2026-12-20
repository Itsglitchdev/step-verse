using UnityEngine;

namespace StepVerse
{
    [CreateAssetMenu(menuName = "StepVerse/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [SerializeField] private RuleSet rules = new();
        [SerializeField] private ItemCatalog itemCatalog;
        public ItemCatalog ItemCatalog => itemCatalog;
        public RuleSet Rules => rules;
    }
}
