using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse.Editor
{
    public static partial class SceneAuthoring
    {
        private static Image JourneyModal(Transform parent, string rootName, string panelName, float bottom, float top)
        {
            var shade = Image(parent, rootName, 0, 0, 1, 1, new Color(.035f, .023f, .08f, .65f));
            shade.raycastTarget = true;
            var panel = Image(shade.transform, panelName, .045f, bottom, .955f, top, Color.white);
            StyleJourneyPassport(panel);
            panel.raycastTarget = true;
            return panel;
        }

        private static void StyleJourneyPassport(Image panel)
        {
            const string name = "Profile passport";
            panel.sprite = ImportNextStopSprite(name);
            var importer = (TextureImporter)AssetImporter.GetAtPath(NextStopArt + name + ".png");
            var border = new Vector4(230, 230, 230, 230);
            if (importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                importer.SaveAndReimport();
                panel.sprite = ImportNextStopSprite(name);
            }
            panel.type = UnityEngine.UI.Image.Type.Sliced;
            panel.pixelsPerUnitMultiplier = 1.8f;
        }

        private static Button JourneyClose(Transform parent, string name, Sprite frame, float height)
        {
            var close = JourneyHudButton(parent, name, frame, .84f, .96f);
            Place(close.transform, .84f, height, .96f, height);
            StyleJourneyClose(close, frame);
            return close;
        }

        private static void StyleJourneyClose(Button close, Sprite frame)
        {
            close.image.sprite = frame;
            close.image.type = UnityEngine.UI.Image.Type.Simple;
            close.image.color = Color.white;
            var icon = close.transform.Find("Cross");
            if (icon != null) icon.gameObject.SetActive(false);
            var text = close.GetComponentInChildren<TMP_Text>(true);
            text.gameObject.SetActive(true);
            text.text = "X";
            text.fontSize = 48;
            text.color = Gold;
        }

        private static void StyleJourneyAction(Button button)
        {
            RoundWelcomePill(button.image, Gold);
            var face = Image(button.transform, "Teal face", .014f, .085f, .986f, .915f, Hex(0x17666B));
            RoundWelcomePill(face, Hex(0x17666B));
            face.transform.SetAsFirstSibling();
            var label = button.GetComponentInChildren<TMP_Text>();
            label.color = Cream;
            label.fontStyle = FontStyles.Bold;
        }

        private static void BuildJourneySettingIcon(RectTransform icon, string kind)
        {
            Square(icon);
            switch (kind)
            {
                case "Music":
                    SettingIconShape(icon, "Note head", .08f, .16f, .46f, .43f, 18);
                    SettingIconShape(icon, "Note stem", .34f, .29f, .45f, .83f);
                    SettingIconShape(icon, "Note flag", .37f, .69f, .83f, .82f, -22);
                    break;
                case "Sound":
                    SettingIconShape(icon, "Speaker base", .08f, .34f, .41f, .66f);
                    SettingIconShape(icon, "Speaker body", .32f, .24f, .57f, .76f);
                    SettingIconShape(icon, "Short wave", .62f, .36f, .71f, .64f);
                    SettingIconShape(icon, "Long wave", .78f, .27f, .88f, .73f);
                    break;
                case "Vibration":
                    SettingIconShape(icon, "Phone", .30f, .10f, .70f, .90f);
                    var screen = Image(icon, "Phone screen", .38f, .23f, .62f, .76f, Midnight);
                    Round(screen, Midnight);
                    SettingIconShape(icon, "Left vibration", .11f, .32f, .22f, .68f, -10);
                    SettingIconShape(icon, "Right vibration", .78f, .32f, .89f, .68f, 10);
                    break;
                case "Link":
                    BuildLinkLoop(icon, "Lower loop", .14f, .15f, .59f, .43f);
                    BuildLinkLoop(icon, "Upper loop", .42f, .55f, .87f, .83f);
                    SettingIconShape(icon, "Connecting link", .34f, .43f, .67f, .56f, 48);
                    break;
            }
        }

        private static void BuildLinkLoop(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            var loop = SettingIconShape(parent, name, x0, y0, x1, y1, 48);
            var cutout = Image(loop.transform, "Center", .19f, .27f, .81f, .73f, Hex(0x17666B));
            RoundWelcomePill(cutout, cutout.color);
        }

        private static Image SettingIconShape(Transform parent, string name, float x0, float y0, float x1, float y1,
            float angle = 0)
        {
            var shape = Image(parent, name, x0, y0, x1, y1, Gold);
            RoundWelcomePill(shape, Gold);
            shape.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            return shape;
        }

        private static JourneyLeaderboardPanel BuildJourneyLeaderboard(Transform parent, Sprite frame,
            out Button[] filters, out Button close)
        {
            var panel = JourneyModal(parent, "Leaderboard overlay", "Leaderboard panel", .105f, .845f);
            Text(panel.transform, "Leaderboard title", "Leaderboard", 63, .13f, .865f, .87f, .97f, Cream).fontStyle = FontStyles.Bold;
            close = JourneyClose(panel.transform, "Close leaderboard", frame, .91f);
            var rim = Image(panel.transform, "Period rim", .08f, .78f, .92f, .855f, Gold);
            Round(rim, Gold);
            var selector = Image(rim.transform, "Period selector", .009f, .075f, .991f, .925f, Midnight);
            Round(selector, Midnight);
            string[] periods = { "Daily", "Weekly", "Monthly" };
            filters = new Button[periods.Length];
            for (int i = 0; i < filters.Length; i++)
                filters[i] = JourneyButton(selector.transform, periods[i], periods[i],
                    i / 3f + .004f, .02f, (i + 1) / 3f - .004f, .98f);
            foreach (var tab in filters)
                tab.image.pixelsPerUnitMultiplier = 1.25f;

            var status = Text(panel.transform, "Leaderboard status", "Top 20", 31, .08f, .723f, .92f, .78f, Cream);
            Text(panel.transform, "Rank column", "Rank", 32, .08f, .67f, .23f, .723f, Cream);
            Text(panel.transform, "Name column", "Name", 32, .25f, .67f, .58f, .723f, Cream, TextAlignmentOptions.MidlineLeft);
            Text(panel.transform, "Steps column", "Steps", 32, .72f, .67f, .895f, .723f, Cream, TextAlignmentOptions.MidlineRight);
            Image(panel.transform, "Column divider", .08f, .668f, .92f, .670f, Gold);

            var scrollRoot = Image(panel.transform, "Ranking scroll", .08f, .17f, .92f, .665f, Color.clear);
            scrollRoot.raycastTarget = true;
            var viewport = Box(scrollRoot.transform, "Viewport", 0, 0, .96f, 1);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = List(viewport, "Ranking rows", 0, 1, 1, 1);
            content.pivot = new Vector2(.5f, 1f);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var track = Image(scrollRoot.transform, "Scroll track", .975f, 0, 1, 1, Hex(0x413154));
            RoundWelcomePill(track, track.color);
            var sliding = Box(track.transform, "Sliding area", 0, .008f, 1, .992f);
            var thumb = Image(sliding, "Thumb", .15f, 0, .85f, 1, Hex(0xAC8B70));
            RoundWelcomePill(thumb, thumb.color);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            track.raycastTarget = true;
            thumb.raycastTarget = true;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = thumb.rectTransform;
            scrollbar.targetGraphic = thumb;
            scroll.verticalScrollbar = scrollbar;

            var view = panel.transform.parent.gameObject.AddComponent<JourneyLeaderboardPanel>();
            Bind(view, "scroll", scroll, "status", status);
            var serialized = new SerializedObject(view);
            var rows = serialized.FindProperty("rows");
            rows.arraySize = JourneyLeaderboardPanel.Limit;
            for (int i = 0; i < rows.arraySize; i++)
            {
                var row = Image(content, "Rank row " + (i + 1), 0, 0, 1, 1, Color.clear);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 87;
                ConfigureJourneyRankRow(row, rows.GetArrayElementAtIndex(i));
            }

            var own = Box(panel.transform, "Outside top 20", .08f, .04f, .92f, .16f);
            Text(own, "Your rank title", "Your Rank", 28, 0, .64f, 1, 1, Cream);
            var ownRow = Image(own, "Pinned player row", 0, .04f, 1, .64f, Color.clear);
            ConfigureJourneyRankRow(ownRow, serialized.FindProperty("ownRow"));
            serialized.FindProperty("ownSection").objectReferenceValue = own.gameObject;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static void ConfigureJourneyRankRow(Image row, SerializedProperty references)
        {
            Round(row, Color.clear);
            var medal = Image(row.transform, "Medal", .032f, .50f, .12f, .50f, Gold);
            medal.sprite = JourneyCircle();
            Square(medal.rectTransform);
            var rank = Text(row.transform, "Rank number", "", 35, .005f, 0, .15f, 1, Cream);
            var handle = Text(row.transform, "Rank handle", "", 35, .20f, 0, .68f, 1, Cream, TextAlignmentOptions.MidlineLeft);
            handle.richText = false;
            handle.enableAutoSizing = true;
            handle.fontSizeMin = 21;
            handle.fontSizeMax = 35;
            handle.textWrappingMode = TextWrappingModes.NoWrap;
            handle.overflowMode = TextOverflowModes.Ellipsis;
            var marker = Text(row.transform, "Player type", "", 22, .675f, 0, .80f, 1, Gold);
            var steps = Text(row.transform, "Rank steps", "", 35, .80f, 0, .985f, 1, Cream, TextAlignmentOptions.MidlineRight);
            Image(row.transform, "Row divider", .01f, 0, .99f, .022f, Hex(0x493665));
            references.FindPropertyRelative("background").objectReferenceValue = row;
            references.FindPropertyRelative("medal").objectReferenceValue = medal;
            references.FindPropertyRelative("rank").objectReferenceValue = rank;
            references.FindPropertyRelative("handle").objectReferenceValue = handle;
            references.FindPropertyRelative("steps").objectReferenceValue = steps;
            references.FindPropertyRelative("marker").objectReferenceValue = marker;
        }
    }
}
