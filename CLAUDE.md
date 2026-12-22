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

ADB=/Applications/Unity/Hub/Editor/6000.3.31f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb
$ADB install -r Builds/DownbeatTiming.apk
$ADB pull /sdcard/Android/data/com.offbeatstudios.downbeattiming/files/ <dest>   # timing CSVs
```

Never judge timing in the Editor: asset refreshes stall it for up to a second. CSVs start with `#` header lines.

## Rhythm code architecture (`Assets/Downbeat`)

- **Assemblies:** `Downbeat` (runtime, `Scripts/`) and `Downbeat.Tests` (Edit Mode only, `Tests/`).
- **Pure C# classes:** `MeterPattern`, `TimingStats` and `DspSmoother` use no UnityEngine, so they are fully unit-tested. Keep timing maths in classes like these, not in MonoBehaviours.
- **`MeterPattern`:** a bar is a list of groups (e.g. `[2,2,3]`). The accent falls on the first step of each group. `bpm` is always the quarter-note tempo, also for eighth-note patterns.
- **`RhythmClock`:** the MonoBehaviour that owns song time.
  - Schedules clicks with `AudioSource.PlayScheduled` on `AudioSettings.dspTime`.
  - Exposes `SongTime`, a smoothed audio clock that never runs backwards.
  - `SongTimeAt(realtime)` converts an input event's `realtimeSinceStartup` timestamp.
  - `ClickScheduled` fires up to 0.2 s *before* a click sounds. Visuals must wait until `SongTime >= StepTime(step)`.
- **`DspSmoother`:** averages `dspTime - realtime` over 60 frames. It lags the true audio position by about half a DSP buffer, so per-device audio offsets must come from calibration, never from hard-coded numbers.

## Timing rules

- Never accumulate `Time.deltaTime` for musical time. Compute step times as `step * unit` from the clock.
- Signed error is negative when early and positive when late. Judge timing and Hit/Accent choice separately.
- Starting hit windows (to tune after headset tests): Perfect ±30, Great ±50, Good ±70, Mid ±90, Bad up to ±120 ms. Target a locked 72 Hz.

## Gotchas

- Keep the project at a path without `!`. A path containing `!/` can break Android/Gradle builds.
- Quest 2's last OS is v2.13 and its last SDK is v213. Don't adopt APIs newer than that while Quest 2 is a target.
- Commits use Conventional Commits (`feat(rhythm): ...`). Make one logical change per commit.
