using System.IO;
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
        private static readonly Color JourneyPanel = Hex(0x29224E);

        private static NextStopJourneyView BuildJourney(RectTransform root, Sprite[] portraits, Sprite platform)
        {
            var view = root.gameObject.AddComponent<NextStopJourneyView>();
            var content = Image(root, "Journey", 0, 0, 1, 1, Midnight);
            var location1 = ImportNextStopSprite("Corner store story");
            var location2 = ImportNextStopSprite("Rooftop");
            var interior = ImportNextStopSprite("Corner store interior");
            var art = Image(content.transform, "Story illustration", 0, 0, 1, 1, Color.white);
            art.sprite = location1;
            var crop = art.gameObject.AddComponent<AspectRatioFitter>();
            crop.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            crop.aspectRatio = location1.rect.width / location1.rect.height;
            art.raycastTarget = true;
            var swipe = art.gameObject.AddComponent<StoryPageSwipe>();
            var rainLayer = BuildAtmosphere(content.transform, true, 36, out var rainDrops);
            var lightLayer = BuildAtmosphere(content.transform, false, 15, out var driftingLights);
            var travelerPath = NextStopArt + "Journey travelers.png";
            ImportNextStopSheet(travelerPath, TravelerNames);
            var travelerAssets = AssetDatabase.LoadAllAssetsAtPath(travelerPath).OfType<Sprite>().ToArray();
            var poses = TravelerNames.Select(name => travelerAssets.Single(sprite => sprite.name == name)).ToArray();
            var traveler = Image(content.transform, "Story traveler", -.035f, .17f, .64f, .69f, Color.white);
            traveler.sprite = poses[0];
            traveler.preserveAspect = true;

            const string iconPath = NextStopArt + "Journey icons.png";
            ImportNextStopSheet(iconPath, new[] { "Coin", "Trophy", "Gear" });
            var icons = AssetDatabase.LoadAllAssetsAtPath(iconPath).OfType<Sprite>().ToArray();
            var hud = ImportJourneyHud();
            var toolbar = Box(content.transform, "Toolbar", .025f, .91f, .975f, .988f);
            var profileButton = JourneyHudButton(toolbar, "Avatar", hud[0], .006f, .143f);
            const string avatarPath = NextStopArt + "Traveler avatars.png";
            ImportNextStopSheet(avatarPath, TravelerNames);
            var avatarAssets = AssetDatabase.LoadAllAssetsAtPath(avatarPath).OfType<Sprite>().ToArray();
            var avatarPortraits = TravelerNames.Select(name => avatarAssets.Single(sprite => sprite.name == name)).ToArray();
            var avatar = Image(profileButton.transform, "Portrait", .12f, .10f, .88f, .9f, Color.white);
            avatar.sprite = avatarPortraits[0];
            avatar.preserveAspect = true;

            var coinCapsule = Image(toolbar, "Coin capsule", .16f, .08f, .429f, .92f, Color.white);
            coinCapsule.sprite = hud[1];
            PutIcon(coinCapsule.transform, "Coin icon", icons.Single(icon => icon.name == "Coin"), .035f, .06f, .39f, .94f);
            var coins = Text(coinCapsule.transform, "Coins", "0", 47, .39f, .12f, .83f, .88f, Cream);
            coins.fontStyle = FontStyles.Bold;
            coins.enableAutoSizing = true;
            coins.fontSizeMin = 20; coins.fontSizeMax = 47;

            var streakCapsule = Image(toolbar, "Streak capsule", .447f, .08f, .714f, .92f, Color.white);
            streakCapsule.sprite = hud[1];
            var flame = PutIcon(streakCapsule.transform, "Streak flame", hud[3], .055f, .08f, .39f, .92f);
            flame.gameObject.AddComponent<StreakFlameMotion>();
            var streak = Text(streakCapsule.transform, "Streak", "0", 47, .40f, .12f, .83f, .88f, Cream);
            streak.fontStyle = FontStyles.Bold;
            var board = JourneyHudButton(toolbar, "Leaderboard", hud[0], .728f, .854f);
            PutIcon(board.transform, "Rank icon", icons.Single(icon => icon.name == "Trophy"), .15f, .15f, .85f, .85f);
            var preferences = JourneyHudButton(toolbar, "Settings", hud[0], .867f, .993f);
            PutIcon(preferences.transform, "Gear icon", icons.Single(icon => icon.name == "Gear"), .15f, .15f, .85f, .85f);

            var goal = Image(content.transform, "Step circle", .39f, .837f, .61f, .837f, Color.white);
            goal.sprite = hud[2];
            var ratio = goal.gameObject.AddComponent<AspectRatioFitter>();
            ratio.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            ratio.aspectRatio = 1;
            var rim = Image(goal.transform, "Remaining track", .105f, .105f, .895f, .895f, Hex(0x615B78));
            rim.sprite = SharedJourneyRing();
            var track = Image(goal.transform, "Progress ring", .105f, .105f, .895f, .895f, Gold);
            track.sprite = SharedJourneyRing();
            track.type = UnityEngine.UI.Image.Type.Filled;
            track.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            track.fillOrigin = 2;
            track.fillAmount = 0;
            PutIcon(goal.transform, "Walking shoe", ImportNextStopSprite("Walking shoe"), .20f, .55f, .80f, .91f);
            var steps = Text(goal.transform, "Steps", "0 / 10,000", 28, .065f, .30f, .935f, .56f, Cream);
            steps.enableAutoSizing = true; steps.fontSizeMin = 16; steps.fontSizeMax = 28;
            steps.textWrappingMode = TextWrappingModes.NoWrap;
            steps.fontStyle = FontStyles.Bold;
            Text(goal.transform, "Steps label", "steps", 27, .12f, .15f, .88f, .30f, Cream);
            var source = Text(content.transform, "Source", "Counting steps", 21, .20f, .747f, .80f, .769f, Cream);
            var debugOpen = Button(goal.transform, "Debug", "", 0, 0, 1, 1);
            debugOpen.image.color = Color.clear;
            debugOpen.transition = Selectable.Transition.None;

            var card = Image(content.transform, "Story card", .012f, .009f, .988f, .287f, Color.white);
            card.sprite = ImportNextStopSprite("Story page panel");
            card.raycastTarget = true;
            var narrationGroup = card.gameObject.AddComponent<CanvasGroup>();
            var panelSwipe = card.gameObject.AddComponent<StoryPageSwipe>();

            var title = Text(card.transform, "Story title", "The Corner Store", 58, .10f, .73f, .90f, .935f, Cream);
            title.fontStyle = FontStyles.Bold;
            var line = Image(card.transform, "Story divider", .29f, .695f, .71f, .701f, Gold);
            line.raycastTarget = false;
            var storyText = Text(card.transform, "Story text", "", 42, .105f, .31f, .905f, .68f, Cream,
                TextAlignmentOptions.MidlineLeft);
            storyText.enableAutoSizing = true; storyText.fontSizeMin = 30; storyText.fontSizeMax = 42;
            var cornerChoices = Box(card.transform, "Corner Store choice", .105f, .325f, .905f, .535f);
            var chooseCompany = JourneyButton(cornerChoices, "Offer company", "Offer company", 0, .10f, .485f, .90f);
            var chooseWarmDrink = JourneyButton(cornerChoices, "Bring a warm drink", "Bring a warm drink", .515f, .10f, 1, .90f);
            cornerChoices.gameObject.SetActive(false);
            var pageLabel = Text(card.transform, "Page", "1 / 12", 35, .37f, .175f, .63f, .31f, Cream);
            var previous = PageArrow(card.transform, "Previous page", -1, .26f, .175f, .37f, .31f);
            var next = PageArrow(card.transform, "Next page", 1, .63f, .175f, .74f, .31f);
            var nextGate = Text(card.transform, "Next gate", "Next page at 1,000 steps", 28, .23f, .065f, .85f, .173f, Cream);
            var lockIcon = Box(card.transform, "Page lock", .359f, .083f, .389f, .148f);
            var loop = Image(lockIcon, "Lock shackle", .14f, .35f, .86f, 1, Gold);
            loop.sprite = SharedJourneyRing();
            loop.preserveAspect = true;
            Round(Image(lockIcon, "Lock body", .08f, .02f, .92f, .61f, Gold), Gold);
            Image(lockIcon, "Keyhole", .43f, .19f, .57f, .39f, Midnight);


            var profileView = BuildJourneyProfile(content.transform, hud, icons, platform);

            var ranking = BuildJourneyLeaderboard(content.transform, hud[0], out var filters, out var closeBoard);
            var settings = JourneyModal(content.transform, "Settings overlay", "Settings panel", .19f, .81f);
            Text(settings.transform, "Settings title", "Settings", 62, .1f, .82f, .90f, .96f, Cream).fontStyle = FontStyles.Bold;
            var closeSettings = JourneyClose(settings.transform, "Close settings", hud[0], .875f);
            UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(closeBoard.onClick, ranking.gameObject.SetActive, false);
            UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(closeSettings.onClick, settings.transform.parent.gameObject.SetActive, false);
            var music = JourneyToggle(settings.transform, "Music", .60f, .77f);
            var sound = JourneyToggle(settings.transform, "Sound", .43f, .60f);
            var vibration = JourneyToggle(settings.transform, "Vibration", .26f, .43f);
            var link = JourneyButton(settings.transform, "Link account", "Link Account", .10f, .17f, .55f, .25f);
            StyleJourneyAction(link);
            BuildJourneySettingIcon(Box(link.transform, "Link icon", .10f, .50f, .21f, .50f), "Link");
            var linkLabel = link.GetComponentInChildren<TMP_Text>();
            Place(linkLabel.transform, .22f, 0, .96f, 1);
            linkLabel.fontSizeMax = 37;
            linkLabel.textWrappingMode = TextWrappingModes.NoWrap;
            var signIn = JourneyButton(settings.transform, "Sign in", "Sign In", .57f, .17f, .90f, .25f);
            StyleJourneyAction(signIn);
            var health = JourneyButton(settings.transform, "Health Connect settings", "Health Connect", .10f, .091f, .56f, .158f);
            var signOut = JourneyButton(settings.transform, "Sign out", "Sign Out", .58f, .091f, .90f, .158f);
            signOut.gameObject.SetActive(false);
            var signOutCard = JourneyModal(content.transform, "Sign out confirmation", "Sign out panel", .35f, .65f);
            Text(signOutCard.transform, "Sign out title", "Sign out?", 56, .12f, .72f, .88f, .96f, Cream);
            Text(signOutCard.transform, "Sign out details", "Your synced journey stays with your account.", 38, .12f, .33f, .88f, .72f, Cream);
            var cancelSignOut = JourneyButton(signOutCard.transform, "Cancel sign out", "Cancel", .10f, .10f, .48f, .28f);
            var confirmSignOut = JourneyButton(signOutCard.transform, "Confirm sign out", "Sign Out", .52f, .10f, .90f, .28f);
            var signOutPanel = signOutCard.transform.parent.gameObject;
            signOutPanel.SetActive(false);
            StyleJourneyAction(health);
            var cloud = Text(settings.transform, "Cloud status", "", 26, .08f, .03f, .92f, .135f, Cream);
            cloud.enableAutoSizing = true;
            cloud.fontSizeMin = 18;
            cloud.fontSizeMax = 26;
            var signInForm = BuildJourneyRestoreForm(content.transform, "Journey sign in", hud[0]);
            var retry = JourneyButton(settings.transform, "Retry cloud save", "Retry Save", .64f, .025f, .91f, .088f);
            Place(cloud.transform, .08f, .02f, .62f, .086f);
            retry.gameObject.SetActive(false);
            var account = BuildAccountForm(content.transform, "Journey link account", "Link Account", "Link");
            ConfigureConfirmation(account);
            StyleJourneyAccountForm(account, hud[0]);

            var recap = JourneyModal(content.transform, "Walk recap", "Walk recap panel", .28f, .72f);
            Text(recap.transform, "Walk recap title", "While you were walking", 51, .08f, .74f, .92f, .95f, Cream).fontStyle = FontStyles.Bold;
            var details = Text(recap.transform, "Walk recap details", "", 45, .09f, .25f, .91f, .73f, Cream);
            var dismissRecap = JourneyButton(recap.transform, "Close walk recap", "Continue", .23f, .08f, .77f, .21f);
            StyleJourneyAction(dismissRecap);
            var recapOverlay = recap.transform.parent.gameObject;
            recapOverlay.SetActive(false);

            var returning = JourneyModal(content.transform, "Story return", "Story return panel", .31f, .69f);
            var returnTitle = Text(returning.transform, "Story return title", "Your train’s still here.", 53, .08f, .71f, .92f, .93f, Cream);
            returnTitle.fontStyle = FontStyles.Bold;
            var returningDetails = Text(returning.transform, "Story return details", "", 43, .10f, .30f, .90f, .71f, Cream);
            var dismissReturn = JourneyButton(returning.transform, "Continue reading", "Continue reading", .20f, .095f, .80f, .27f);
            StyleJourneyAction(dismissReturn);
            var storyReturn = returning.transform.parent.gameObject;
            storyReturn.SetActive(false);

            var debug = JourneyPlate(content.transform, "Debug panel", .12f, .34f, .88f, .61f);
            Text(debug.transform, "Debug title", "Simulated steps", 45, .03f, .74f, .82f, .97f, Cream);
            var debugClose = JourneyButton(debug.transform, "Close debug", "X", .83f, .76f, .96f, .96f);
            var add = JourneyButton(debug.transform, "Add 500 steps", "+500 steps", .09f, .43f, .91f, .69f);
            var day = JourneyButton(debug.transform, "Advance day", "Advance day", .09f, .10f, .91f, .36f);
            var effects = content.gameObject.AddComponent<AudioSource>();
            effects.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Project + "/Audio/PixelTick.wav");
            effects.playOnAwake = false;
            var audio = content.gameObject.AddComponent<AudioSource>();
            audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Project + "/Audio/Woodland loop.wav");
            audio.playOnAwake = false;
            audio.loop = true; audio.volume = .17f;
            Bind(view, "content", content.gameObject, "profile", profileView.gameObject, "profileView", profileView, "leaderboard", ranking.gameObject,
                "settings", settings.transform.parent.gameObject, "debug", debug.gameObject, "avatar", avatar, "storyArt", art, "ring", track,
                "portraits", portraits, "avatarPortraits", avatarPortraits, "locations", new[] { location1, location2, platform, platform, location2, location1, platform, interior, interior, location2 },
                "rainLayer", rainLayer, "rainDrops", rainDrops, "lightLayer", lightLayer, "driftingLights", driftingLights, "cornerInterior", interior, "travelerPoses", poses, "traveler", traveler, "coins", coins, "steps", steps,
                "streak", streak, "storyTitle", title, "storyText", storyText, "pageLabel", pageLabel, "nextGate", nextGate, "nextGateIcon", lockIcon.gameObject, "storyPanel", narrationGroup, "cornerChoices", cornerChoices.gameObject, "chooseCompany", chooseCompany, "chooseWarmDrink", chooseWarmDrink, "pageSwipe", swipe, "panelSwipe", panelSwipe, "source", source,
                "rankings", ranking, "accountLabel", link.GetComponentInChildren<TMP_Text>(),
                "avatarButton", profileButton, "leaderboardButton", board, "settingsButton", preferences,
                "previous", previous, "next", next, "debugOpen", debugOpen, "debugAdd", add, "debugDay", day, "link", link,
                "periodButtons", filters, "closeButtons", new[] { debugClose },
                "sound", sound, "music", music, "vibration", vibration, "effects", effects, "soundtrack", audio, "accountForm", account, "signInForm", signInForm, "signIn", signIn, "cloudStatus", cloud, "retryCloudSave", retry, "healthSettings", health, "signOut", signOut, "signOutPanel", signOutPanel, "cancelSignOut", cancelSignOut, "confirmSignOut", confirmSignOut, "walkRecap", recapOverlay, "recapDetails", details, "dismissRecap", dismissRecap, "storyReturn", storyReturn, "storyReturnDetails", returningDetails, "storyReturnTitle", returnTitle, "storyReturnAction", dismissReturn.GetComponentInChildren<TMP_Text>(), "dismissStoryReturn", dismissReturn,
                "stepConfig", AssetDatabase.LoadAssetAtPath<GameConfig>(Project + "/ScriptableObjects/GameConfig.asset"));
            foreach (var panel in new[] { profileView.gameObject, ranking.gameObject, settings.transform.parent.gameObject, debug.gameObject, content.gameObject })
                panel.SetActive(false);
            return view;
        }

        private static AccountFormView BuildJourneyRestoreForm(Transform parent, string name, Sprite frame)
        {
            var form = BuildAccountForm(parent, name, "Restore Journey", "Restore");
            StyleJourneyAccountForm(form, frame);
            var card = form.transform.Find("Account parchment");
            Place(card.Find("Submit account"), .19f, .25f, .53f, .36f);
            var forgot = JourneyButton(card, "Forgot password", "Forgot Password", .55f, .25f, .83f, .36f);
            Bind(form, "forgotPassword", forgot);
            return form;
        }

        private static void StyleJourneyAccountForm(AccountFormView form, Sprite frame)
        {
            var accountCard = form.transform.Find("Account parchment");
            StyleJourneyPassport(accountCard.GetComponent<Image>());
            foreach (var label in accountCard.GetComponentsInChildren<TMP_Text>(true))
                if (label.gameObject.name == "Heading" || label.gameObject.name == "Account status") label.color = Cream;
            StyleJourneyAction(accountCard.Find("Submit account").GetComponent<Button>());
            var accountClose = accountCard.Find("Close account form").GetComponent<Button>();
            StyleJourneyClose(accountClose, frame);
        }

        private static JourneyProfileView BuildJourneyProfile(Transform parent, Sprite[] hud, Sprite[] icons, Sprite platform)
        {
            var shade = Image(parent, "Profile", 0, 0, 1, 1, new Color(.035f, .023f, .08f, .65f));
            shade.raycastTarget = true;
            var card = Image(shade.transform, "Passport panel", .045f, .16f, .955f, .84f, Color.white);
            StyleJourneyPassport(card);
            card.raycastTarget = true;
            Text(card.transform, "Profile heading", "PROFILE", 63, .13f, .865f, .87f, .97f, Cream).fontStyle = FontStyles.Bold;
            var close = JourneyHudButton(card.transform, "Close profile", hud[0], .83f, .96f);
            Place(close.transform, .83f, .91f, .96f, .91f);
            var cross = close.GetComponentInChildren<TMP_Text>();
            cross.text = "X";
            cross.color = Gold;
            cross.fontSize = 53;

            var frame = Image(card.transform, "Avatar frame", .285f, .574f, .715f, .574f, Color.white);
            frame.sprite = hud[0];
            Place(frame.transform, .285f, .715f, .715f, .715f);
            Square(frame.rectTransform);
            var photoBackground = Image(frame.transform, "Portrait backdrop", .12f, .12f, .88f, .88f, Color.white);
            photoBackground.sprite = platform;
            var portrait = Image(frame.transform, "Profile traveler", .13f, .135f, .87f, .885f, Color.white);
            portrait.preserveAspect = true;

            var handle = Text(card.transform, "Profile handle", "", 57, .075f, .493f, .925f, .572f, Cream);
            handle.enableAutoSizing = true;
            handle.fontSizeMin = 27;
            handle.fontSizeMax = 57;
            handle.textWrappingMode = TextWrappingModes.NoWrap;
            handle.fontStyle = FontStyles.Bold;
            var reservation = Text(card.transform, "Handle status", "Handle reservation pending", 21, .08f, .458f, .92f, .495f, Teal);
            reservation.gameObject.SetActive(false);

            var badge = Image(card.transform, "Level badge", .32f, .387f, .68f, .458f, Color.white);
            Round(badge, Gold);
            var badgeFace = Image(badge.transform, "Level badge face", .018f, .095f, .982f, .905f, Midnight);
            Round(badgeFace, Midnight);
            var level = Text(badge.transform, "Profile level", "Level 0", 40, .09f, .09f, .91f, .91f, Cream);
            level.fontStyle = FontStyles.Bold;
            var barBorder = Image(card.transform, "XP border", .13f, .321f, .87f, .378f, Gold);
            RoundWelcomePill(barBorder, Gold);
            var barTrack = Image(barBorder.transform, "XP track", .015f, .12f, .985f, .88f, Hex(0x17666B));
            RoundWelcomePill(barTrack, Hex(0x17666B));
            var xpFill = Image(barTrack.transform, "XP fill", 0, 0, 1, 1, Gold);
            xpFill.sprite = Art("Welcome rounded");
            xpFill.type = UnityEngine.UI.Image.Type.Filled;
            xpFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            xpFill.fillOrigin = 0;
            xpFill.fillAmount = 0;

            var shoe = ImportNextStopSprite("Walking shoe");
            var calendar = ImportNextStopSprite("Profile calendar");
            var trophy = icons.Single(icon => icon.name == "Trophy");
            var lifetime = ProfileStat(card.transform, "Lifetime steps", "Lifetime steps", shoe, .055f, .178f, .493f, .310f);
            var today = ProfileStat(card.transform, "Today steps", "Today's steps", calendar, .507f, .178f, .945f, .310f);
            var current = ProfileStat(card.transform, "Current streak", "Current streak", hud[3], .055f, .042f, .493f, .174f);
            var longest = ProfileStat(card.transform, "Longest streak", "Longest streak", trophy, .507f, .042f, .945f, .174f);
            var view = shade.gameObject.AddComponent<JourneyProfileView>();
            Bind(view, "close", close, "portrait", portrait, "xpFill", xpFill, "handle", handle, "level", level,
                "lifetime", lifetime, "today", today, "currentStreak", current, "longestStreak", longest,
                "reservationStatus", reservation);
            return view;
        }

        private static TMP_Text ProfileStat(Transform parent, string name, string label, Sprite icon,
            float x0, float y0, float x1, float y1)
        {
            var tile = Image(parent, name, x0, y0, x1, y1, Color.white);
            Round(tile, Hex(0xB8792F));
            var face = Image(tile.transform, "Stat card face", .018f, .048f, .982f, .952f, Midnight);
            Round(face, Midnight);
            PutIcon(tile.transform, "Stat icon", icon, .07f, .16f, .29f, .84f);
            Image(tile.transform, "Divider", .31f, .16f, .319f, .84f, Gold);
            var title = Text(tile.transform, "Stat label", label, 25, .36f, .49f, .86f, .84f, Cream,
                TextAlignmentOptions.MidlineLeft);
            title.enableAutoSizing = true;
            title.fontSizeMin = 16;
            title.fontSizeMax = 25;
            var value = Text(tile.transform, name + " value", "0", 38, .36f, .15f, .91f, .49f, Cream,
                TextAlignmentOptions.MidlineRight);
            value.enableAutoSizing = true;
            value.fontSizeMin = 20;
            value.fontSizeMax = 38;
            value.textWrappingMode = TextWrappingModes.NoWrap;
            value.fontStyle = FontStyles.Bold;
            return value;
        }


        private static Button JourneyHudButton(Transform parent, string name, Sprite frame, float left, float right)
        {
            var button = Button(parent, name, "", left, .5f, right, .5f);
            Square((RectTransform)button.transform);
            button.image.sprite = frame;
            button.image.type = UnityEngine.UI.Image.Type.Simple;
            button.image.color = Color.white;
            return button;
        }

        private static Button PageArrow(Transform parent, string name, int direction, float x0, float y0, float x1, float y1)
        {
            var button = Button(parent, name, direction < 0 ? "‹" : "›", x0, y0, x1, y1);
            button.image.color = Color.clear;
            var label = button.GetComponentInChildren<TMP_Text>();
            label.color = Gold;
            label.fontSize = 66;
            label.fontStyle = FontStyles.Bold;
            return button;
        }

        private static Sprite[] ImportJourneyHud()
        {
            const string path = NextStopArt + "Brass HUD.png";
            string[] names = { "Square", "Capsule", "Medallion", "Flame" };
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            if (!names.All(name => sprites.Any(sprite => sprite.name == name)))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                var bounds = new[] {
                    new Rect(.025f, .225f, .19f, .55f),
                    new Rect(.225f, .30f, .31f, .40f),
                    new Rect(.542f, .185f, .21f, .63f),
                    new Rect(.795f, .22f, .17f, .56f)
                };
                var factories = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
                factories.Init();
                var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
                provider.InitSpriteEditorDataProvider();
                var rects = names.Select((name, index) => new SpriteRect
                {
                    name = name, alignment = SpriteAlignment.Center, spriteID = GUID.Generate(),
                    rect = new Rect(bounds[index].x * width, bounds[index].y * height,
                        bounds[index].width * width, bounds[index].height * height)
                }).ToArray();
                provider.SetSpriteRects(rects);
                provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>()
                    .SetNameFileIdPairs(rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
                provider.Apply();
                importer.SaveAndReimport();
                sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            }
            return names.Select(name => sprites.Single(sprite => sprite.name == name)).ToArray();
        }


        private static Image JourneyPlate(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            var image = Image(parent, name, x0, y0, x1, y1, JourneyPanel);
            Round(image, JourneyPanel);
            image.raycastTarget = true;
            return image;
        }

        private static CanvasGroup BuildAtmosphere(Transform parent, bool rain, int count, out RectTransform[] elements)
        {
            var layer = Box(parent, rain ? "Rain streaks" : "Drifting warm lights", 0, 0, 1, 1);
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            elements = new RectTransform[count];
            for (int i = 0; i < count; i++)
            {
                var tint = rain ? new Color(.62f, .83f, 1f, .14f + i % 4 * .045f) :
                    new Color(1f, .72f, .24f, .28f + i % 3 * .10f);
                var particle = Image(layer, rain ? $"Rain streak {i + 1}" : $"Warm light {i + 1}", 0, 0, 0, 0, tint);
                particle.raycastTarget = false;
                var rect = particle.rectTransform;
                rect.sizeDelta = rain ? new Vector2(2 + i % 2, 38 + i % 6 * 8) : Vector2.one * (3 + i % 4 * 2);
                if (rain) rect.localEulerAngles = new Vector3(0, 0, -12);
                else
                {
                    Round(particle, tint);
                    particle.raycastTarget = false;
                }
                elements[i] = rect;
            }
            layer.gameObject.SetActive(false);
            return group;
        }

        private static Button JourneyButton(Transform parent, string name, string label, float x0, float y0, float x1, float y1)
        {
            var button = Button(parent, name, label, x0, y0, x1, y1);
            RoundWelcomePill(button.image, Gold);
            var text = button.GetComponentInChildren<TMP_Text>();
            text.color = Midnight; text.fontSize = 39;
            text.enableAutoSizing = true; text.fontSizeMin = 20; text.fontSizeMax = 39;
            return button;
        }

        private static Toggle JourneyToggle(Transform parent, string label, float bottom, float top)
        {
            var row = Image(parent, label, .10f, bottom, .90f, top, Color.clear);
            Image(row.transform, "Divider", 0, 0, 1, .025f, Hex(0x493665));
            BuildJourneySettingIcon(Box(row.transform, label + " icon", .02f, .50f, .13f, .50f), label);
            Text(row.transform, "Label", label, 42, .16f, .03f, .59f, .97f, Cream, TextAlignmentOptions.MidlineLeft);

            var rim = Image(row.transform, "Switch rim", .60f, .16f, .99f, .84f, Gold);
            RoundWelcomePill(rim, Gold);
            var rail = Image(rim.transform, "Switch rail", .018f, .06f, .982f, .94f, Midnight);
            RoundWelcomePill(rail, Midnight);
            rail.raycastTarget = true;
            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = rail;
            var switchColors = toggle.colors;
            switchColors.disabledColor = new Color(.66f, .66f, .66f, 1);
            toggle.colors = switchColors;
            var mark = Image(rail.transform, "Selected position", .025f, .075f, .495f, .925f, Gold);
            RoundWelcomePill(mark, Gold);
            var on = Text(rail.transform, "On", "ON", 32, 0, 0, .5f, 1, Cream);
            var off = Text(rail.transform, "Off", "OFF", 32, .5f, 0, 1, 1, Cream);
            var switchView = rail.gameObject.AddComponent<SwitchTrackView>();
            Bind(switchView, "toggle", toggle, "highlight", mark.rectTransform, "off", off, "on", on);
            var style = new SerializedObject(switchView);
            style.FindProperty("active").colorValue = Midnight;
            style.FindProperty("inactive").colorValue = Cream;
            style.FindProperty("onAtLeft").boolValue = true;
            style.ApplyModifiedPropertiesWithoutUndo();
            return toggle;
        }

        private static Sprite JourneyCircle() => CreateJourneyCircle("Journey circle", false);
        private static Sprite SharedJourneyRing() => CreateJourneyCircle("Journey ring", true);

        private static Sprite CreateJourneyCircle(string name, bool outline)
        {
            string path = NextStopArt + name + ".png";
            if (!File.Exists(path))
            {
                const int size = 256;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float radius = Vector2.Distance(new Vector2(x, y), new Vector2(127.5f, 127.5f));
                        float alpha = Mathf.Clamp01(126 - radius);
                        if (outline) alpha *= Mathf.Clamp01(radius - 110);
                        pixels[y * size + x] = new Color(1, 1, 1, alpha);
                    }
                texture.SetPixels32(pixels); texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            return ImportNextStopSprite(name);
        }
    }
}

