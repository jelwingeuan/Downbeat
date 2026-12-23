# Downbeat!

A first-person VR rhythm-action game for Meta Quest that teaches odd time signatures (4/4 → 3/4 → 5/8 → 7/8). It is a final year project at MMU by Offbeat Studios, a team of four students.

![Three screens from the timing test: the menu, a 7/8 bar grouped 2+2+3, and a calibration pass](docs/images/timing-test.png)

*Screens from the Unity Editor, played by a simulated player. The red "Redo" is a freeze we caused on purpose.*

## Status

**There is no game to play yet.** This repo holds the rhythm clock and a headset timing test, which measures how late sound and picture arrive so the game can judge hits fairly.

| Part | State |
|---|---|
| Rhythm clock and 4/4, 3/4, 5/8 and 7/8 patterns | Done |
| Timing test app | Done, tested in the Editor with a simulated player |
| Unit tests | 67 Edit Mode tests, all passing on 23 December 2026 |
| Real delay numbers from Quest 2 and Quest 3 | Not measured yet. The app has not run on a headset |
| Scoring, combat and art | Start in January 2027 |

## Set up

1. In Unity Hub, install **Unity 6000.3.31f1** with **Android Build Support**, including its SDK, NDK and OpenJDK options. Everyone on the team needs this exact version.
2. Clone the repo into a folder whose path has no `!`. Such paths can break Android builds.

   ```bash
   git clone https://github.com/jelwingeuan/Downbeat.git
   ```

3. In Unity Hub, choose **Add project from disk** and pick the folder. The first open takes a while, because Unity downloads the packages.
4. Open `Assets/Scenes/SampleScene.unity` and press Play. The timing test builds its own screen.

In the Editor, **J** stands for the B button and **K** for the A button.

## Build for Quest

1. Join or create a developer organisation on Meta's developer site, then turn on developer mode in the Meta Horizon phone app. [Meta's setup page](https://developers.meta.com/horizon/documentation/native/android/mobile-device-setup) has the steps.
2. On Windows only, install Meta's [ADB drivers](https://developers.meta.com/vr/downloads/package/oculus-adb-drivers/).
3. Connect the headset with a USB data cable and accept the prompt inside it.
4. In Unity, open **File > Build Profiles**, pick **Meta Quest** and choose **Switch Profile**. You only need to switch once.
5. Choose **Build And Run**. The first build can take over 20 minutes.

If the build says Android SDK Platform 32 is missing, install it with `sdkmanager "platforms;android-32"`, because Unity Hub doesn't offer it. `sdkmanager` comes with Unity, in `PlaybackEngines/AndroidPlayer/SDK/cmdline-tools`. On Windows, run it as administrator.

The app installs as `com.offbeatstudios.downbeattiming`.

## Use the timing test

On the right controller: **B** moves down the menu, **A** selects, and holding **A+B** for one second goes back.

| Test | What you do | What it measures |
|---|---|---|
| Press to sound | Press B 50 times while a phone records | Delay from button to beep |
| Sound to picture | Film 30 flashes at 240 fps | Gap between sound and picture |
| Beat stability | Record 5 minutes of clicks | Whether the beat drifts |
| Calibrate | Tap 40 beats, then 40 more to check | Your delay, and whether correcting for it works (within ±15 ms) |
| Pattern check | Listen to 5/8 and 7/8 | Accents and groupings sound right |

- Set **Output** to speaker or wired first. Plug headphones in before you open the app, and don't use Bluetooth, which adds its own delay.
- Set the headset's auto sleep to longer than 5 minutes. If the headset sleeps, the test stops early.
- **Redo** means run it again, and says why. Either something spoiled the run, or the calibration check missed the ±15 ms limit.

Each run saves a CSV file on the headset. Copy them to your computer with:

```bash
adb pull /sdcard/Android/data/com.offbeatstudios.downbeattiming/files/ timing-logs
```

`adb` comes with Unity, in `PlaybackEngines/AndroidPlayer/SDK/platform-tools`.

## Run the unit tests

In Unity, open **Window > General > Test Runner**, choose **EditMode** and click **Run All**.

There are no automatic checks on GitHub yet, so run these before you push.

## Work on the code

- Our code is in `Assets/Downbeat`. The other folders in `Assets` hold Unity's own files and settings.
- [The architecture notes](docs/ARCHITECTURE.md) explain the code structure, the timing rules and the known traps.
- [The timing test design](docs/superpowers/specs/2026-12-23-timing-test-v2-design.md) explains why each test works the way it does.
- Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/), for example `fix(clock): queue clicks 1 s ahead`.

## Licence and credits

This project has no open-source licence. All rights stay with the Offbeat Studios team, except for these parts:

- [Barlow Condensed](https://github.com/jpt/barlow) and Liberation Sans fonts: SIL Open Font License 1.1.
- XR Interaction Toolkit samples and TextMesh Pro files: © Unity Technologies, Unity Companion License.
- The sample emoji in `Assets/TextMesh Pro/Sprites`: EmojiOne, under its own terms.
- Unity's project template files (`Assets/TutorialInfo`, `Assets/Readme.asset`) and the Unity Pipeline guide in `tools/unity-pipeline`: © Unity Technologies, under Unity's own terms.
