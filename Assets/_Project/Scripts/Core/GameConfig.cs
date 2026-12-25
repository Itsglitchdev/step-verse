using UnityEngine;

namespace StepVerse
{
    [CreateAssetMenu(menuName = "The Next Stop/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [SerializeField] private RuleSet rules = new();
        [SerializeField] private ItemCatalog itemCatalog;
        public ItemCatalog ItemCatalog => itemCatalog;
        public RuleSet Rules => rules;
    }
}
