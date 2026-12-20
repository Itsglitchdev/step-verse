using System;
using System.Collections.Generic;
using System.Linq;

namespace StepVerse
{
    public static class LookCode
    {
        public static string Build(WardrobeLook look) =>
            string.Join(".", new[] { look.head, look.face, look.body, look.feet }.Select(id =>
                string.IsNullOrEmpty(id) ? "-" : id));

        public static bool TryParse(string value, out WardrobeLook look)
        {
            look = new WardrobeLook();
            var tokens = value?.Split('.');
            if (tokens == null || tokens.Length != 4 ||
                tokens.Any(token => token != "-" && (token.Length == 0 || token.Any(c =>
                    !(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_'))))
                return false;
            for (int i = 0; i < tokens.Length; i++)
                Set(look, (ItemSlot)i, tokens[i] == "-" ? null : tokens[i]);
            return true;
        }

        public static string Get(WardrobeLook look, ItemSlot slot) => slot switch
        {
            ItemSlot.Head => look.head, ItemSlot.Face => look.face, ItemSlot.Body => look.body,
            ItemSlot.Feet => look.feet, _ => null
        };

        public static void Set(WardrobeLook look, ItemSlot slot, string item)
        {
            switch (slot)
            {
                case ItemSlot.Head: look.head = item; break;
                case ItemSlot.Face: look.face = item; break;
                case ItemSlot.Body: look.body = item; break;
                case ItemSlot.Feet: look.feet = item; break;
            }
        }
    }

    public static class WardrobeRules
    {
        public static bool Equip(WardrobeData data, IReadOnlyList<ItemDefinition> catalog, ItemSlot slot, string id)
        {
            if (!Enum.IsDefined(typeof(ItemSlot), slot) || LookCode.Get(data.equipped, slot) == id) return false;
            if (id != null && (!data.owned.Contains(id) || !catalog.Any(item => item.id == id && item.slot == slot)))
                return false;
            LookCode.Set(data.equipped, slot, id);
            return true;
        }

        public static void RefreshSets(WardrobeData data, IReadOnlyList<ItemDefinition> catalog)
        {
            foreach (var group in catalog.GroupBy(item => item.setId))
                if (!string.IsNullOrEmpty(group.Key) && group.All(item => data.owned.Contains(item.id)) &&
                    !data.setTitles.Contains(group.Key))
                    data.setTitles.Add(group.Key);
            if (!data.setTitles.Contains(data.equippedTitle))
                data.equippedTitle = data.setTitles.FirstOrDefault();
            data.glow = data.setTitles.Count > 0;
        }

        public static WardrobeData Merge(WardrobeData local, WardrobeData remote)
        {
            local ??= new WardrobeData();
            remote ??= new WardrobeData();
            var chosen = local.equippedAt > remote.equippedAt ? local : remote;
            return new WardrobeData
            {
                owned = local.owned.Union(remote.owned).ToList(),
                equipped = chosen.equipped,
                equippedAt = chosen.equippedAt,
                equippedTitle = chosen.equippedTitle,
                dropsSeedIndex = Math.Max(local.dropsSeedIndex, remote.dropsSeedIndex),
                setTitles = local.setTitles.Union(remote.setTitles).ToList(),
                glow = local.glow || remote.glow
            };
        }
    }
}
