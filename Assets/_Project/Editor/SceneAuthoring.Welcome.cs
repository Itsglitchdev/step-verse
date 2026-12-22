using System;
using System.IO;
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
        private static UiTheme welcomeTheme;
        private const string Kit = Prefabs + "/UI/Kit";

        /// <summary>Bakes the two scenes that expose linked-account access.</summary>
        public static void BuildAccountScenes()
        {
            BuildWelcomeOnly();
            ApplyWoodlandHomeTheme();
        }

        [MenuItem("StepVerse/Build Welcome UI")]
        public static void BuildWelcomeOnly()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            font = TMP_Settings.defaultFontAsset;
            AuthorWelcomeKit();
            var boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            BuildBoot(AssetDatabase.LoadAssetAtPath<GameServices>(Prefabs + "/GameServices.prefab"));
            if (!EditorSceneManager.SaveScene(boot, TouchGrassWelcomePath)) throw new InvalidOperationException("Could not save the Touch Grass Welcome scene.");
            AssetDatabase.SaveAssets();
            WriteHierarchy();
            if (!Application.isBatchMode) EditorSceneManager.OpenScene(TouchGrassWelcomePath);
            Debug.Log("STEPVERSE_WELCOME_SCENES_SAVED");
        }

        private static void AuthorWelcomeKit()
        {
            Directory.CreateDirectory(Kit);
            AssetDatabase.Refresh();
            string path = Project + "/ScriptableObjects/UiTheme.asset";
            welcomeTheme = AssetDatabase.LoadAssetAtPath<UiTheme>(path);
            if (welcomeTheme == null)
            {
                welcomeTheme = ScriptableObject.CreateInstance<UiTheme>();
                AssetDatabase.CreateAsset(welcomeTheme, path);
            }
            var theme = new SerializedObject(welcomeTheme);
            theme.FindProperty("font").objectReferenceValue = font;
            theme.ApplyModifiedPropertiesWithoutUndo();
            PaintSprite("Welcome rounded", 128, 128, (x,y) =>
            {
                float r = welcomeTheme.CornerRadius / 128f;
                float dx = Mathf.Max(Mathf.Abs(x-.5f)-(.5f-r),0);
                float dy = Mathf.Max(Mathf.Abs(y-.5f)-(.5f-r),0);
                return dx*dx+dy*dy <= r*r ? Color.white : Color.clear;
            });
            var importer = (TextureImporter)AssetImporter.GetAtPath(Placeholder + "/Welcome rounded.png");
            importer.spriteBorder = Vector4.one * welcomeTheme.CornerRadius;
            importer.SaveAndReimport();
            foreach(var name in new[] {"PrimaryButton","SecondaryButton","IconButton","ColorSwatch"})
            {
                var button = Button(null,name,name,0,0,1,1);
                StyleButton(button, name == "PrimaryButton");
                SavePrefab(button,Kit+"/"+name+".prefab");
            }
            var input = Field(null,"NameInputField",0,0,1,1,12);
            input.image.sprite = Art("Welcome rounded");
            input.image.type = UnityEngine.UI.Image.Type.Sliced;
            input.image.color = welcomeTheme.Parchment;
            input.textComponent.color = welcomeTheme.Ink;
            var placeholder = Text(input.textViewport, "Placeholder", "Your name", welcomeTheme.BodySize, 0,0,1,1,welcomeTheme.Muted);
            input.placeholder = placeholder;
            SavePrefab(input, Kit+"/NameInputField.prefab");
            var root = Image(null,"ScreenRoot",0,0,1,1,welcomeTheme.Background);
            var safe = Box(root.rectTransform,"Safe area",0,0,1,1);
            Bind(safe.gameObject.AddComponent<SafeAreaFitter>(),"root",safe);
            SavePrefab(root,Kit+"/ScreenRoot.prefab");
        }

        private static void StyleButton(Button button, bool primary)
        {
            button.image.sprite = Art("Welcome rounded");
            button.image.type = UnityEngine.UI.Image.Type.Sliced;
            button.image.color = primary ? welcomeTheme.Primary : welcomeTheme.Parchment;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.color = primary ? Color.white : welcomeTheme.Ink;
            label.fontSize = welcomeTheme.BodySize;
            label.fontStyle = FontStyles.Bold;
            var shadows = button.GetComponent<Shadow>() ?? button.gameObject.AddComponent<Shadow>();
            shadows.effectColor = new Color(.12f,.09f,.035f,.35f);
            shadows.effectDistance = new Vector2(0,-5);
            var feedback = button.GetComponent<ThemeButton>() ?? button.gameObject.AddComponent<ThemeButton>();
            Bind(feedback,"theme",welcomeTheme,"button",button);
        }

        private static T KitItem<T>(string name, Transform parent, string label, float x0,float y0,float x1,float y1) where T:Component
        {
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Kit+"/"+name+".prefab"),parent);
            obj.name = label;
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = new Vector2(x0,y0); rect.anchorMax = new Vector2(x1,y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return obj.GetComponent<T>();
        }

        private const string WelcomeArt = Project + "/Art/Welcome/";
        private const string ContinueLabel = "Continue";

        private static Sprite WelcomeSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(WelcomeArt + name + ".png");

        private static void ImportWelcomeArtwork()
        {
            foreach (var name in new[] { "Cabin", "Gremlin", "Touch Grass sign", "Name parchment" })
            {
                string path = WelcomeArt + name + ".png";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.textureType == TextureImporterType.Sprite) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }

        private static void BuildWelcome(GameServices prefab)
        {
            if (welcomeTheme == null) AuthorWelcomeKit();
            ImportWelcomeArtwork();
            var root = SceneRoot();
            var services = ((GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject)).GetComponent<GameServices>();
            var fade = root.gameObject.AddComponent<CanvasGroup>();

            var background = Image(root, "Illustrated cabin", 0, 0, 1, 1, Color.white);
            background.sprite = WelcomeSprite("Cabin");
            var cover = background.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = background.sprite.rect.width / background.sprite.rect.height;

            var titleBoard = Image(root, "Touch Grass title", .085f, .768f, .915f, .961f, Color.white);
            titleBoard.sprite = WelcomeSprite("Touch Grass sign");
            titleBoard.preserveAspect = true;
            var actor = Image(root, "Welcome gremlin", .045f, .331f, .875f, .746f, Color.white);
            actor.sprite = WelcomeSprite("Gremlin");
            actor.preserveAspect = true;
            var taglineBacking = Image(root, "Tagline backing", .105f, .352f, .895f, .400f, HomeInk);
            Round(taglineBacking, HomeInk);
            Text(taglineBacking.transform, "Tagline", "Every step pulls him outside.", 43,
                .025f, 0, .975f, 1, Hex(0xFFF5D9)).fontStyle = FontStyles.Bold;

            var welcome = Image(root, "Welcome form", .046f, .048f, .954f, .334f, Color.white);
            welcome.sprite = WelcomeSprite("Name parchment");
            var heading = Text(welcome.transform, "Name heading", "Choose your name", 52, .05f, .78f, .95f, .96f, HomeInk);
            heading.fontStyle = FontStyles.Bold;
            heading.characterSpacing = -.5f;

            var inputEdge = Image(welcome.transform, "Input border", .09f, .54f, .91f, .77f, Hex(0x95764C));
            Round(inputEdge, Hex(0x95764C));
            var input = KitItem<TMP_InputField>("NameInputField", welcome.transform, "Handle", .095f, .551f, .905f, .759f);
            input.image.color = Hex(0xFFFAEB);
            input.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            input.textComponent.fontSize = 45;
            var placeholder = (TMP_Text)input.placeholder;
            placeholder.text = "Your name";
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            placeholder.color = Hex(0x716149);
            placeholder.fontSize = 42;

            var preview = Text(welcome.transform, "Handle preview", "", 29, .07f, .431f, .93f, .54f, HomeInk);
            var enter = KitItem<Button>("PrimaryButton", welcome.transform, "Enter Lobby", .15f, .193f, .85f, .421f);
            enter.image.color = Hex(0x456820);
            var buttonColors = enter.colors;
            buttonColors.disabledColor = Hex(0xBDBBA1);
            enter.colors = buttonColors;
            var enterLabel = enter.GetComponentInChildren<TMP_Text>();
            enterLabel.text = ContinueLabel;
            enterLabel.fontSize = 51;
            var status = Text(welcome.transform, "Sign-in status", "", 29, .06f, .018f, .94f, .18f, Hex(0x703721));
            status.enableAutoSizing = true;
            status.fontSizeMin = 21;
            status.fontSizeMax = 29;

            var retry = KitItem<Button>("SecondaryButton", root, "Retry", .62f, .008f, .94f, .054f);
            retry.GetComponentInChildren<TMP_Text>().text = "Retry";
            retry.gameObject.SetActive(false);
            var splash = Box(root, "Returning splash", .14f, .11f, .86f, .215f);
            var splashPaper = Image(splash, "Splash parchment", 0, 0, 1, 1, HomePaper);
            Round(splashPaper, HomePaper);
            Text(splash, "Returning message", "Welcome back", 42, .05f, .37f, .95f, .94f, HomeInk);
            var loadingBar = Image(splash, "Loading bar", .20f, .21f, .80f, .28f, HomeMoss);
            Round(loadingBar, HomeMoss);
            splash.gameObject.SetActive(false);
            var mockMode = Text(root, "Mock mode notice", "MOCK · local only", 25, .08f, .008f, .55f, .039f, HomePaper,
                TextAlignmentOptions.Left);
            mockMode.gameObject.SetActive(false);
            var accountForm = BuildAccountForm(root, "Linked sign-in form", "Sign in", "Sign in");
            Bind(root.gameObject.AddComponent<BootView>(), "services", services, "theme", welcomeTheme, "handleInput", input,
                "enter", enter, "retry", retry, "welcome", welcome.gameObject, "splash", splash.gameObject, "status", status,
                "accountForm", accountForm,
                "preview", preview, "enterLabel", enterLabel, "gremlin", actor.rectTransform, "fade", fade, "mockMode", mockMode);
        }

        private static void StyleGear(Button open, Transform top)
        {
            if (welcomeTheme == null) AuthorWelcomeKit();
            var rect=(RectTransform)open.transform;
            rect.SetParent(top,false);
            rect.anchorMin=new Vector2(.91f,.12f); rect.anchorMax=new Vector2(1,.93f); rect.offsetMin=rect.offsetMax=Vector2.zero;
            open.name="Settings gear";
            StyleButton(open,false);
            open.GetComponentInChildren<TMP_Text>().text="⚙";
            open.GetComponentInChildren<TMP_Text>().fontSize=welcomeTheme.BodySize;
        }

        private static void StyleSettings(GameObject panel)
        {
            var image=panel.GetComponent<Image>(); image.color=welcomeTheme.Parchment;
            image.sprite=Art("Welcome rounded"); image.type=UnityEngine.UI.Image.Type.Sliced;
            foreach(var label in panel.GetComponentsInChildren<TMP_Text>(true)) label.color=welcomeTheme.Ink;
            foreach(var button in panel.GetComponentsInChildren<Button>(true)) StyleButton(button,true);
        }
    }
}