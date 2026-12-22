using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse.Editor
{
    public static partial class SceneAuthoring
    {
        private const string IconAtlas = WoodlandArt + "Settings icons.png";
        private const string NavAtlas = WoodlandArt + "Navigation icons.png";
        private static readonly string[] NavIcons = { "Home", "Missions", "Wardrobe", "League", "Vault" };
        private static readonly string[] IconNames = { "Flame", "Coins", "Gear", "Sound", "Music", "Vibration" };

        private static void ImportControlIcons(string atlas, string[] names)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(atlas).OfType<Sprite>().ToArray();
            if (names.All(name => sprites.Any(sprite => sprite.name == name))) return;
            AssetDatabase.ImportAsset(atlas, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(atlas);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var tiles = new SpriteRect[names.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                float centerX = (i % 3 + .5f) * width / 3;
                float centerY = (1.5f - i / 3) * height / 2;
                float size = width * .255f;
                tiles[i] = new SpriteRect
                {
                    name = names[i],
                    alignment = SpriteAlignment.Center,
                    spriteID = GUID.Generate(),
                    rect = new Rect(centerX - size / 2, centerY - size / 2, size, size)
                };
            }
            provider.SetSpriteRects(tiles);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
                .SetNameFileIdPairs(tiles.Select(tile => new SpriteNameFileIdPair(tile.name, tile.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
        }

        private static Sprite ControlIcon(string name, string atlas = IconAtlas) =>
            AssetDatabase.LoadAllAssetsAtPath(atlas).OfType<Sprite>().Single(sprite => sprite.name == name);

        private static Image PutIcon(Transform parent, string name, Sprite sprite, float x0, float y0, float x1, float y1)
        {
            var icon = parent.Find(name)?.GetComponent<Image>() ?? Image(parent, name, x0, y0, x1, y1, Color.white);
            Place(icon.transform, x0, y0, x1, y1);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            return icon;
        }

        private static void Square(RectTransform frame)
        {
            var fitter = frame.GetComponent<AspectRatioFitter>();
            if (fitter == null) fitter = frame.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fitter.aspectRatio = 1;
        }

        private static void IconClose(Button close)
        {
            Place(close.transform, .84f, .916f, .953f, .916f);
            Square((RectTransform)close.transform);
            Round(close.image, Hex(0x634223));
            close.GetComponentInChildren<TMP_Text>(true).gameObject.SetActive(false);
            if (close.transform.Find("Cross") != null) return;
            var cross = Box(close.transform, "Cross", .21f, .21f, .79f, .79f);
            Image(cross, "Stroke A", .43f, .04f, .57f, .96f, HomePaper).rectTransform.localRotation =
                Quaternion.Euler(0, 0, 45);
            Image(cross, "Stroke B", .43f, .04f, .57f, .96f, HomePaper).rectTransform.localRotation =
                Quaternion.Euler(0, 0, -45);
        }

        private static void PolishHomeControls(RectTransform body)
        {
            ImportControlIcons(IconAtlas, IconNames);
            ImportControlIcons(NavAtlas, NavIcons);
            var top = body.Find("Top bar");
            var avatar = top.Find("Open profile").GetComponent<Button>();
            var gear = top.Find("Settings gear").GetComponent<Button>();
            Place(avatar.transform, .025f, .50f, .151f, .50f);
            Place(gear.transform, .85f, .50f, .976f, .50f);
            foreach (var control in new[] { avatar, gear })
            {
                var rect = (RectTransform)control.transform;
                rect.anchoredPosition = Vector2.zero;
                Square(rect);
                control.GetComponentInChildren<TMP_Text>(true).gameObject.SetActive(false);
            }
            PutIcon(avatar.transform, "Gremlin portrait", WelcomeSprite("Gremlin"), .10f, .11f, .90f, .89f);
            PutIcon(gear.transform, "Settings icon", ControlIcon("Gear"), .12f, .12f, .88f, .88f);

            var flame = top.Find("Streak flame").GetComponent<Image>();
            flame.sprite = ControlIcon("Flame");
            flame.preserveAspect = true;
            Place(flame.transform, .213f, .17f, .31f, .85f);
            if (flame.GetComponent<StreakFlameMotion>() == null) flame.gameObject.AddComponent<StreakFlameMotion>();
            PutIcon(top, "Coin icon", ControlIcon("Coins"), .475f, .17f, .575f, .85f);
            Place(top.Find("Coin counter"), .575f, .18f, .748f, .82f);

            var card = body.Find("Player profile/Profile card");
            card.Find("Profile heading").gameObject.SetActive(false);
            var portrait = card.Find("Profile portrait");
            Place(portrait, .30f, .66f, .70f, .905f);
            Place(card.Find("Stats"), .08f, .54f, .92f, .663f);
            Place(card.Find("Progress stats"), .14f, .14f, .86f, .505f);
            IconClose(card.Find("Close profile").GetComponent<Button>());
            StyleUnifiedToolbar(top);
            StyleNavigationIcons(body.Find("Bottom navigation"));
            StyleIllustratedSettings(body);
        }

        private static void StyleUnifiedToolbar(Transform top)
        {
            var border = PaperBacking(top, "Toolbar border", -.012f, .085f, 1.012f, .915f, Hex(0xB58647));
            var paper = PaperBacking(top, "Toolbar parchment", 0, .12f, 1, .88f, HomePaper);
            border.transform.SetAsFirstSibling();
            paper.transform.SetSiblingIndex(1);
            foreach (var name in new[] { "Streak chip", "Coins chip" }) top.Find(name).gameObject.SetActive(false);
            var connection = top.Find("Connection indicators");
            Place(connection, .744f, -.36f, .998f, .025f);
            PaperBacking(connection, "Connection pill", 0, 0, 1, 1, HomeInk);
            foreach (float x in new[] { .182f, .457f, .789f })
            {
                string name = $"Toolbar separator {x:0.000}";
                var divider = top.Find(name)?.GetComponent<Image>() ??
                    Image(top, name, x, .29f, x + .002f, .71f, Hex(0xD6A25D));
                divider.raycastTarget = false;
            }
        }

        private static void StyleNavigationIcons(Transform nav)
        {
            var background = nav.Find("Navigation parchment").GetComponent<Image>();
            Round(background, HomePaper);
            var names = new[] { "Home", "Missions", "Wardrobe", "League", "Vault" };
            for (int i = 0; i < names.Length; i++)
            {
                var button = nav.Find(names[i]).GetComponent<Button>();
                var label = button.GetComponentInChildren<TMP_Text>();
                Place(label.transform, .025f, .07f, .975f, .43f);
                label.fontSize = 26;
                if (i == 0)
                    PaperBacking(button.transform, "Home icon backing", .365f, .41f, .635f, .90f, HomePaper);
                PutIcon(button.transform, "Tab icon", ControlIcon(names[i], NavAtlas), .28f, .39f, .72f, .94f);
            }
        }


        private static void StyleIllustratedSettings(RectTransform body)
        {
            var view = body.GetComponent<StepSettingsView>();
            var settings = body.Find("Settings panel");
            var paper = WelcomeSprite("Name parchment");
            Place(settings, .055f, .22f, .945f, .79f);
            IllustratedPaper(settings.GetComponent<Image>(), paper);
            settings.Find("Heading").gameObject.SetActive(false);
            settings.Find("Player handle").gameObject.SetActive(false);
            PutIcon(settings, "Settings emblem", ControlIcon("Gear"), .38f, .825f, .62f, .964f);
            IconClose(settings.Find("Close panel").GetComponent<Button>());
            Place(settings.Find("Current source"), .10f, .744f, .90f, .806f);
            var bindings = new SerializedObject(view);
            var real = (Toggle)bindings.FindProperty("real").objectReferenceValue;
            var sound = (Toggle)bindings.FindProperty("mute").objectReferenceValue;
            StyleSwitch(real, null, "Real steps", .631f, .72f);


            StyleSwitch(sound, "Sound", "Sound", .516f, .619f);
            var music = settings.Find("Music")?.GetComponent<Toggle>() ?? SettingsToggle((RectTransform)settings, "Music", .438f, .516f);
            StyleSwitch(music, "Music", "Music", .399f, .502f);
            var vibration = settings.Find("Vibration")?.GetComponent<Toggle>() ?? SettingsToggle((RectTransform)settings, "Vibration", .334f, .412f);
            StyleSwitch(vibration, "Vibration", "Vibration", .282f, .385f);

            var link = settings.Find("Link account")?.GetComponent<Button>() ??
                Button(settings, "Link account", "Link account", .15f, .174f, .85f, .271f);
            Place(link.transform, .15f, .118f, .85f, .226f);
            Round(link.image, HomeMoss);
            var linkLabel = link.GetComponentInChildren<TMP_Text>();
            linkLabel.fontSize = 37;
            linkLabel.color = Color.white;
            var account = body.Find("Link account form")?.GetComponent<AccountFormView>() ??
                BuildAccountForm(body, "Link account form", "Link account", "Link");
            ConfigureConfirmation(account);
            account.transform.SetAsLastSibling();
            var musicSource = body.GetComponent<AudioSource>();
            if (musicSource == null) musicSource = body.gameObject.AddComponent<AudioSource>();
            musicSource.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Project + "/Audio/Woodland loop.wav");
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = .20f;
            Bind(view, "music", music, "vibration", vibration, "musicSource", musicSource, "linkAccount", link,
                "linkLabel", linkLabel, "accountForm", account);
            var style = new SerializedObject(view);
            style.FindProperty("settingsTextColor").colorValue = HomeInk;
            style.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void StyleSwitch(Toggle toggle, string icon, string label, float bottom, float top)
        {
            Place(toggle.transform, .12f, bottom, .88f, top);
            Round((Image)toggle.targetGraphic, Hex(0xFFF4D7));
            var title = toggle.transform.Find("Label").GetComponent<TMP_Text>();
            title.text = label;
            title.color = HomeInk;
            Place(title.transform, .19f, 0, .60f, 1);
            if (icon != null) PutIcon(toggle.transform, "Control symbol", ControlIcon(icon), .026f, .08f, .166f, .92f);
            var rail = toggle.transform.Find("Checkbox").GetComponent<Image>();
            Place(rail.transform, .60f, .15f, .97f, .85f);
            Round(rail, Hex(0x765F45));
            toggle.transition = Selectable.Transition.None;
            var legacyCheck = toggle.graphic;
            if (legacyCheck != null)
            {
                legacyCheck.gameObject.SetActive(false);
                toggle.graphic = null;
            }
            var oldState = rail.transform.Find("Switch state");
            if (oldState != null) oldState.gameObject.SetActive(false);

            var highlight = rail.transform.Find("Selected position")?.GetComponent<Image>() ??
                Image(rail.transform, "Selected position", .025f, .075f, .495f, .925f, HomeMoss);
            Round(highlight, HomeMoss);
            var off = rail.transform.Find("Off choice")?.GetComponent<TMP_Text>() ??
                Text(rail.transform, "Off choice", "OFF", 24, 0, 0, .5f, 1, HomePaper);
            var on = rail.transform.Find("On choice")?.GetComponent<TMP_Text>() ??
                Text(rail.transform, "On choice", "ON", 24, .5f, 0, 1, 1, HomePaper);
            var track = rail.GetComponent<SwitchTrackView>();
            if (track == null) track = rail.gameObject.AddComponent<SwitchTrackView>();
            Bind(track, "toggle", toggle, "highlight", highlight.rectTransform, "off", off, "on", on);
            var style = new SerializedObject(track);
            style.FindProperty("active").colorValue = Color.white;
            style.FindProperty("inactive").colorValue = Hex(0xE1CDA8);
            style.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureConfirmation(AccountFormView form)
        {
            var card = form.transform.Find("Account parchment");
            Place(card, .06f, .20f, .94f, .80f);
            Place(card.Find("Email"), .13f, .625f, .87f, .755f);
            Place(card.Find("Password"), .13f, .474f, .87f, .604f);
            var confirmation = card.Find("Confirm password")?.GetComponent<TMP_InputField>() ??
                AccountField(card, "Confirm password", .323f, .453f, TMP_InputField.ContentType.Password);
            Place(card.Find("Submit account"), .23f, .181f, .77f, .292f);
            Place(card.Find("Account status"), .10f, .045f, .90f, .157f);
            Bind(form, "confirmation", confirmation);
        }

        private static AccountFormView BuildAccountForm(Transform parent, string name, string title, string action)
        {
            var mask = Image(parent, name, 0, 0, 1, 1, new Color(.10f, .08f, .045f, .86f));
            mask.raycastTarget = true;
            var card = Image(mask.transform, "Account parchment", .06f, .245f, .94f, .755f, Color.white);
            IllustratedPaper(card, WelcomeSprite("Name parchment"));
            Text(card.transform, "Heading", title, 53, .05f, .78f, .95f, .91f, HomeInk).fontStyle = FontStyles.Bold;
            var close = Button(card.transform, "Close account form", "", .84f, .88f, .95f, .96f);
            IconClose(close);
            var email = AccountField(card.transform, "Email", .57f, .715f, TMP_InputField.ContentType.EmailAddress);
            var password = AccountField(card.transform, "Password", .39f, .535f, TMP_InputField.ContentType.Password);
            var submit = Button(card.transform, "Submit account", action, .23f, .23f, .77f, .35f);
            Round(submit.image, HomeMoss);
            var status = Text(card.transform, "Account status", "", 32, .10f, .06f, .90f, .205f, HomeInk);
            var view = mask.gameObject.AddComponent<AccountFormView>();
            Bind(view, "submit", submit, "close", close, "email", email, "password", password, "status", status);
            mask.gameObject.SetActive(false);
            return view;
        }

        private static TMP_InputField AccountField(Transform parent, string label, float bottom, float top, TMP_InputField.ContentType type)
        {
            var field = Field(parent, label, .13f, bottom, .87f, top, 254);
            Round(field.image, Hex(0xFFFAE8));
            field.textComponent.color = HomeInk;
            field.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            field.placeholder = Text(field.textViewport, "Placeholder", label, 37, 0, 0, 1, 1, Hex(0x736149),
                TextAlignmentOptions.MidlineLeft);
            field.contentType = type;
            return field;
        }
    }
}

