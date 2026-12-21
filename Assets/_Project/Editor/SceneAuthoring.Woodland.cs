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

            var home = EditorSceneManager.OpenScene(HomePath);
            var lobby = home.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<LobbyView>(true)).Single();
            StyleWoodlandHome((RectTransform)lobby.transform.Find("Home content"));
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

        private static Sprite WoodlandSprite(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(WoodlandArt + name + ".png");

        private static void StyleWoodlandHome(RectTransform body)
        {
            var cabin = WoodlandSprite("Cabin");
            var woodland = WoodlandSprite("Woodland");
            if (cabin == null || woodland == null)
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
                layer.raycastTarget = false;
                if (i == 3) Place(layer.transform.Find("Growing grass"), .15f, .23f, .60f, .35f);
            }
            Place(world.Find("GremlinView"), .10f, .25f, .56f, .54f);

            var top = body.Find("Top bar");
            Place(top, .035f, .88f, .965f, .985f);
            var header = PaperPlate(top, "Home title", 0, .51f, .44f, 1, HomePaper);
            header.text = "Home";
            header.fontSize = 49;
            var stats = top.Find("Stats").GetComponent<TMP_Text>();
            Place(stats.transform, .025f, .04f, .865f, .50f);
            stats.color = HomeInk;
            stats.enableAutoSizing = true;
            stats.fontSizeMin = 19;
            stats.fontSizeMax = 29;
            PaperBacking(top, "Profile parchment", 0, 0, .89f, .52f, HomePaper);
            Place(top.Find("Streak flame"), .46f, .57f, .55f, .94f);
            Place(top.Find("XP track"), .025f, .02f, .85f, .05f);
            top.Find("XP track/XP fill").GetComponent<Image>().color = HomeMoss;

            var goal = body.Find("Step goal");
            Place(goal, .20f, .535f, .80f, .875f);
            var track = goal.Find("Ring track").GetComponent<Image>();
            track.color = Hex(0xBDA773);
            goal.Find("Ring track/Step progress").GetComponent<Image>().color = HomeMoss;
            var disk = goal.Find("Parchment disk");
            if (disk == null)
            {
                disk = Image(goal, "Parchment disk", .08f, .08f, .92f, .92f, HomePaper).transform;
                var fitter = disk.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = 1;
            }
            disk.GetComponent<Image>().sprite = HomeDisk();
            disk.SetAsFirstSibling();
            var steps = goal.Find("Step total").GetComponent<TMP_Text>();
            steps.color = HomeInk;
            steps.fontSize = 66;
            steps.fontStyle = FontStyles.Bold;
            Place(steps.transform, .10f, .27f, .90f, .72f);
            var hint = goal.Find("Debug hint").GetComponent<TMP_Text>();
            hint.color = HomeInk;
            Place(hint.transform, .14f, .23f, .86f, .33f);

            var stage = body.Find("Stage banner").GetComponent<TMP_Text>();
            Place(stage.transform, .10f, .217f, .90f, .262f);
            stage.color = HomeInk;
            var backing = PaperBacking(body, "Stage parchment", .08f, .217f, .92f, .262f, HomePaper);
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
                Round(chest.GetComponent<Image>(), HomePaper);
                chest.Find("Reward").GetComponent<TMP_Text>().color = HomeInk;
                chest.Find("Status").GetComponent<TMP_Text>().color = HomeInk;
                chest.Find("Progress fill").GetComponent<Image>().color = HomeMoss;
            }

            var nav = body.Find("Bottom navigation");
            Place(nav, .045f, .018f, .955f, .079f);
            (string name, float x)[] tabs = { ("Home", 0), ("Missions", .20f), ("Wardrobe", .40f), ("League", .60f), ("Vault", .80f) };
            foreach (var (name, x) in tabs)
            {
                var button = nav.Find(name).GetComponent<Button>();
                bool isHome = name == "Home";
                Place(button.transform, x, 0, x + .195f, 1);
                Round(button.image, isHome ? HomeMoss : HomePaper);
                var label = button.GetComponentInChildren<TMP_Text>();
                label.color = isHome ? HomePaper : HomeInk;
                label.fontStyle = FontStyles.Bold;
            }
        }

        private static Sprite HomeDisk()
        {
            const string path = WoodlandArt + "Goal disk.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float radius = (size - 2) / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(radius, radius));
                    pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(radius - distance));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            ImportWoodlandSprite("Goal disk");
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static TMP_Text PaperPlate(Transform parent, string name, float x0, float y0, float x1, float y1, Color paper)
        {
            var plate = parent.Find(name);
            if (plate != null) return plate.GetComponent<TMP_Text>();
            var face = Image(parent, name + " backing", x0, y0, x1, y1, paper);
            Round(face, paper);
            var label = Text(parent, name, "", 32, x0, y0, x1, y1, HomeInk);
            label.fontStyle = FontStyles.Bold;
            return label;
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

