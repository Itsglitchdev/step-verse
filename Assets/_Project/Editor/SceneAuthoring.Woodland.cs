using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse.Editor
{
    public static partial class SceneAuthoring
    {
        private const string WoodlandArt = Project + "/Art/Home/";
        private static readonly Color HomePaper = Hex(0xFAEAC7);
        private static readonly Color HomeInk = Hex(0x283920);
        private static readonly Color HomeMoss = Hex(0x55782D);

        /// <summary>Applies the woodland artwork and styles to the authored Home scene.</summary>
        [MenuItem("StepVerse/Apply Woodland Home Theme")]
        public static void ApplyWoodlandHomeTheme()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            font = TMP_Settings.defaultFontAsset;
            ImportWoodlandSprite("Cabin");
            ImportWoodlandSprite("Woodland");
            ImportHomeIllustrations();

            var home = EditorSceneManager.OpenScene(HomePath);
            var lobby = home.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<LobbyView>(true)).Single();
            var body = (RectTransform)lobby.transform.Find("Home content");
            StyleWoodlandHome(body);
            StyleHomeProfile(body, lobby);
            PolishHomeControls(body);
            if (!EditorSceneManager.SaveScene(home)) throw new InvalidOperationException("Could not save Home.");
            AssetDatabase.SaveAssets();
            Debug.Log("STEPVERSE_WOODLAND_SCENES_SAVED");
        }

        private static void ImportWoodlandSprite(string name)
        {
            string path = WoodlandArt + name + ".png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static void ImportHomeIllustrations()
        {
            foreach (var name in new[] { "Step medallion", "Closed trail chest", "Open trail chest" })
                if (WoodlandSprite(name) == null) ImportWoodlandSprite(name);
        }

        private static Sprite WoodlandSprite(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(WoodlandArt + name + ".png");

        private static void StyleWoodlandHome(RectTransform body)
        {
            ImportHomeIllustrations();
            var cabin = WelcomeSprite("Cabin");
            var paper = WelcomeSprite("Name parchment");
            var woodland = WoodlandSprite("Woodland");
            if (cabin == null || woodland == null || paper == null)
                throw new InvalidOperationException("The Home artwork must be imported as sprites.");

            var world = body.Find("WorldView");
            world.SetAsFirstSibling();
            Place(world, 0, 0, 1, 1);
            Color[] light = { Hex(0x9A8468), Hex(0xCDB391), Hex(0xEEE0B9), Color.white, Hex(0xFFF2C9) };
            for (int i = 0; i < StageNames.Length; i++)
            {
                var layer = world.Find("Stage " + i + " " + StageNames[i]).GetComponent<Image>();
                layer.sprite = i < 3 ? cabin : woodland;
                layer.color = light[i];
                var cover = layer.GetComponent<AspectRatioFitter>() ?? layer.gameObject.AddComponent<AspectRatioFitter>();
                cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                cover.aspectRatio = layer.sprite.rect.width / layer.sprite.rect.height;
                layer.raycastTarget = false;
                if (i == 3) Place(layer.transform.Find("Growing grass"), .15f, .23f, .60f, .35f);
            }
            var actor = world.Find("GremlinView");
            Place(actor, .10f, .25f, .56f, .54f);
            var restingPose = WelcomeSprite("Gremlin");
            actor.Find("Base body").GetComponent<Image>().sprite = restingPose;
            Bind(actor.GetComponent<GremlinView>(), "bareRestingPose", restingPose);

            var top = body.Find("Top bar");
            Place(top, .035f, .88f, .965f, .985f);
            var gear = top.Find("Settings gear").GetComponent<Button>();
            IllustratedPaper(gear.image, paper);
            Place(gear.transform, .775f, .52f, 1, 1);
            var gearLabel = gear.GetComponentInChildren<TMP_Text>(true);
            gearLabel.text = "Settings";
            gearLabel.fontSize = 31;
            gearLabel.color = HomeInk;


            var goal = body.Find("Step goal");
            Place(goal, .19f, .536f, .81f, .872f);
            var track = goal.Find("Ring track").GetComponent<Image>();
            track.color = Hex(0xB89858);
            goal.Find("Ring track/Step progress").GetComponent<Image>().color = Hex(0x426521);
            var disk = goal.Find("Parchment disk");
            if (disk == null)
            {
                disk = Image(goal, "Parchment disk", .08f, .08f, .92f, .92f, HomePaper).transform;
                var fitter = disk.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = 1;
            }
            var medallion = disk.GetComponent<Image>();
            medallion.sprite = WoodlandSprite("Step medallion");
            medallion.color = Color.white;
            medallion.preserveAspect = true;
            disk.SetAsFirstSibling();
            var steps = goal.Find("Step total").GetComponent<TMP_Text>();
            steps.color = HomeInk;
            steps.fontSize = 74;
            steps.fontStyle = FontStyles.Bold;
            Place(steps.transform, .10f, .27f, .90f, .72f);
            var hint = goal.Find("Debug hint").GetComponent<TMP_Text>();
            hint.color = HomeInk;
            Place(hint.transform, .14f, .19f, .86f, .29f);

            var stage = body.Find("Stage banner").GetComponent<TMP_Text>();
            Place(stage.transform, .10f, .217f, .90f, .262f);
            stage.color = HomeInk;
            var backing = PaperBacking(body, "Stage parchment", .08f, .217f, .92f, .262f, HomePaper);
            IllustratedPaper(backing, paper);
            stage.fontStyle = FontStyles.Bold;
            backing.transform.SetSiblingIndex(stage.transform.GetSiblingIndex() - 1);

            var source = body.Find("Step source");
            Place(source, .665f, .493f, .955f, .525f);
            var sourceBacking = PaperBacking(body, "Source badge backing", .655f, .493f, .965f, .525f, HomeInk);
            sourceBacking.transform.SetSiblingIndex(source.GetSiblingIndex() - 1);
            Place(body.Find("Real steps banner"), .13f, .458f, .87f, .492f);

            var chests = body.Find("Chest slots");
            Place(chests, .045f, .09f, .955f, .207f);
            foreach (Transform chest in chests)
            {
                var card = chest.GetComponent<Image>();
                var slot = chest.GetComponent<ChestSlotView>();
                var icon = chest.Find("Chest icon").GetComponent<Image>();
                var reward = chest.Find("Reward").GetComponent<TMP_Text>();
                var status = chest.Find("Status").GetComponent<TMP_Text>();
                var progress = chest.Find("Progress fill").GetComponent<Image>();
                IllustratedPaper(card, paper);
                var closed = WoodlandSprite("Closed trail chest");
                Bind(slot, "closed", closed, "opened", WoodlandSprite("Open trail chest"));
                icon.sprite = closed;
                Place(icon.transform, .18f, .50f, .82f, .98f);
                reward.color = status.color = HomeInk;
                progress.color = HomeMoss;
                foreach (var item in new UnityEngine.Object[] { card, slot, icon, icon.rectTransform, reward, status, progress })
                    if (PrefabUtility.IsPartOfPrefabInstance(item))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }

            var nav = body.Find("Bottom navigation");
            Place(nav, .045f, .018f, .955f, .079f);
            IllustratedPaper(PaperBacking(nav, "Navigation parchment", -.015f, -.11f, 1.015f, 1.11f, HomePaper), paper);
            (string name, float x)[] tabs = { ("Home", 0), ("Missions", .20f), ("Wardrobe", .40f), ("League", .60f), ("Vault", .80f) };
            foreach (var (name, x) in tabs)
            {
                var button = nav.Find(name).GetComponent<Button>();
                bool isHome = name == "Home";
                Place(button.transform, x + .01f, .08f, x + .187f, .92f);
                Round(button.image, isHome ? Hex(0x426521) : Hex(0xFFF0D0));
                var label = button.GetComponentInChildren<TMP_Text>();
                label.color = isHome ? HomePaper : HomeInk;
                label.fontStyle = FontStyles.Bold;
            }
        }

        private static void StyleHomeProfile(RectTransform body, LobbyView lobby)
        {
            var paper = WelcomeSprite("Name parchment");
            var top = body.Find("Top bar");
            Place(top, .035f, .91f, .965f, .988f);
            foreach (var name in new[] { "Home title", "Home title backing", "Profile parchment" })
            {
                var obsolete = top.Find(name);
                if (obsolete != null) UnityEngine.Object.DestroyImmediate(obsolete.gameObject);
            }

            var gear = top.Find("Settings gear").GetComponent<Button>();
            Place(gear.transform, .77f, .12f, 1, .88f);
            Place(top.Find("Connection indicators"), .73f, -.42f, 1, .02f);

            var avatar = top.Find("Open profile")?.GetComponent<Button>() ??
                Button(top, "Open profile", "Profile", 0, .05f, .19f, .95f);
            IllustratedPaper(avatar.image, paper);
            var avatarLabel = avatar.GetComponentInChildren<TMP_Text>(true);
            Place(avatarLabel.transform, .03f, .024f, .97f, .27f);
            avatarLabel.color = HomeInk;
            avatarLabel.fontStyle = FontStyles.Bold;
            avatarLabel.fontSize = 24;
            var portrait = avatar.transform.Find("Gremlin portrait")?.GetComponent<Image>() ??
                Image(avatar.transform, "Gremlin portrait", .12f, .24f, .88f, .94f, Color.white);
            portrait.sprite = WelcomeSprite("Gremlin");
            portrait.preserveAspect = true;

            var streakPlate = PaperBacking(top, "Streak chip", .205f, .15f, .455f, .85f, HomePaper);
            IllustratedPaper(streakPlate, paper);
            var fire = top.Find("Streak flame");
            Place(fire, .218f, .29f, .296f, .73f);
            var streak = top.Find("Streak count")?.GetComponent<TMP_Text>() ??
                Text(top, "Streak count", "0 days", 31, .30f, .17f, .45f, .83f, HomeInk);
            streak.fontStyle = FontStyles.Bold;

            var coinPlate = PaperBacking(top, "Coins chip", .471f, .15f, .754f, .85f, HomePaper);
            IllustratedPaper(coinPlate, paper);
            var coins = top.Find("Coin counter")?.GetComponent<TMP_Text>() ??
                Text(top, "Coin counter", "0 Coins", 34, .486f, .18f, .74f, .82f, HomeInk);
            coins.fontStyle = FontStyles.Bold;
            coins.enableAutoSizing = true;
            coins.fontSizeMin = 19;
            coins.fontSizeMax = 34;

            var profile = body.Find("Player profile") as RectTransform;
            if (profile == null)
            {
                var identity = top.Find("Stats").GetComponent<TMP_Text>();
                var xpTrack = top.Find("XP track");
                var shade = Image(body, "Player profile", 0, 0, 1, 1, new Color(.12f, .09f, .04f, .82f));
                shade.raycastTarget = true;
                profile = shade.rectTransform;
                var card = Image(profile, "Profile card", .065f, .19f, .935f, .81f, Color.white);
                IllustratedPaper(card, paper);
                Text(card.transform, "Profile heading", "Profile", 76, .05f, .84f, .95f, .96f, HomeInk).fontStyle = FontStyles.Bold;
                var playerArt = Image(card.transform, "Profile portrait", .32f, .68f, .68f, .86f, Color.white);
                playerArt.sprite = WelcomeSprite("Gremlin");
                playerArt.preserveAspect = true;
                identity.transform.SetParent(card.transform, false);
                Place(identity.transform, .09f, .55f, .91f, .685f);
                identity.alignment = TextAlignmentOptions.Center;
                identity.color = HomeInk;
                identity.fontSizeMin = 29;
                identity.fontSizeMax = 47;
                identity.fontStyle = FontStyles.Bold;
                xpTrack.SetParent(card.transform, false);
                Place(xpTrack, .17f, .53f, .83f, .546f);
                xpTrack.Find("XP fill").GetComponent<Image>().color = HomeMoss;
                Text(card.transform, "Progress stats", "", 39, .14f, .19f, .86f, .51f, HomeInk,
                    TextAlignmentOptions.MidlineLeft).lineSpacing = 12;
                var close = Button(card.transform, "Close profile", "Close", .25f, .08f, .75f, .17f);
                Round(close.image, HomeMoss);
                profile.gameObject.SetActive(false);
            }
            profile.SetAsLastSibling();
            var panel = profile.Find("Profile card");
            Bind(lobby, "profile", profile.gameObject, "profileOpen", avatar,
                "profileClose", panel.Find("Close profile").GetComponent<Button>(), "coinCounter", coins,
                "streakCounter", streak, "profileDetails", panel.Find("Progress stats").GetComponent<TMP_Text>());
        }


        private static void IllustratedPaper(Image image, Sprite paper)
        {
            image.sprite = paper;
            image.type = UnityEngine.UI.Image.Type.Simple;
            image.color = Color.white;
        }

        private static Image PaperBacking(Transform parent, string name, float x0, float y0, float x1, float y1, Color color)
        {
            var existing = parent.Find(name);
            var image = existing == null ? Image(parent, name, x0, y0, x1, y1, color) : existing.GetComponent<Image>();
            Round(image, color);
            image.transform.SetAsFirstSibling();
            return image;
        }

        private static void Round(Image image, Color color)
        {
            image.sprite = Art("Welcome rounded");
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = color;
        }

        private static void Place(Transform transform, float x0, float y0, float x1, float y1)
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}

