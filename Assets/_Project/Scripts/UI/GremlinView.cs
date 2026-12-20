using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class GremlinView : MonoBehaviour
    {
        [SerializeField] private Image body, head, face, clothing, feet;
        [SerializeField] private Sprite[] poses;
        [SerializeField] private Image aura;
        private float auraRate;

        public void SetLook(WardrobeData wardrobe, IReadOnlyList<ItemDefinition> items, float pulseRate = 2)
        {
            var slots = new[] { head, face, clothing, feet };
            for (int i = 0; i < slots.Length; i++)
            {
                string id = LookCode.Get(wardrobe.equipped, (ItemSlot)i);
                slots[i].sprite = items.FirstOrDefault(item => item.id == id)?.sprite;
                slots[i].enabled = slots[i].sprite != null;
            }
            aura.enabled = wardrobe.glow;
            auraRate = pulseRate;
        }

        private void Update()
        {
            if (!aura.enabled) return;
            var color = aura.color;
            color.a = Mathf.Lerp(.24f, .65f, Mathf.PingPong(Time.unscaledTime * auraRate, 1));
            aura.color = color;
        }

        public void SetPose(int stage) => body.sprite = poses[stage];

        public void Move(float height, float squash)
        {
            var root = (RectTransform)transform;
            root.anchoredPosition = new Vector2(0, height);
            root.localScale = new Vector3(1 + squash, 1 - squash, 1);
        }
    }
}
