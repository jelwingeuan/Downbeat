# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

Downbeat! is a first-person VR rhythm-action game for an MMU final year project. It teaches odd time signatures (4/4 → 3/4 → 5/8 → 7/8) through Hit and Accent attacks on a virtual bass. The target headset is Meta Quest 2 (with Quest 3 also tested), using Unity 6000.3.31f1, URP and OpenXR (Unity's Meta OpenXR package, not Meta's own SDK). FYP1 currently covers the rhythm clock and a headset timing test. Scoring, combat and art start in January 2027.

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
unity command build run --profile-name "Meta Quest" --output-path Builds/DownbeatTiming.apk --options '["DetailedBuildReport"]' --confirm true --project-path .
unity command build status --project-path .

# macOS path; on Windows, adb is in the same SDK/platform-tools folder of the Editor install
ADB=/Applications/Unity/Hub/Editor/6000.3.31f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb
$ADB install -r Builds/DownbeatTiming.apk
$ADB pull /sdcard/Android/data/com.offbeatstudios.downbeattiming/files/ <dest>   # timing CSVs
```

Never judge timing in the Editor: asset refreshes stall it for up to a second.

## Rhythm code architecture (`Assets/Downbeat`)

- **Assemblies:** `Downbeat` (runtime, `Scripts/`) and `Downbeat.Tests` (Edit Mode only, `Tests/`).
- **Pure C# classes:** `MeterPattern`, `TimingStats`, `DspSmoother` and `TestResult` use no UnityEngine, so they are fully unit-tested. Keep timing maths in classes like these, not in MonoBehaviours.
- **`MeterPattern`:** a bar is a list of groups (e.g. `[2,2,3]`). The accent falls on the first step of each group. `bpm` is always the quarter-note tempo, also for eighth-note patterns.
- **`RhythmClock`:** the MonoBehaviour that owns song time.
  - Schedules clicks with `AudioSource.PlayScheduled` on `AudioSettings.dspTime`. `StartPattern(pattern, clicks)` stops clicking after that many.
  - `SkippedClicks` counts the clicks a stall made too late to play.
  - Exposes `SongTime`, a smoothed audio clock that never runs backwards.
  - `SongTimeAt(realtime)` converts an input event's `realtimeSinceStartup` timestamp.
  - `ClickScheduled` fires up to 1 s *before* a click sounds. Visuals must wait until `SongTime >= StepTime(step)`.
- **`DspSmoother`:** averages `dspTime - realtime` over 60 frames. It lags the true audio position by about half a DSP buffer, so per-device audio offsets must come from calibration, never from hard-coded numbers.

## Timing test app

`TimingTest` runs the tests, `TimingTestView` draws the canvas, and `TestResult` holds the pass and Redo limits. Design: `docs/superpowers/specs/2026-12-23-timing-test-v2-design.md`.

- **Calibrate:** round 1 (`tap_test` rows) saves the median tap error in PlayerPrefs as `TapDelayMs.speaker` or `TapDelayMs.wired`, if all 40 taps came and their SD is 35 ms or less. Round 2 (`tap_check` rows) passes if the SD is again 35 ms or less and its median minus that delay is within ±15 ms. The delay includes the player's own habit of tapping early, so it is not the hardware delay.
- **Redo:** any skipped click, or over 1% of frames longer than 1.5 display frames. In Sound to picture, a flash more than 1.5 display frames after its click time is also a Redo. Pausing the app stops a run early. Results are kept until the app closes.
- **While calibrating, nothing on screen may change on the beat**, only on a tap. Otherwise people tap to the picture.
- **CSVs:** one file per run or round. `#` lines hold the device info before the rows and the result after them. `error_ms` and `median_ms` are raw, before the saved delay is subtracted. A file with no `# status=` line is unfinished, because the Quest can kill the app without warning. After a long stall, `nearest_step` and `error_ms` on click and flash rows can point at the wrong step. In sound to picture, beat stability and pattern check, use `song_time_at_event - index * unit` instead (0.6 s beats, 0.3 s eighths, 60/59 s flashes). Tap files count taps in `index` too, so it is not the step there.
- **Fonts and textures** are in `Resources`. The two SDF font assets are static and hold ASCII only. To add characters, turn on Include Font Data for the `.ttf` and make them again.

## Timing rules

- Never accumulate `Time.deltaTime` for musical time. Compute step times as `step * unit` from the clock.
- Signed error is negative when early and positive when late. Judge timing and Hit/Accent choice separately.
- Starting hit windows (to tune after headset tests): Perfect ±30, Great ±50, Good ±70, Mid ±90, Bad up to ±120 ms. Target a locked 72 Hz.

## Gotchas

- Keep the project at a path without `!`. A path containing `!/` can break Android/Gradle builds.
- Quest 2's last OS is v2.13 and its last SDK is v213. Don't adopt APIs newer than that while Quest 2 is a target.
- Commits use Conventional Commits (`feat(rhythm): ...`). Make one logical change per commit.
