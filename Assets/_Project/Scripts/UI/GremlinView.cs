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
        [SerializeField] private Sprite bareRestingPose;
        [SerializeField] private Image aura;
        private float auraRate;
        private int pose;
        private bool hasGear;
        private Color tint = Color.white;

        public void SetLook(WardrobeData wardrobe, IReadOnlyList<ItemDefinition> items, float pulseRate = 2)
        {
            var slots = new[] { head, face, clothing, feet };
            hasGear = false;
            for (int i = 0; i < slots.Length; i++)
            {
                string id = LookCode.Get(wardrobe.equipped, (ItemSlot)i);
                slots[i].sprite = items.FirstOrDefault(item => item.id == id)?.sprite;
                slots[i].enabled = slots[i].sprite != null;
                hasGear |= slots[i].enabled;
            }
            aura.enabled = wardrobe.glow;
            auraRate = pulseRate;
            if (bareRestingPose != null) RefreshPose();
        }

        private void Update()
        {
            if (!aura.enabled) return;
            var color = aura.color;
            color.a = Mathf.Lerp(.24f, .65f, Mathf.PingPong(Time.unscaledTime * auraRate, 1));
            aura.color = color;
        }

        public void SetMiniLook(LeagueEntry entry, IReadOnlyList<ItemDefinition> items)
        {
            SetPose(1);
            LookCode.TryParse(entry.look, out var look);
            SetLook(new WardrobeData { equipped = look }, items);
            int color = entry.color;
            body.color = entry.sim ? new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255) : ProfilePalette.Color(color);
        }

        public void Tint(Color color)
        {
            tint = color;
            if (bareRestingPose == null || pose != 0 || hasGear) body.color = color;
        }

        public void SetPose(int stage)
        {
            pose = stage;
            RefreshPose();
        }

        private void RefreshPose()
        {
            bool illustrated = pose == 0 && !hasGear && bareRestingPose != null;
            body.sprite = illustrated ? bareRestingPose : poses[pose];
            if (bareRestingPose != null) body.color = illustrated ? Color.white : tint;
        }

        public void Move(float height, float squash)
        {
            var root = (RectTransform)transform;
            root.anchoredPosition = new Vector2(0, height);
            root.localScale = new Vector3(1 + squash, 1 - squash, 1);
        }
    }
}
