using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class WardrobeView : MonoBehaviour
    {
        [SerializeField] private Button[] tabs;
        [SerializeField] private Button close;
        [SerializeField] private ItemCellView cellPrefab;
        [SerializeField] private TMP_Text setRowPrefab;
        [SerializeField] private RectTransform itemsHost, setsHost;
        [SerializeField] private GremlinView gremlin;
        [SerializeField] private Sprite silhouette;
        [SerializeField] private Color[] rarityColors;
        private GameServices services;
        private ItemCellView[] cells;
        private TMP_Text[] sets;
        private string[] names;
        private ItemSlot slot;

        public void Bind(GameServices owner)
        {
            services = owner;
            names = owner.Session.Items.Select(item => item.setId).Distinct().ToArray();
            sets = names.Select(_ => Instantiate(setRowPrefab, setsHost)).ToArray();
            int cellCount = owner.Session.Items.GroupBy(item => item.slot).Max(group => group.Count());
            cells = Enumerable.Range(0, cellCount).Select(_ => Instantiate(cellPrefab, itemsHost)).ToArray();
            gremlin.SetPose(1);
            services.Session.WardrobeChanged += Refresh;
            Refresh();
        }

        private void Awake()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                var captured = (ItemSlot)i;
                tabs[i].onClick.AddListener(() => { slot = captured; Refresh(); });
            }
            close.onClick.AddListener(() => gameObject.SetActive(false));
        }

        private void OnEnable() => Refresh();

        private void Refresh()
        {
            if (services == null) return;
            var session = services.Session;
            var wardrobe = session.State.wardrobe;
            gremlin.SetLook(wardrobe, session.Items);
            gremlin.Tint(ProfilePalette.Color(session.State.profileColor));
            var shown = session.Items.Where(item => item.slot == slot).ToArray();
            for (int i = 0; i < tabs.Length; i++) tabs[i].interactable = i != (int)slot;
            for (int i = 0; i < cells.Length; i++)
            {
                var item = shown[i];
                bool owned = wardrobe.owned.Contains(item.id);
                bool equipped = LookCode.Get(wardrobe.equipped, slot) == item.id;
                cells[i].Show(item, owned, equipped, silhouette, rarityColors[(int)item.rarity],
                    () => session.Equip(item.slot, equipped ? null : item.id));
            }
            for (int i = 0; i < names.Length; i++)
            {
                var group = session.Items.Where(item => item.setId == names[i]).ToArray();
                int count = group.Count(item => wardrobe.owned.Contains(item.id));
                sets[i].text = $"{names[i]}    {count}/{group.Length}";
            }
        }

        private void OnDestroy()
        {
            if (services != null && services.Session != null)
                services.Session.WardrobeChanged -= Refresh;
        }
    }
}
