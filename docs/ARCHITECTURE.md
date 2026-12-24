# Architecture

How the Downbeat! code works, with the commands, timing rules and known traps.

## Project

Downbeat! is a first-person VR rhythm-action game for an MMU final year project. It teaches odd time signatures (4/4 → 3/4 → 5/8 → 7/8) through Hit and Accent attacks on a virtual bass. The target headset is Meta Quest 2 (with Quest 3 also tested), using Unity 6000.3.31f1, URP and OpenXR (Unity's Meta OpenXR package, not Meta's own SDK). FYP1 currently covers the rhythm clock, calibration and a playable 4/4 tutorial. The virtual bass, the 5/8 encounter, combat and art start in January 2027.

## Commands

The `unity` CLI (in `~/.unity/bin`) drives the open Editor through the `com.unity.pipeline` package. Run these from the project root, or pass `--project-path .`.

```bash
unity open .                                    # open the project
unity status --until-ready --project-path .     # wait for the Editor
unity command script recompile                  # recompile after editing C#
unity command console status --project-path .   # compile errors and console counts
unity command test run --mode editor --project-path .                        # all Edit Mode tests
unity command test run --mode editor --filter Downbeat.Tests.TimingStatsTests --project-path .   # one fixture or test

# Quest APK (release, so debug overhead can't skew timing); poll until completed. First build takes 20+ min.
unity command build run --profile-name "Meta Quest" --output-path Builds/DownbeatTutorial.apk --options '["DetailedBuildReport"]' --confirm true --project-path .
unity command build status --project-path .

# macOS path; on Windows, adb is in the same SDK/platform-tools folder of the Editor install
ADB=/Applications/Unity/Hub/Editor/6000.3.31f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb
$ADB install -r Builds/DownbeatTutorial.apk
$ADB pull /sdcard/Android/data/com.offbeatstudios.downbeattiming/files/ <dest>   # timing CSVs
```

Never judge timing in the Editor: asset refreshes stall it for up to a second.

## Rhythm code architecture (`Assets/Downbeat`)

- **Assemblies:** `Downbeat` (runtime, `Scripts/`) and `Downbeat.Tests` (Edit Mode only, `Tests/`).
- **Pure C# classes:** `MeterPattern`, `TimingStats`, `DspSmoother`, `TestResult`, `HitJudge` and `BeatSpots` use no UnityEngine, so they are fully unit-tested. Keep timing maths in classes like these, not in MonoBehaviours.
- **`MeterPattern`:** a bar is a list of groups (e.g. `[2,2,3]`). The accent falls on the first step of each group. `bpm` is always the quarter-note tempo, also for eighth-note patterns.
- **`RhythmClock`:** the MonoBehaviour that owns song time.
  - Schedules clicks with `AudioSource.PlayScheduled` on `AudioSettings.dspTime`. `StartPattern(pattern, clicks)` stops clicking after that many.
  - `SkippedClicks` counts the clicks a stall made too late to play.
  - Exposes `SongTime`, a smoothed audio clock that never runs backwards.
  - `SongTimeAt(realtime)` converts an input event's `realtimeSinceStartup` timestamp.
  - `ClickScheduled` fires up to 1 s *before* a click sounds. Visuals must wait until `SongTime >= StepTime(step)`.
- **`DspSmoother`:** averages `dspTime - realtime` over 60 frames. It lags the true audio position by about half a DSP buffer, so per-device audio offsets must come from calibration, never from hard-coded numbers.

## App

`TimingTest` owns the menu and Calibrate, and hands over to `Tutorial`. `TimingTestView` draws the panel, and `TestResult` holds Calibrate's pass and Redo limits.

- **Tutorial:** ready, 8 count-in clicks, 64 beats, summary. The clock only plays the count-in. The song is one clip, scheduled on the clock's ninth beat, so it can't drift from it.
- **Everything the player sees and is graded on runs on `SongTime` minus the count-in and the saved delay**, so the rings, the heard sound and the grades agree.
- **`HitJudge`** holds all grading rules and the only accent rule (`WantsAccent`). Beats close in order. An early Terrible leaves its beat open, so a stray press doesn't ruin the right one after it.
- **`BeatSpots`** picks where each beat comes out. `TutorialStage` draws the rings, neck and amp, and `PassiveAmp` is a placeholder until there is a model.
- **To change the tempo**, change `Tutorial.Bpm` and `BPM` in `tools/music/tutorial44.py`, then make the track again.
- **Calibrate:** round 1 (`tap_test` rows) saves the median tap error in PlayerPrefs as `TapDelayMs.speaker` or `TapDelayMs.wired`, if all 40 taps came and their SD is 35 ms or less. Round 2 (`tap_check` rows) passes if the SD is again 35 ms or less and its median minus that delay is within ±15 ms. The delay includes the player's own habit of tapping early, so it is not the hardware delay.
- **Redo (Calibrate):** any skipped click, or over 1% of frames longer than 1.5 display frames. Pausing the app stops a run early. Results are kept until the app closes.
- **While calibrating, nothing on screen may change on the beat**, only on a tap. Otherwise people tap to the picture.
- **CSVs:** one file per calibration round or song. `#` lines hold the device info before the rows and the result after them. `error_ms` and `median_ms` are raw, before the saved delay is subtracted. Song files (`tutorial_44`) have a row per press, count-in included, and `delay_ms` at the end is what to subtract. A file with no `# status=` line is unfinished, because the Quest can kill the app without warning.
- **Fonts and textures** are in `Resources`. The two SDF font assets are static and hold ASCII only. To add characters, turn on Include Font Data for the `.ttf` and make them again.

## Timing rules

- Never accumulate `Time.deltaTime` for musical time. Compute step times as `step * unit` from the clock.
- Signed error is negative when early and positive when late. Judge timing and Hit/Accent choice separately.
- Hit windows (in `HitJudge`, to tune after headset tests): Perfect ±30, Great ±50, Good ±70, Mid ±90, Bad up to ±120 ms. Target a locked 72 Hz.

## Gotchas

- Keep the project at a path without `!`. A path containing `!/` can break Android/Gradle builds.
- Unity turns off the Quest features when the project is opened on the PC platform. See the README, and check `OpenXR Package Settings.asset` before committing.
- Quest 2's last OS is v2.13 and its last SDK is v213. Don't adopt APIs newer than that while Quest 2 is a target.
- Commits use Conventional Commits (`feat(rhythm): ...`). Make one logical change per commit.
