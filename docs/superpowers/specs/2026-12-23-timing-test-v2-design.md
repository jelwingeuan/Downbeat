# Timing test app v2: design

Status: approved 23 Dec 2026, with the look changed to the deck's purple neon. Size: small change to the existing app.

![Proposed screens, example numbers](2026-12-23-timing-test-v2-screens.png)

## Why

The app gives the Quest 2 and Quest 3 delay numbers for the GDD and will be shown at Critique 1 on 4 January 2027.
Today it cannot check its own pass mark (tap median within ±15 ms after correction), and bad runs look like good ones.

## Goals

1. **Calibrate, then check.** Replaces the tap test.
   - Round 1: 4 count-in clicks, then 40 taps at 100 BPM. The first 4 taps are warm-up. The median is the player's delay. The wheel has 10 segments, one per 4 taps.
     - Why 40: in mock-player simulation, with 12 scored taps an honest player with 20 ms tap spread failed the ±15 ms check about 1 time in 5 by chance; 36 scored taps bring that to about 1 in 25. This assumes each tap drifts a little with the one before (lag-1 correlation 0.3); with independent taps it is 1 in 8 and 1 in 100.
   - Spread (SD) above 35 ms: "Too uneven, tap again". Nothing is saved.
   - Otherwise the delay is saved for this output (speaker or wired) and A starts round 2.
   - Round 2: the same taps with the delay subtracted. PASS if the spread is 35 ms or less and the median is within ±15 ms, else REDO.
2. **Results on the menu.** Each test shows its latest result for the selected output:
   Not run, Needs recording, Needs video, PASS, Redo, Stopped early or Done.
   - A run is marked Redo if the clock skipped any click, or if more than 1% of frames were late.
   - A late frame took over 1.5 times the display's frame time.
   - Sound to picture is also marked Redo if any flash came more than 1.5 frame times after its click time.
3. **New look: the deck's purple neon** (combat mockups, slides 24-25 and 37), not the GDD's grungy PS2.
   - Dark violet panel, neon-outlined boxes with cut corners, and the deck's rhythm wheel.
   - The wheel has one equal segment per beat, because the beats are equal. Magenta arcs outside it mark the groups (2+3).
   - Accent beats are amber when lit and dark amber when unlit. Other beats light violet.
   - On the menu, five segments stand for the five tests, and the selected row is amber.
   - Results are always written in words, not colour alone.

## Rules that protect the measurements

- While tapping, lights respond to taps only. A light on the beat would let people tap to the light, not the sound.
- Sound to picture keeps its plain black screen and full white flash.
- No tweens, particles or post-processing. Screens change only on a press, a beat or a new number.
- CSV rows stay raw. The delay, late frames, skipped clicks and complete/stopped status go in `#` lines.
- The saved delay includes the player's own habit of tapping early. It is not the hardware delay, and the report must say so.

## Approaches

| Approach | Trade-off |
|---|---|
| **A. Extend the code-built canvas (picked)** | Least new code, no scene to merge. Layout is tuned in code |
| B. Prefab canvas in the scene | Easier to adjust by hand, but adds scene files and wiring for a test tool |
| C. UI Toolkit in world space | Web-like styling, but a rewrite in a system the project does not use |

## Build notes

- Move drawing out of `TimingTest.cs` into one view class. `TimingTest` keeps the test logic.
- Reuse `TapScorer` for both rounds, `MeterPattern` for wheel segments and groups, and `PlayerPrefs` for the saved delay.
- Text: TextMeshPro, already in the project. No text smaller than today's 40 units (30 for the log path).
- Art: textures made for this project, with the glow painted in (no bloom). Font: Barlow Condensed (Google Fonts).

## Not included

Guided run (next, if time allows), in-headset graphs, player profiles, hand tracking, and any scoring grades.
In the pattern check, lights can lead the sound by about 80 ms on Quest 2 until the real gap is measured.

## Done when

- Edit Mode tests cover the delay subtraction, the 35 ms and 15 ms limits, and the Redo rule. All tests pass.
- A simulated player tapping 80 ms late gets +80 ms in round 1 and 0 ms in round 2.
- Every screen matches the picture in Play Mode with no console errors.
- The Quest build succeeds. Text size and frame rate still need a real headset.
