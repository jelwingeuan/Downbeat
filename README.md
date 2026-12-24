# Downbeat!

A first-person VR rhythm-action game for Meta Quest that teaches odd time signatures (4/4 → 3/4 → 5/8 → 7/8). It is a final year project at MMU by Offbeat Studios, a team of four students.

![Three screens from the 4/4 tutorial: the ready screen, a perfect accent on beat 1, and the results](docs/images/tutorial.png)

*Screens from the Unity Editor, played by a simulated player.*

## Status

**The 4/4 tutorial is playable.** You hit along to a rock track, get a grade for every beat, and see your results at the end. A calibration step measures your delay first, so the grades are fair.

| Part | State |
|---|---|
| Rhythm clock and 4/4, 3/4, 5/8 and 7/8 patterns | Done |
| Calibration | Done, tested in the Editor with a simulated player |
| 4/4 tutorial with grades, combo and results | Done, tested in the Editor with simulated players |
| Unit tests | 102 Edit Mode tests, all passing on 24 December 2026 |
| Running on a headset | Not tried yet |
| Virtual bass, 5/8 encounter, combat and art | Start in January 2027 |

## Set up

1. In Unity Hub, install **Unity 6000.3.31f1** with **Android Build Support**, including its SDK, NDK and OpenJDK options. Everyone on the team needs this exact version.
2. Clone the repo into a folder whose path has no `!`. Such paths can break Android builds.

   ```bash
   git clone https://github.com/jelwingeuan/Downbeat.git
   ```

3. In Unity Hub, choose **Add project from disk** and pick the folder. The first open takes a while, because Unity downloads the packages.
4. Open `Assets/Scenes/SampleScene.unity` and press Play. The app builds its own screens.

In the Editor, **J** stands for the B button and **K** for the A button.

## Build for Quest

1. Join or create a developer organisation on Meta's developer site, then turn on developer mode in the Meta Horizon phone app. [Meta's setup page](https://developers.meta.com/horizon/documentation/native/android/mobile-device-setup) has the steps.
2. On Windows only, install Meta's [ADB drivers](https://developers.meta.com/vr/downloads/package/oculus-adb-drivers/).
3. Connect the headset with a USB data cable and accept the prompt inside it.
4. In Unity, open **File > Build Profiles**, pick **Meta Quest** and choose **Switch Profile**. You only need to switch once.
5. Choose **Build And Run**. The first build can take over 20 minutes.

If the build says Android SDK Platform 32 is missing, install it with `sdkmanager "platforms;android-32"`, because Unity Hub doesn't offer it. `sdkmanager` comes with Unity, in `PlaybackEngines/AndroidPlayer/SDK/cmdline-tools`. On Windows, run it as administrator.

The app installs as `com.offbeatstudios.downbeattiming`.

## Play

On the right controller: **B** moves down the menu, **A** selects, and holding **A+B** for one second goes back.

1. Set **Output** to speaker or wired. Plug headphones in before you open the app, and don't use Bluetooth, which adds its own delay.
2. Run **Calibrate**. Tap 40 beats, then 40 more to check. It saves your delay for that output.
3. Open **Tutorial 4/4** and press **A**. After READY, 3, 2, 1, the song starts.

In the tutorial, a numbered ring comes out at a random one of four spots. Press when it closes on the circle.

| Bars | What to press |
|---|---|
| 1 to 4 | **B** (Hit) on every beat |
| 5 to 16 | **A** (Accent) on beat 1, **B** on beats 2, 3 and 4 |

| Grade | How close to the beat |
|---|---|
| Perfect | 30 ms |
| Great | 50 ms |
| Good | 70 ms |
| Mid | 90 ms |
| Bad | 120 ms |
| Terrible | Further away |

The score counts beats from Perfect to Mid with the right button. These limits are starting values, to be tuned with real players.

Each calibration round and each song saves a CSV file on the headset. Copy them to your computer with:

```bash
adb pull /sdcard/Android/data/com.offbeatstudios.downbeattiming/files/ timing-logs
```

`adb` comes with Unity, in `PlaybackEngines/AndroidPlayer/SDK/platform-tools`.

## If Quest support switches off

Opening the project on the PC platform makes Unity turn off Meta Quest Support and some controller profiles, and a Quest build then fails. Don't commit changes to `Assets/XR/Settings/OpenXR Package Settings.asset` or `ProjectSettings/BuildProfileUtilityOpenXR.asset` that come from there. Keep `com.unity.xr.openxr` at 1.19.0 or newer.

## Run the unit tests

In Unity, open **Window > General > Test Runner**, choose **EditMode** and click **Run All**.

There are no automatic checks on GitHub yet, so run these before you push.

## Work on the code

- Our code is in `Assets/Downbeat`. The other folders in `Assets` hold Unity's own files and settings.
- [The architecture notes](docs/ARCHITECTURE.md) explain the code structure, the timing rules and the known traps.
- [The timing test design](docs/superpowers/specs/2026-12-23-timing-test-v2-design.md) explains why Calibrate works the way it does. The other tests it describes were removed; the last commit with them is `b6225c0`.
- `tools/music/tutorial44.py` makes the tutorial's track, our own original. To use another one, replace `Assets/Downbeat/Resources/Music/Tutorial44.wav` with a 120 BPM file that starts exactly on beat 1.
- Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/), for example `fix(clock): queue clicks 1 s ahead`.

## Licence and credits

This project has no open-source licence. All rights stay with the Offbeat Studios team, except for these parts:

- [Barlow Condensed](https://github.com/jpt/barlow) and Liberation Sans fonts: SIL Open Font License 1.1.
- XR Interaction Toolkit samples and TextMesh Pro files: © Unity Technologies, Unity Companion License.
- The sample emoji in `Assets/TextMesh Pro/Sprites`: EmojiOne, under its own terms.
- Unity's project template files (`Assets/TutorialInfo`, `Assets/Readme.asset`) and the Unity Pipeline guide in `tools/unity-pipeline`: © Unity Technologies, under Unity's own terms.
