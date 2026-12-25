# The Next Stop

The Next Stop is a portrait Android walking game set in a rainy city. You play a traveler who meets people at late-night stops, from a corner store to a rooftop. Real steps unlock illustrated story pages. At turning points, you choose how to respond, and your choice changes what happens next and what the story leaves you with.


## Start playing

1. Open the supplied **TheNextStop-Android.apk** on an ARM64 Android phone running Android 8.0 or later. This is a signed APK for direct installation.
2. Enter your name, choose **She / Her**, **He / Him**, or **They / Them**, and tap **Start Journey**. Your selection sets your traveler portrait. The game adds a short tag to your name for the leaderboard.
3. Allow the app to read your activity when Android asks. On Android 14 or later, you can also open **Settings → Health Connect** and grant step access. Health Connect can read the steps recorded by a compatible connected app or device.
4. Walk, then open the game to see your steps and unlocked pages. Swipe the story card or use the arrows to turn pages. When two choices appear, pick one. The next step milestone reveals its outcome.
5. Reach **10,000 steps in a day** to add a day to your streak. When you finish your current story and read its ending, the next episode becomes available on a later calendar day.

You can start as a guest. An internet connection is needed for first-time live sign-in, account changes, and leaderboard updates. A returning player with cached progress can continue offline and sync when the connection returns.

## What the buttons do

| On screen | What it does |
| --- | --- |
| **Traveler portrait** | Opens your profile with your handle, level, XP progress bar, lifetime steps, today's steps, current streak, and longest streak. |
| **Coin counter** | Shows the coins earned from walking. |
| **Flame counter** | Shows your current streak of days reaching the step goal. |
| **Trophy** | Opens the leaderboard. Switch between **Daily**, **Weekly**, and **Monthly**. It shows the top 20 and highlights your row if you are in the list. Your rank is shown separately when you are outside it. |
| **Gear** | Opens Settings for **Music**, **Sound**, **Vibration**, **Health Connect**, and account options. |
| **Step ring** | Shows today's steps against 10,000. The source label below it tells you where the steps came from. |
| **Story card** | Shows the current page, page count, and the next step requirement. Swipe or use the arrows. Tap one of the two responses when a choice appears. |
| **While you were walking → Continue** | Closes the recap, which shows credited steps, coins earned, and progress toward today's goal. |
| **Link Account** | Adds an email and password to your guest account. Enter the email, password, and confirmation. Settings then shows the linked email and cloud save status. |
| **Sign In / Switch Account** | Restores a linked journey using its email and password. Use **Forgot Password** from this form if needed. |
| **Retry Save / Sign Out** | Retry a pending cloud connection when offered, or sign out of a linked account from Settings. |

## Story and rewards

Each episode has 12 pages. The first page is available immediately. Later pages unlock at different step milestones, up to 10,000 story steps. Each episode includes a decision and a different outcome and ending for each choice. For example, at *The Corner Store* you can offer Nia company or give her a warm drink and a quiet moment. That choice is remembered in the next story.

| What you do | What you get |
| --- | --- |
| Walk 100 credited steps | 1 coin toward your lifetime total. |
| Walk 4 credited steps | 1 XP. Level thresholds start at 50 XP and double to 100, 200, 400, and so on. |
| Reach a story milestone | Another page or the outcome of a choice. |
| Finish the day's 10,000-step goal | Progress toward your daily streak. |

The daily counter resets on the next calendar day. A missed goal can break the streak, but you keep the story pages and choices you've earned. If you still have pages left, you can keep walking toward the same story on the next day. After the tenth story, you can keep earning coins and XP and compete on the leaderboard.

## Verify the multiplayer loop

1. Open the APK on two phones using **different accounts**. For a first-time setup, choose a different name on each. Both phones should be online.
2. Allow step tracking, then walk with one phone. Confirm its step ring increases.
3. Give that phone time to upload, then close and reopen the Daily leaderboard on the other phone. Check the first player's tagged handle and updated score. Keep both phones on the same calendar day for this test.

Leaderboard scores use **real credited steps**. The game publishes periodically while open and online, around every 15 seconds, and reads the board when you open it or switch periods. The board can include generated opponents to fill out the competition. For a two-player demonstration, follow the two tagged player accounts so their updates are easy to identify.

## Unity setup

1. Clone this repository. Install **Unity 6.0.71f1** through Unity Hub with **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK**.
2. Open the repository as a Unity project. Let the packages and Android dependencies resolve. Switch the active build target to **Android**.
3. Open [Welcome.unity](Assets/_Project/Scenes/NextStop/Welcome.unity) and press Play. The authored Welcome scene is the main entry point. The older Boot scene redirects to it.
4. For Editor testing, start a journey and use **The Next Stop → Simulate → Add 500 Steps** or **Add 1,000 Steps**. The same menu has streak shortcuts. The Editor preview can also expose a debug panel through the step ring. The interactive simulation tool can use Firebase for a cloud test. Simulated steps advance the story and rewards but stay out of real leaderboard scores.
5. Run **Window → General → Test Runner → EditMode → Run All**. The suite includes tests that enter Play Mode and check the Welcome flow, story choices, save recovery, and daily rollover.

To build from source, use **File → Build Profiles → Android**, with **Welcome** as the first enabled scene, and build an APK. The project's batch build method is `StepVerse.Editor.SceneAuthoring.BuildAndroidSteps`, which outputs `Builds/Android/TheNextStop.apk`. Use the APK supplied with this submission for a quick review.

### Firebase setup for the source project

The supplied APK is already configured for the demo Firebase project. For a fresh source checkout with live services, use Firebase configuration files from the project you are authorized to use:

- Register the Android app with the project's package ID, `com.saurav.stepverse`. Put `google-services.json` at `Assets/google-services.json` and the desktop config at `Assets/StreamingAssets/google-services-desktop.json` for live Editor testing.
- Enable **Anonymous** and **Email/Password** in Firebase Authentication. Create the Realtime Database and publish the repository's [database.rules.json](database.rules.json) to that database.
- If you use a different Firebase project, update the database URL in [JourneyCloudSave.cs](Assets/_Project/Scripts/Backend/JourneyCloudSave.cs) and [JourneyHandleReservation.cs](Assets/_Project/Scripts/Backend/JourneyHandleReservation.cs) to match it. Ensure the app package ID still matches its Firebase registration.

Firebase config files are excluded from Git. This prototype uses Firebase Authentication and Realtime Database and does not require Firebase Functions.

## How the parts connect

| Part | How it works |
| --- | --- |
| **Android walking** | A Java bridge listens to Android's `TYPE_STEP_COUNTER` through `SensorManager`. Unity requests activity-recognition permission, keeps a baseline for the cumulative reading, and credits changes. On Android 14+, the optional Health Connect bridge reads the day's step total. The walking logic reconciles the two sources so it doesn't simply add the same walk twice. |
| **Walking while the game is closed** | On return, the app reads the latest available sensor or Health Connect total and can credit steps recorded while away. Recovery depends on device sensor support, permissions, and the records available. |
| **Game logic** | The story controller applies the page gates and keeps choices with the journey. The walking coordinator handles step readings and calendar-day rollover. The presenter supplies the text and button states to the authored Unity UI. |
| **Startup** | [JourneyBootstrap](Assets/_Project/Scripts/Core/Bootstrap/JourneyBootstrap.cs) creates and connects the story, walking, and account services and cleans them up when the scene closes. |
| **Guest and linked accounts** | Firebase Authentication gives a guest a user ID. Linking an email and password keeps that ID and its progress. Signing in on another device reads the save tied to the linked account. |
| **Cloud save** | Progress lives under `nextStopCloudSaves/<uid>` in Firebase Realtime Database. It includes story progress, choices, and walking history. The game stores a pending recovery snapshot on the device when an upload needs retrying. Revision checks detect overlapping writes before newer cloud data is replaced. |
| **Leaderboard** | Firebase Realtime Database stores real-step scores under `nextStopLeaderboard`, grouped by day, week, and month. The game uploads the scores, and other clients fetch them when opening the board. |
| **Trust and limits** | Firebase rules scope user writes and enforce score bounds. The game supplies the step totals, so this prototype does not provide server-verified proof of walking. |

## Submission notes and credits

- **Prototype scope:** Ten branching episodes, a solo story, and a shared leaderboard. The social experience is asynchronous competition.

- **Credits:** Game concept and project by Saurav. The story text and UI are original to the project. Illustrated backgrounds, traveler art, and the train launcher icon were created with OpenAI image generation. The game uses Unity URP, Unity UI, TextMesh Pro, the Firebase Unity SDK, Android step sensor APIs, and Health Connect. The bundled Liberation Sans fallback carries its SIL Open Font License in the project.
