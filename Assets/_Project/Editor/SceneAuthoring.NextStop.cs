using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TextCore.LowLevel;

namespace StepVerse.Editor
{
    public static partial class SceneAuthoring
    {
        private const string NextStopArt = Project + "/Art/NextStop/";
        private const string NextStopScene = NextStopStartup.WelcomeScenePath;
        private const string TouchGrassWelcomePath = Project + "/Scenes/Boot/TouchGrassWelcome.unity";
        private static readonly Color Midnight = Hex(0x171437);
        private static readonly Color Cream = Hex(0xFFF1D9);
        private static readonly Color Gold = Hex(0xFFB521);
        private static readonly Color Teal = Hex(0x52C9BE);
        private static readonly string[] TravelerNames = { "She", "He", "They" };

        /// <summary>Builds the standalone The Next Stop welcome scene.</summary>
        [MenuItem("StepVerse/The Next Stop/Build Welcome")]
        public static void BuildNextStopWelcome()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            font = LoadNextStopFont();
            ImportNextStopSheet(NextStopArt + "Travelers.png", TravelerNames);
            Sprite platform = ImportNextStopSprite("Rainy platform");
            Sprite titleArt = ImportNextStopSprite("Hanging transit sign");
            Sprite ticketArt = ImportNextStopSprite("Illustrated ticket");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var root = SceneRoot();
            var backdrop = Image(root, "Rainy platform", 0, 0, 1, 1, Color.white);
            backdrop.sprite = platform;
            var cover = backdrop.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = platform.rect.width / platform.rect.height;
            Image(root, "Midnight wash", 0, 0, 1, 1, new Color(.06f, .04f, .16f, .14f));

            var sign = Image(root, "Hanging title sign", .448f, .819f, .975f, 1f, Color.white);
            sign.sprite = titleArt;
            sign.preserveAspect = true;

            var portrait = Image(root, "Selected traveler", -.015f, .466f, .653f, .916f, Color.white);
            portrait.preserveAspect = true;
            var sprites = AssetDatabase.LoadAllAssetsAtPath(NextStopArt + "Travelers.png").OfType<Sprite>().ToArray();
            var portraits = TravelerNames.Select(name => sprites.Single(sprite => sprite.name == name)).ToArray();
            portrait.sprite = portraits[0];

            var card = Image(root, "Character ticket", .012f, .014f, .988f, .528f, Color.white);
            card.sprite = ticketArt;

            Text(card.transform, "Name label", "Your name", 57, .159f, .827f, .89f, .94f, Cream,
                TextAlignmentOptions.MidlineLeft).fontStyle = FontStyles.Bold;
            var input = Field(card.transform, "Name", .151f, .745f, .864f, .852f, 24);
            Round(input.image, Cream);
            input.textComponent.color = Midnight;
            input.textComponent.fontSize = 46;
            input.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            input.placeholder = Text(input.textViewport, "Name placeholder", "Enter your name", 44, 0, 0, 1, 1,
                Hex(0x725E73), TextAlignmentOptions.MidlineLeft);
            ((TMP_Text)input.placeholder).fontStyle = FontStyles.Italic;

            Text(card.transform, "Pronouns label", "Pronouns", 57, .159f, .625f, .88f, .738f, Cream,
                TextAlignmentOptions.MidlineLeft).fontStyle = FontStyles.Bold;
            string[] choices = { "She / her", "He / him", "They / them" };
            var buttons = new Button[choices.Length];
            for (int i = 0; i < choices.Length; i++)
            {
                float left = i == 0 ? .156f : i == 1 ? .52f : .338f;
                float bottom = i == 2 ? .305f : .447f;
                float right = left + .349f;
                var outline = Image(card.transform, choices[i] + " outline",
                    left - .005f, bottom - .006f, right + .005f, bottom + .123f, Cream);
                RoundWelcomePill(outline, Cream);
                buttons[i] = Button(card.transform, choices[i], choices[i], left, bottom, right, bottom + .117f);
                RoundWelcomePill(buttons[i].image, Hex(0x433B6F));
                var label = buttons[i].GetComponentInChildren<TMP_Text>();
                label.color = Cream;
                label.fontSize = 44;
                label.enableAutoSizing = true;
                label.fontSizeMin = 22;
                label.fontSizeMax = 44;
                label.fontStyle = FontStyles.Bold;
            }

            var buttonEdge = Image(card.transform, "Journey button border", .174f, .126f, .826f, .269f, Midnight);
            RoundWelcomePill(buttonEdge, Midnight);
            var start = Button(card.transform, "Start Journey", "Start Journey", .185f, .137f, .815f, .268f);
            RoundWelcomePill(start.image, Gold);
            AddEpisodeRays(card.transform);
            var buttonColors = start.colors;
            buttonColors.disabledColor = Hex(0xC8C2B2);
            start.colors = buttonColors;
            start.interactable = false;
            var startLabel = start.GetComponentInChildren<TMP_Text>();
            startLabel.color = Midnight;
            startLabel.fontStyle = FontStyles.Bold;
            startLabel.fontSize = 63;
            var status = Text(card.transform, "Ticket status", "", 28, .145f, .063f, .855f, .122f, Cream);
            status.enableAutoSizing = true;
            status.fontSizeMin = 20;
            status.fontSizeMax = 28;

            var welcomeGroup = Box(root, "Welcome setup", 0, 0, 1, 1);
            foreach (var item in new[] { backdrop.transform, sign.transform, portrait.transform, card.transform })
                item.SetParent(welcomeGroup, false);
            var wash = root.Find("Midnight wash");
            if (wash != null) { wash.SetParent(welcomeGroup, false); wash.SetSiblingIndex(1); }
            var journey = BuildJourney(root, portraits, platform);

            Bind(journey, "welcome", welcomeGroup.gameObject);
            var view = root.gameObject.AddComponent<NextStopWelcomeView>();
            Bind(view, "nameField", input, "pronounButtons", buttons, "travelerPortraits", portraits, "portrait", portrait,
                "startEpisode", start, "status", status, "actionLabel", startLabel, "journey", journey);
            var style = new SerializedObject(view);
            style.FindProperty("selected").colorValue = Teal;
            style.FindProperty("unselected").colorValue = Hex(0x433B6F);
            style.FindProperty("selectedText").colorValue = Midnight;
            style.FindProperty("unselectedText").colorValue = Cream;
            style.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(NextStopScene));
            if (!EditorSceneManager.SaveScene(scene, NextStopScene)) throw new InvalidOperationException("Could not save Welcome.");
            AssetDatabase.SaveAssets();
            ConfigureNextStopStartup();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(NextStopScene);
            Debug.Log("NEXT_STOP_WELCOME_SAVED");
        }

        private static void ConfigureNextStopStartup()
        {
            var boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var root = SceneRoot();
            root.gameObject.AddComponent<NextStopStartup>();
            if (!EditorSceneManager.SaveScene(boot, BootPath))
                throw new InvalidOperationException("Could not update the Boot scene.");

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(NextStopScene, true),
                new EditorBuildSettingsScene(BootPath, true)
            };
        }

        private static TMP_FontAsset LoadNextStopFont()
        {
            const string fontPath = NextStopArt + "Next Stop Rounded.ttf";
            const string assetPath = NextStopArt + "Next Stop Rounded SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;
            var source = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (source == null) throw new InvalidOperationException("Next Stop Rounded font file is missing.");
            var custom = TMP_FontAsset.CreateFontAsset(source, 80, 8, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            if (custom == null) throw new InvalidOperationException("Could not create the TextMeshPro font asset.");

            custom.name = "Next Stop Rounded SDF";
            custom.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            AssetDatabase.CreateAsset(custom, assetPath);
            custom.material.name = "Next Stop Rounded Material";
            AssetDatabase.AddObjectToAsset(custom.material, custom);
            foreach (var atlas in custom.atlasTextures)
                AssetDatabase.AddObjectToAsset(atlas, custom);
            custom.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?-/()’…");
            EditorUtility.SetDirty(custom);
            return custom;
        }

        private static void RoundWelcomePill(Image image, Color color)
        {
            Round(image, color);
            image.pixelsPerUnitMultiplier = .42f;
        }

        private static void AddEpisodeRays(Transform card)
        {
            Color coral = Hex(0xFA795D);
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < 3; i++)
                {
                    float x = side == 0 ? .136f : .861f;
                    float y = .158f + .042f * i;
                    var ray = Image(card, "Journey accent", x - .018f, y, x + .018f, y + .010f, coral);
                    RoundWelcomePill(ray, coral);
                    ray.rectTransform.localRotation = Quaternion.Euler(0, 0, (i - 1) * (side == 0 ? -27 : 27));
                }
        }

        private static Sprite ImportNextStopSprite(string name)
        {
            string path = NextStopArt + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void ImportNextStopSheet(string path, string[] names)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            if (names.All(name => sprites.Any(sprite => sprite.name == name))) return;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.maxTextureSize = 4096;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var rects = names.Select((name, i) => new SpriteRect
            {
                name = name, alignment = SpriteAlignment.Center, spriteID = GUID.Generate(),
                rect = new Rect(Mathf.Round(i * width / (float)names.Length), 0,
                    Mathf.Round((i + 1) * width / (float)names.Length) - Mathf.Round(i * width / (float)names.Length), height)
            }).ToArray();
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
                .SetNameFileIdPairs(rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
        }
    }
}

