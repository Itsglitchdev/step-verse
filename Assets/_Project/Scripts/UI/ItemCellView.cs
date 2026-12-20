using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class ItemCellView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon, frame;
        [SerializeField] private TMP_Text label;
        [SerializeField] private GameObject highlight;

        public void Show(ItemDefinition item, bool owned, bool equipped, Sprite silhouette, Color rarity, Action action)
        {
            icon.sprite = owned ? item.sprite : silhouette;
            icon.color = owned ? Color.white : rarity;
            frame.color = rarity;
            label.text = owned ? item.name : "?";
            highlight.SetActive(equipped);
            button.interactable = owned;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => action());
        }
    }
}
