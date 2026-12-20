using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse.Editor
{
    public static partial class SceneAuthoring
    {
        private static readonly Color[] RarityColors = { new(.66f, .70f, .77f), new(.31f, .69f, 1f), new(.83f, .51f, 1f) };

        private static void AuthorWardrobeArt()
        {
            string[] ids = { "beanie", "snapback", "bucket_hat", "grass_crown",
                "shades", "round_specs", "heart_glasses", "aura_visor",
                "hoodie", "tee", "varsity_jacket", "glow_cape", "crocs", "slides", "sneakers", "gold_kicks" };
            string[] names = { "Beanie", "Snapback", "Bucket Hat", "Grass Crown", "Shades", "Round Specs",
                "Heart Glasses", "Aura Visor", "Hoodie", "Tee", "Varsity Jacket", "Glow Cape",
                "Crocs", "Slides", "Sneakers", "Gold Kicks" };
            string[] sets = { "Cozy", "Streetwear", "Main Character", "Cosmic" };
            int[] palette = { 0xE68D9F, 0x54BFB1, 0x7797EB, 0xBDDA81, 0x272A54, 0xD99158, 0xEA6C91,
                0xA276DF, 0x5792BB, 0xF0A279, 0xB55268, 0x9762D9, 0x6CC483, 0xEA94CC, 0x829DEB, 0xF4C358 };
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(Project + "/ScriptableObjects/ItemCatalog.asset");
            catalog.items = new ItemDefinition[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                int slot = i / 4;
                int style = i % 4;
                int ink = palette[i];
                int set = style < 2 && (slot == 1 || slot == 2 || slot == 3) ? 1 - style : style;
                PaintSprite(ids[i], 224, 224, (x, y) => ItemPixel(slot, style, Hex(ink), x, y));
                catalog.items[i] = new ItemDefinition { id = ids[i], name = names[i], setId = sets[set],
                    slot = (ItemSlot)slot, rarity = (ItemRarity)Mathf.Max(0, style - 1), sprite = Art(ids[i]) };
            }
            PaintSprite("Wardrobe silhouette", 120, 120, (x, y) =>
                Oval(x, y, .5f, .53f, .38f, .36f) ? Color.white : Color.clear);
            PaintSprite("Set aura", 224, 224, (x, y) =>
                Oval(x, y, .5f, .47f, .40f, .42f) && !Oval(x, y, .5f, .47f, .35f, .37f)
                    ? Hex(0xFFEAB6) : Color.clear);
            PaintSprite("Opened chest", 128, 96, (x, y) =>
            {
                if (Rect(x, y, .08f, .12f, .92f, .52f)) return Hex(y > .39f ? 0x744831 : 0xCE8153);
                if (Rect(x + (y - .52f) * .29f, y, .09f, .60f, .94f, .79f)) return Hex(0xFCCD74);
                return Color.clear;
            });
            EditorUtility.SetDirty(catalog);
        }

        private static Color ItemPixel(int slot, int style, Color color, float x, float y)
        {
            bool shape = slot switch
            {
                0 => Oval(x, y, .5f, .74f, .24f + style * .024f, .085f) ||
                     Rect(x, y, .26f, .695f, style == 1 ? .83f : .74f, .735f),
                1 => Oval(x, y, .37f, .61f, .14f, .047f + style * .006f) ||
                     Oval(x, y, .63f, .61f, .14f, .047f + style * .006f) ||
                     Rect(x, y, .43f, .605f, .57f, .626f),
                2 => Oval(x, y, .50f, .315f, .215f + .022f * style, .16f) &&
                     !Oval(x, y, .5f, .448f, .066f, .035f),
                _ => Oval(x, y, .31f, .15f, .15f, .049f + style * .007f) ||
                     Oval(x, y, .69f, .15f, .15f, .049f + style * .007f)
            };
            if (!shape) return Color.clear;
            return (style + (int)(x * 42 + y * 12)) % (style + 5) == 0
                ? Color.Lerp(color, Color.white, .38f) : color;
        }

        private static GremlinView BuildGremlin(RectTransform actor)
        {
            var aura = Image(actor, "Set glow", 0, 0, 1, 1, Color.white);
            aura.sprite = Art("Set aura");
            aura.preserveAspect = true;
            aura.enabled = false;
            var character = Image(actor, "Base body", 0, 0, 1, 1, Color.white);
            character.sprite = Art("Gremlin 0");
            character.preserveAspect = true;
            string[] slots = { "Head", "Face", "Body", "Feet" };
            var images = slots.Select(name =>
            {
                var image = Image(actor, name, 0, 0, 1, 1, Color.white);
                image.enabled = false;
                image.preserveAspect = true;
                return image;
            }).ToArray();
            var gremlin = actor.gameObject.AddComponent<GremlinView>();
            var poses = StageNames.Select((_, index) => Art("Gremlin " + index)).ToArray();
            Bind(gremlin, "body", character, "head", images[0], "face", images[1],
                "clothing", images[2], "feet", images[3], "poses", poses, "aura", aura);
            return gremlin;
        }

        private static void BindRarity(Component target)
        {
            var serialized = new SerializedObject(target);
            var array = serialized.FindProperty("rarityColors");
            array.arraySize = RarityColors.Length;
            for (int i = 0; i < RarityColors.Length; i++)
                array.GetArrayElementAtIndex(i).colorValue = RarityColors[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ItemCellView AuthorItemCell()
        {
            var root = Box(null, "ItemCell", 0, 0, 1, 1);
            var frame = Image(root, "Rarity", 0, 0, 1, 1, White);
            var button = Button(root, "Equip item", "", .027f, .032f, .973f, .968f);
            button.transition = Selectable.Transition.None;
            button.image.color = Navy;
            var icon = Image(root, "Item sprite", .06f, .23f, .94f, .99f, White);
            icon.preserveAspect = true;
            var label = Text(root, "Item name", "", 23, .04f, .04f, .96f, .36f, White);
            var highlight = Image(root, "Equipped highlight", .05f, .04f, .95f, .085f, Accent);
            highlight.gameObject.SetActive(false);
            var view = root.gameObject.AddComponent<ItemCellView>();
            Bind(view, "button", button, "frame", frame, "icon", icon, "label", label, "highlight", highlight.gameObject);
            return SavePrefab(view, Prefabs + "/UI/ItemCell.prefab");
        }

        private static WardrobeView BuildWardrobe(RectTransform body)
        {
            var panel = Popup(body, "Wardrobe panel", "Wardrobe", out var close);
            var gremlin = BuildGremlin(Box(panel, "Wardrobe gremlin", .23f, .54f, .77f, .86f));
            var labels = new[] { "Head", "Face", "Body", "Feet" };
            var tabs = labels.Select((label, i) => Button(panel, label + " tab", label,
                .055f + i * .227f, .48f, .262f + i * .227f, .54f)).ToArray();
            var items = Box(panel, "Item grid", .055f, .30f, .945f, .46f);
            var layout = items.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(188, 172);
            layout.spacing = new Vector2(12, 0);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = labels.Length;
            layout.childAlignment = TextAnchor.MiddleCenter;
            Text(panel, "Sets heading", "Sets", 37, .07f, .251f, .93f, .295f, Accent);
            var sets = Box(panel, "Sets list", .11f, .105f, .89f, .247f);
            var stack = sets.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = 4;
            var setRow = CreateRow("SetRow", 27, 37, TextAlignmentOptions.Left);
            var wardrobe = panel.gameObject.AddComponent<WardrobeView>();
            Bind(wardrobe, "tabs", tabs, "close", close, "gremlin", gremlin, "itemsHost", items,
                "setsHost", sets, "cellPrefab", AuthorItemCell(), "setRowPrefab", setRow, "silhouette", Art("Wardrobe silhouette"));
            BindRarity(wardrobe);
            panel.gameObject.SetActive(false);
            return wardrobe;
        }

        private static ChestRevealView BuildChestReveal(RectTransform body)
        {
            var overlay = Image(null, "ChestRevealPopup", 0, 0, 1, 1, new Color(.02f, .025f, .06f, .84f));
            overlay.raycastTarget = true;
            var panel = Image(overlay.rectTransform, "Reveal card", .08f, .22f, .92f, .82f, PanelColor).rectTransform;
            var title = Text(panel, "Reveal title", "Chest opened", 44, .04f, .85f, .96f, .985f, Accent);
            var burst = Box(panel, "Opening burst", .26f, .52f, .74f, .81f);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                float x = .5f + Mathf.Cos(angle) * .35f;
                float y = .5f + Mathf.Sin(angle) * .35f;
                var spark = Image(burst, "Spark " + (i + 1), x - .09f, y - .09f, x + .09f, y + .09f, Accent);
                spark.sprite = Art("Spark");
            }
            var chest = Image(panel, "Animated chest", .36f, .54f, .64f, .78f, White);
            chest.preserveAspect = true;
            var coins = Text(panel, "Coins reward", "", 47, .10f, .48f, .90f, .55f, Accent);
            Image(panel, "XP track", .19f, .435f, .81f, .45f, Navy);
            var fill = Image(panel, "XP fill", .19f, .435f, .81f, .45f, Accent);
            fill.sprite = Art("Solid");
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            var xp = Text(panel, "XP reward", "", 29, .08f, .449f, .92f, .486f, White);
            var level = Text(panel, "Level up", "", 31, .08f, .389f, .92f, .431f, Accent);
            var itemCard = Image(panel, "Item card", .25f, .15f, .75f, .385f, Navy).rectTransform;
            var rarity = Image(itemCard, "Rarity glow", .04f, .09f, .96f, .92f, White);
            var itemIcon = Image(itemCard, "Dropped sprite", .12f, .19f, .88f, .99f, White);
            itemIcon.preserveAspect = true;
            var itemName = Text(itemCard, "Item name", "", 29, .02f, .02f, .98f, .30f, White);
            var equip = Button(panel, "Equip now", "Equip now", .08f, .04f, .47f, .13f);
            var next = Button(panel, "Later or next", "Later", .53f, .04f, .92f, .13f);
            var skip = Button(panel, "Skip reveal", "Skip", .32f, .04f, .68f, .13f);
            var reveal = overlay.gameObject.AddComponent<ChestRevealView>();
            Bind(reveal, "title", title, "coins", coins, "xp", xp, "level", level, "itemName", itemName,
                "nextLabel", next.GetComponentInChildren<TMP_Text>(), "chest", chest, "xpFill", fill, "itemIcon", itemIcon,
                "rarityGlow", rarity, "burst", burst, "itemCard", itemCard.gameObject,
                "closedSprite", Art("Chest"), "openSprite", Art("Opened chest"), "skip", skip, "next", next, "equip", equip);
            BindRarity(reveal);
            overlay.gameObject.SetActive(false);
            var prefab = SavePrefab(reveal, Prefabs + "/UI/ChestRevealPopup.prefab");
            return ((GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, body)).GetComponent<ChestRevealView>();
        }
    }
}
