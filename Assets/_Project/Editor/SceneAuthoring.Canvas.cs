using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse.Editor
{
    public static partial class SceneAuthoring
    {
        private const string CanvasPath = Project + "/Scenes/MapCanvas/MapCanvas.unity";
        private const string PalettePath = Project + "/ScriptableObjects/CanvasPalettes.asset";
        private const string FlashPath = Prefabs + "/UI/PixelFlash.prefab";
        private static readonly string[] StampNames = { "Heart", "Spark", "Smile", "Crown" };

        private static void AuthorCanvasAssets()
        {
            Directory.CreateDirectory(Project + "/Scenes/MapCanvas");
            var palettes = LoadOrCreate<PaletteSet>(PalettePath);
            palettes.palettes = new[]
            {
                Palette("Base", "", "121822 344054 667085 98A2B3 D0D5DD F9FAFB 9B1C31 F04763 EA783D F8CA56 8FC75A 32A383 3BA8D4 4275D4 7C54C7 D95FA8"),
                Palette("Pastel", "Pastel palette", "FFD2D9 FFE0B7 FFF1AA D9F4B4 BDEFD7 B8E9F5 BFCDF8 E3CDF7 F2C8E3 F8DBD5 E7DED4 E1E8F4 D2D5EE 99B7CE B1CBBB D5ADD1"),
                Palette("Neon", "Neon palette", "26F7FF 36E4C7 18FA7F A6FF24 E9FF27 FFD51E FF8A22 FF5534 FF2C79 F644E7 C562FF 804DFF 405AFF 4844D5 332258 BFFDF5"),
                Palette("Sunset", "Sunset palette", "FFEAAC FFD176 FFAB63 FB825F ED615B D34459 BA345A 963666 733866 5C345F 4D2D63 3E2658 34204F 2C2349 292A50 35345F"),
                Palette("Aurora", "Aurora palette", "09192C 122D45 184D68 247987 25A5A0 39CAA6 68E5B5 B3F9C4 DEFFE5 65DEDC 4AB9EC 477CDC 6251B5 8961C6 BB81D9 E4B7F7")
            };
            EditorUtility.SetDirty(palettes);
            string[] bitmaps =
            {
                "00100"+"01110"+"11111"+"11111"+"01010",
                "00100"+"01110"+"11111"+"01110"+"00100",
                "01110"+"10001"+"10001"+"11011"+"01110",
                "11111"+"11111"+"10101"+"10101"+"10001"
            };
            for (int i = 0; i < StampNames.Length; i++)
            {
                var stamp = LoadOrCreate<StampDesign>(StampPath(i));
                stamp.title = StampNames[i];
                stamp.bitmap = bitmaps[i];
                EditorUtility.SetDirty(stamp);
            }

            var effect = Box(null, "Pixel flash", .5f, .5f, .5f, .5f);
            var picture = effect.gameObject.AddComponent<Image>();
            picture.color = White;
            picture.raycastTarget = false;
            var view = effect.gameObject.AddComponent<PixelFlash>();
            Bind(view, "view", effect, "tint", picture);
            SavePrefab(view, FlashPath);

            var grid = new Texture2D(512, 512, TextureFormat.RGBA32, false);
            var pixels = new Color32[512 * 512];
            for (int y = 0; y < 512; y++)
            for (int x = 0; x < 512; x++)
                if (x % 8 == 0 || y % 8 == 0)
                    pixels[y * 512 + x] = new Color32(211, 228, 244, 38);
            grid.SetPixels32(pixels);
            grid.Apply();
            string path = Project + "/Art/CanvasGrid.png";
            File.WriteAllBytes(path, grid.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(grid);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            WriteTick();
            WriteFlame();
            AssetDatabase.SaveAssets();
        }

        private static void WriteTick()
        {
            string path = Project + "/Audio/PixelTick.wav";
            using var stream = File.Create(path);
            using var writer = new BinaryWriter(stream);
            const int samples = 1323;
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + samples * 2);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(22050);
            writer.Write(44100);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(samples * 2);
            for (int i = 0; i < samples; i++)
                writer.Write((short)(1600 * Math.Exp(-i / 190d) * Math.Sin(Math.PI * 2 * 1050 * i / 22050)));
            writer.Flush();
            stream.Close();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        private static void WriteFlame()
        {
            const int width = 16;
            const int height = 24;
            const string path = Project + "/Art/StreakFlame.png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            int[] left = { 6, 4, 3, 2, 2, 1, 1, 1, 2, 3, 4, 5, 5, 5, 4, 4, 4, 5, 6, 7, 8, 8, 8, 9 };
            int[] right = { 10, 12, 13, 14, 14, 15, 15, 14, 14, 13, 13, 12, 12, 11, 11, 11, 11, 10, 10, 10, 10, 10, 9, 9 };
            for (int y = 0; y < height; y++)
                for (int x = left[y]; x <= right[y]; x++)
                    pixels[y * width + x] = y <= 11 && x >= 5 && x <= 11 && (x - 8) * (x - 8) + (y - 5) * (y - 5) / 4 < 12
                        ? new Color32(255, 224, 107, 255)
                        : new Color32(255, 118, 61, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static string StampPath(int index) => Project + "/ScriptableObjects/Stamp" + StampNames[index] + ".asset";

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static CanvasPalette Palette(string name, string unlock, string hex)
        {
            var strings = hex.Split(' ');
            var colors = new Color32[strings.Length];
            for (int i = 0; i < strings.Length; i++)
            {
                ColorUtility.TryParseHtmlString("#" + strings[i], out var color);
                colors[i] = color;
            }
            return new CanvasPalette { name = name, unlock = unlock, colors = colors };
        }

        private static void BuildCanvas(TMP_Text boardRow, TMP_Text memberRow, TMP_Text toast, Sprite ringSprite)
        {
            var root = SceneRoot();
            root.gameObject.AddComponent<LobbyGuard>();
            var top = Box(root, "Top bar", 0, 0, 1, 1);
            var back = Button(top, "Back to Lobby", "‹ Lobby", .04f, .93f, .29f, .98f);
            Text(top, "Map title", "STEP CANVAS", 57, .30f, .93f, .95f, .99f, Accent);
            var ink = Text(top, "Coin balance", "0 Coins", 36, .32f, .85f, .62f, .92f, Accent);
            var flame = Image(top, "Streak flame", .655f, .872f, .686f, .904f, White);
            flame.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Project + "/Art/StreakFlame.png");
            flame.preserveAspect = true;
            var streak = Text(top, "Streak count", "0 day streak", 31, .69f, .85f, .96f, .92f, White);
            var ring = BuildRing(top, ringSprite);
            var ringRect = (RectTransform)ring.transform;
            ringRect.anchorMin = new Vector2(.04f, .823f);
            ringRect.anchorMax = new Vector2(.29f, .935f);
            ring.transform.Find("Step total").GetComponent<TMP_Text>().fontSize = 27;
            ring.transform.Find("Debug hint").GetComponent<TMP_Text>().fontSize = 16;
            var goal = Text(top, "Personal or squad goal", "Personal goal · 0 / 10,000", 29, .28f, .805f, .96f, .85f, White);

            var window = Box(root, "Wall viewport", .045f, .34f, .955f, .80f);
            var aspect = window.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1;
            window.gameObject.AddComponent<RectMask2D>();
            var wall = Box(window, "Wall surface", 0, 0, 1, 1);
            var image = wall.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            var grid = Box(wall, "Zoom grid", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            grid.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Project + "/Art/CanvasGrid.png");
            grid.raycastTarget = false;
            grid.gameObject.SetActive(false);
            var cursor = Box(wall, "Selection cursor", .5f, .5f, .5f, .5f);
            Image(cursor, "Edge top", 0, .85f, 1, 1, Accent);
            Image(cursor, "Edge bottom", 0, 0, 1, .15f, Accent);
            Image(cursor, "Edge left", 0, 0, .15f, 1, Accent);
            Image(cursor, "Edge right", .85f, 0, 1, 1, Accent);
            cursor.gameObject.SetActive(false);

            var flashes = Box(wall, "Remote pixel flash pool", 0, 0, 1, 1);
            var flashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FlashPath);
            var effects = new PixelFlash[12];
            for (int i = 0; i < effects.Length; i++)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(flashPrefab, flashes);
                instance.name = $"Flash {i + 1}";
                instance.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                effects[i] = instance.GetComponent<PixelFlash>();
            }
            var audioObject = new GameObject("Canvas audio", typeof(AudioSource), typeof(AudioManager));
            audioObject.transform.SetParent(root, false);
            var audioSource = audioObject.GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            var audio = audioObject.GetComponent<AudioManager>();
            Bind(audio, "source", audioSource, "pixelTick", AssetDatabase.LoadAssetAtPath<AudioClip>(Project + "/Audio/PixelTick.wav"));
            var viewport = window.gameObject.AddComponent<WallViewport>();
            Bind(viewport, "viewport", window, "wall", wall, "cursor", cursor, "image", image,
                "grid", grid.gameObject, "effects", effects, "audioManager", audio);

            var footer = Box(root, "Paint controls", 0, 0, 1, 1);
            var lastBy = Text(footer, "Last artist tag", "", 25, .06f, .305f, .94f, .345f, White);
            var nextPalette = Button(footer, "Next palette", "Base", .06f, .267f, .47f, .307f);
            var nextBrush = Button(footer, "Next brush", "1x1", .53f, .267f, .94f, .307f);
            var swatches = new Button[16];
            var fills = new Image[16];
            var swatchRoot = Box(footer, "Palette swatches", .06f, .213f, .94f, .260f);
            for (int i = 0; i < swatches.Length; i++)
            {
                float x = i / 16f;
                var tint = Image(swatchRoot, $"Swatch {i + 1}", x + .003f, .12f, x + .057f, .88f, White);
                tint.raycastTarget = true;
                fills[i] = tint;
                swatches[i] = tint.gameObject.AddComponent<Button>();
                swatches[i].targetGraphic = tint;
            }
            var stampRoot = Box(footer, "Mega Stamp designs", .06f, .16f, .94f, .207f);
            var stampButtons = new Button[4];
            var stamps = new StampDesign[4];
            for (int i = 0; i < 4; i++)
            {
                stampButtons[i] = Button(stampRoot, StampNames[i], StampNames[i], i * .25f + .01f, 0, (i + 1) * .25f - .01f, 1);
                stamps[i] = AssetDatabase.LoadAssetAtPath<StampDesign>(StampPath(i));
            }
            stampRoot.gameObject.SetActive(false);
            var place = Button(footer, "Place pixels", "Place (1 Coins)", .24f, .103f, .76f, .153f);
            var missionsButton = Button(footer, "Missions", "Missions", .06f, .047f, .43f, .097f);
            var socialButton = Button(footer, "Social sidebar", "Progress", .57f, .047f, .94f, .097f);
            var connection = Connection(root);
            var debug = BuildDebug(root);
            var missions = BuildMissions(root);
            var leaderboard = BuildLeaderboard(root, boardRow);
            var squad = BuildSquad(root, memberRow);
            ((RectTransform)leaderboard.transform).anchorMin = new Vector2(.15f, .13f);
            ((RectTransform)squad.transform).anchorMin = new Vector2(.15f, .13f);
            var toastArea = Box(root, "Toast area", 0, 0, 1, 1);
            var normal = Box(toastArea, "Normal toast host", .04f, .075f, .96f, .11f);
            var aboveDebug = Box(toastArea, "Debug toast host", .07f, .49f, .93f, .53f);
            var toasts = toastArea.gameObject.AddComponent<ToastView>();
            Bind(toasts, "prefab", toast, "normalHost", normal, "debugHost", aboveDebug);
            var view = root.gameObject.AddComponent<MapCanvasView>();
            Bind(view, "viewport", viewport, "paletteSet", AssetDatabase.LoadAssetAtPath<PaletteSet>(PalettePath),
                "stamps", stamps, "back", back, "missionButton", missionsButton, "place", place,
                "nextPalette", nextPalette, "nextBrush", nextBrush, "socialButton", socialButton,
                "swatches", swatches, "stampButtons", stampButtons, "swatchColors", fills,
                "paletteLabel", nextPalette.GetComponentInChildren<TMP_Text>(), "brushLabel", nextBrush.GetComponentInChildren<TMP_Text>(),
                "placeLabel", place.GetComponentInChildren<TMP_Text>(), "lastBy", lastBy, "ink", ink, "streak", streak,
                "goal", goal, "stepRing", ring, "debug", debug, "connection", connection, "toasts", toasts,
                "missions", missions, "squad", squad, "leaderboard", leaderboard, "stampControls", stampRoot.gameObject);
        }

        private static CollectionView BuildCollection(RectTransform root)
        {
            var panel = Popup(root, "Collection panel", "Collection", out var close);
            var listing = Text(panel, "Collection list", "", 29, .09f, .15f, .91f, .84f, White, TextAlignmentOptions.TopLeft);
            var view = panel.gameObject.AddComponent<CollectionView>();
            Bind(view, "close", close, "list", listing);
            panel.gameObject.SetActive(false);
            return view;
        }
    }
}
