using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse.Editor
{
    public static partial class SceneAuthoring
    {
        private const string Placeholder = Project + "/Art/Placeholder";
        private static readonly string[] StageNames = { "Dark room", "Lights on", "Window open", "Park", "Golden hour" };

        private static void AuthorHomeArt()
        {
            Directory.CreateDirectory(Placeholder);
            for (int stage = 0; stage < StageNames.Length; stage++)
            {
                int index = stage;
                PaintSprite("World " + stage, 480, 432, (x, y) => WorldPixel(index, x, y));
                PaintSprite("Gremlin " + stage, 224, 224, (x, y) => GremlinPixel(index, x, y));
            }
            PaintSprite("Chest", 128, 96, (x, y) =>
            {
                if (!Rect(x, y, .05f, .12f, .95f, .86f)) return Color.clear;
                if (Rect(x, y, .42f, .44f, .58f, .64f)) return Hex(0xFFF3AF);
                if (y < .21f || Mathf.Abs(y - .56f) < .027f) return Hex(0x784321);
                return Hex(y > .56f ? 0xFFD47C : 0xCC8151);
            });
            PaintSprite("Grass", 300, 90, (x, y) =>
            {
                float height = Mathf.Abs(Mathf.Sin(x * 93)) * .42f + .13f;
                return y < height * Mathf.Sin(x * Mathf.PI) ? Hex(y < .16f ? 0x246647 : 0x76C878) : Color.clear;
            });
            PaintSprite("Streak flame", 72, 88, (x, y) =>
            {
                if (!Oval(x + Mathf.Sin(y * 4) * .22f, y, .57f, .44f, .34f - y * .16f, .43f)) return Color.clear;
                return Oval(x, y, .49f, .32f, .13f, .20f) ? Hex(0xFFF0A4) : Hex(0xFF965F);
            });
            PaintSprite("Bird", 100, 50, (x, y) =>
                Mathf.Abs(y - (.29f + Mathf.Abs(x - .5f) * .85f)) < .09f ? Hex(0xEEF8FF) : Color.clear);
            PaintSprite("Solid", 8, 8, (x, y) => Color.white);
            PaintSprite("Spark", 60, 60, (x, y) =>
                Mathf.Abs(x - .5f) + Mathf.Abs(y - .5f) < .43f ? Color.white : Color.clear);
        }

        private static Color WorldPixel(int stage, float x, float y)
        {
            if (stage >= 3)
            {
                bool gold = stage == 4;
                Color sky = Color.Lerp(Hex(gold ? 0xFFC68C : 0xBCE8BA), Hex(gold ? 0xEE8B73 : 0x68AD98), y);
                float horizon = .38f + Mathf.Sin(x * 8) * .08f;
                if (Oval(x, y, .77f, .79f, .095f, .105f)) return Hex(gold ? 0xFFF0AB : 0xF0F8CB);
                if (y < horizon)
                {
                    if (gold && (Oval(x, y, .18f, .22f, .016f, .016f) ||
                        Oval(x, y, .77f, .18f, .025f, .019f) || Oval(x, y, .87f, .31f, .016f, .016f) ||
                        Oval(x, y, .33f, .10f, .019f, .017f))) return Hex(0xFFE5AE);
                    return Hex(y < .19f + Mathf.Sin(x * 12) * .035f ?
                        (gold ? 0x485E44 : 0x266C51) : (gold ? 0x7F874B : 0x499567));
                }
                if (Oval(x, y, .13f, .66f, .08f, .025f) || Oval(x, y, .22f, .65f, .10f, .032f))
                    return Hex(gold ? 0xFFE0AE : 0xDFEED2);
                return sky;
            }

            bool dark = stage == 0;
            Color wall = Color.Lerp(Hex(dark ? 0x23213D : 0x544353), Hex(dark ? 0x191A35 : 0x906B66), y);
            if (y < .21f)
                wall = Hex(dark ? 0x17192E : 0x473541);
            if (Rect(x, y, .60f, .46f, .93f, .84f))
            {
                if (x < .614f || x > .916f || y < .475f || y > .82f) return Hex(dark ? 0x302C4D : 0x52394F);
                if (stage < 2) return Hex((int)(x * 85) % 5 == 0 ? 0x493553 : (dark ? 0x342442 : 0x7D4F70));
                if (x < .66f || x > .87f) return Hex(0x785675);
                if (Oval(x, y, .77f, .68f, .075f, .025f)) return Hex(0xDCEEFF);
                return Color.Lerp(Hex(0xA4DCD4), Hex(0x597FCC), y);
            }
            if (Rect(x, y, .16f, .22f, .18f, .57f)) return Hex(0x493C57);
            if (Rect(x, y, .105f + y * .025f, .56f, .25f - y * .025f, .66f))
                return Hex(dark ? 0x664D78 : 0xFFCE8A);
            if (Oval(x, y, .17f, .53f, .27f, .3f) && !dark) wall = Color.Lerp(wall, Hex(0xE2A96B), .28f);
            if (Rect(x, y, .08f, .09f, .27f, .15f) || Rect(x, y, .10f, .15f, .24f, .19f))
                return Hex(y < .105f || Mathf.Abs(y - .147f) < .007f ? 0x5F424C : 0xB97D61);
            if (dark && Rect(x + y * .31f, y, .67f, .16f, .77f, .215f)) return Hex(0x91A5FF);
            return wall;
        }

        private static Color GremlinPixel(int pose, float x, float y)
        {
            float h = pose == 0 ? -.10f : 0;
            if (pose == 4 && (Oval(x, y, .18f, .63f, .10f, .045f) || Oval(x, y, .82f, .65f, .10f, .045f)))
                return Hex(0x88BA75);
            if (y > .65f + h && y < .86f + h &&
                (Mathf.Abs(x - .22f) < (.86f + h - y) * .59f || Mathf.Abs(x - .78f) < (.86f + h - y) * .59f))
                return Hex(0x82B16B);
            float stride = pose == 3 ? .10f : 0;
            if (Oval(x, y, .31f - stride, .14f, .14f, .065f) || Oval(x, y, .69f + stride, .14f, .14f, .065f))
                return Hex(pose >= 2 ? 0xF5CE84 : 0x6D975C);
            if (Oval(x, y, .5f, .32f + h * .3f, .23f, .20f)) return Hex(0x414467);
            if (!Oval(x, y, .50f, .57f + h, .30f, .22f)) return Color.clear;
            if (Oval(x, y, .38f, .61f + h, .031f, pose == 0 ? .012f : .043f) ||
                Oval(x, y, .62f, .61f + h, .031f, pose == 0 ? .012f : .043f))
                return Hex(0x262D40);
            if (Oval(x, y, .50f, .50f + h, .07f, pose == 4 ? .040f : .014f)) return Hex(0x375849);
            if (Oval(x, y, .30f, .53f + h, .037f, .02f) || Oval(x, y, .70f, .53f + h, .037f, .02f))
                return Hex(0xE7A083);
            return Hex(pose == 0 ? 0x92AC82 : 0xACCE82);
        }

        private static bool Oval(float x, float y, float cx, float cy, float rx, float ry) =>
            Mathf.Pow((x - cx) / rx, 2) + Mathf.Pow((y - cy) / ry, 2) <= 1;

        private static bool Rect(float x, float y, float x0, float y0, float x1, float y1) =>
            x >= x0 && x <= x1 && y >= y0 && y <= y1;

        private static Color Hex(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        private static void PaintSprite(string name, int width, int height, Func<float, float, Color> paint)
        {
            var path = Placeholder + "/" + name + ".png";
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = paint((x + .5f) / width, (y + .5f) / height);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static Sprite Art(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(Placeholder + "/" + name + ".png");

        private static ChestSlotView AuthorChest()
        {
            var root = Box(null, "ChestSlot", 0, 0, 1, 1);
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = PanelColor;
            var tap = root.gameObject.AddComponent<Button>();
            tap.targetGraphic = bg;
            tap.transition = Selectable.Transition.None;
            var glow = Image(root, "Ready glow", .08f, .46f, .92f, .99f, new Color(.99f, .81f, .35f, .45f));
            glow.enabled = false;
            var icon = Image(root, "Chest icon", .22f, .49f, .78f, .97f, Color.white);
            icon.sprite = Art("Chest");
            icon.preserveAspect = true;
            var reward = Text(root, "Reward", "", 21, .02f, .13f, .98f, .45f, White);
            var status = Text(root, "Status", "", 21, .02f, .38f, .98f, .56f, Accent);
            Image(root, "Progress track", .09f, .055f, .91f, .11f, Navy);
            var progress = Image(root, "Progress fill", .09f, .055f, .91f, .11f, Accent);
            progress.sprite = Art("Solid");
            progress.type = UnityEngine.UI.Image.Type.Filled;
            progress.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            progress.fillAmount = 0;
            var view = root.gameObject.AddComponent<ChestSlotView>();
            Bind(view, "tap", tap, "icon", icon, "glow", glow, "status", status, "reward", reward, "progress", progress);
            var so = new SerializedObject(view);
            so.FindProperty("lockedColor").colorValue = Hex(0x828395);
            so.FindProperty("activeColor").colorValue = Color.white;
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(view, Prefabs + "/UI/ChestSlot.prefab");
        }

        private static ParticleSystem AuthorParticles(string name, string art, bool isBird, Camera camera)
        {
            var obj = new GameObject(name, typeof(ParticleSystem));
            obj.transform.position = camera.transform.position + new Vector3(isBird ? -3.2f : 0f, 1.5f, 8f);
            obj.transform.rotation = Quaternion.Euler(0, isBird ? 90 : 0, 0);
            var particles = obj.GetComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            main.startSize = isBird ? .35f : .12f;
            main.startLifetime = isBird ? 3.8f : 1.2f;
            main.startSpeed = isBird ? 1.7f : 2.8f;
            main.gravityModifier = isBird ? 0 : .4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = isBird ? Color.white : new ParticleSystem.MinMaxGradient(Hex(0xFFC46B), Hex(0xC1F99C));
            var emission = particles.emission;
            emission.rateOverTime = isBird ? 1.2f : 0;
            var shape = particles.shape;
            shape.shapeType = isBird ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
            shape.angle = 7;
            shape.radius = .22f;
            var materialPath = Placeholder + "/" + art + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.mainTexture = Art(art).texture;
            EditorUtility.SetDirty(material);
            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 5;
            var prefab = SavePrefab(particles, Prefabs + "/UI/" + name + ".prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
            return instance.GetComponent<ParticleSystem>();
        }

        private static WorldStageController BuildWorld(RectTransform body, Camera camera)
        {
            var world = Box(body, "WorldView", .035f, .405f, .965f, .915f);
            var layers = new CanvasGroup[StageNames.Length];
            RectTransform grass = null;
            for (int i = 0; i < layers.Length; i++)
            {
                var backdrop = Image(world, "Stage " + i + " " + StageNames[i], 0, 0, 1, 1, Color.white);
                backdrop.sprite = Art("World " + i);
                layers[i] = backdrop.gameObject.AddComponent<CanvasGroup>();
                layers[i].alpha = i == 0 ? 1 : 0;
                backdrop.gameObject.SetActive(i == 0);
                if (i == 3)
                {
                    var grassImage = Image(backdrop.rectTransform, "Growing grass", .21f, .10f, .79f, .31f, Color.white);
                    grassImage.sprite = Art("Grass");
                    grass = grassImage.rectTransform;
                }
                if (i == 4)
                    Image(backdrop.rectTransform, "Sun glow", 0, 0, 1, 1, new Color(1f, .66f, .30f, .10f));
            }
            var actor = Box(world, "GremlinView", .25f, .12f, .75f, .70f);
            var character = Image(actor, "Base body", 0, 0, 1, 1, Color.white);
            character.sprite = Art("Gremlin 0");
            character.preserveAspect = true;
            var head = Image(actor, "Head", 0, 0, 1, 1, Color.clear);
            var face = Image(actor, "Face", 0, 0, 1, 1, Color.clear);
            var clothing = Image(actor, "Body", 0, 0, 1, 1, Color.clear);
            var feet = Image(actor, "Feet", 0, 0, 1, 1, Color.clear);
            var gremlin = actor.gameObject.AddComponent<GremlinView>();
            var poses = new Sprite[layers.Length];
            for (int i = 0; i < poses.Length; i++) poses[i] = Art("Gremlin " + i);
            Bind(gremlin, "body", character, "head", head, "face", face, "clothing", clothing, "feet", feet, "poses", poses);

            var banner = Text(body, "Stage banner", "Chronically Online", 35, .04f, .357f, .96f, .405f, Accent);
            var chestPrefab = AuthorChest();
            var row = Box(body, "Chest slots", .04f, .074f, .96f, .155f);
            var chests = new ChestSlotView[4];
            for (int i = 0; i < chests.Length; i++)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(chestPrefab.gameObject, row);
                instance.name = "Chest " + (i + 1);
                var rt = (RectTransform)instance.transform;
                rt.anchorMin = new Vector2(i * .255f, 0);
                rt.anchorMax = new Vector2(i * .255f + .235f, 1);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                rt.localScale = Vector3.one;
                chests[i] = instance.GetComponent<ChestSlotView>();
            }

            var controller = body.gameObject.AddComponent<WorldStageController>();
            Bind(controller, "world", world, "grass", grass, "layers", layers, "banner", banner, "gremlin", gremlin,
                "birds", AuthorParticles("Birds", "Bird", true, camera),
                "burst", AuthorParticles("Stage burst", "Spark", false, camera), "chests", chests);
            return controller;
        }

        private static void BuildHomeNavigation(RectTransform body, MissionsView missionPanel,
            LeaderboardView leaderboardPanel, out Button missions, out Button global)
        {
            var rival = Button(body, "Rival chip", "League coming soon", .23f, .155f, .77f, .19f);
            rival.interactable = false;
            rival.gameObject.SetActive(false);

            var nav = Box(body, "Bottom navigation", .04f, .012f, .96f, .065f);
            var home = Button(nav, "Home", "Home", 0, 0, .19f, 1);
            var league = Button(nav, "League", "League", .20f, 0, .39f, 1);
            var wardrobe = Button(nav, "Wardrobe", "Wardrobe", .40f, 0, .59f, 1);
            missions = Button(nav, "Missions", "Missions", .60f, 0, .79f, 1);
            var vault = Button(nav, "Vault", "Vault", .80f, 0, 1, 1);
            foreach (var button in new[] { home, league, wardrobe, missions, vault })
                button.GetComponentInChildren<TMP_Text>().fontSize = 26;
            var panels = new GameObject[3];
            string[] names = { "League", "Wardrobe", "Vault" };
            global = null;
            for (int i = 0; i < names.Length; i++)
            {
                var popup = Popup(body, names[i] + " placeholder", names[i], out var close);
                Text(popup, "Coming soon", "Coming in the next update", 37, .07f, .53f, .93f, .68f, White);
                if (i == 0) global = Button(popup, "Global today", "Global today", .20f, .35f, .80f, .46f);
                UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(close.onClick, popup.gameObject.SetActive, false);
                if (i == 0) UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(global.onClick, popup.gameObject.SetActive, false);
                popup.gameObject.SetActive(false);
                popup.SetSiblingIndex(nav.GetSiblingIndex());
                panels[i] = popup.gameObject;
            }
            Bind(nav.gameObject.AddComponent<HomeNavigation>(), "home", home, "league", league,
                "wardrobe", wardrobe, "missions", missions, "vault", vault, "panels", panels,
                "missionsPanel", missionPanel.gameObject, "leaderboardPanel", leaderboardPanel.gameObject);
        }
    }
}
