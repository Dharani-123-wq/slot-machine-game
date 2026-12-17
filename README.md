# Slot Machine - Unity Assignment

A 3-reel slot machine built in **Unity 2022.3 LTS** with uGUI, using the supplied "JACKPOT" artwork.
Pull the lever (or press **SPACE**), the reels spin and stop one after another, and you win when **all three
reels show the same symbol on the pay line**.

![Reference design supplied with the assets](Docs/reference_design.gif)

## Contents
1. [Game overview](#game-overview)
2. [How to run it](#how-to-run-it)
3. [Rules, pay table and fairness](#rules-pay-table-and-fairness)
4. [Bonus features](#bonus-features)
5. [Thought process and architecture](#thought-process-and-architecture)
6. [Project structure](#project-structure)
7. [Tests](#tests)
8. [Notes and assumptions](#notes-and-assumptions)

---

## Game overview

| | |
|---|---|
| Reels / rows | 3 reels, 3 visible rows, **middle row is the pay line** |
| Symbols | Seven, Cherry, Bell, Bar (the four supplied symbol sprites) |
| Win rule | All 3 pay-line symbols identical |
| Bets | 10 / 50 / 100 credits (arrows next to BET) |
| Bankroll | 1000 credits to start, saved between sessions |
| Controls | Click the lever, click SPIN, or press **SPACE / ENTER**; X (top right) restarts after confirmation |

## How to run it

### A) In Unity (recommended)
1. Open the folder with **Unity 2022.3 LTS** (any 2022.3.x; Unity will offer to upgrade if yours differs).
2. On first open the project **builds its own scene automatically** (sprite import settings, config asset,
   prefabs, animation clip and `Assets/Scenes/SlotMachine.unity`). The same thing is available any time from
   **Slot Game > 1. Setup Project**.
3. Open `Assets/Scenes/SlotMachine.unity` and press **Play**.

### B) WebGL build (`/Build/WebGL`)
* In Unity: **Slot Game > 2. Build WebGL** (writes to `Build/WebGL`), or from a terminal:
  `Unity -batchmode -quit -projectPath . -executeMethod SlotGame.EditorTools.BuildScript.BuildWebGLFromCommandLine`
* Serve the folder over HTTP - browsers will not run WebGL from `file://`:
  `cd Build/WebGL && python3 -m http.server 8000`, then open <http://localhost:8000>.
* Compression is turned off in the build script, so any static host works (GitHub Pages included).

### C) Instant browser preview (no Unity needed)
`WebPreview/index.html` is a **JavaScript port** of the same rules, reel strips and animation maths, handy
for trying the game quickly: `cd WebPreview && python3 -m http.server 8000`.
It is a convenience copy - the Unity project in `/Assets` is the real submission.

## Rules, pay table and fairness

Each reel is a circular **strip of 20 stops**, exactly like a physical reel. A spin picks one random stop per
reel; the symbols above and below the pay line are the real neighbours on the strip.

| Symbol | Stops on reel | P(3 in a row) | Pays (x bet) | Share of RTP |
|---|---|---|---|---|
| Cherry | 7 | 4.29 % | x4 | 17.2 % |
| Bar | 6 | 2.70 % | x10 | 27.0 % |
| Bell | 4 | 0.80 % | x25 | 20.0 % |
| Seven (**JACKPOT**) | 3 | 0.34 % | x100 | 33.8 % |

* **Hit frequency:** 8.125 % of spins win. **Return to player (RTP): 97.9 %** (exact: `sum((stops/20)^3 x multiplier)`).
* A win pays `bet x multiplier` on top of the bet that was already taken. Two matching symbols pay nothing (per the brief).
* **RNG:** an injectable `IRandomSource`. The Unity build uses a `System.Random` seeded from GUID + tick count
  (not `UnityEngine.Random`, which is global state and cannot be unit-tested). The web preview uses
  `crypto.getRandomValues` with rejection sampling.
* **The outcome is decided before the animation starts.** The reels only *reveal* a result that already exists,
  so animation timing, frame rate or closing the tab cannot change the odds.

All numbers live in one place: `SlotRules.CreateDefault()` (and the `SlotGameConfig` asset, which a designer can edit).

## Bonus features

* **Bet selector** (10 / 50 / 100) like the "Bet 10G / 50G / 100G" menu in the reference GIF; the bet auto-lowers when credits run short.
* **Pull lever** with a squash/spring animation built from the two supplied lever poses.
* **Anticipation / near-miss suspense**: if the first two reels match, the last reel is held back and the pay line flashes (a classic casino trick).
* **Win celebration**: flashing pay line, pulsing winning symbols, count-up prize banner, extra-long fanfare for the **Seven jackpot**.
* **Game-over flow** with the supplied popup and Yes / No buttons; the X button offers a restart with the same popup.
* **Persistent bankroll** (PlayerPrefs, i.e. browser storage on WebGL).
* **Sound**: 7 effects (lever, spin loop, reel stop, win, jackpot, lose, click) synthesised with a script, so there are no licences to track.
* **Fully tested rules** including a 1,000,000-spin Monte-Carlo RTP check.

## Thought process and architecture

**Goals:** correctness of the rules first, then a satisfying reel feel, then clean, testable code.

### Separate the rules from the visuals
```
SlotGame.Core (pure C#, no UnityEngine)        SlotGame.Gameplay (MonoBehaviours, uGUI)
------------------------------------------      -----------------------------------------------
IRandomSource / SystemRandomSource              SlotGameController  - glue: input -> session -> views
ReelStrip, SlotRules, PayTable                  SlotMachineView     - 3 reels + pay line + celebration
SlotMachine  (draws stops)                      ReelView            - recycled-cell scrolling reel
WinEvaluator (outcome -> result)                LeverView, HudView, PopupView, WinBannerView
Wallet, BetSelector                             AudioManager, CreditsStore, SlotGameConfig (ScriptableObject)
SlotGameSession  (state machine)
```
* `Core` is its own assembly with `noEngineReferences`, so the whole game flow runs in fast EditMode tests.
* `SlotGameSession` is a small state machine: `Idle -> Spinning -> Idle | GameOver`. `TryStartSpin` takes the bet and decides the result;
  `CompleteSpin` (called when the reels stop) credits the payout. The controller owns **no** rules.
* Views are "dumb": they receive data and raise events (`SpinPressed`, `ReelStopped`, ...). No view knows another view.
* Data-driven: symbols, stops, payouts, bets and animation feel are in the `SlotGameConfig` ScriptableObject.

### The reel animation (the interesting part - see the long comment in `ReelView.cs`)
* Only **5 symbol Images per reel** exist; they are recycled like a conveyor belt (no allocations while spinning).
* Position is a float in "cells". Phases: accelerate -> cruise -> **quadratic ease-out that starts exactly at the current speed**
  (no visible jerk) -> small overshoot -> smooth spring-back.
* Because the result is known, the symbols that scroll in *after* the stop request are re-mapped (off-screen, above the window)
  so the target lands exactly when the deceleration ends - the reel never has to "wait" up to a full lap for the right symbol,
  and the pictures above/below the pay line are still the true strip neighbours.
* Stops are staggered (reel 1, 2, 3) with an extra delay on reel 3 when anticipation applies.

### Layout and scene generation
All art layers (frame, reel background, lever up/down) share one **816x624** canvas, so they line up by stacking them at the same
position. The measured numbers (window size 108x210, row height 70, lever pivot, ...) are documented in `SlotGameSceneBuilder.MachineLayout`.
The scene is generated by an editor script so the layout is reproducible and reviewable as code.

## Project structure
```
Assets/
  Scripts/
    Core/        pure C# game rules (own assembly)            + SlotGame.Gameplay.asmdef covers:
    Gameplay/    controller, reel/machine/lever views, config, persistence
    UI/          HUD, popup, win banner
    Audio/       AudioManager
  Editor/        scene builder, sprite import rules, WebGL build script (editor-only assembly)
  Tests/EditMode NUnit tests for the Core assembly
  Prefabs/       Reel, Popup, WinBanner (generated)
  Animations/    WinBannerPulse.anim (generated)
  Scenes/        SlotMachine.unity (generated)
  Data/          SlotGameConfig.asset (generated)
  Sprites/       Machine/ (frame, reel background, lever) and Symbols/
  UI/            background, panels and Buttons/ (Yes/No, arrows, close - one PNG per state)
  Sounds/        procedurally synthesised .wav effects
Build/WebGL/     output of the WebGL build
WebPreview/      JavaScript port for instant browser play
Docs/            reference GIF from the asset pack
```

## Tests
Open **Window > General > Test Runner > EditMode > Run All** (39 tests):
reel strip construction, win evaluation for every symbol, session flow (bet taken up-front, payout only on completion,
no double spins, game over, restart), wallet/bet rules, RNG uniformity, and a 1M-spin simulation proving the observed RTP
and hit rate match the closed-form maths.

## Notes and assumptions
* The asset pack contained **only sprites and a reference GIF** (no separate design document), so the layout follows the GIF.
* The 256x1024 arrow/close sheets and the Yes/No sheet were **cut into one PNG per button state** so buttons can use plain Sprite Swap.
* "Wins when all slots have the same symbol" is implemented on the **middle row**; the top and bottom rows are decoration.
* Text uses Unity's built-in legacy `Text` + built-in font to keep the project free of the TextMeshPro import step.
* Uses the legacy Input Manager (the default of a new Unity project) for the SPACE shortcut.
* `.meta` files are generated by Unity when the project is first opened - **commit them** (they hold GUIDs/import settings).
