# Jackpot Classic — 3-Reel Unity Slot Machine

A clean, modular 3-reel slot machine built with Unity (C#), ScriptableObjects, cryptographically seeded weighted RNG, smooth staggered reel animations, synthesized SFX, and a full bonus system.

> **Live playable demo:** [https://shaikmohammedyasin-create.github.io/unity-slot-game/Build/WebGL/](https://shaikmohammedyasin-create.github.io/unity-slot-game/Build/WebGL/)

---

## Game Overview

**Jackpot Classic** uses the provided cabinet, lever, symbol, and UI sprites arranged on a `816 × 624` masked playfield with a crisp center payline:

| Symbol | Weight | 3-of-a-Kind Payout | Bonus / Extra Rule |
| :--- | :---: | :---: | :--- |
| **Lucky 7** (`slot-symbol1.png`) | 12% | **50× Bet** | Top-tier **JACKPOT!** fanfare |
| **Triple BAR** (`slot-symbol4.png`) | 20% | **22× Bet** | — |
| **Golden Bell** (`slot-symbol3.png`) | 28% | **12× Bet** | Awards **+3 Free Spins** |
| **Cherries** (`slot-symbol2.png`) | 40% | **4× Bet** | Left-to-right **2× Cherries = 1× Bet** |

**Verified Math Model:** Analytical effective RTP = **93.97%** | Empirical 100,000-spin RTP ≈ **93.95%** (Monte Carlo, run-to-run variance) | Hit Rate ≈ **20.6%**.

---

## Screenshots

| Gameplay | Jackpot Win State | Paytable & Bonus Modal |
| :---: | :---: | :---: |
| ![Gameplay](screenshots/preview_1_gameplay.png) | ![Jackpot](screenshots/preview_2_jackpot.png) | ![Paytable](screenshots/preview_3_paytable.png) |

---

## Bonus Features

- **Free Spins Bonus:** Landing `3× Golden Bell` awards **+3 Free Spins** (bet is not deducted while spinning free).
- **2-of-a-Kind Consolation Prize:** Landing `2× Cherries` on Reels 1 & 2 refunds **1× Bet** so gameplay stays lively.
- **Auto-Spin (×5) & Turbo Mode:** Hands-free queue and `0.5×` animation speed toggle.
- **Paytable & Reset Modals:** Built directly from the provided `popup.png`, `Yes_No_Btn.png`, and `slot_machine_buttons-*.png` sheets.
- **Synthesized Audio + Mute Toggle:** Custom `.wav` SFX (`lever_pull`, `reel_tick`, `reel_stop`, `win_chime`, `jackpot`) persisted via `PlayerPrefs`.

---

## Instructions to Run WebGL Build

1. Navigate to `Build/WebGL/` inside the repository.
2. Start a local HTTP server (browsers restrict local file loading for WebGL/audio):
   ```bash
   cd Build/WebGL
   python -m http.server 8000
   ```
3. Open `http://localhost:8000` in your browser and press **SPIN**, click the **lever**, or press **Space / Enter**.

> **Note:** `Build/WebGL/index.html` is a self-contained **interactive HTML5/Canvas playable build** included in this repository for instant browser play. It uses the **exact provided sprites**, the **measured reel coordinates** from the cabinet layout, the same **CSPRNG weighted-RNG math** (**93.97% theoretical / 93.95% empirical RTP** over 100k spins, with run-to-run Monte Carlo variance), and the **synthesized SFX** as the Unity project. It ships alongside the **full modular Unity C# project** (18 scripts, ScriptableObject-driven), the **Unity EditMode unit tests** (`Assets/Tests/Editor/SlotGameEditModeTests.cs`), and the one-click Editor wizard `Assets/Editor/SlotGameSetupWizard.cs`. To regenerate the native Unity-compiled WebGL binary:
> 1. Open this folder in **Unity 2022.3 LTS+** (2D Core template).
> 2. Run **Tools → Slot Game → Generate ScriptableObject Assets** (auto-imports all sprites as `Sprite (2D and UI)` and creates the 4 `SymbolData` assets + `SlotConfig`).
> 3. Run **Tools → Slot Game → 2. Build MainScene (One-Click)** (`BuildMainScene` auto-generates Cabinet, 3 masked Reels, Lever, HUD Banner, Spin button, WinEffectsController, and Modals).
> 4. Run **Tools → Slot Game → 3. Build WebGL (One-Click)** (`BuildWebGL` auto-disables WebGL compression and exports directly to `Build/WebGL/`).
> 5. Run `push_to_github.ps1` in PowerShell to push everything cleanly to your public GitHub repository.

---

## Thought Process & Architecture

1. **Outcome-First RNG (`RNGService.cs`):** Spin outcomes are rolled using `System.Security.Cryptography.RandomNumberGenerator` with rejection sampling (zero modulo bias) *before* any reel begins moving. Visuals always land on the exact pre-decided result, preventing payout/animation desyncs.
2. **Data-Driven Design (`SymbolData.cs`, `SlotConfig.cs`):** All drop weights, multipliers, free-spin triggers, and spin timings live in ScriptableObjects so balance can be tuned without modifying C#.
3. **Decoupled Event Bus (`GameEvents.cs`):** `GameManager` never references UI text labels directly; `UIManager` subscribes in `OnEnable`/`OnDisable` with zero `Update()` polling.
4. **Procedural Reel Feel (`ReelController.cs`, `LeverAnimator.cs`):** Recycled UI slots scroll smoothly through 4 phases — anticipation kick-back, ramped cruise, smooth ease-out deceleration, and a damped-sine overshoot bounce — with left-to-right staggered stops.
5. **Defensive State Machine (`GameManager.cs`):** Explicit `Idle / Spinning / Evaluating` states lock Spin, Bet, and Reset buttons while reels move, preventing double-clicks or mid-spin bet manipulation.

---

## Project Folder Structure

```text
├── Assets/
│   ├── Animations/       # Animation specs & procedural reel specs
│   ├── Editor/           # SlotGameSetupWizard.cs (one-click asset generator)
│   ├── Prefabs/          # Prefab coordinate blueprint & prefabs
│   ├── Scripts/
│   │   ├── Core/         # GameManager, GameEvents, AudioManager
│   │   ├── Data/         # SymbolData, SlotConfig (ScriptableObjects)
│   │   ├── Logic/        # RNGService, PayoutEvaluator, BonusManager
│   │   ├── Reels/        # ReelController, SlotMachineController, LeverAnimator
│   │   └── UI/           # UIManager, PaytableUI, ConfirmPopupUI
│   ├── Sounds/           # 5 synthesized WAV sound effects
│   └── UI/               # Organized sprites (Cabinet, Symbols, Buttons, Panels)
├── Build/WebGL/          # Ready-to-serve WebGL / HTML5 preview build
├── Tests/                # 10-suite automated logic & 100k-spin RTP verification
└── README.md
```

---

## Automated Verification Results (`Tests/test_slot_logic.py`)

All **10/10** automated verification suites pass:
- Symbol weight sum (`100`) & payout matrix (`3× Lucky7 = 50×`, `3× BAR = 22×`, `3× Bell = 12× + 3 Free Spins`, `3× Cherry = 4×`, `Left-2 Cherry = 1×`)
- Non-matching combos & right-side pairs return `0`
- CSPRNG uniformity over `50,000` rolls
- `100,000`-spin Monte Carlo simulation: **RTP ≈ 93.95%** (theoretical `93.97%`, run-to-run variance), Hit Rate ≈ **20.6%**
- Bankroll guard blocks insufficient-fund spins while still allowing Free Spins
